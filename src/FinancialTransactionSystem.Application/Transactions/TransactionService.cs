using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.Domain.Exceptions;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace FinancialTransactionSystem.Application.Transactions;

public class TransactionService : ITransactionService
{
    private readonly IAccountRepository _accounts;
    private readonly ITransactionRepository _transactions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<MoneyCommand> _moneyValidator;
    private readonly IValidator<TransferCommand> _transferValidator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TransactionService> _logger;

    public TransactionService(
        IAccountRepository accounts,
        ITransactionRepository transactions,
        IUnitOfWork unitOfWork,
        IValidator<MoneyCommand> moneyValidator,
        IValidator<TransferCommand> transferValidator,
        TimeProvider timeProvider,
        ILogger<TransactionService> logger)
    {
        _accounts = accounts;
        _transactions = transactions;
        _unitOfWork = unitOfWork;
        _moneyValidator = moneyValidator;
        _transferValidator = transferValidator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<TransactionResponse>> DepositAsync(
        long accountId, MoneyCommand command, CancellationToken cancellationToken)
    {
        var validation = await _moneyValidator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<TransactionResponse>.Failure(Error.Validation(validation));
        }

        var amount = command.Amount!.Value;
        var idempotencyKey = command.IdempotencyKey!;
        var requestHash = RequestHash.Compute(TransactionType.Deposit, null, accountId, amount);

        return await ExecuteAsync(TransactionType.Deposit, idempotencyKey, requestHash, async () =>
        {
            var account = await _accounts.GetByIdForUpdateAsync(accountId, cancellationToken);
            if (account is null)
            {
                return Result<Transaction>.Failure(AccountErrors.NotFound);
            }

            var transaction = Transaction.CreateDeposit(
                NewReferenceNo(), idempotencyKey, requestHash, accountId, amount, _timeProvider.GetUtcDateTime());

            Complete(transaction, () => account.Credit(amount));
            return Result<Transaction>.Success(transaction);
        }, cancellationToken);
    }

    public async Task<Result<TransactionResponse>> WithdrawAsync(
        long accountId, MoneyCommand command, CancellationToken cancellationToken)
    {
        var validation = await _moneyValidator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<TransactionResponse>.Failure(Error.Validation(validation));
        }

        var amount = command.Amount!.Value;
        var idempotencyKey = command.IdempotencyKey!;
        var requestHash = RequestHash.Compute(TransactionType.Withdraw, accountId, null, amount);

        return await ExecuteAsync(TransactionType.Withdraw, idempotencyKey, requestHash, async () =>
        {
            var account = await _accounts.GetByIdForUpdateAsync(accountId, cancellationToken);
            if (account is null)
            {
                return Result<Transaction>.Failure(AccountErrors.NotFound);
            }

            var transaction = Transaction.CreateWithdraw(
                NewReferenceNo(), idempotencyKey, requestHash, accountId, amount, _timeProvider.GetUtcDateTime());

            Complete(transaction, () => account.Debit(amount));
            return Result<Transaction>.Success(transaction);
        }, cancellationToken);
    }

    public async Task<Result<TransactionResponse>> TransferAsync(
        TransferCommand command, CancellationToken cancellationToken)
    {
        var validation = await _transferValidator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<TransactionResponse>.Failure(Error.Validation(validation));
        }

        var sourceId = command.SourceAccountId!.Value;
        var targetId = command.TargetAccountId!.Value;
        var amount = command.Amount!.Value;
        var idempotencyKey = command.IdempotencyKey!;
        var requestHash = RequestHash.Compute(TransactionType.Transfer, sourceId, targetId, amount);

        return await ExecuteAsync(TransactionType.Transfer, idempotencyKey, requestHash, async () =>
        {
            var (source, target) = await LockInIdOrderAsync(sourceId, targetId, cancellationToken);
            if (source is null || target is null)
            {
                return Result<Transaction>.Failure(AccountErrors.NotFound);
            }

            var transaction = Transaction.CreateTransfer(
                NewReferenceNo(), idempotencyKey, requestHash, sourceId, targetId, amount,
                _timeProvider.GetUtcDateTime());

            Complete(transaction, () =>
            {
                source.EnsureCanDebit(amount);
                target.EnsureCanCredit(amount);
                source.Debit(amount);
                target.Credit(amount);
            });

            return Result<Transaction>.Success(transaction);
        }, cancellationToken);
    }

    private async Task<Result<TransactionResponse>> ExecuteAsync(
        TransactionType type,
        string idempotencyKey,
        string requestHash,
        Func<Task<Result<Transaction>>> lockAndApply,
        CancellationToken cancellationToken)
    {
        var previous = await _transactions.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
        if (previous is not null)
        {
            return Replay(previous, requestHash);
        }

        var startedAt = _timeProvider.GetTimestamp();
        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var applied = await lockAndApply();
            if (!applied.IsSuccess)
            {
                await _unitOfWork.RollbackAsync();
                return Result<TransactionResponse>.Failure(applied.Error!);
            }

            var transaction = applied.Value!;
            _transactions.Add(transaction);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Transaction {ReferenceNo} {Type} finished as {Status} {FailureCode} in {ElapsedMs} ms",
                transaction.ReferenceNo, transaction.Type, transaction.Status, transaction.FailureCode,
                _timeProvider.GetElapsedTime(startedAt).TotalMilliseconds);

            return ToResult(transaction);
        }
        catch (UniqueConstraintViolationException exception)
            when (exception.ConstraintName == ConstraintNames.TransactionIdempotencyKey)
        {
            await _unitOfWork.RollbackAsync();

            var winner = await _transactions.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken)
                ?? throw new InvalidOperationException("The conflicting idempotency key could not be read.", exception);

            return Replay(winner, requestHash);
        }
        catch (ConcurrencyConflictException)
        {
            await _unitOfWork.RollbackAsync();
            _logger.LogWarning("{Type} could not acquire the account lock", type);
            return Result<TransactionResponse>.Failure(AccountErrors.ConcurrencyConflict);
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
    }

    private async Task<(Account? Source, Account? Target)> LockInIdOrderAsync(
        long sourceId, long targetId, CancellationToken cancellationToken)
    {
        var first = await _accounts.GetByIdForUpdateAsync(Math.Min(sourceId, targetId), cancellationToken);
        var second = await _accounts.GetByIdForUpdateAsync(Math.Max(sourceId, targetId), cancellationToken);

        return sourceId < targetId ? (first, second) : (second, first);
    }

    private string NewReferenceNo()
    {
        return TransactionConstants.ReferencePrefix
            + Guid.CreateVersion7(_timeProvider.GetUtcNow()).ToString("N").ToUpperInvariant();
    }

    private void Complete(Transaction transaction, Action moveMoney)
    {
        try
        {
            moveMoney();
            transaction.MarkSucceeded(_timeProvider.GetUtcDateTime());
        }
        catch (DomainException exception) when (exception.Code
            is DomainErrorCodes.AccountInactive
            or DomainErrorCodes.InsufficientBalance
            or DomainErrorCodes.BalanceLimitExceeded)
        {
            transaction.MarkFailed(exception.Code, _timeProvider.GetUtcDateTime());
        }
    }

    private Result<TransactionResponse> Replay(Transaction previous, string requestHash)
    {
        if (previous.RequestHash != requestHash)
        {
            return Result<TransactionResponse>.Failure(TransactionErrors.IdempotencyKeyConflict);
        }

        _logger.LogInformation("Transaction {ReferenceNo} replayed for a repeated request", previous.ReferenceNo);
        return ToResult(previous);
    }

    private static Result<TransactionResponse> ToResult(Transaction transaction)
    {
        return transaction.Status == TransactionStatus.Succeeded
            ? Result<TransactionResponse>.Success(TransactionResponse.From(transaction))
            : Result<TransactionResponse>.Failure(TransactionErrors.Rejected(transaction));
    }
}

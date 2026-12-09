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
    private readonly IValidator<MoneyCommand> _validator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TransactionService> _logger;

    public TransactionService(
        IAccountRepository accounts,
        ITransactionRepository transactions,
        IUnitOfWork unitOfWork,
        IValidator<MoneyCommand> validator,
        TimeProvider timeProvider,
        ILogger<TransactionService> logger)
    {
        _accounts = accounts;
        _transactions = transactions;
        _unitOfWork = unitOfWork;
        _validator = validator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public Task<Result<TransactionResponse>> DepositAsync(
        long accountId, MoneyCommand command, CancellationToken cancellationToken)
    {
        return ExecuteAsync(TransactionType.Deposit, accountId, command, cancellationToken);
    }

    public Task<Result<TransactionResponse>> WithdrawAsync(
        long accountId, MoneyCommand command, CancellationToken cancellationToken)
    {
        return ExecuteAsync(TransactionType.Withdraw, accountId, command, cancellationToken);
    }

    private async Task<Result<TransactionResponse>> ExecuteAsync(
        TransactionType type, long accountId, MoneyCommand command, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<TransactionResponse>.Failure(Error.Validation(validation));
        }

        var amount = command.Amount!.Value;
        var idempotencyKey = command.IdempotencyKey!;
        var requestHash = type == TransactionType.Deposit
            ? RequestHash.Compute(type, null, accountId, amount)
            : RequestHash.Compute(type, accountId, null, amount);

        var previous = await _transactions.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
        if (previous is not null)
        {
            return Replay(previous, requestHash);
        }

        var startedAt = _timeProvider.GetTimestamp();
        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var account = await _accounts.GetByIdForUpdateAsync(accountId, cancellationToken);
            if (account is null)
            {
                await _unitOfWork.RollbackAsync();
                return Result<TransactionResponse>.Failure(AccountErrors.NotFound);
            }

            var transaction = CreateTransaction(type, idempotencyKey, requestHash, accountId, amount);
            Apply(type, account, transaction);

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

            _logger.LogWarning(
                "{Type} on account {AccountId} could not acquire the account lock", type, accountId);

            return Result<TransactionResponse>.Failure(AccountErrors.ConcurrencyConflict);
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
    }

    private Transaction CreateTransaction(
        TransactionType type, string idempotencyKey, string requestHash, long accountId, decimal amount)
    {
        var utcNow = _timeProvider.GetUtcDateTime();
        var referenceNo = TransactionConstants.ReferencePrefix
            + Guid.CreateVersion7(_timeProvider.GetUtcNow()).ToString("N").ToUpperInvariant();

        return type == TransactionType.Deposit
            ? Transaction.CreateDeposit(referenceNo, idempotencyKey, requestHash, accountId, amount, utcNow)
            : Transaction.CreateWithdraw(referenceNo, idempotencyKey, requestHash, accountId, amount, utcNow);
    }

    private void Apply(TransactionType type, Account account, Transaction transaction)
    {
        try
        {
            if (type == TransactionType.Deposit)
            {
                account.Credit(transaction.Amount);
            }
            else
            {
                account.Debit(transaction.Amount);
            }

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

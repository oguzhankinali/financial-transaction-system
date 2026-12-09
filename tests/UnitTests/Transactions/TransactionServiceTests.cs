using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.Domain.Exceptions;
using FinancialTransactionSystem.UnitTests.Accounts.Fakes;
using FinancialTransactionSystem.UnitTests.Customers.Fakes;
using FinancialTransactionSystem.UnitTests.Transactions.Fakes;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinancialTransactionSystem.UnitTests.Transactions;

public class TransactionServiceTests
{
    private const long AccountId = 1;
    private const string Key = "key-1";

    private static readonly DateTimeOffset Now = new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeAccountRepository _accounts = new();
    private readonly FakeTransactionRepository _transactions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly TransactionService _service;

    public TransactionServiceTests()
    {
        _accounts.Add(Account.Create(1, "0000000000000001", Now.UtcDateTime));
        _service = new TransactionService(
            _accounts,
            _transactions,
            _unitOfWork,
            new MoneyCommandValidator(),
            new TransferCommandValidator(),
            new FixedTimeProvider(Now),
            NullLogger<TransactionService>.Instance);
    }

    private Account Account => _accounts.Accounts[0];

    public static TheoryData<decimal?> InvalidAmounts => new() { default(decimal?), 0m, -1m, 10.001m, 1_000_000.01m };

    [Fact]
    public async Task Deposit_ValidRequest_CreditsAccount_AndCommitsSucceededTransaction()
    {
        var result = await _service.DepositAsync(AccountId, new MoneyCommand(100.50m, Key), CancellationToken.None);

        var transaction = Assert.Single(_transactions.Transactions);
        Assert.True(result.IsSuccess);
        Assert.Equal(100.50m, Account.Balance);
        Assert.Equal(TransactionStatus.Succeeded, result.Value!.Status);
        Assert.Equal(TransactionType.Deposit, result.Value.Type);
        Assert.Equal(AccountId, result.Value.TargetAccountId);
        Assert.Null(result.Value.SourceAccountId);
        Assert.Equal(transaction.ReferenceNo, result.Value.ReferenceNo);
        Assert.StartsWith(TransactionConstants.ReferencePrefix, transaction.ReferenceNo);
        Assert.Equal(Now.UtcDateTime, result.Value.CompletedAt);
        Assert.Equal(1, _unitOfWork.CommitCount);
    }

    [Fact]
    public async Task Withdraw_ValidRequest_DebitsAccount()
    {
        Account.Credit(100m);

        var result = await _service.WithdrawAsync(AccountId, new MoneyCommand(40m, Key), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(60m, Account.Balance);
        Assert.Equal(TransactionType.Withdraw, result.Value!.Type);
        Assert.Equal(AccountId, result.Value.SourceAccountId);
        Assert.Null(result.Value.TargetAccountId);
    }

    [Fact]
    public async Task Withdraw_InsufficientBalance_CommitsFailedTransaction_AndKeepsBalance()
    {
        Account.Credit(10m);

        var result = await _service.WithdrawAsync(AccountId, new MoneyCommand(10.01m, Key), CancellationToken.None);

        var transaction = Assert.Single(_transactions.Transactions);
        Assert.Equal(ErrorType.BusinessRule, result.Error!.Type);
        Assert.Equal(DomainErrorCodes.InsufficientBalance, result.Error.Code);
        Assert.Equal(new TransactionReference(transaction.Id, transaction.ReferenceNo), result.Error.Transaction);
        Assert.Equal(TransactionStatus.Failed, transaction.Status);
        Assert.Equal(DomainErrorCodes.InsufficientBalance, transaction.FailureCode);
        Assert.Equal(10m, Account.Balance);
        Assert.Equal(1, _unitOfWork.CommitCount);
    }

    [Fact]
    public async Task Deposit_InactiveAccount_CommitsFailedTransaction_AndKeepsBalance()
    {
        Account.Deactivate();

        var result = await _service.DepositAsync(AccountId, new MoneyCommand(50m, Key), CancellationToken.None);

        Assert.Equal(DomainErrorCodes.AccountInactive, result.Error!.Code);
        Assert.Equal(TransactionStatus.Failed, Assert.Single(_transactions.Transactions).Status);
        Assert.Equal(0m, Account.Balance);
    }

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public async Task Deposit_InvalidAmount_ReturnsValidationError_WithoutStartingTransaction(decimal? amount)
    {
        var result = await _service.DepositAsync(AccountId, new MoneyCommand(amount, Key), CancellationToken.None);

        var error = Assert.Single(result.Error!.FieldErrors!);
        Assert.Equal(nameof(MoneyCommand.Amount), error.Field);
        Assert.Equal(0, _unitOfWork.BeginCount);
        Assert.Empty(_transactions.Transactions);
        Assert.Equal(0m, Account.Balance);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("k")]
    public async Task Deposit_MissingOrTooLongKey_ReturnsValidationError(string? key)
    {
        var idempotencyKey = key == "k" ? new string('k', FieldLengths.IdempotencyKey + 1) : key;

        var result = await _service.DepositAsync(AccountId, new MoneyCommand(10m, idempotencyKey), CancellationToken.None);

        var error = Assert.Single(result.Error!.FieldErrors!);
        Assert.Equal(nameof(MoneyCommand.IdempotencyKey), error.Field);
        Assert.Equal(0, _unitOfWork.BeginCount);
    }

    [Fact]
    public async Task Deposit_UnknownAccount_ReturnsNotFound_RollsBack_AndRecordsNothing()
    {
        var result = await _service.DepositAsync(99, new MoneyCommand(10m, Key), CancellationToken.None);

        Assert.Equal(AccountErrors.NotFound, result.Error);
        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Empty(_transactions.Transactions);
    }

    [Fact]
    public async Task Deposit_SameKeyAndEquivalentAmount_ReturnsFirstResult_WithoutApplyingTwice()
    {
        var first = await _service.DepositAsync(AccountId, new MoneyCommand(100m, Key), CancellationToken.None);

        var second = await _service.DepositAsync(AccountId, new MoneyCommand(100.00m, Key), CancellationToken.None);

        Assert.Equal(first.Value, second.Value);
        Assert.Single(_transactions.Transactions);
        Assert.Equal(100m, Account.Balance);
        Assert.Equal(1, _unitOfWork.BeginCount);
    }

    [Fact]
    public async Task Withdraw_SameKeyAfterFailure_ReturnsOriginalFailure_EvenWhenNowAffordable()
    {
        var first = await _service.WithdrawAsync(AccountId, new MoneyCommand(50m, Key), CancellationToken.None);
        Account.Credit(100m);

        var second = await _service.WithdrawAsync(AccountId, new MoneyCommand(50m, Key), CancellationToken.None);

        Assert.Equal(first.Error, second.Error);
        Assert.Equal(DomainErrorCodes.InsufficientBalance, second.Error!.Code);
        Assert.Single(_transactions.Transactions);
        Assert.Equal(100m, Account.Balance);
    }

    [Fact]
    public async Task SameKey_DifferentAmount_ReturnsIdempotencyKeyConflict()
    {
        await _service.DepositAsync(AccountId, new MoneyCommand(100m, Key), CancellationToken.None);

        var result = await _service.DepositAsync(AccountId, new MoneyCommand(100.01m, Key), CancellationToken.None);

        Assert.Equal(TransactionErrors.IdempotencyKeyConflict, result.Error);
        Assert.Equal(100m, Account.Balance);
    }

    [Fact]
    public async Task SameKey_DifferentOperation_ReturnsIdempotencyKeyConflict()
    {
        await _service.DepositAsync(AccountId, new MoneyCommand(100m, Key), CancellationToken.None);

        var result = await _service.WithdrawAsync(AccountId, new MoneyCommand(100m, Key), CancellationToken.None);

        Assert.Equal(TransactionErrors.IdempotencyKeyConflict, result.Error);
        Assert.Equal(100m, Account.Balance);
    }

    [Fact]
    public async Task Deposit_KeyTakenByConcurrentRequest_RollsBack_AndReturnsWinnerResult()
    {
        var winner = Transaction.CreateDeposit(
            "TRX-WINNER", Key, RequestHash.Compute(TransactionType.Deposit, null, AccountId, 10m),
            AccountId, 10m, Now.UtcDateTime);
        winner.MarkSucceeded(Now.UtcDateTime);
        _unitOfWork.ViolatedConstraint = ConstraintNames.TransactionIdempotencyKey;
        _unitOfWork.OnRollback = () =>
        {
            _transactions.Transactions.Clear();
            _transactions.Transactions.Add(winner);
        };

        var result = await _service.DepositAsync(AccountId, new MoneyCommand(10m, Key), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("TRX-WINNER", result.Value!.ReferenceNo);
        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Equal(0, _unitOfWork.CommitCount);
    }

    [Fact]
    public async Task Deposit_LockNotAcquired_ReturnsConcurrencyConflict_AndRollsBack()
    {
        _accounts.LockException = new ConcurrencyConflictException(new Exception("fake"));

        var result = await _service.DepositAsync(AccountId, new MoneyCommand(10m, Key), CancellationToken.None);

        Assert.Equal(AccountErrors.ConcurrencyConflict, result.Error);
        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Equal(0, _unitOfWork.CommitCount);
        Assert.Empty(_transactions.Transactions);
    }

    [Fact]
    public async Task Deposit_UnexpectedSaveFailure_RollsBack_AndRethrows()
    {
        _unitOfWork.SaveException = new InvalidOperationException("boom");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DepositAsync(AccountId, new MoneyCommand(10m, Key), CancellationToken.None));

        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Equal(0, _unitOfWork.CommitCount);
    }

    [Fact]
    public async Task Deposit_BeginFails_RollsBack_AndRethrows()
    {
        _unitOfWork.BeginException = new InvalidOperationException("boom");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DepositAsync(AccountId, new MoneyCommand(10m, Key), CancellationToken.None));

        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Empty(_transactions.Transactions);
    }

    [Fact]
    public async Task Deposit_UnexpectedDomainError_RollsBack_AndRethrows_InsteadOfRecordingFailure()
    {
        var service = new TransactionService(
            _accounts,
            _transactions,
            _unitOfWork,
            new InlineValidator<MoneyCommand>(),
            new TransferCommandValidator(),
            new FixedTimeProvider(Now),
            NullLogger<TransactionService>.Instance);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => service.DepositAsync(AccountId, new MoneyCommand(10.001m, Key), CancellationToken.None));

        Assert.Equal(DomainErrorCodes.InvalidAmount, exception.Code);
        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Equal(0, _unitOfWork.CommitCount);
        Assert.Empty(_transactions.Transactions);
        Assert.Equal(0m, Account.Balance);
    }

    [Fact]
    public async Task Deposit_BalanceLimitExceeded_CommitsFailedTransaction()
    {
        typeof(Account).GetProperty(nameof(Account.Balance))!.SetValue(Account, MoneyConstants.MaxBalance);

        var result = await _service.DepositAsync(AccountId, new MoneyCommand(0.01m, Key), CancellationToken.None);

        Assert.Equal(DomainErrorCodes.BalanceLimitExceeded, result.Error!.Code);
        Assert.Equal(TransactionStatus.Failed, Assert.Single(_transactions.Transactions).Status);
        Assert.Equal(MoneyConstants.MaxBalance, Account.Balance);
        Assert.Equal(1, _unitOfWork.CommitCount);
    }
}

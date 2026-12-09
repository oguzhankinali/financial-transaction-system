using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.UnitTests.Accounts.Fakes;
using FinancialTransactionSystem.UnitTests.Customers.Fakes;
using FinancialTransactionSystem.UnitTests.Transactions.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinancialTransactionSystem.UnitTests.Transactions;

public class TransferServiceTests
{
    private const string Key = "key-1";

    private static readonly DateTimeOffset Now = new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeAccountRepository _accounts = new();
    private readonly FakeTransactionRepository _transactions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly TransactionService _service;

    public TransferServiceTests()
    {
        _accounts.Add(Account.Create(1, "0000000000000001", Now.UtcDateTime));
        _accounts.Add(Account.Create(1, "0000000000000002", Now.UtcDateTime));
        _service = new TransactionService(
            _accounts,
            _transactions,
            _unitOfWork,
            new MoneyCommandValidator(),
            new TransferCommandValidator(),
            new FixedTimeProvider(Now),
            NullLogger<TransactionService>.Instance);
    }

    private Account First => _accounts.Accounts[0];

    private Account Second => _accounts.Accounts[1];

    private Task<Result<TransactionResponse>> TransferAsync(long source, long target, decimal amount, string key = Key)
    {
        return _service.TransferAsync(new TransferCommand(source, target, amount, key), CancellationToken.None);
    }

    [Fact]
    public async Task Transfer_ValidRequest_MovesMoney_AndKeepsTotal()
    {
        First.Credit(100m);

        var result = await TransferAsync(1, 2, 40m);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransactionType.Transfer, result.Value!.Type);
        Assert.Equal(TransactionStatus.Succeeded, result.Value.Status);
        Assert.Equal(1, result.Value.SourceAccountId);
        Assert.Equal(2, result.Value.TargetAccountId);
        Assert.Equal(60m, First.Balance);
        Assert.Equal(40m, Second.Balance);
        Assert.Equal(100m, First.Balance + Second.Balance);
        Assert.Equal(1, _unitOfWork.CommitCount);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public async Task Transfer_LocksAccountsInAscendingIdOrder(long source, long target)
    {
        await TransferAsync(source, target, 10m);

        Assert.Equal(new long[] { 1, 2 }, _accounts.LockedIds);
    }

    [Fact]
    public async Task Transfer_InsufficientBalance_CommitsFailedTransaction_AndKeepsBothBalances()
    {
        First.Credit(10m);

        var result = await TransferAsync(1, 2, 10.01m);

        Assert.Equal(ErrorType.BusinessRule, result.Error!.Type);
        Assert.Equal(DomainErrorCodes.InsufficientBalance, result.Error.Code);
        Assert.Equal(TransactionStatus.Failed, Assert.Single(_transactions.Transactions).Status);
        Assert.Equal(10m, First.Balance);
        Assert.Equal(0m, Second.Balance);
        Assert.Equal(1, _unitOfWork.CommitCount);
    }

    [Fact]
    public async Task Transfer_InactiveTarget_FailsWithoutDebitingSource()
    {
        First.Credit(100m);
        Second.Deactivate();

        var result = await TransferAsync(1, 2, 30m);

        Assert.Equal(DomainErrorCodes.AccountInactive, result.Error!.Code);
        Assert.Equal(100m, First.Balance);
        Assert.Equal(0m, Second.Balance);
    }

    [Fact]
    public async Task Transfer_InactiveSource_FailsWithoutCreditingTarget()
    {
        First.Credit(100m);
        First.Deactivate();

        var result = await TransferAsync(1, 2, 30m);

        Assert.Equal(DomainErrorCodes.AccountInactive, result.Error!.Code);
        Assert.Equal(100m, First.Balance);
        Assert.Equal(0m, Second.Balance);
    }

    [Fact]
    public async Task Transfer_TargetBalanceLimitExceeded_FailsWithoutDebitingSource()
    {
        First.Credit(100m);
        typeof(Account).GetProperty(nameof(Account.Balance))!.SetValue(Second, MoneyConstants.MaxBalance);

        var result = await TransferAsync(1, 2, 0.01m);

        Assert.Equal(DomainErrorCodes.BalanceLimitExceeded, result.Error!.Code);
        Assert.Equal(100m, First.Balance);
        Assert.Equal(MoneyConstants.MaxBalance, Second.Balance);
    }

    [Fact]
    public async Task Transfer_SameAccount_ReturnsValidationError_WithoutStartingTransaction()
    {
        var result = await TransferAsync(1, 1, 10m);

        var error = Assert.Single(result.Error!.FieldErrors!);
        Assert.Equal(nameof(TransferCommand.TargetAccountId), error.Field);
        Assert.Equal(DomainErrorCodes.SameAccountTransfer, error.Code);
        Assert.Equal(0, _unitOfWork.BeginCount);
    }

    [Fact]
    public async Task Transfer_MissingAccounts_ReturnsRequiredErrors()
    {
        var result = await _service.TransferAsync(new TransferCommand(null, null, 10m, Key), CancellationToken.None);

        Assert.Equal(2, result.Error!.FieldErrors!.Count);
        Assert.Equal(0, _unitOfWork.BeginCount);
    }

    [Theory]
    [InlineData(1, 99)]
    [InlineData(99, 1)]
    public async Task Transfer_UnknownAccount_ReturnsNotFound_RollsBack_AndKeepsBalances(long source, long target)
    {
        First.Credit(100m);

        var result = await TransferAsync(source, target, 10m);

        Assert.Equal(AccountErrors.NotFound, result.Error);
        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Empty(_transactions.Transactions);
        Assert.Equal(100m, First.Balance);
    }

    [Fact]
    public async Task Transfer_SameKeySameRequest_ReturnsFirstResult_WithoutMovingTwice()
    {
        First.Credit(100m);
        var first = await TransferAsync(1, 2, 25m);

        var second = await TransferAsync(1, 2, 25.00m);

        Assert.Equal(first.Value, second.Value);
        Assert.Equal(75m, First.Balance);
        Assert.Equal(25m, Second.Balance);
    }

    [Fact]
    public async Task Transfer_SameKeyReversedDirection_ReturnsIdempotencyKeyConflict()
    {
        First.Credit(100m);
        await TransferAsync(1, 2, 25m);

        var result = await TransferAsync(2, 1, 25m);

        Assert.Equal(TransactionErrors.IdempotencyKeyConflict, result.Error);
        Assert.Equal(75m, First.Balance);
    }

    [Fact]
    public async Task Transfer_LockNotAcquired_ReturnsConcurrencyConflict_AndRollsBack()
    {
        _accounts.LockException = new ConcurrencyConflictException(new Exception("fake"));

        var result = await TransferAsync(1, 2, 10m);

        Assert.Equal(AccountErrors.ConcurrencyConflict, result.Error);
        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Empty(_transactions.Transactions);
    }
}

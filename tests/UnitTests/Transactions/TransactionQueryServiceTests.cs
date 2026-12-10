using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.UnitTests.Accounts.Fakes;
using FinancialTransactionSystem.UnitTests.Transactions.Fakes;

namespace FinancialTransactionSystem.UnitTests.Transactions;

public class TransactionQueryServiceTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeAccountRepository _accounts = new();
    private readonly FakeTransactionRepository _transactions = new();
    private readonly TransactionQueryService _service;

    public TransactionQueryServiceTests()
    {
        _service = new TransactionQueryService(_accounts, _transactions, new TransactionHistoryQueryValidator());
    }

    [Fact]
    public async Task GetAsync_ExistingTransaction_ReturnsIt()
    {
        var transaction = Transaction.CreateDeposit("TRX-1", "key", "hash", 1, 10m, Now);
        _transactions.Add(transaction);

        var result = await _service.GetAsync(transaction.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("TRX-1", result.Value!.ReferenceNo);
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNotFound()
    {
        var result = await _service.GetAsync(99, CancellationToken.None);

        Assert.Equal(ErrorCodes.TransactionNotFound, result.Error!.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task ListByAccountAsync_UnknownAccount_ReturnsNotFound_WithoutQuerying()
    {
        var result = await _service.ListByAccountAsync(99, new TransactionHistoryQuery(), CancellationToken.None);

        Assert.Equal(ErrorCodes.AccountNotFound, result.Error!.Code);
        Assert.Null(_transactions.PageQuery);
    }

    [Fact]
    public async Task ListByAccountAsync_InvalidQuery_ReturnsValidationError_WithoutQuerying()
    {
        var accountId = AddAccount();

        var result = await _service.ListByAccountAsync(
            accountId, new TransactionHistoryQuery(PageSize: 0), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Null(_transactions.PageQuery);
    }

    [Fact]
    public async Task ListByAccountAsync_DatesWithoutOffset_AreReadAsUtc()
    {
        var accountId = AddAccount();
        var from = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var to = new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Unspecified);

        await _service.ListByAccountAsync(
            accountId, new TransactionHistoryQuery(From: from, To: to), CancellationToken.None);

        var passed = _transactions.PageQuery!;
        Assert.Equal(DateTimeKind.Utc, passed.From!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, passed.To!.Value.Kind);
        Assert.Equal(from.Ticks, passed.From.Value.Ticks);
        Assert.Equal(to.Ticks, passed.To.Value.Ticks);
    }

    [Fact]
    public async Task ListByAccountAsync_LocalDates_AreConvertedToUtc_BeforeValidation()
    {
        var accountId = AddAccount();
        var from = new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Local);
        var to = from.ToUniversalTime().AddHours(1);

        var result = await _service.ListByAccountAsync(
            accountId, new TransactionHistoryQuery(From: from, To: to), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(from.ToUniversalTime(), _transactions.PageQuery!.From);
        Assert.Equal(DateTimeKind.Utc, _transactions.PageQuery.From!.Value.Kind);
    }

    private long AddAccount()
    {
        var account = Account.Create(1, "1234567890123456", Now);
        _accounts.Add(account);
        return account.Id;
    }
}

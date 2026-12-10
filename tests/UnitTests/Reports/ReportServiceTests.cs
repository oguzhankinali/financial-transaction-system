using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Reports;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.UnitTests.Accounts.Fakes;
using FinancialTransactionSystem.UnitTests.Reports.Fakes;

namespace FinancialTransactionSystem.UnitTests.Reports;

public class ReportServiceTests
{
    private static readonly DateTime Day = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly FakeReportRepository _reports = new();
    private readonly FakeAccountRepository _accounts = new();
    private readonly ReportService _service;

    public ReportServiceTests()
    {
        _service = new ReportService(
            _reports, _accounts, new ReportSummaryQueryValidator(), new ReportRangeQueryValidator());
    }

    [Fact]
    public async Task Summary_OrdersPeriods_AndExcludesTransfersFromSystemTotals()
    {
        var first = new DateOnly(2026, 3, 1);
        var second = new DateOnly(2026, 3, 2);
        _reports.PeriodTotals.AddRange(
        [
            new PeriodTotalRow(second, TransactionType.Withdraw, 1, 30m),
            new PeriodTotalRow(second, TransactionType.Transfer, 2, 500m),
            new PeriodTotalRow(first, TransactionType.Deposit, 3, 100m)
        ]);

        var result = await _service.GetSummaryAsync(
            new ReportSummaryQuery(Day, Day.AddDays(7)), CancellationToken.None);

        var report = result.Value!;
        Assert.Equal(100m, report.TotalInflow);
        Assert.Equal(30m, report.TotalOutflow);
        Assert.Equal(70m, report.NetFlow);
        Assert.Equal(
            [
                new ReportPeriodResponse(first, 3, 100m, 0, 0m, 0, 0m),
                new ReportPeriodResponse(second, 0, 0m, 1, 30m, 2, 500m)
            ],
            report.Periods);
    }

    [Fact]
    public async Task AccountReport_CountsIncomingTransfersAsIn_AndOutgoingAsOut()
    {
        var accountId = AddAccount();
        _reports.AccountFlows.AddRange(
        [
            new AccountFlowRow(TransactionType.Deposit, true, 1, 100m),
            new AccountFlowRow(TransactionType.Withdraw, false, 1, 20m),
            new AccountFlowRow(TransactionType.Transfer, true, 2, 15m),
            new AccountFlowRow(TransactionType.Transfer, false, 3, 40m)
        ]);

        var result = await _service.GetAccountReportAsync(accountId, new ReportRangeQuery(), CancellationToken.None);

        Assert.Equal(
            new AccountReportResponse(accountId, null, null, 1, 100m, 1, 20m, 2, 15m, 3, 40m, 115m, 60m, 55m),
            result.Value);
    }

    [Fact]
    public async Task AccountReport_UnknownAccount_ReturnsNotFound_WithoutQuerying()
    {
        var result = await _service.GetAccountReportAsync(99, new ReportRangeQuery(), CancellationToken.None);

        Assert.Equal(ErrorCodes.AccountNotFound, result.Error!.Code);
        Assert.Equal(0, _reports.CallCount);
    }

    [Fact]
    public async Task StatusReport_ListsEveryType_AndOrdersFailureReasonsByCountThenCode()
    {
        _reports.StatusCounts.AddRange(
        [
            new StatusCountRow(TransactionType.Withdraw, TransactionStatus.Failed, "InsufficientBalance", 1),
            new StatusCountRow(TransactionType.Transfer, TransactionStatus.Failed, "BalanceLimitExceeded", 2),
            new StatusCountRow(TransactionType.Transfer, TransactionStatus.Failed, "InsufficientBalance", 2),
            new StatusCountRow(TransactionType.Withdraw, TransactionStatus.Failed, "AccountInactive", 2),
            new StatusCountRow(TransactionType.Withdraw, TransactionStatus.Succeeded, null, 5)
        ]);

        var result = await _service.GetStatusReportAsync(new ReportRangeQuery(), CancellationToken.None);

        var report = result.Value!;
        Assert.Equal(12, report.TotalCount);
        Assert.Equal(5, report.SucceededCount);
        Assert.Equal(7, report.FailedCount);
        Assert.Equal(
            [
                new TypeStatusResponse(TransactionType.Deposit, 0, 0),
                new TypeStatusResponse(TransactionType.Withdraw, 5, 3),
                new TypeStatusResponse(TransactionType.Transfer, 0, 4)
            ],
            report.ByType);
        Assert.Equal(
            [
                new FailureReasonResponse("InsufficientBalance", 3),
                new FailureReasonResponse("AccountInactive", 2),
                new FailureReasonResponse("BalanceLimitExceeded", 2)
            ],
            report.FailureReasons);
    }

    [Fact]
    public async Task EveryReport_InvalidRange_ReturnsValidationError_WithoutQuerying()
    {
        var accountId = AddAccount();
        var range = new ReportRangeQuery(Day, Day);

        var summary = await _service.GetSummaryAsync(new ReportSummaryQuery(Day, Day), CancellationToken.None);
        var account = await _service.GetAccountReportAsync(accountId, range, CancellationToken.None);
        var status = await _service.GetStatusReportAsync(range, CancellationToken.None);

        Assert.Equal(ErrorType.Validation, summary.Error!.Type);
        Assert.Equal(ErrorType.Validation, account.Error!.Type);
        Assert.Equal(ErrorType.Validation, status.Error!.Type);
        Assert.Equal(0, _reports.CallCount);
    }

    [Fact]
    public async Task EveryReport_NormalizesDatesToUtc()
    {
        var accountId = AddAccount();
        var from = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var to = new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Unspecified);
        var range = new ReportRangeQuery(from, to);

        await _service.GetSummaryAsync(new ReportSummaryQuery(from, to), CancellationToken.None);
        AssertUtcRangePassed(from, to);

        await _service.GetAccountReportAsync(accountId, range, CancellationToken.None);
        AssertUtcRangePassed(from, to);

        await _service.GetStatusReportAsync(range, CancellationToken.None);
        AssertUtcRangePassed(from, to);
    }

    private void AssertUtcRangePassed(DateTime from, DateTime to)
    {
        Assert.Equal(DateTimeKind.Utc, _reports.From!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, _reports.To!.Value.Kind);
        Assert.Equal(from.Ticks, _reports.From.Value.Ticks);
        Assert.Equal(to.Ticks, _reports.To.Value.Ticks);
    }

    private long AddAccount()
    {
        var account = Account.Create(1, "1234567890123456", Day);
        _accounts.Add(account);
        return account.Id;
    }
}

using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Reports;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.UnitTests.Reports.Fakes;

namespace FinancialTransactionSystem.UnitTests.Reports;

public class ReportServiceTests
{
    private static readonly DateTime Day = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly FakeReportRepository _reports = new();
    private readonly ReportService _service;

    public ReportServiceTests()
    {
        _service = new ReportService(_reports, new ReportSummaryQueryValidator());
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
    public async Task EveryReport_InvalidRange_ReturnsValidationError_WithoutQuerying()
    {
        var summary = await _service.GetSummaryAsync(new ReportSummaryQuery(Day, Day), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, summary.Error!.Type);
        Assert.Equal(0, _reports.CallCount);
    }

    [Fact]
    public async Task EveryReport_NormalizesDatesToUtc()
    {
        var from = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var to = new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Unspecified);

        await _service.GetSummaryAsync(new ReportSummaryQuery(from, to), CancellationToken.None);
        AssertUtcRangePassed(from, to);
    }

    private void AssertUtcRangePassed(DateTime from, DateTime to)
    {
        Assert.Equal(DateTimeKind.Utc, _reports.From!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, _reports.To!.Value.Kind);
        Assert.Equal(from.Ticks, _reports.From.Value.Ticks);
        Assert.Equal(to.Ticks, _reports.To.Value.Ticks);
    }
}

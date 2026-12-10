using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Reports;

namespace FinancialTransactionSystem.UnitTests.Reports.Fakes;

public class FakeReportRepository : IReportRepository
{
    public List<PeriodTotalRow> PeriodTotals { get; } = new();

    public List<AccountFlowRow> AccountFlows { get; } = new();

    public List<StatusCountRow> StatusCounts { get; } = new();

    public int CallCount { get; private set; }

    public DateTime? From { get; private set; }

    public DateTime? To { get; private set; }

    public Task<IReadOnlyList<PeriodTotalRow>> GetPeriodTotalsAsync(
        DateTime from, DateTime to, ReportPeriod period, CancellationToken cancellationToken)
    {
        Record(from, to);
        return Task.FromResult<IReadOnlyList<PeriodTotalRow>>(PeriodTotals);
    }

    public Task<IReadOnlyList<AccountFlowRow>> GetAccountFlowsAsync(
        long accountId, DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        Record(from, to);
        return Task.FromResult<IReadOnlyList<AccountFlowRow>>(AccountFlows);
    }

    public Task<IReadOnlyList<StatusCountRow>> GetStatusCountsAsync(
        DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        Record(from, to);
        return Task.FromResult<IReadOnlyList<StatusCountRow>>(StatusCounts);
    }

    private void Record(DateTime? from, DateTime? to)
    {
        CallCount++;
        From = from;
        To = to;
    }
}

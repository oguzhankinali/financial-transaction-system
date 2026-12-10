using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Reports;

namespace FinancialTransactionSystem.UnitTests.Reports.Fakes;

public class FakeReportRepository : IReportRepository
{
    public List<PeriodTotalRow> PeriodTotals { get; } = new();

    public int CallCount { get; private set; }

    public DateTime? From { get; private set; }

    public DateTime? To { get; private set; }

    public Task<IReadOnlyList<PeriodTotalRow>> GetPeriodTotalsAsync(
        DateTime from, DateTime to, ReportPeriod period, CancellationToken cancellationToken)
    {
        Record(from, to);
        return Task.FromResult<IReadOnlyList<PeriodTotalRow>>(PeriodTotals);
    }

    private void Record(DateTime? from, DateTime? to)
    {
        CallCount++;
        From = from;
        To = to;
    }
}

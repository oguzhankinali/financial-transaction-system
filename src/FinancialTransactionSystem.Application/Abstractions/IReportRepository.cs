using FinancialTransactionSystem.Application.Reports;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface IReportRepository
{
    Task<IReadOnlyList<PeriodTotalRow>> GetPeriodTotalsAsync(
        DateTime from, DateTime to, ReportPeriod period, CancellationToken cancellationToken);
}

using FinancialTransactionSystem.Application.Reports;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface IReportRepository
{
    Task<IReadOnlyList<PeriodTotalRow>> GetPeriodTotalsAsync(
        DateTime from, DateTime to, ReportPeriod period, CancellationToken cancellationToken);

    Task<IReadOnlyList<AccountFlowRow>> GetAccountFlowsAsync(
        long accountId, DateTime? from, DateTime? to, CancellationToken cancellationToken);

    Task<IReadOnlyList<StatusCountRow>> GetStatusCountsAsync(
        DateTime? from, DateTime? to, CancellationToken cancellationToken);
}

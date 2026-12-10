using FinancialTransactionSystem.Application.Common;

namespace FinancialTransactionSystem.Application.Reports;

public interface IReportService
{
    Task<Result<ReportSummaryResponse>> GetSummaryAsync(
        ReportSummaryQuery query, CancellationToken cancellationToken);
}

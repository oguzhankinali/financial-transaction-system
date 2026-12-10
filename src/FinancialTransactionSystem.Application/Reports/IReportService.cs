using FinancialTransactionSystem.Application.Common;

namespace FinancialTransactionSystem.Application.Reports;

public interface IReportService
{
    Task<Result<ReportSummaryResponse>> GetSummaryAsync(
        ReportSummaryQuery query, CancellationToken cancellationToken);

    Task<Result<AccountReportResponse>> GetAccountReportAsync(
        long accountId, ReportRangeQuery query, CancellationToken cancellationToken);

    Task<Result<StatusReportResponse>> GetStatusReportAsync(
        ReportRangeQuery query, CancellationToken cancellationToken);
}

namespace FinancialTransactionSystem.Application.Reports;

public sealed record StatusReportResponse(
    DateTime? From,
    DateTime? To,
    long TotalCount,
    long SucceededCount,
    long FailedCount,
    IReadOnlyList<TypeStatusResponse> ByType,
    IReadOnlyList<FailureReasonResponse> FailureReasons);

namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record StatusReportBody(
    DateTime? From,
    DateTime? To,
    long TotalCount,
    long SucceededCount,
    long FailedCount,
    List<TypeStatusBody> ByType,
    List<FailureReasonBody> FailureReasons);

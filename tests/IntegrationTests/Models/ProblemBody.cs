namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record ProblemBody(
    int Status,
    string Title,
    string Code,
    string TraceId,
    List<FieldErrorBody>? Errors,
    long? TransactionId = null,
    string? ReferenceNo = null);

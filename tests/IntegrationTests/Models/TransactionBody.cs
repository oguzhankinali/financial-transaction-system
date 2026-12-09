namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record TransactionBody(
    long Id,
    string ReferenceNo,
    string Type,
    string Status,
    decimal Amount,
    long? SourceAccountId,
    long? TargetAccountId,
    string? FailureCode,
    DateTime CreatedAt,
    DateTime? CompletedAt);

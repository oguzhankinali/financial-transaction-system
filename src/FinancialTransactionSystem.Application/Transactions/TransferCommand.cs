namespace FinancialTransactionSystem.Application.Transactions;

public sealed record TransferCommand(
    long? SourceAccountId, long? TargetAccountId, decimal? Amount, string? IdempotencyKey);

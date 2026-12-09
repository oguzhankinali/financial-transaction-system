namespace FinancialTransactionSystem.Application.Transactions;

public sealed record TransferRequest(long? SourceAccountId, long? TargetAccountId, decimal? Amount);

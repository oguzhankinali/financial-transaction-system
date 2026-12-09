namespace FinancialTransactionSystem.Application.Transactions;

public sealed record MoneyCommand(decimal? Amount, string? IdempotencyKey);

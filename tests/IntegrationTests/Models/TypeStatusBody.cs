namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record TypeStatusBody(string Type, long SucceededCount, long FailedCount);

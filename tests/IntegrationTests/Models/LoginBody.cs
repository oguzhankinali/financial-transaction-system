namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record LoginBody(string AccessToken, DateTime ExpiresAt, string Role);

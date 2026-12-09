namespace FinancialTransactionSystem.Application.Auth;

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, string Role);

namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record AccountBody(
    long Id,
    long CustomerId,
    string AccountNumber,
    decimal Balance,
    bool IsActive,
    DateTime CreatedAt);

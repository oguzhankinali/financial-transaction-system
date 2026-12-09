namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record CustomerBody(
    long Id,
    string FirstName,
    string LastName,
    string Email,
    DateTime CreatedAt,
    DateTime UpdatedAt);

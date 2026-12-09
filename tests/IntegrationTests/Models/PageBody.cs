namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record PageBody<T>(List<T> Items, int Page, int PageSize, long TotalCount);

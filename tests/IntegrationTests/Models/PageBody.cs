namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record PageBody(List<CustomerBody> Items, int Page, int PageSize, long TotalCount);

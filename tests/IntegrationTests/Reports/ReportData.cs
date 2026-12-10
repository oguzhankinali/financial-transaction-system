using FinancialTransactionSystem.IntegrationTests.Infrastructure;

namespace FinancialTransactionSystem.IntegrationTests.Reports;

public static class ReportData
{
    // 2026-03-01 is a Sunday, so rows 1 and 2 fall into different weeks one second apart.
    public static async Task<(long First, long Second)> SeedAsync(ApiFactory factory, HttpClient client)
    {
        var (a, b) = await CreateAccountsAsync(client);

        await TransactionSeed.InsertAsync(factory, 1, "Deposit", null, a, 100m, "2026-03-01T23:59:59Z");
        await TransactionSeed.InsertAsync(factory, 2, "Deposit", null, a, 200m, "2026-03-02T00:00:00Z");
        await TransactionSeed.InsertAsync(factory, 3, "Withdraw", a, null, 30m, "2026-03-02T10:00:00Z");
        await TransactionSeed.InsertAsync(factory, 4, "Transfer", a, b, 50m, "2026-03-08T23:59:59Z");
        await TransactionSeed.InsertAsync(factory, 5, "Deposit", null, b, 500m, "2026-03-31T23:59:59Z");
        await TransactionSeed.InsertAsync(factory, 6, "Withdraw", b, null, 40m, "2026-04-01T00:00:00Z");
        await TransactionSeed.InsertAsync(
            factory, 7, "Withdraw", a, null, 999m, "2026-03-02T11:00:00Z", "InsufficientBalance");

        return (a, b);
    }

    public static async Task<(long First, long Second)> CreateAccountsAsync(HttpClient client)
    {
        var customer = await CustomerApi.CreateAsync(client, "ayse@example.com");
        var first = await AccountApi.CreateAsync(client, customer.Id);
        var second = await AccountApi.CreateAsync(client, customer.Id);
        return (first.Id, second.Id);
    }
}

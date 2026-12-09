using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

public static class AccountApi
{
    public static async Task<AccountBody> CreateAsync(HttpClient client, long customerId)
    {
        var response = await client.PostAsync($"/api/customers/{customerId}/accounts", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountBody>())!;
    }
}

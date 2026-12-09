using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

public static class TransactionApi
{
    public const string Deposit = "deposit";
    public const string Withdraw = "withdraw";

    public static Task<HttpResponseMessage> PostAsync(
        HttpClient client, long accountId, string operation, decimal amount, string? idempotencyKey)
    {
        return PostAsync(client, accountId, operation, JsonContent.Create(new { amount }), idempotencyKey);
    }

    public static Task<HttpResponseMessage> PostAsync(
        HttpClient client, long accountId, string operation, HttpContent content, string? idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/accounts/{accountId}/{operation}")
        {
            Content = content
        };

        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return client.SendAsync(request);
    }

    public static async Task<TransactionBody> DepositAsync(HttpClient client, long accountId, decimal amount)
    {
        var response = await PostAsync(client, accountId, Deposit, amount, Guid.NewGuid().ToString());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TransactionBody>())!;
    }

    public static Task<HttpResponseMessage> TransferAsync(
        HttpClient client, long sourceAccountId, long targetAccountId, decimal amount, string idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/transfers")
        {
            Content = JsonContent.Create(new { sourceAccountId, targetAccountId, amount })
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);

        return client.SendAsync(request);
    }

    public static async Task<decimal> GetBalanceAsync(HttpClient client, long accountId)
    {
        var account = await client.GetFromJsonAsync<AccountBody>($"/api/accounts/{accountId}");
        return account!.Balance;
    }
}

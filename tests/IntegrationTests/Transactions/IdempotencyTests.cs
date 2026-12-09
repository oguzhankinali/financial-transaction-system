using System.Net;
using System.Net.Http.Json;
using System.Text;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Transactions;

public class IdempotencyTests : IntegrationTestBase
{
    public IdempotencyTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task SameKey_EquivalentAmount_ReturnsTheSame201_AndAppliesOnce()
    {
        var account = await CreateAccountAsync();

        var first = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, Json("100"), "key-1");
        var second = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, Json("100.00"), "key-1");

        var firstBody = await first.Content.ReadFromJsonAsync<TransactionBody>(Ct);
        var secondBody = await second.Content.ReadFromJsonAsync<TransactionBody>(Ct);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(firstBody, secondBody);
        Assert.Equal(1, await Factory.CountRowsAsync("Transactions"));
        Assert.Equal(100m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task SameKey_AfterFailure_ReturnsTheOriginal422_EvenWhenNowAffordable()
    {
        var account = await CreateAccountAsync();
        var first = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Withdraw, 30m, "key-1");
        await TransactionApi.DepositAsync(Client, account.Id, 100m);

        var retry = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Withdraw, 30m, "key-1");

        var firstProblem = await CustomerApi.ReadProblemAsync(first);
        var retryProblem = await CustomerApi.ReadProblemAsync(retry);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, retry.StatusCode);
        Assert.Equal("InsufficientBalance", retryProblem.Code);
        Assert.Equal(firstProblem.ReferenceNo, retryProblem.ReferenceNo);
        Assert.Equal(100m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task FailedTransfer_SameKey_ReturnsTheOriginal422_AndMovesNothing()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var source = await AccountApi.CreateAsync(Client, customer.Id);
        var target = await AccountApi.CreateAsync(Client, customer.Id);
        var first = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 30m, "key-1");
        await TransactionApi.DepositAsync(Client, source.Id, 100m);

        var retry = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 30m, "key-1");

        var firstProblem = await CustomerApi.ReadProblemAsync(first);
        var retryProblem = await CustomerApi.ReadProblemAsync(retry);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, first.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, retry.StatusCode);
        Assert.Equal("InsufficientBalance", retryProblem.Code);
        Assert.Equal(firstProblem.ReferenceNo, retryProblem.ReferenceNo);
        Assert.NotNull(retryProblem.TransactionId);
        Assert.Equal(firstProblem.TransactionId, retryProblem.TransactionId);
        Assert.Equal(100m, await TransactionApi.GetBalanceAsync(Client, source.Id));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, target.Id));
        Assert.Equal(2, await Factory.CountRowsAsync("Transactions"));
    }

    [Fact]
    public async Task SameKey_DifferentAmount_Returns409IdempotencyKeyConflict()
    {
        var account = await CreateAccountAsync();
        await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 100m, "key-1");

        var response = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 100.01m, "key-1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("IdempotencyKeyConflict", (await CustomerApi.ReadProblemAsync(response)).Code);
        Assert.Equal(100m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task SameKey_DifferentAccount_Returns409IdempotencyKeyConflict()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var first = await AccountApi.CreateAsync(Client, customer.Id);
        var second = await AccountApi.CreateAsync(Client, customer.Id);
        await TransactionApi.PostAsync(Client, first.Id, TransactionApi.Deposit, 100m, "key-1");

        var response = await TransactionApi.PostAsync(Client, second.Id, TransactionApi.Deposit, 100m, "key-1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, second.Id));
    }

    private static StringContent Json(string amount)
    {
        return new StringContent($"{{\"amount\":{amount}}}", Encoding.UTF8, "application/json");
    }

    private async Task<AccountBody> CreateAccountAsync()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        return await AccountApi.CreateAsync(Client, customer.Id);
    }
}

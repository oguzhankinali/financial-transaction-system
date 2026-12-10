using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Transactions;

public class TransactionLocationTests : IntegrationTestBase
{
    public TransactionLocationTests(ApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData(TransactionApi.Deposit)]
    [InlineData(TransactionApi.Withdraw)]
    public async Task SingleAccountOperation_AndItsReplay_PointToTheDetailEndpoint(string operation)
    {
        var accountId = await CreateAccountAsync("ayse@example.com");
        await TransactionApi.DepositAsync(Client, accountId, 100m);

        var first = await TransactionApi.PostAsync(Client, accountId, operation, 10m, "key-1");
        var replay = await TransactionApi.PostAsync(Client, accountId, operation, 10m, "key-1");

        await AssertLocationAsync(first, replay);
    }

    [Fact]
    public async Task Transfer_AndItsReplay_PointToTheDetailEndpoint()
    {
        var sourceId = await CreateAccountAsync("ayse@example.com");
        var targetId = await CreateAccountAsync("mehmet@example.com");
        await TransactionApi.DepositAsync(Client, sourceId, 100m);

        var first = await TransactionApi.TransferAsync(Client, sourceId, targetId, 10m, "key-1");
        var replay = await TransactionApi.TransferAsync(Client, sourceId, targetId, 10m, "key-1");

        await AssertLocationAsync(first, replay);
    }

    [Fact]
    public async Task RejectedOperation_HasNoLocation_ButIsReadableById()
    {
        var accountId = await CreateAccountAsync("ayse@example.com");

        var response = await TransactionApi.PostAsync(Client, accountId, TransactionApi.Withdraw, 10m, "key-1");

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Null(response.Headers.Location);

        var stored = await Client.GetFromJsonAsync<TransactionBody>($"/api/transactions/{problem.TransactionId}", Ct);
        Assert.Equal("Failed", stored!.Status);
        Assert.Equal(problem.ReferenceNo, stored.ReferenceNo);
    }

    private async Task AssertLocationAsync(HttpResponseMessage first, HttpResponseMessage replay)
    {
        var created = (await first.Content.ReadFromJsonAsync<TransactionBody>(Ct))!;

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
        Assert.Equal($"/api/transactions/{created.Id}", first.Headers.Location!.AbsolutePath);
        Assert.Equal(first.Headers.Location, replay.Headers.Location);
        Assert.Equal(created, await Client.GetFromJsonAsync<TransactionBody>(first.Headers.Location, Ct));
    }

    private async Task<long> CreateAccountAsync(string email)
    {
        var customer = await CustomerApi.CreateAsync(Client, email);
        return (await AccountApi.CreateAsync(Client, customer.Id)).Id;
    }
}

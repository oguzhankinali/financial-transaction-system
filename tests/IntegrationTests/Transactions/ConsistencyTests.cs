using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Transactions;

public class ConsistencyTests : IntegrationTestBase
{
    public ConsistencyTests(ApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("Accounts", "\"Balance\" <> 87.77")]
    [InlineData("Transactions", "\"Amount\" <> 77.77")]
    public async Task Deposit_WhenOneStatementFails_RollsBackBothBalanceAndTransaction(string table, string check)
    {
        var account = await CreateAccountAsync();
        await TransactionApi.DepositAsync(Client, account.Id, 10m);
        await Factory.ExecuteAsync($"ALTER TABLE \"{table}\" ADD CONSTRAINT \"CK_Test_Reject\" CHECK ({check})");

        HttpResponseMessage failed;
        try
        {
            failed = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 77.77m, "key-1");
        }
        finally
        {
            await Factory.ExecuteAsync($"ALTER TABLE \"{table}\" DROP CONSTRAINT \"CK_Test_Reject\"");
        }

        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.Equal(10m, await TransactionApi.GetBalanceAsync(Client, account.Id));
        Assert.Equal(1, await Factory.CountRowsAsync("Transactions"));

        var retry = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 77.77m, "key-1");
        Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
        Assert.Equal(87.77m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task Deposit_WhileAccountRowIsLocked_Returns409ConcurrencyConflict_AndKeyStaysUsable()
    {
        var account = await CreateAccountAsync();

        HttpResponseMessage blocked;
        await using (await Factory.LockAccountRowAsync(account.Id))
        {
            blocked = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 10m, "key-1");
        }

        var retry = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 10m, "key-1");

        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal("ConcurrencyConflict", (await CustomerApi.ReadProblemAsync(blocked)).Code);
        Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
        Assert.Equal(10m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task StatusChange_WhileAccountRowIsLocked_Returns409ConcurrencyConflict_AndKeepsStatus()
    {
        var account = await CreateAccountAsync();

        HttpResponseMessage blocked;
        await using (await Factory.LockAccountRowAsync(account.Id))
        {
            blocked = await Client.PatchAsJsonAsync($"/api/accounts/{account.Id}/status", new { isActive = false }, Ct);
        }

        var stored = await Client.GetFromJsonAsync<AccountBody>($"/api/accounts/{account.Id}", Ct);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal("ConcurrencyConflict", (await CustomerApi.ReadProblemAsync(blocked)).Code);
        Assert.True(stored!.IsActive);
    }

    [Fact]
    public async Task StatusChange_WaitsForTheAccountLock_ThenApplies()
    {
        var account = await CreateAccountAsync();

        Task<HttpResponseMessage> pending;
        await using (await Factory.LockAccountRowAsync(account.Id))
        {
            pending = Client.PatchAsJsonAsync($"/api/accounts/{account.Id}/status", new { isActive = false }, Ct);
            await Task.Delay(TimeSpan.FromMilliseconds(500), Ct);
            Assert.False(pending.IsCompleted);
        }

        var response = await pending;
        var stored = await Client.GetFromJsonAsync<AccountBody>($"/api/accounts/{account.Id}", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(stored!.IsActive);
    }

    private async Task<AccountBody> CreateAccountAsync()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        return await AccountApi.CreateAsync(Client, customer.Id);
    }
}

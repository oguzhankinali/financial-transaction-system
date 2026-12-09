using System.Net;
using System.Net.Http.Json;
using System.Text;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Transactions;

public class TransferTests : IntegrationTestBase
{
    public TransferTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Transfer_ValidRequest_Returns201_MovesMoney_AndKeepsTotal()
    {
        var (source, target) = await CreateAccountsAsync(sourceBalance: 100m);

        var response = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 40.25m, "key-1");

        var body = await response.Content.ReadFromJsonAsync<TransactionBody>(Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Transfer", body!.Type);
        Assert.Equal("Succeeded", body.Status);
        Assert.Equal(source.Id, body.SourceAccountId);
        Assert.Equal(target.Id, body.TargetAccountId);
        Assert.Equal(59.75m, await TransactionApi.GetBalanceAsync(Client, source.Id));
        Assert.Equal(40.25m, await TransactionApi.GetBalanceAsync(Client, target.Id));
    }

    [Fact]
    public async Task Transfer_FromHigherToLowerId_Succeeds()
    {
        var (lower, higher) = await CreateAccountsAsync(sourceBalance: 0m);
        await TransactionApi.DepositAsync(Client, higher.Id, 50m);

        var response = await TransactionApi.TransferAsync(Client, higher.Id, lower.Id, 50m, "key-1");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(50m, await TransactionApi.GetBalanceAsync(Client, lower.Id));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, higher.Id));
    }

    [Fact]
    public async Task Transfer_InsufficientBalance_Returns422_StoresFailed_AndKeepsBothBalances()
    {
        var (source, target) = await CreateAccountsAsync(sourceBalance: 30m);

        var response = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 30.01m, "key-1");

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("InsufficientBalance", problem.Code);
        Assert.Equal("Failed:InsufficientBalance", await Factory.GetTransactionStatusAsync(problem.ReferenceNo!));
        Assert.Equal(30m, await TransactionApi.GetBalanceAsync(Client, source.Id));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, target.Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Transfer_InactiveAccount_Returns422_AndKeepsBothBalances(bool deactivateTarget)
    {
        var (source, target) = await CreateAccountsAsync(sourceBalance: 100m);
        var inactive = deactivateTarget ? target : source;
        await Client.PatchAsJsonAsync($"/api/accounts/{inactive.Id}/status", new { isActive = false }, Ct);

        var response = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 10m, "key-1");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("AccountInactive", (await CustomerApi.ReadProblemAsync(response)).Code);
        Assert.Equal(100m, await TransactionApi.GetBalanceAsync(Client, source.Id));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, target.Id));
    }

    [Fact]
    public async Task Transfer_SameAccount_Returns400_AndRecordsNothing()
    {
        var (source, _) = await CreateAccountsAsync(sourceBalance: 100m);

        var response = await TransactionApi.TransferAsync(Client, source.Id, source.Id, 10m, "key-1");

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == "targetAccountId" && e.Code == "SameAccountTransfer");
        Assert.Equal(1, await Factory.CountRowsAsync("Transactions"));
    }

    [Fact]
    public async Task Transfer_MissingFields_Returns400WithEachField()
    {
        var content = new StringContent("{}", Encoding.UTF8, "application/json");
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/transfers") { Content = content };

        var response = await Client.SendAsync(request, Ct);

        var fields = (await CustomerApi.ReadProblemAsync(response)).Errors!.Select(e => e.Field).ToList();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("sourceAccountId", fields);
        Assert.Contains("targetAccountId", fields);
        Assert.Contains("amount", fields);
        Assert.Contains("idempotencyKey", fields);
    }

    [Fact]
    public async Task Transfer_UnknownTarget_Returns404_KeepsSourceBalance_AndDoesNotConsumeTheKey()
    {
        var (source, target) = await CreateAccountsAsync(sourceBalance: 100m);

        var notFound = await TransactionApi.TransferAsync(Client, source.Id, 999, 10m, "key-1");
        var sourceBalance = await TransactionApi.GetBalanceAsync(Client, source.Id);
        var retry = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 10m, "key-1");

        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.Equal(100m, sourceBalance);
        Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
    }

    [Fact]
    public async Task Transfer_SameKey_ReturnsTheSame201_AndMovesMoneyOnce()
    {
        var (source, target) = await CreateAccountsAsync(sourceBalance: 100m);

        var first = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 20m, "key-1");
        var second = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 20m, "key-1");
        var reversed = await TransactionApi.TransferAsync(Client, target.Id, source.Id, 20m, "key-1");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(
            await first.Content.ReadFromJsonAsync<TransactionBody>(Ct),
            await second.Content.ReadFromJsonAsync<TransactionBody>(Ct));
        Assert.Equal(HttpStatusCode.Conflict, reversed.StatusCode);
        Assert.Equal(80m, await TransactionApi.GetBalanceAsync(Client, source.Id));
        Assert.Equal(20m, await TransactionApi.GetBalanceAsync(Client, target.Id));
    }

    [Fact]
    public async Task Transfer_WhenTargetUpdateFails_RollsBackSourceDebitAndTransaction()
    {
        var (source, target) = await CreateAccountsAsync(sourceBalance: 100m);
        await Factory.ExecuteAsync(
            $"ALTER TABLE \"Accounts\" ADD CONSTRAINT \"CK_Test_Reject\" CHECK (\"Id\" <> {target.Id} OR \"Balance\" <> 33.33)");

        HttpResponseMessage failed;
        try
        {
            failed = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 33.33m, "key-1");
        }
        finally
        {
            await Factory.ExecuteAsync("ALTER TABLE \"Accounts\" DROP CONSTRAINT \"CK_Test_Reject\"");
        }

        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.Equal(100m, await TransactionApi.GetBalanceAsync(Client, source.Id));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, target.Id));
        Assert.Equal(1, await Factory.CountRowsAsync("Transactions"));
    }

    [Fact]
    public async Task Transfer_WhileTargetRowIsLocked_Returns409_AndMovesNothing()
    {
        var (source, target) = await CreateAccountsAsync(sourceBalance: 100m);

        HttpResponseMessage blocked;
        await using (await Factory.LockAccountRowAsync(target.Id))
        {
            blocked = await TransactionApi.TransferAsync(Client, source.Id, target.Id, 10m, "key-1");
        }

        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal("ConcurrencyConflict", (await CustomerApi.ReadProblemAsync(blocked)).Code);
        Assert.Equal(100m, await TransactionApi.GetBalanceAsync(Client, source.Id));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, target.Id));
    }

    private async Task<(AccountBody Source, AccountBody Target)> CreateAccountsAsync(decimal sourceBalance)
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var source = await AccountApi.CreateAsync(Client, customer.Id);
        var target = await AccountApi.CreateAsync(Client, customer.Id);

        if (sourceBalance > 0)
        {
            await TransactionApi.DepositAsync(Client, source.Id, sourceBalance);
        }

        return (source, target);
    }
}

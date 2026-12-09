using System.Net;
using System.Net.Http.Json;
using System.Text;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Transactions;

public class DepositWithdrawTests : IntegrationTestBase
{
    public DepositWithdrawTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Deposit_ValidRequest_Returns201_IncreasesBalance_AndStoresSucceededTransaction()
    {
        var account = await CreateAccountAsync();

        var response = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 250.75m, "key-1");

        var body = await response.Content.ReadFromJsonAsync<TransactionBody>(Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Deposit", body!.Type);
        Assert.Equal("Succeeded", body.Status);
        Assert.Equal(250.75m, body.Amount);
        Assert.Equal(account.Id, body.TargetAccountId);
        Assert.Null(body.SourceAccountId);
        Assert.StartsWith("TRX-", body.ReferenceNo);
        Assert.Equal(250.75m, await TransactionApi.GetBalanceAsync(Client, account.Id));
        Assert.Equal("Succeeded:", await Factory.GetTransactionStatusAsync(body.ReferenceNo));
    }

    [Fact]
    public async Task Withdraw_ValidRequest_Returns201_AndDecreasesBalance()
    {
        var account = await CreateAccountAsync();
        await TransactionApi.DepositAsync(Client, account.Id, 100m);

        var response = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Withdraw, 100m, "key-1");

        var body = await response.Content.ReadFromJsonAsync<TransactionBody>(Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Withdraw", body!.Type);
        Assert.Equal(account.Id, body.SourceAccountId);
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task Withdraw_InsufficientBalance_Returns422WithReference_KeepsBalance_AndStoresFailedTransaction()
    {
        var account = await CreateAccountAsync();
        await TransactionApi.DepositAsync(Client, account.Id, 50m);

        var response = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Withdraw, 50.01m, "key-1");

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("InsufficientBalance", problem.Code);
        Assert.NotNull(problem.TransactionId);
        Assert.Equal("Failed:InsufficientBalance", await Factory.GetTransactionStatusAsync(problem.ReferenceNo!));
        Assert.Equal(50m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task Deposit_InactiveAccount_Returns422AccountInactive_AndKeepsBalance()
    {
        var account = await CreateAccountAsync();
        await Client.PatchAsJsonAsync($"/api/accounts/{account.Id}/status", new { isActive = false }, Ct);

        var response = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 10m, "key-1");

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("AccountInactive", problem.Code);
        Assert.Equal("Failed:AccountInactive", await Factory.GetTransactionStatusAsync(problem.ReferenceNo!));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Theory]
    [InlineData("0", "OutOfRange")]
    [InlineData("-5", "OutOfRange")]
    [InlineData("1000000.01", "OutOfRange")]
    [InlineData("10.001", "TooManyDecimalPlaces")]
    [InlineData("null", "Required")]
    [InlineData("\"abc\"", "InvalidValue")]
    public async Task Deposit_InvalidAmount_Returns400_AndRecordsNothing(string amountJson, string expectedCode)
    {
        var account = await CreateAccountAsync();
        var content = new StringContent($"{{\"amount\":{amountJson}}}", Encoding.UTF8, "application/json");

        var response = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, content, "key-1");

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == "amount" && e.Code == expectedCode);
        Assert.Equal(0, await Factory.CountRowsAsync("Transactions"));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Theory]
    [InlineData(null, "Required")]
    [InlineData(" ", "Required")]
    [InlineData("101", "MaxLength")]
    public async Task Deposit_InvalidIdempotencyKey_Returns400(string? key, string expectedCode)
    {
        var account = await CreateAccountAsync();
        var idempotencyKey = key == "101" ? new string('k', 101) : key;

        var response = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 10m, idempotencyKey);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == "idempotencyKey" && e.Code == expectedCode);
        Assert.Equal(0, await Factory.CountRowsAsync("Transactions"));
    }

    [Fact]
    public async Task Deposit_UnknownAccount_Returns404_AndDoesNotConsumeTheKey()
    {
        var account = await CreateAccountAsync();

        var notFound = await TransactionApi.PostAsync(Client, 999, TransactionApi.Deposit, 10m, "key-1");
        var rows = await Factory.CountRowsAsync("Transactions");
        var retry = await TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 10m, "key-1");

        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.Equal("AccountNotFound", (await CustomerApi.ReadProblemAsync(notFound)).Code);
        Assert.Equal(0, rows);
        Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
    }

    private async Task<AccountBody> CreateAccountAsync()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        return await AccountApi.CreateAsync(Client, customer.Id);
    }
}

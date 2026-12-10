using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Reports;

public class AccountReportTests : IntegrationTestBase
{
    public AccountReportTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task WithoutRange_SummarizesSucceededMovements_FromTheAccountsPointOfView()
    {
        var (a, b) = await ReportData.SeedAsync(Factory, Client);

        Assert.Equal(
            new AccountReportBody(a, null, null, 2, 300m, 1, 30m, 0, 0m, 1, 50m, 300m, 80m, 220m),
            await GetAsync(a, ""));
        Assert.Equal(
            new AccountReportBody(b, null, null, 1, 500m, 1, 40m, 1, 50m, 0, 0m, 550m, 40m, 510m),
            await GetAsync(b, ""));
    }

    [Fact]
    public async Task WithRange_IncludesFrom_AndExcludesTo()
    {
        var (a, _) = await ReportData.SeedAsync(Factory, Client);

        var report = await GetAsync(a, "from=2026-03-02T00:00:00Z&to=2026-03-08T23:59:59Z");

        Assert.Equal(200m, report.DepositAmount);
        Assert.Equal(30m, report.WithdrawAmount);
        Assert.Equal(0, report.OutgoingTransferCount);
        Assert.Equal(170m, report.NetChange);
        Assert.Equal(new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc), report.From);
    }

    [Fact]
    public async Task NetChange_MatchesTheBalance_AfterRealOperations()
    {
        var (a, b) = await ReportData.CreateAccountsAsync(Client);
        await TransactionApi.DepositAsync(Client, a, 100m);
        await TransactionApi.TransferAsync(Client, a, b, 40m, "transfer-1");
        await TransactionApi.TransferAsync(Client, b, a, 10m, "transfer-2");
        await TransactionApi.PostAsync(Client, a, TransactionApi.Withdraw, 20m, "withdraw-1");
        await TransactionApi.PostAsync(Client, a, TransactionApi.Withdraw, 1000m, "withdraw-2");

        var first = await GetAsync(a, "");
        var second = await GetAsync(b, "");

        Assert.Equal(await TransactionApi.GetBalanceAsync(Client, a), first.NetChange);
        Assert.Equal(await TransactionApi.GetBalanceAsync(Client, b), second.NetChange);
        Assert.Equal(50m, first.NetChange);
        Assert.Equal(1, first.WithdrawCount);
    }

    [Fact]
    public async Task AccountWithoutTransactions_ReturnsZeros()
    {
        var (a, _) = await ReportData.CreateAccountsAsync(Client);

        Assert.Equal(
            new AccountReportBody(a, null, null, 0, 0m, 0, 0m, 0, 0m, 0, 0m, 0m, 0m, 0m),
            await GetAsync(a, ""));
    }

    [Fact]
    public async Task UnknownAccount_Returns404()
    {
        var response = await Client.GetAsync("/api/reports/accounts/999", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("AccountNotFound", problem.Code);
    }

    [Fact]
    public async Task EmptyRange_Returns400()
    {
        var response = await Client.GetAsync("/api/reports/accounts/1?from=2026-03-02&to=2026-03-02", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("to", Assert.Single(problem.Errors!).Field);
    }

    private async Task<AccountReportBody> GetAsync(long accountId, string queryString)
    {
        var report = await Client.GetFromJsonAsync<AccountReportBody>(
            $"/api/reports/accounts/{accountId}?{queryString}", Ct);
        return report!;
    }
}

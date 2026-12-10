using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Reports;

public class StatusReportTests : IntegrationTestBase
{
    public StatusReportTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task WithoutRange_CountsSucceededAndFailed_ByTypeAndReason()
    {
        var (a, b) = await ReportData.SeedAsync(Factory, Client);
        await TransactionSeed.InsertAsync(
            Factory, 8, "Transfer", a, b, 1m, "2026-04-02T00:00:00Z", "AccountInactive");
        await TransactionSeed.InsertAsync(
            Factory, 9, "Deposit", null, a, 1m, "2026-04-02T00:00:00Z", "AccountInactive");
        await TransactionSeed.InsertAsync(
            Factory, 10, "Transfer", a, b, 1m, "2026-04-02T00:00:00Z", "InsufficientBalance");
        await TransactionSeed.InsertAsync(
            Factory, 11, "Withdraw", a, null, 1m, "2026-04-02T00:00:00Z", "InsufficientBalance");

        var report = await GetAsync("");

        Assert.Equal(11, report.TotalCount);
        Assert.Equal(6, report.SucceededCount);
        Assert.Equal(5, report.FailedCount);
        Assert.Equal(
            [
                new TypeStatusBody("Deposit", 3, 1),
                new TypeStatusBody("Withdraw", 2, 2),
                new TypeStatusBody("Transfer", 1, 2)
            ],
            report.ByType);
        Assert.Equal(
            [new FailureReasonBody("InsufficientBalance", 3), new FailureReasonBody("AccountInactive", 2)],
            report.FailureReasons);
    }

    [Fact]
    public async Task WithRange_CountsOnlyRowsInside()
    {
        await ReportData.SeedAsync(Factory, Client);

        var report = await GetAsync("from=2026-03-02T00:00:00Z&to=2026-03-08T23:59:59Z");

        Assert.Equal(3, report.TotalCount);
        Assert.Equal(2, report.SucceededCount);
        Assert.Equal([new FailureReasonBody("InsufficientBalance", 1)], report.FailureReasons);
    }

    [Fact]
    public async Task NoTransactions_ListsEveryTypeWithZero()
    {
        var report = await GetAsync("");

        Assert.Equal(0, report.TotalCount);
        Assert.Equal(["Deposit", "Withdraw", "Transfer"], report.ByType.Select(item => item.Type));
        Assert.Empty(report.FailureReasons);
    }

    [Fact]
    public async Task EmptyRange_Returns400()
    {
        var response = await Client.GetAsync("/api/reports/status?from=2026-03-02&to=2026-03-01", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("to", Assert.Single(problem.Errors!).Field);
    }

    private async Task<StatusReportBody> GetAsync(string queryString)
    {
        var report = await Client.GetFromJsonAsync<StatusReportBody>($"/api/reports/status?{queryString}", Ct);
        return report!;
    }
}

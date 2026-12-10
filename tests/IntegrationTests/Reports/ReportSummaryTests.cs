using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;
using Microsoft.AspNetCore.Hosting;

namespace FinancialTransactionSystem.IntegrationTests.Reports;

public class ReportSummaryTests : IntegrationTestBase
{
    private const string MarchAndApril = "from=2026-03-01&to=2026-05-01";

    public ReportSummaryTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Daily_GroupsByUtcDay_AndCountsOnlySucceeded()
    {
        await ReportData.SeedAsync(Factory, Client);

        var report = await GetAsync(MarchAndApril);

        Assert.Equal("Day", report.Period);
        Assert.Equal(800m, report.TotalInflow);
        Assert.Equal(70m, report.TotalOutflow);
        Assert.Equal(730m, report.NetFlow);
        Assert.Equal(DailyPeriods, report.Periods);
    }

    [Fact]
    public async Task Weekly_StartsOnMonday()
    {
        await ReportData.SeedAsync(Factory, Client);

        var report = await GetAsync($"{MarchAndApril}&period=week");

        Assert.Equal(
            [
                Period("2026-02-23", deposit: (1, 100m)),
                Period("2026-03-02", deposit: (1, 200m), withdraw: (1, 30m), transfer: (1, 50m)),
                Period("2026-03-30", deposit: (1, 500m), withdraw: (1, 40m))
            ],
            report.Periods);
    }

    [Fact]
    public async Task Monthly_GroupsByCalendarMonth()
    {
        await ReportData.SeedAsync(Factory, Client);

        var report = await GetAsync($"{MarchAndApril}&period=Month");

        Assert.Equal(
            [
                Period("2026-03-01", deposit: (3, 800m), withdraw: (1, 30m), transfer: (1, 50m)),
                Period("2026-04-01", withdraw: (1, 40m))
            ],
            report.Periods);
    }

    [Fact]
    public async Task Weekly_AcrossNewYear_KeepsOneWeek()
    {
        var (accountId, _) = await ReportData.CreateAccountsAsync(Client);
        await TransactionSeed.InsertAsync(Factory, 1, "Deposit", null, accountId, 10m, "2026-12-31T23:00:00Z");
        await TransactionSeed.InsertAsync(Factory, 2, "Deposit", null, accountId, 20m, "2027-01-01T01:00:00Z");

        var report = await GetAsync("from=2026-12-01&to=2027-02-01&period=week");

        Assert.Equal([Period("2026-12-28", deposit: (2, 30m))], report.Periods);
    }

    [Fact]
    public async Task Range_IncludesFrom_AndExcludesTo()
    {
        await ReportData.SeedAsync(Factory, Client);

        var report = await GetAsync("from=2026-03-02T00:00:00Z&to=2026-03-08T23:59:59Z");

        Assert.Equal(200m, report.TotalInflow);
        Assert.Equal(30m, report.TotalOutflow);
        Assert.Equal([DailyPeriods[1]], report.Periods);
    }

    [Fact]
    public async Task Periods_DoNotDependOnTheDatabaseSessionTimeZone()
    {
        await ReportData.SeedAsync(Factory, Client);
        using var factory = Factory.WithWebHostBuilder(builder => builder.UseSetting(
            "ConnectionStrings:Default", $"{Factory.ConnectionString};Timezone=Pacific/Kiritimati"));
        using var client = factory.CreateApiClient();

        var report = await client.GetFromJsonAsync<ReportSummaryBody>($"/api/reports/summary?{MarchAndApril}", Ct);

        Assert.Equal(DailyPeriods, report!.Periods);
    }

    [Fact]
    public async Task NoTransactions_ReturnsZeroTotals_AndNoPeriods()
    {
        var report = await GetAsync(MarchAndApril);

        Assert.Equal(0m, report.TotalInflow);
        Assert.Equal(0m, report.TotalOutflow);
        Assert.Empty(report.Periods);
    }

    [Theory]
    [InlineData("to=2026-03-02", "from", "Required")]
    [InlineData("from=2026-03-02", "to", "Required")]
    [InlineData("from=yesterday&to=2026-03-02", "from", "InvalidValue")]
    [InlineData("from=2026-03-02&to=2026-03-02", "to", "OutOfRange")]
    [InlineData("from=2026-01-01&to=2027-01-03", "to", "OutOfRange")]
    [InlineData("from=2026-03-01&to=2026-03-02&period=year", "period", "InvalidValue")]
    public async Task InvalidParameter_Returns400WithFieldError(string queryString, string field, string code)
    {
        var response = await Client.GetAsync($"/api/reports/summary?{queryString}", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = Assert.Single(problem.Errors!);
        Assert.Equal(field, error.Field);
        Assert.Equal(code, error.Code);
    }

    private static List<ReportPeriodBody> DailyPeriods =>
    [
        Period("2026-03-01", deposit: (1, 100m)),
        Period("2026-03-02", deposit: (1, 200m), withdraw: (1, 30m)),
        Period("2026-03-08", transfer: (1, 50m)),
        Period("2026-03-31", deposit: (1, 500m)),
        Period("2026-04-01", withdraw: (1, 40m))
    ];

    private static ReportPeriodBody Period(
        string start,
        (long Count, decimal Amount) deposit = default,
        (long Count, decimal Amount) withdraw = default,
        (long Count, decimal Amount) transfer = default)
    {
        return new ReportPeriodBody(
            DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            deposit.Count, deposit.Amount,
            withdraw.Count, withdraw.Amount,
            transfer.Count, transfer.Amount);
    }

    private async Task<ReportSummaryBody> GetAsync(string queryString)
    {
        var report = await Client.GetFromJsonAsync<ReportSummaryBody>($"/api/reports/summary?{queryString}", Ct);
        return report!;
    }
}

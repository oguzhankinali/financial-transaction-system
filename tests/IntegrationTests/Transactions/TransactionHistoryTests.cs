using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Transactions;

public class TransactionHistoryTests : IntegrationTestBase
{
    private long _accountId;
    private long _otherAccountId;

    public TransactionHistoryTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Get_WithoutParameters_ReturnsOnlyThisAccountsRows_NewestFirst_IncludingFailed()
    {
        await SeedAsync();

        var page = await GetPageAsync(_accountId, "");

        Assert.Equal([5L, 4, 3, 2, 1], Ids(page));
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(1, page.Page);
        Assert.Equal(20, page.PageSize);
        Assert.Equal("Failed", page.Items[0].Status);
        Assert.Equal("InsufficientBalance", page.Items[0].FailureCode);
    }

    [Theory]
    [InlineData("from=2026-03-03T00:00:00Z", new long[] { 5, 4, 3 })]
    [InlineData("to=2026-03-02T00:00:00Z", new long[] { 1 })]
    [InlineData("from=2026-03-02T00:00:00Z&to=2026-03-03T00:00:00Z", new long[] { 2 })]
    [InlineData("from=2026-03-04T00:00:00.000001Z", new long[0])]
    [InlineData("from=2026-03-02&to=2026-03-03", new long[] { 2 })]
    [InlineData("from=2026-03-02T00:00:00&to=2026-03-03T00:00:00", new long[] { 2 })]
    [InlineData("from=2026-03-02T03:00:00%2B03:00&to=2026-03-03T03:00:00%2B03:00", new long[] { 2 })]
    [InlineData("type=Transfer", new long[] { 4, 3 })]
    [InlineData("type=deposit", new long[] { 1 })]
    [InlineData("type=Withdraw", new long[] { 5, 2 })]
    [InlineData("minAmount=50", new long[] { 5, 3, 1 })]
    [InlineData("maxAmount=50", new long[] { 4, 3, 2 })]
    [InlineData("minAmount=30&maxAmount=50", new long[] { 3, 2 })]
    [InlineData("type=Withdraw&minAmount=50&from=2026-03-01", new long[] { 5 })]
    public async Task Get_WithFilters_ReturnsMatchingRows(string queryString, long[] expectedIds)
    {
        await SeedAsync();

        var page = await GetPageAsync(_accountId, queryString);

        Assert.Equal(expectedIds, Ids(page));
        Assert.Equal(expectedIds.Length, page.TotalCount);
    }

    [Theory]
    [InlineData("sortBy=createdAt&sortDir=asc", new long[] { 1, 2, 3, 4, 5 })]
    [InlineData("sortBy=createdAt&sortDir=desc", new long[] { 5, 4, 3, 2, 1 })]
    [InlineData("sortBy=amount&sortDir=asc", new long[] { 4, 2, 3, 1, 5 })]
    [InlineData("sortBy=amount&sortDir=desc", new long[] { 5, 1, 3, 2, 4 })]
    [InlineData("sortBy=amount", new long[] { 5, 1, 3, 2, 4 })]
    [InlineData("sortDir=asc", new long[] { 1, 2, 3, 4, 5 })]
    public async Task Get_Sorted_BreaksTiesById(string queryString, long[] expectedIds)
    {
        await SeedAsync();

        var page = await GetPageAsync(_accountId, queryString);

        Assert.Equal(expectedIds, Ids(page));
    }

    [Theory]
    [InlineData(1, new long[] { 5, 4 })]
    [InlineData(2, new long[] { 3, 2 })]
    [InlineData(3, new long[] { 1 })]
    [InlineData(4, new long[0])]
    public async Task Get_Paged_ReturnsRequestedPage_WithTotalCount(int pageNumber, long[] expectedIds)
    {
        await SeedAsync();

        var page = await GetPageAsync(_accountId, $"page={pageNumber}&pageSize=2");

        Assert.Equal(expectedIds, Ids(page));
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(pageNumber, page.Page);
        Assert.Equal(2, page.PageSize);
    }

    [Theory]
    [InlineData("sortBy=createdAt&sortDir=asc", new long[] { 1, 2, 3, 4, 5 })]
    [InlineData("sortBy=createdAt&sortDir=desc", new long[] { 5, 4, 3, 2, 1 })]
    [InlineData("sortBy=amount&sortDir=asc", new long[] { 4, 2, 3, 1, 5 })]
    [InlineData("sortBy=amount&sortDir=desc", new long[] { 5, 1, 3, 2, 4 })]
    public async Task Get_PageByPage_KeepsTheOrderAcrossIncomingAndOutgoingRows(
        string sorting, long[] expectedIds)
    {
        await SeedAsync();

        var ids = new List<long>();
        for (var pageNumber = 1; pageNumber <= expectedIds.Length; pageNumber++)
        {
            ids.AddRange(Ids(await GetPageAsync(_accountId, $"{sorting}&page={pageNumber}&pageSize=1")));
        }

        Assert.Equal(expectedIds, ids);
    }

    [Fact]
    public async Task Get_FilteredAndPaged_CountsOnlyMatchingRows()
    {
        await SeedAsync();

        var page = await GetPageAsync(_accountId, "minAmount=50&sortBy=amount&sortDir=asc&page=2&pageSize=2");

        Assert.Equal([5L], Ids(page));
        Assert.Equal(3, page.TotalCount);
    }

    [Fact]
    public async Task Get_AccountWithoutTransactions_ReturnsEmptyPage()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var account = await AccountApi.CreateAsync(Client, customer.Id);

        var page = await GetPageAsync(account.Id, "");

        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public async Task Get_UnknownAccount_Returns404()
    {
        var response = await Client.GetAsync("/api/accounts/999/transactions", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("AccountNotFound", problem.Code);
    }

    [Theory]
    [InlineData("from=yesterday", "from", "InvalidValue")]
    [InlineData("from=2026-03-02&to=2026-03-02", "to", "OutOfRange")]
    [InlineData("type=Refund", "type", "InvalidValue")]
    [InlineData("type=99", "type", "InvalidValue")]
    [InlineData("minAmount=-1", "minAmount", "OutOfRange")]
    [InlineData("minAmount=10&maxAmount=5", "maxAmount", "OutOfRange")]
    [InlineData("maxAmount=1.001", "maxAmount", "TooManyDecimalPlaces")]
    [InlineData("sortBy=referenceNo", "sortBy", "InvalidValue")]
    [InlineData("sortDir=sideways", "sortDir", "InvalidValue")]
    [InlineData("page=0", "page", "OutOfRange")]
    [InlineData("pageSize=101", "pageSize", "OutOfRange")]
    public async Task Get_InvalidParameter_Returns400WithFieldError(string queryString, string field, string code)
    {
        var response = await Client.GetAsync($"/api/accounts/1/transactions?{queryString}", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ValidationFailed", problem.Code);
        var error = Assert.Single(problem.Errors!);
        Assert.Equal(field, error.Field);
        Assert.Equal(code, error.Code);
    }

    [Fact]
    public async Task GetById_ReturnsTheStoredTransaction()
    {
        await SeedAsync();

        var transaction = await Client.GetFromJsonAsync<TransactionBody>("/api/transactions/3", Ct);

        Assert.Equal(
            new TransactionBody(3, "TRX-SEED-3", "Transfer", "Succeeded", 50m, _accountId, _otherAccountId, null,
                new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc)),
            transaction);
    }

    [Fact]
    public async Task GetById_UnknownId_Returns404()
    {
        var response = await Client.GetAsync("/api/transactions/999", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("TransactionNotFound", problem.Code);
    }

    private static long[] Ids(PageBody<TransactionBody> page)
    {
        return page.Items.Select(item => item.Id).ToArray();
    }

    private async Task<PageBody<TransactionBody>> GetPageAsync(long accountId, string queryString)
    {
        var page = await Client.GetFromJsonAsync<PageBody<TransactionBody>>(
            $"/api/accounts/{accountId}/transactions?{queryString}", Ct);
        return page!;
    }

    // Ids follow the insert order, starting at 1.
    private async Task SeedAsync()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        _accountId = (await AccountApi.CreateAsync(Client, customer.Id)).Id;
        _otherAccountId = (await AccountApi.CreateAsync(Client, customer.Id)).Id;

        await TransactionSeed.InsertAsync(Factory, 1, "Deposit", null, _accountId, 100m, "2026-03-01T00:00:00Z");
        await TransactionSeed.InsertAsync(Factory, 2, "Withdraw", _accountId, null, 30m, "2026-03-02T00:00:00Z");
        await TransactionSeed.InsertAsync(
            Factory, 3, "Transfer", _accountId, _otherAccountId, 50m, "2026-03-03T00:00:00Z");
        await TransactionSeed.InsertAsync(
            Factory, 4, "Transfer", _otherAccountId, _accountId, 20m, "2026-03-03T00:00:00Z");
        await TransactionSeed.InsertAsync(
            Factory, 5, "Withdraw", _accountId, null, 100m, "2026-03-04T00:00:00Z", "InsufficientBalance");
        await TransactionSeed.InsertAsync(Factory, 6, "Deposit", null, _otherAccountId, 500m, "2026-03-05T00:00:00Z");
    }
}

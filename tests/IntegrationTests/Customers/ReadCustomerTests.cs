using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Customers;

public class ReadCustomerTests : IntegrationTestBase
{
    public ReadCustomerTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Get_ExistingCustomer_Returns200()
    {
        var created = await CustomerApi.CreateAsync(Client, "ayse@example.com");

        var response = await Client.GetAsync($"/api/customers/{created.Id}", Ct);

        var body = await response.Content.ReadFromJsonAsync<CustomerBody>(Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(created.Id, body!.Id);
        Assert.Equal("ayse@example.com", body.Email);
    }

    [Fact]
    public async Task Get_UnknownCustomer_Returns404CustomerNotFound()
    {
        var response = await Client.GetAsync("/api/customers/12345", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CustomerNotFound", problem.Code);
    }

    [Fact]
    public async Task Get_NonNumericId_Returns400InTheSameFormat()
    {
        var response = await Client.GetAsync("/api/customers/abc", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == "id" && e.Code == "InvalidValue");
    }

    [Fact]
    public async Task Get_AcceptLanguageTurkish_ReturnsTurkishMessage()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/customers/12345");
        request.Headers.AcceptLanguage.ParseAdd("tr");

        var response = await Client.SendAsync(request, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal("CustomerNotFound", problem.Code);
        Assert.Equal("Müşteri bulunamadı.", problem.Title);
    }

    [Fact]
    public async Task List_Empty_ReturnsEmptyPage()
    {
        var response = await Client.GetAsync("/api/customers", Ct);

        var page = await response.Content.ReadFromJsonAsync<PageBody<CustomerBody>>(Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(page!.Items);
        Assert.Equal(0, page.TotalCount);
        Assert.Equal(1, page.Page);
        Assert.Equal(20, page.PageSize);
    }

    [Fact]
    public async Task List_ReturnsRequestedPage_OrderedById_WithTotalCount()
    {
        for (var i = 1; i <= 5; i++)
        {
            await CustomerApi.CreateAsync(Client, $"c{i}@example.com");
        }

        var response = await Client.GetAsync("/api/customers?page=2&pageSize=2", Ct);

        var page = await response.Content.ReadFromJsonAsync<PageBody<CustomerBody>>(Ct);
        Assert.Equal(new long[] { 3, 4 }, page!.Items.Select(c => c.Id));
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
    }

    [Theory]
    [InlineData("pageSize=101", "pageSize", "OutOfRange")]
    [InlineData("pageSize=0", "pageSize", "OutOfRange")]
    [InlineData("page=0", "page", "OutOfRange")]
    [InlineData("page=2147483647&pageSize=100", "page", "OutOfRange")]
    [InlineData("page=abc", "page", "InvalidValue")]
    public async Task List_InvalidPaging_Returns400(string query, string field, string code)
    {
        var response = await Client.GetAsync($"/api/customers?{query}", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == field && e.Code == code);
    }
}

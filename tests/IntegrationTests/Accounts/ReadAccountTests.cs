using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Accounts;

public class ReadAccountTests : IntegrationTestBase
{
    public ReadAccountTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Get_ExistingAccount_ReturnsTheStoredAccount()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var created = await AccountApi.CreateAsync(Client, customer.Id);

        var stored = await Client.GetFromJsonAsync<AccountBody>($"/api/accounts/{created.Id}", Ct);

        Assert.Equal(created, stored);
    }

    [Fact]
    public async Task Get_UnknownAccount_Returns404WithLocalizedTitle()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/accounts/999");
        request.Headers.Add("Accept-Language", "tr");

        var response = await Client.SendAsync(request, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("AccountNotFound", problem.Code);
        Assert.Equal("Hesap bulunamadı.", problem.Title);
    }

    [Fact]
    public async Task List_ReturnsOnlyThatCustomersAccounts_Paged()
    {
        var owner = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var other = await CustomerApi.CreateAsync(Client, "fatma@example.com");
        await AccountApi.CreateAsync(Client, owner.Id);
        await AccountApi.CreateAsync(Client, other.Id);
        var second = await AccountApi.CreateAsync(Client, owner.Id);

        var page = await Client.GetFromJsonAsync<PageBody<AccountBody>>(
            $"/api/customers/{owner.Id}/accounts?page=2&pageSize=1", Ct);

        Assert.Equal(second.Id, Assert.Single(page!.Items).Id);
        Assert.Equal(2, page.TotalCount);
    }

    [Fact]
    public async Task List_UnknownCustomer_Returns404CustomerNotFound()
    {
        var response = await Client.GetAsync("/api/customers/999/accounts", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CustomerNotFound", problem.Code);
    }

    [Fact]
    public async Task List_InvalidPageSize_Returns400()
    {
        var response = await Client.GetAsync("/api/customers/1/accounts?pageSize=101", Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == "pageSize");
    }
}

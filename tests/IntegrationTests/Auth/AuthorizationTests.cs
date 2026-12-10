using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;

namespace FinancialTransactionSystem.IntegrationTests.Auth;

public class AuthorizationTests : IntegrationTestBase
{
    public AuthorizationTests(ApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("GET", "/api/customers")]
    [InlineData("POST", "/api/customers")]
    [InlineData("GET", "/api/customers/1")]
    [InlineData("PUT", "/api/customers/1")]
    [InlineData("GET", "/api/customers/1/accounts")]
    [InlineData("POST", "/api/customers/1/accounts")]
    [InlineData("GET", "/api/accounts/1")]
    [InlineData("GET", "/api/accounts/1/transactions")]
    [InlineData("GET", "/api/transactions/1")]
    [InlineData("GET", "/api/reports/summary")]
    [InlineData("GET", "/api/reports/accounts/1")]
    [InlineData("GET", "/api/reports/status")]
    [InlineData("PATCH", "/api/accounts/1/status")]
    [InlineData("POST", "/api/accounts/1/deposit")]
    [InlineData("POST", "/api/accounts/1/withdraw")]
    [InlineData("POST", "/api/transfers")]
    public async Task WithoutToken_Returns401(string method, string url)
    {
        using var client = Factory.CreateAnonymousClient();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("Unauthorized", problem.Code);
        Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
    }

    [Theory]
    [InlineData("POST", "/api/customers")]
    [InlineData("PUT", "/api/customers/1")]
    [InlineData("POST", "/api/customers/1/accounts")]
    [InlineData("PATCH", "/api/accounts/1/status")]
    [InlineData("POST", "/api/accounts/1/deposit")]
    [InlineData("POST", "/api/accounts/1/withdraw")]
    [InlineData("POST", "/api/transfers")]
    public async Task Viewer_OnWriteEndpoint_Returns403(string method, string url)
    {
        using var client = Factory.CreateApiClient(UserRole.Viewer);
        var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) };

        var response = await client.SendAsync(request, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Forbidden", problem.Code);
    }

    [Fact]
    public async Task Viewer_CanRead()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var account = await AccountApi.CreateAsync(Client, customer.Id);
        var deposit = await TransactionApi.DepositAsync(Client, account.Id, 10m);
        using var viewer = Factory.CreateApiClient(UserRole.Viewer);

        foreach (var url in new[]
        {
            "/api/customers",
            $"/api/customers/{customer.Id}",
            $"/api/customers/{customer.Id}/accounts",
            $"/api/accounts/{account.Id}",
            $"/api/accounts/{account.Id}/transactions",
            $"/api/transactions/{deposit.Id}",
            "/api/reports/summary?from=2026-01-01&to=2026-02-01",
            $"/api/reports/accounts/{account.Id}",
            "/api/reports/status"
        })
        {
            Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(url, Ct)).StatusCode);
        }
    }
}

using System.Net;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FinancialTransactionSystem.IntegrationTests;

public class CorsTests : IntegrationTestBase
{
    private const string WebOrigin = "http://localhost:5173";
    private const string AllowOrigin = "Access-Control-Allow-Origin";

    public CorsTests(ApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData(WebOrigin)]
    [InlineData("http://127.0.0.1:5173")]
    public async Task Preflight_AllowsTheWebOrigin_WithoutToken(string origin)
    {
        using var factory = CreateFactory("Development");
        using var client = factory.CreateAnonymousClient();

        var response = await client.SendAsync(Preflight(origin), Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(origin, Assert.Single(response.Headers.GetValues(AllowOrigin)));
        var headers = string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers"));
        Assert.Contains("Idempotency-Key", headers, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Authorization", headers, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Development", "http://example.com")]
    [InlineData("Production", WebOrigin)]
    public async Task Preflight_DoesNotAllowUnconfiguredOrigins(string environment, string origin)
    {
        using var factory = CreateFactory(environment);
        using var client = factory.CreateAnonymousClient();

        var response = await client.SendAsync(Preflight(origin), Ct);

        Assert.False(response.Headers.Contains(AllowOrigin));
    }

    [Fact]
    public async Task ErrorResponse_CarriesTheCorsHeaders_SoTheWebAppCanReadIt()
    {
        using var factory = CreateFactory("Development");
        using var client = factory.CreateAnonymousClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/customers");
        request.Headers.Add("Origin", WebOrigin);

        var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(WebOrigin, Assert.Single(response.Headers.GetValues(AllowOrigin)));
    }

    private WebApplicationFactory<Program> CreateFactory(string environment)
    {
        return Factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/transfers");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type,idempotency-key");
        return request;
    }
}

using System.Net;
using System.Text.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace FinancialTransactionSystem.IntegrationTests;

public class SwaggerTests : IntegrationTestBase
{
    public SwaggerTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Development_ServesSwaggerDocument_WithCustomerEndpoints()
    {
        using var factory = Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = factory.CreateAnonymousClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json", Ct);

        var document = await response.Content.ReadAsStringAsync(Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/customers", document);
        Assert.Contains("/api/customers/{id}", document);
        Assert.Contains("/api/auth/login", document);
        Assert.Contains("\"bearerFormat\": \"JWT\"", document);
        Assert.Contains("/api/auth/login", document);
        Assert.Contains("\"bearerFormat\": \"JWT\"", document);
    }

    [Theory]
    [InlineData("/api/accounts/{id}/status", "patch")]
    [InlineData("/api/accounts/{id}/deposit", "post")]
    [InlineData("/api/accounts/{id}/withdraw", "post")]
    public async Task Development_DocumentsConflictResponse_ForLockingEndpoints(string path, string method)
    {
        using var factory = Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = factory.CreateAnonymousClient();

        var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json", Ct));

        var responses = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method).GetProperty("responses");
        Assert.True(responses.TryGetProperty("409", out _));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Testing")]
    public async Task OutsideDevelopment_DoesNotExposeSwagger(string environment)
    {
        using var factory = Factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = factory.CreateApiClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

using System.Net;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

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
        using var client = CreateClient(factory);

        var response = await client.GetAsync("/swagger/v1/swagger.json", Ct);

        var document = await response.Content.ReadAsStringAsync(Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/customers", document);
        Assert.Contains("/api/customers/{id}", document);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Testing")]
    public async Task OutsideDevelopment_DoesNotExposeSwagger(string environment)
    {
        using var factory = Factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = CreateClient(factory);

        var response = await client.GetAsync("/swagger/v1/swagger.json", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }
}

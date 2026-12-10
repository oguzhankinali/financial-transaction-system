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
    }

    [Theory]
    [InlineData("/api/accounts/{id}/status", "patch")]
    [InlineData("/api/accounts/{id}/deposit", "post")]
    [InlineData("/api/accounts/{id}/withdraw", "post")]
    [InlineData("/api/transfers", "post")]
    public async Task Development_DocumentsConflictResponse_ForLockingEndpoints(string path, string method)
    {
        using var factory = Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = factory.CreateAnonymousClient();

        var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json", Ct));

        var responses = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method).GetProperty("responses");
        Assert.True(responses.TryGetProperty("409", out _));
    }

    [Fact]
    public async Task Development_RequiresToken_OnEveryOperationExceptLogin()
    {
        var paths = (await GetDocumentAsync()).RootElement.GetProperty("paths");

        var operations = paths.EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject()
                .Select(operation => (path.Name, Secured: operation.Value.TryGetProperty("security", out _))))
            .ToList();

        Assert.Equal(17, operations.Count);
        Assert.Equal(["/api/auth/login"], operations.Where(o => !o.Secured).Select(o => o.Name));
    }

    [Theory]
    [InlineData("/api/accounts/{id}/deposit")]
    [InlineData("/api/accounts/{id}/withdraw")]
    [InlineData("/api/transfers")]
    public async Task Development_MarksIdempotencyKeyAsRequired(string path)
    {
        var parameters = (await GetDocumentAsync()).RootElement
            .GetProperty("paths").GetProperty(path).GetProperty("post").GetProperty("parameters");

        var header = Assert.Single(parameters.EnumerateArray(), p => p.GetProperty("in").GetString() == "header");
        Assert.Equal("Idempotency-Key", header.GetProperty("name").GetString());
        Assert.True(header.GetProperty("required").GetBoolean());
    }

    [Fact]
    public async Task Development_NamesQueryParametersInCamelCase()
    {
        var parameters = (await GetDocumentAsync()).RootElement
            .GetProperty("paths").GetProperty("/api/accounts/{id}/transactions").GetProperty("get")
            .GetProperty("parameters");

        var names = parameters.EnumerateArray().Select(p => p.GetProperty("name").GetString()).ToList();
        Assert.Contains("minAmount", names);
        Assert.Contains("sortBy", names);
        Assert.Contains("pageSize", names);
    }

    [Theory]
    [InlineData("LoginResponse", "accessToken")]
    [InlineData("TransactionResponse", "failureCode")]
    [InlineData("AccountResponsePagedResult", "items")]
    public async Task Development_MarksResponsePropertiesAsRequired(string schemaName, string property)
    {
        var schema = (await GetDocumentAsync()).RootElement
            .GetProperty("components").GetProperty("schemas").GetProperty(schemaName);

        var required = schema.GetProperty("required").EnumerateArray().Select(name => name.GetString());
        Assert.Contains(property, required);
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

    private async Task<JsonDocument> GetDocumentAsync()
    {
        using var factory = Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = factory.CreateAnonymousClient();

        return JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json", Ct));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Customers;

public class CreateCustomerTests : IntegrationTestBase
{
    public CreateCustomerTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_ValidCustomer_Returns201WithLocation_AndStoresLowercaseEmail()
    {
        var response = await Client.PostAsJsonAsync("/api/customers", CustomerApi.Payload("  Ayse@Example.COM "), Ct);

        var body = await response.Content.ReadFromJsonAsync<CustomerBody>(Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/customers/{body!.Id}", response.Headers.Location!.AbsolutePath);
        Assert.Equal("ayse@example.com", body.Email);
        Assert.Equal(1, await Factory.CountRowsAsync("Customers"));
    }

    [Fact]
    public async Task Post_ResponseTimestamps_MatchTheStoredValuesReturnedByGet()
    {
        var created = await CustomerApi.CreateAsync(Client, "ayse@example.com");

        var stored = await Client.GetFromJsonAsync<CustomerBody>($"/api/customers/{created.Id}", Ct);

        Assert.Equal(created.CreatedAt, stored!.CreatedAt);
        Assert.Equal(created.UpdatedAt, stored.UpdatedAt);
    }

    [Fact]
    public async Task Post_InvalidCustomer_Returns400ProblemDetails_AndCreatesNothing()
    {
        var response = await Client.PostAsJsonAsync("/api/customers",
            new { firstName = "", lastName = "Yilmaz", email = "not-an-email" }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("ValidationFailed", problem.Code);
        Assert.Contains(problem.Errors!, e => e.Field == "firstName" && e.Code == "Required");
        Assert.Contains(problem.Errors!, e => e.Field == "email" && e.Code == "InvalidEmail");
        Assert.False(string.IsNullOrEmpty(problem.TraceId));
        Assert.Equal(0, await Factory.CountRowsAsync("Customers"));
    }

    [Fact]
    public async Task Post_MissingFields_Returns400WithRequiredErrors()
    {
        var response = await Client.PostAsJsonAsync("/api/customers", new { }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(3, problem.Errors!.Count(e => e.Code == "Required"));
    }

    [Fact]
    public async Task Post_MalformedJson_Returns400InTheSameFormat()
    {
        var content = new StringContent("{not json", Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/customers", content, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ValidationFailed", problem.Code);
        Assert.Equal(0, await Factory.CountRowsAsync("Customers"));
    }

    [Fact]
    public async Task Post_WrongJsonType_Returns400WithFieldName()
    {
        var response = await Client.PostAsJsonAsync("/api/customers",
            new { firstName = 123, lastName = "Yilmaz", email = "a@example.com" }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == "firstName" && e.Code == "InvalidValue");
    }

    [Fact]
    public async Task Post_DuplicateEmailIgnoringCase_Returns409DuplicateEmail()
    {
        await CustomerApi.CreateAsync(Client, "ayse@example.com");

        var response = await Client.PostAsJsonAsync("/api/customers", CustomerApi.Payload("AYSE@EXAMPLE.COM"), Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("DuplicateEmail", problem.Code);
        Assert.Equal(1, await Factory.CountRowsAsync("Customers"));
    }

    [Fact]
    public async Task Post_SameEmailConcurrently_CreatesExactlyOneCustomer()
    {
        const int requestCount = 8;

        var responses = await Task.WhenAll(Enumerable.Range(0, requestCount)
            .Select(_ => Client.PostAsJsonAsync("/api/customers", CustomerApi.Payload("race@example.com"), Ct)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(requestCount - 1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        foreach (var conflict in responses.Where(r => r.StatusCode == HttpStatusCode.Conflict))
        {
            Assert.Equal("DuplicateEmail", (await CustomerApi.ReadProblemAsync(conflict)).Code);
        }

        Assert.Equal(1, await Factory.CountRowsAsync("Customers"));
    }
}

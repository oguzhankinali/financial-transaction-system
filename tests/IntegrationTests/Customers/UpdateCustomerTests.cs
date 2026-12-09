using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Customers;

public class UpdateCustomerTests : IntegrationTestBase
{
    public UpdateCustomerTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Put_ValidChange_Returns200_AndUpdatesTimestamp()
    {
        var created = await CustomerApi.CreateAsync(Client, "ayse@example.com");

        var response = await Client.PutAsJsonAsync($"/api/customers/{created.Id}",
            CustomerApi.Payload("Fatma@Example.com", "Fatma", "Demir"), Ct);

        var updated = await response.Content.ReadFromJsonAsync<CustomerBody>(Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Fatma", updated!.FirstName);
        Assert.Equal("fatma@example.com", updated.Email);
        Assert.Equal(created.CreatedAt, updated.CreatedAt);
        Assert.True(updated.UpdatedAt > created.UpdatedAt);

        var stored = await Client.GetFromJsonAsync<CustomerBody>($"/api/customers/{created.Id}", Ct);
        Assert.Equal("Demir", stored!.LastName);
    }

    [Fact]
    public async Task Put_KeepingOwnEmail_Returns200()
    {
        var created = await CustomerApi.CreateAsync(Client, "ayse@example.com");

        var response = await Client.PutAsJsonAsync($"/api/customers/{created.Id}",
            CustomerApi.Payload("AYSE@example.com", "Ayse", "Kaya"), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Put_UnknownCustomer_Returns404()
    {
        var response = await Client.PutAsJsonAsync("/api/customers/999", CustomerApi.Payload(), Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CustomerNotFound", problem.Code);
    }

    [Fact]
    public async Task Put_EmailOfAnotherCustomer_Returns409_AndKeepsOriginalData()
    {
        await CustomerApi.CreateAsync(Client, "a@example.com");
        var second = await CustomerApi.CreateAsync(Client, "b@example.com");

        var response = await Client.PutAsJsonAsync($"/api/customers/{second.Id}", CustomerApi.Payload("a@example.com"), Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("DuplicateEmail", problem.Code);

        var stored = await Client.GetFromJsonAsync<CustomerBody>($"/api/customers/{second.Id}", Ct);
        Assert.Equal("b@example.com", stored!.Email);
    }

    [Fact]
    public async Task Put_InvalidBody_Returns400_AndKeepsOriginalData()
    {
        var created = await CustomerApi.CreateAsync(Client, "ayse@example.com");

        var response = await Client.PutAsJsonAsync($"/api/customers/{created.Id}",
            new { firstName = "", lastName = "", email = "bad" }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ValidationFailed", problem.Code);

        var stored = await Client.GetFromJsonAsync<CustomerBody>($"/api/customers/{created.Id}", Ct);
        Assert.Equal("Ayse", stored!.FirstName);
    }
}

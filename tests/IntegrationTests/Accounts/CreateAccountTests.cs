using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialTransactionSystem.IntegrationTests.Accounts;

public class CreateAccountTests : IntegrationTestBase
{
    private const string TakenNumber = "1111111111111111";
    private const string FreeNumber = "2222222222222222";

    public CreateAccountTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_ExistingCustomer_Returns201WithLocation_AndZeroBalance()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");

        var response = await Client.PostAsync($"/api/customers/{customer.Id}/accounts", null, Ct);

        var body = await response.Content.ReadFromJsonAsync<AccountBody>(Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/accounts/{body!.Id}", response.Headers.Location!.AbsolutePath);
        Assert.Equal(customer.Id, body.CustomerId);
        Assert.Matches("^[0-9]{16}$", body.AccountNumber);
        Assert.Equal(0m, body.Balance);
        Assert.True(body.IsActive);
    }

    [Fact]
    public async Task Post_TwiceForTheSameCustomer_CreatesTwoDistinctAccounts()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");

        var first = await AccountApi.CreateAsync(Client, customer.Id);
        var second = await AccountApi.CreateAsync(Client, customer.Id);

        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(first.AccountNumber, second.AccountNumber);
        Assert.Equal(2, await Factory.CountRowsAsync("Accounts"));
    }

    [Fact]
    public async Task Post_UnknownCustomer_Returns404CustomerNotFound()
    {
        var response = await Client.PostAsync("/api/customers/999/accounts", null, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CustomerNotFound", problem.Code);
        Assert.Equal(0, await Factory.CountRowsAsync("Accounts"));
    }

    [Fact]
    public async Task Post_NumberAlreadyTaken_RetriesWithANewNumber()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        using var client = CreateClientWithNumbers(TakenNumber, TakenNumber, TakenNumber, FreeNumber);
        await AccountApi.CreateAsync(client, customer.Id);

        var account = await AccountApi.CreateAsync(client, customer.Id);

        Assert.Equal(FreeNumber, account.AccountNumber);
        Assert.Equal(2, await Factory.CountRowsAsync("Accounts"));
    }

    [Fact]
    public async Task Post_NumberTakenOnEveryAttempt_Returns500_AndCreatesNothing()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        using var client = CreateClientWithNumbers(TakenNumber, TakenNumber, TakenNumber, TakenNumber);
        await AccountApi.CreateAsync(client, customer.Id);

        var response = await client.PostAsync($"/api/customers/{customer.Id}/accounts", null, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("Unexpected", problem.Code);
        Assert.Equal(1, await Factory.CountRowsAsync("Accounts"));
    }

    private HttpClient CreateClientWithNumbers(params string[] numbers)
    {
        var generator = new SequenceAccountNumberGenerator(numbers);
        var factory = Factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<IAccountNumberGenerator>(generator)));

        return factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }
}

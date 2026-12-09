using System.Net;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialTransactionSystem.IntegrationTests.Customers;

public class UnexpectedErrorTests : IntegrationTestBase
{
    public UnexpectedErrorTests(ApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task UnexpectedException_Returns500ProblemDetails_WithoutLeakingInternals(string environment)
    {
        using var factory = Factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureServices(services =>
            {
                services.AddScoped<ICustomerService, ThrowingCustomerService>();
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var response = await client.GetAsync("/api/customers/1", Ct);

        var raw = await response.Content.ReadAsStringAsync(Ct);
        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("Unexpected", problem.Code);
        Assert.False(string.IsNullOrEmpty(problem.TraceId));
        Assert.DoesNotContain(ThrowingCustomerService.SecretMessage, raw);
        Assert.DoesNotContain("InvalidOperationException", raw);
        Assert.DoesNotContain("   at ", raw);
        Assert.DoesNotContain("stackTrace", raw, StringComparison.OrdinalIgnoreCase);
    }
}

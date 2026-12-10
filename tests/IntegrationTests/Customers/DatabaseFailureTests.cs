using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace FinancialTransactionSystem.IntegrationTests.Customers;

public class DatabaseFailureTests : IntegrationTestBase
{
    private const string Constraint = "CK_Test_Customers_Rejected";

    public DatabaseFailureTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task DatabaseRejection_InProduction_Returns500_WithoutDatabaseDetails()
    {
        using var factory = Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = factory.CreateApiClient();
        var request = new { firstName = "Ayse", lastName = "Yilmaz", email = "ayse@example.com" };

        await Factory.ExecuteAsync($"""ALTER TABLE "Customers" ADD CONSTRAINT "{Constraint}" CHECK (FALSE)""");
        try
        {
            var response = await client.PostAsJsonAsync("/api/customers", request, Ct);

            var raw = await response.Content.ReadAsStringAsync(Ct);
            var problem = await CustomerApi.ReadProblemAsync(response);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("Unexpected", problem.Code);
            Assert.DoesNotContain(Constraint, raw);
            Assert.DoesNotContain("Customers", raw);
            Assert.DoesNotContain("INSERT", raw);
            Assert.DoesNotContain("Npgsql", raw);
            Assert.DoesNotContain("23514", raw);
            Assert.DoesNotContain("ayse@example.com", raw);
        }
        finally
        {
            await Factory.ExecuteAsync($"""ALTER TABLE "Customers" DROP CONSTRAINT "{Constraint}" """);
        }
    }
}

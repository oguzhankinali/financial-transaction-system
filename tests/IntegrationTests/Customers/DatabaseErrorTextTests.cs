using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Infrastructure.Persistence;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialTransactionSystem.IntegrationTests.Customers;

public class DatabaseErrorTextTests : IntegrationTestBase
{
    private const string SensitiveEmail = "private.person@example.com";

    public DatabaseErrorTextTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task UniqueViolation_ExceptionText_DoesNotContainRowValues()
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;
        dbContext.Customers.Add(Customer.Create("Private", "Person", SensitiveEmail, now));
        dbContext.Customers.Add(Customer.Create("Other", "Person", SensitiveEmail, now));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => dbContext.SaveChangesAsync(Ct));

        Assert.DoesNotContain(SensitiveEmail, exception.ToString());
        Assert.DoesNotContain("Private", exception.ToString());
    }
}

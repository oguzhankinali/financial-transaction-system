using FinancialTransactionSystem.Infrastructure.Persistence;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace FinancialTransactionSystem.IntegrationTests.Auth;

public class UserSeedingTests : IntegrationTestBase
{
    public UserSeedingTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Startup_CreatesBothUsers_AndARestartDoesNotChangeThem()
    {
        using var first = Factory.WithWebHostBuilder(_ => { });
        var seeded = await ReadHashesAsync(first);

        using var second = Factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Seed:OperatorPassword", "a-different-password"));
        var afterRestart = await ReadHashesAsync(second);

        Assert.Equal(["operator", "viewer"], seeded.Keys.Order());
        Assert.DoesNotContain(TestSecrets.OperatorPassword, seeded.Values);
        Assert.Equal(seeded, afterRestart);
    }

    [Fact]
    public async Task Database_RejectsAnUnknownRole()
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(() => dbContext.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"Users\" (\"UserName\", \"PasswordHash\", \"Role\") VALUES ('x', 'y', 'Admin')", Ct));

        Assert.Equal("CK_Users_Role", exception.ConstraintName);
    }

    private static async Task<Dictionary<string, string>> ReadHashesAsync(WebApplicationFactory<Program> host)
    {
        using var scope = host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Users.AsNoTracking().ToDictionaryAsync(u => u.UserName, u => u.PasswordHash, Ct);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace FinancialTransactionSystem.Infrastructure.Persistence;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = new NpgsqlConnectionStringBuilder
        {
            Host = Read("POSTGRES_HOST", "localhost"),
            Port = int.Parse(Read("POSTGRES_PORT", "5432")),
            Database = Read("POSTGRES_DB"),
            Username = Read("POSTGRES_USER"),
            Password = Read("POSTGRES_PASSWORD")
        }.ConnectionString;

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AppDbContext(options);
    }

    private static string Read(string name, string? fallback = null)
    {
        return Environment.GetEnvironmentVariable(name)
            ?? fallback
            ?? throw new InvalidOperationException($"Environment variable {name} is not set.");
    }
}

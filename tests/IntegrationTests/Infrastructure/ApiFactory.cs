using FinancialTransactionSystem.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.7").Build();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.MigrateAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        await ExecuteAsync(
            "TRUNCATE TABLE \"Transactions\", \"Accounts\", \"Customers\", \"Users\" RESTART IDENTITY CASCADE");
    }

    public async Task<long> CountRowsAsync(string tableName)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT COUNT(*) FROM \"{tableName}\"", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task<string?> GetTransactionStatusAsync(string referenceNo)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT \"Status\" || ':' || COALESCE(\"FailureCode\", '') FROM \"Transactions\" WHERE \"ReferenceNo\" = @referenceNo",
            connection);
        command.Parameters.AddWithValue("referenceNo", referenceNo);
        return (string?)await command.ExecuteScalarAsync();
    }

    public async Task<NpgsqlConnection> LockAccountRowAsync(long accountId)
    {
        var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await connection.BeginTransactionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT 1 FROM \"Accounts\" WHERE \"Id\" = @id FOR UPDATE", connection);
        command.Parameters.AddWithValue("id", accountId);
        await command.ExecuteNonQueryAsync();
        return connection;
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _container.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _container.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", TestSecrets.SigningKey);
        builder.UseSetting("Seed:OperatorPassword", TestSecrets.OperatorPassword);
        builder.UseSetting("Seed:ViewerPassword", TestSecrets.ViewerPassword);
    }
}

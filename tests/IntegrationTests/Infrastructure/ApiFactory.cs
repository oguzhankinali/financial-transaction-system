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

    public string ConnectionString => _container.GetConnectionString();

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
        try
        {
            await connection.OpenAsync();
            await connection.BeginTransactionAsync();
            await using var command = new NpgsqlCommand(
                "SELECT 1 FROM \"Accounts\" WHERE \"Id\" = @id FOR UPDATE", connection);
            command.Parameters.AddWithValue("id", accountId);
            await command.ExecuteNonQueryAsync();
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task<bool> TryLockAccountRowWithoutWaitingAsync(long accountId)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT 1 FROM \"Accounts\" WHERE \"Id\" = @id FOR UPDATE NOWAIT", connection);
        command.Parameters.AddWithValue("id", accountId);

        try
        {
            await command.ExecuteNonQueryAsync();
            return true;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.LockNotAvailable)
        {
            return false;
        }
    }

    public async Task<int[]> WaitForAccountLockWaitersAsync(int expectedCount, DateTime? deadline = null)
    {
        const string sql = """
            SELECT pid FROM pg_stat_activity
            WHERE datname = current_database()
              AND pid <> pg_backend_pid()
              AND wait_event_type = 'Lock'
              AND query LIKE '%FROM "Accounts"%FOR UPDATE%'
            ORDER BY pid
            """;

        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        var waitUntil = deadline ?? DateTime.UtcNow.AddSeconds(2);
        var waiters = Array.Empty<int>();

        while (DateTime.UtcNow < waitUntil)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            var pids = new List<int>();
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    pids.Add(reader.GetInt32(0));
                }
            }

            waiters = pids.ToArray();
            if (waiters.Length == expectedCount)
            {
                return waiters;
            }

            await Task.Delay(20);
        }

        throw new TimeoutException(
            $"Expected {expectedCount} requests waiting for an account lock, found {waiters.Length}.");
    }

    public async Task<long> CountTransactionsAsync(string type, string status)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT COUNT(*) FROM \"Transactions\" WHERE \"Type\" = @type AND \"Status\" = @status", connection);
        command.Parameters.AddWithValue("type", type);
        command.Parameters.AddWithValue("status", status);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task<int[]> GetBlockingPidsAsync(int pid)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT pg_blocking_pids(@pid)", connection);
        command.Parameters.AddWithValue("pid", pid);
        return (int[])(await command.ExecuteScalarAsync())!;
    }

    public async Task<decimal> GetLedgerBalanceAsync(long accountId)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT COALESCE(SUM(CASE WHEN "TargetAccountId" = @id THEN "Amount" ELSE -"Amount" END), 0)
            FROM "Transactions"
            WHERE "Status" = 'Succeeded' AND (@id = "SourceAccountId" OR @id = "TargetAccountId")
            """,
            connection);
        command.Parameters.AddWithValue("id", accountId);
        return (decimal)(await command.ExecuteScalarAsync())!;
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

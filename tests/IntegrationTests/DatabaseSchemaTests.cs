using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Npgsql;

namespace FinancialTransactionSystem.IntegrationTests;

public class DatabaseSchemaTests : IntegrationTestBase
{
    private const string ScriptDatabase = "schema_script_check";

    private const string DescribeSchema = """
        SELECT 'column ' || concat_ws(' ', table_name, column_name, data_type, character_maximum_length,
            numeric_precision, numeric_scale, is_nullable, is_identity)
        FROM information_schema.columns WHERE table_schema = 'public'
        UNION ALL
        SELECT 'constraint ' || conrelid::regclass || ' ' || conname || ' ' || pg_get_constraintdef(oid)
        FROM pg_constraint WHERE connamespace = 'public'::regnamespace
        UNION ALL
        SELECT 'index ' || indexdef FROM pg_indexes WHERE schemaname = 'public'
        UNION ALL
        SELECT 'migration ' || "MigrationId" FROM "__EFMigrationsHistory"
        ORDER BY 1
        """;

    public DatabaseSchemaTests(ApiFactory factory) : base(factory)
    {
    }

    // Regenerate database/schema.sql after adding a migration, otherwise this fails.
    [Fact]
    public async Task SchemaScript_BuildsTheSameSchemaAsTheMigrations()
    {
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "schema.sql"), Ct);
        var scriptDatabase = new NpgsqlConnectionStringBuilder(Factory.ConnectionString)
        {
            Database = ScriptDatabase,
            Pooling = false
        }.ConnectionString;

        await Factory.ExecuteAsync($"CREATE DATABASE {ScriptDatabase}");
        try
        {
            await using (var connection = new NpgsqlConnection(scriptDatabase))
            {
                await connection.OpenAsync(Ct);
                await using var command = new NpgsqlCommand(script, connection);
                await command.ExecuteNonQueryAsync(Ct);
            }

            var expected = await DescribeAsync(Factory.ConnectionString);
            Assert.NotEmpty(expected);
            Assert.Equal(expected, await DescribeAsync(scriptDatabase));
        }
        finally
        {
            await Factory.ExecuteAsync($"DROP DATABASE {ScriptDatabase} WITH (FORCE)");
        }
    }

    private static async Task<List<string>> DescribeAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(DescribeSchema, connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);

        var lines = new List<string>();
        while (await reader.ReadAsync(Ct))
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
    }
}

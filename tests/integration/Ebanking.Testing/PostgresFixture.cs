using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Ebanking.Testing;

public sealed class PostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private Exception? _startupError;

    public bool IsAvailable => _container is not null && _startupError is null;
    public string? UnavailableReason => _startupError?.Message;

    public async Task InitializeAsync()
    {
        try
        {
            // Prefer a locally cached image when registry access is flaky.
            var image = Environment.GetEnvironmentVariable("EBANKING_TEST_PG_IMAGE");
            if (string.IsNullOrWhiteSpace(image))
                image = "postgres:14-alpine";

            _container = new PostgreSqlBuilder()
                .WithImage(image)
                .WithUsername("ebanking")
                .WithPassword("ebanking")
                .WithDatabase("ebanking")
                .Build();
            await _container.StartAsync();
        }
        catch (Exception ex)
        {
            _startupError = ex;
            _container = null;
        }
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
            await _container.DisposeAsync();
    }

    public async Task<string> CreateDatabaseAsync(string databaseName)
    {
        if (_container is null)
            throw new InvalidOperationException(_startupError?.Message ?? "PostgreSQL container is not available.");

        var admin = _container.GetConnectionString();
        await using (var conn = new NpgsqlConnection(admin))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", conn);
            await cmd.ExecuteNonQueryAsync();
        }

        var builder = new NpgsqlConnectionStringBuilder(admin) { Database = databaseName };
        return builder.ConnectionString;
    }
}

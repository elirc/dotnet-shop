using Microsoft.EntityFrameworkCore;
using Npgsql;
using NetShopifyLite.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace NetShopifyLite.IntegrationTests;

[CollectionDefinition("Postgres")]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture> { }

public sealed class PostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private string _server = "";
    private readonly string _database = "netshop_test_" + Guid.NewGuid().ToString("N");
    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        _server = Environment.GetEnvironmentVariable("NETSHOP_TEST_SERVER") ?? "";
        if (_server.Length == 0)
        {
            _container = new PostgreSqlBuilder().WithImage("postgres:16-alpine").WithDatabase("postgres")
                .WithUsername("netshop").WithPassword("netshop").Build();
            await _container.StartAsync();
            _server = _container.GetConnectionString();
        }
        var builder = new NpgsqlConnectionStringBuilder(_server);
        if (builder.Host is not ("localhost" or "127.0.0.1") || builder.Database != "postgres")
            throw new InvalidOperationException("Tests require an explicitly supplied loopback postgres server; each run creates its own database.");
        await using (var admin = new NpgsqlConnection(_server))
        {
            await admin.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE {_database}", admin);
            await command.ExecuteNonQueryAsync();
        }
        builder.Database = _database;
        ConnectionString = builder.ConnectionString;
        await using var db = CreateContext();
        await db.Database.EnsureCreatedAsync();
    }

    public AppDbContext CreateContext() => new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        try
        {
            if (ConnectionString.Length > 0)
            {
                await using var admin = new NpgsqlConnection(_server);
                await admin.OpenAsync();
                await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS {_database} WITH (FORCE)", admin);
                await command.ExecuteNonQueryAsync();
            }
        }
        finally { if (_container is not null) await _container.DisposeAsync(); }
    }
}

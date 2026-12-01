using Microsoft.EntityFrameworkCore;
using Npgsql;
using RustAdminPanel.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace RustAdminPanel.Application.Tests.Support;

public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18").Build();
    public Task InitializeAsync() => _container.StartAsync();
    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
    
    public async Task<TestDatabase> CreateDatabaseAsync()
    {
        NpgsqlConnectionStringBuilder builder = new(_container.GetConnectionString()) { Database = $"test_{Guid.NewGuid():N}" };
        TestDatabase database = new(builder.ConnectionString);
        await using AppDbContext db = database.CreateContext();
        await db.Database.EnsureCreatedAsync();
        return database;
    }
}

public class TestDatabase(string connectionString)
{
    public AppDbContext CreateContext() => new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);
}

[CollectionDefinition("Postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture>;

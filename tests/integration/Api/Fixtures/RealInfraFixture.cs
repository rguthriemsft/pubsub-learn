using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using StackExchange.Redis;
using Testcontainers.MsSql;
using Testcontainers.Redis;

namespace PortalJobSystem.Api.IntegrationTests.Fixtures;

/// <summary>
/// Manages real Redis and SQL Server containers plus a <see cref="Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory{TEntryPoint}"/>
/// for API integration tests. Starts both containers in parallel, initializes the SQL schema,
/// and configures the API to use the containerized connection strings.
/// </summary>
public sealed class RealInfraFixture : IAsyncLifetime
{
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();
    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private WebApplicationFactory<Program> _factory = null!;
    private IConnectionMultiplexer _multiplexer = null!;

    public HttpClient CreateClient() => _factory.CreateClient();

    public IConnectionMultiplexer GetRedisMultiplexer() => _multiplexer;

    public string GetSqlConnectionString()
    {
        var builder = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "portaldb"
        };
        return builder.ConnectionString;
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_redis.StartAsync(), _sql.StartAsync());
        await InitializeDatabaseAsync();

        _multiplexer = await ConnectionMultiplexer.ConnectAsync(_redis.GetConnectionString());

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
                builder.UseSetting("ConnectionStrings:SqlDatabase", GetSqlConnectionString());
            });
    }

    public async Task DisposeAsync()
    {
        _factory?.Dispose();
        _multiplexer?.Dispose();
        await _redis.DisposeAsync();
        await _sql.DisposeAsync();
    }

    private async Task InitializeDatabaseAsync()
    {
        var sqlScript = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "SqlScripts", "init-jobs-table.sql"));

        var batches = Regex.Split(sqlScript, @"^\s*GO\s*$",
            RegexOptions.Multiline | RegexOptions.IgnoreCase);

        await using var connection = new SqlConnection(_sql.GetConnectionString());
        await connection.OpenAsync();

        foreach (var batch in batches)
        {
            var trimmed = batch.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;

            await using var command = new SqlCommand(trimmed, connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}

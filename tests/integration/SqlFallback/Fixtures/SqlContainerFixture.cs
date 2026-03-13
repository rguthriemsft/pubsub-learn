using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace PortalJobSystem.SqlFallback.IntegrationTests.Fixtures;

/// <summary>
/// Manages a Testcontainers SQL Server instance for SQL fallback integration tests.
/// Starts the container, creates the portaldb database, and runs the schema init script
/// from <c>infra/sql/init-jobs-table.sql</c>. Implements <see cref="IAsyncLifetime"/>
/// for xUnit fixture lifecycle.
/// </summary>
public sealed class SqlContainerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string GetConnectionString()
    {
        var builder = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = "portaldb"
        };
        return builder.ConnectionString;
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await InitializeDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    private async Task InitializeDatabaseAsync()
    {
        var sqlScript = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "SqlScripts", "init-jobs-table.sql"));

        var batches = Regex.Split(sqlScript, @"^\s*GO\s*$",
            RegexOptions.Multiline | RegexOptions.IgnoreCase);

        await using var connection = new SqlConnection(_container.GetConnectionString());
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

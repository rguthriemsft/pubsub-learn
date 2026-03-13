extern alias Workers;

using System.Text.RegularExpressions;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Polly;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Extensions;
using StackExchange.Redis;
using Testcontainers.MsSql;
using Testcontainers.Redis;
using Workers::PortalJobSystem.Workers.Functions;
using Workers::PortalJobSystem.Workers.Handlers;
using Workers::PortalJobSystem.Workers.Pipeline;
using Workers::PortalJobSystem.Workers.Services;

namespace PortalJobSystem.Pipeline.IntegrationTests.Fixtures;

/// <summary>
/// Shared test infrastructure for full-pipeline E2E tests (spec §4.5, tasks T059–T063).
/// Spins up Redis and SQL Server containers, configures the API via <see cref="WebApplicationFactory{TEntryPoint}"/>,
/// and provides Worker pipeline construction for direct invocation.
/// Uses Testcontainers fallback per research decision R4 — the Aspire AppHost starts
/// Vite/Azurite/Azure Functions which is too heavyweight for isolated pipeline tests.
/// </summary>
public sealed class PipelineTestFixture : IAsyncLifetime
{
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();
    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private WebApplicationFactory<Program> _factory = null!;
    private IConnectionMultiplexer _redisMultiplexer = null!;
    private ServiceProvider _workerServiceProvider = null!;
    private IServiceScope _workerScope = null!;

    /// <summary>Creates an <see cref="HttpClient"/> routed to the in-process API.</summary>
    public HttpClient CreateApiClient() => _factory.CreateClient();

    /// <summary>Returns a Redis <see cref="IDatabase"/> for direct hash inspection.</summary>
    public IDatabase GetRedisDatabase() => _redisMultiplexer.GetDatabase();

    /// <summary>Returns the SQL connection string targeting the portaldb database.</summary>
    public string GetSqlConnectionString()
    {
        var builder = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "portaldb"
        };
        return builder.ConnectionString;
    }

    /// <summary>
    /// Creates a Worker pipeline (<see cref="FileOperationFunction"/>) that shares Redis/SQL
    /// infrastructure with the API. Published events are captured in <paramref name="capturedEvents"/>.
    /// </summary>
    public FileOperationFunction CreateWorkerPipeline(List<EventGridEvent> capturedEvents)
    {
        var jobsService = _workerScope.ServiceProvider.GetRequiredService<IJobsService>();

        var publisher = Substitute.For<IEventGridPublisher>();
        publisher
            .SendEventAsync(Arg.Do<EventGridEvent>(e => capturedEvents.Add(e)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var validator = new EventValidator();
        var guard = new IdempotencyGuard(jobsService, NullLogger<IdempotencyGuard>.Instance);
        var moveHandler = new MoveFileHandler(NullLogger<MoveFileHandler>.Instance);
        var createHandler = new CreateFileHandler(NullLogger<CreateFileHandler>.Instance);
        var uploadHandler = new UploadFileHandler(NullLogger<UploadFileHandler>.Instance);
        var deleteHandler = new DeleteFileHandler(NullLogger<DeleteFileHandler>.Instance);
        var dispatcher = new OperationDispatcher([moveHandler, createHandler, uploadHandler, deleteHandler]);

        return new FileOperationFunction(
            validator, guard, dispatcher, jobsService,
            publisher, ResiliencePipeline.Empty,
            NullLogger<FileOperationFunction>.Instance);
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_redis.StartAsync(), _sql.StartAsync());
        await InitializeDatabaseAsync();

        _redisMultiplexer = await ConnectionMultiplexer.ConnectAsync(_redis.GetConnectionString());

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
                builder.UseSetting("ConnectionStrings:SqlDatabase", GetSqlConnectionString());
            });

        var workerConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Redis"] = _redis.GetConnectionString(),
                ["ConnectionStrings:SqlDatabase"] = GetSqlConnectionString(),
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJobsService(workerConfig);
        _workerServiceProvider = services.BuildServiceProvider();
        _workerScope = _workerServiceProvider.CreateScope();
    }

    public async Task DisposeAsync()
    {
        _workerScope?.Dispose();
        _workerServiceProvider?.Dispose();
        _factory?.Dispose();
        _redisMultiplexer?.Dispose();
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

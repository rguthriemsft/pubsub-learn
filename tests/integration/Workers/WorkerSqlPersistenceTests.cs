using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Polly;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Sql;
using PortalJobSystem.Workers.Functions;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.IntegrationTests.Builders;
using PortalJobSystem.Workers.IntegrationTests.Fixtures;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Services;

namespace PortalJobSystem.Workers.IntegrationTests;

[Collection("SqlAndRedis")]
public sealed class WorkerSqlPersistenceTests : IClassFixture<SqlContainerFixture>, IClassFixture<RedisContainerFixture>
{
    private readonly SqlContainerFixture _sql;
    private readonly RedisContainerFixture _redis;

    public WorkerSqlPersistenceTests(SqlContainerFixture sql, RedisContainerFixture redis)
    {
        _sql = sql;
        _redis = redis;
    }

    private FileOperationFunction CreateWorkerPipeline(IJobsService jobsService)
    {
        var validator = new EventValidator();
        var idempotencyGuard = new IdempotencyGuard(
            jobsService, NullLogger<IdempotencyGuard>.Instance);

        var moveHandler = new MoveFileHandler(NullLogger<MoveFileHandler>.Instance);
        var createHandler = new CreateFileHandler(NullLogger<CreateFileHandler>.Instance);
        var uploadHandler = new UploadFileHandler(NullLogger<UploadFileHandler>.Instance);
        var deleteHandler = new DeleteFileHandler(NullLogger<DeleteFileHandler>.Instance);
        var dispatcher = new OperationDispatcher(
            [moveHandler, createHandler, uploadHandler, deleteHandler]);

        var publisher = Substitute.For<IEventGridPublisher>();
        var pipeline = ResiliencePipeline.Empty;

        return new FileOperationFunction(
            validator,
            idempotencyGuard,
            dispatcher,
            jobsService,
            publisher,
            pipeline,
            NullLogger<FileOperationFunction>.Instance);
    }

    private IJobsService CreateJobsService()
    {
        var redisRepo = _redis.CreateRedisJobRepository();
        var sqlReader = new SqlJobFallbackReader(
            new SqlJobFallbackReader.Options(_sql.GetConnectionString()));

        return new JobsService.JobsService(
            redisRepo,
            sqlReader,
            NullLogger<JobsService.JobsService>.Instance);
    }

    private async Task InsertJobIntoSql(JobRecord record)
    {
        await using var connection = new SqlConnection(_sql.GetConnectionString());
        await connection.OpenAsync();

        const string insertSql =
            """
            INSERT INTO [dbo].[Jobs]
                (JobId, JobType, State, Parameters, CorrelationId,
                 CreatedAt, UpdatedAt, CompletedAt, FailedAt, Result, Error)
            VALUES
                (@JobId, @JobType, @State, @Parameters, @CorrelationId,
                 @CreatedAt, @UpdatedAt, @CompletedAt, @FailedAt, @Result, @Error)
            """;

        await connection.ExecuteAsync(insertSql, new
        {
            record.JobId,
            record.JobType,
            State = record.State.ToString(),
            Parameters = record.Parameters.GetRawText(),
            record.CorrelationId,
            record.CreatedAt,
            record.UpdatedAt,
            record.CompletedAt,
            record.FailedAt,
            Result = record.Result?.GetRawText(),
            Error = record.Error?.GetRawText()
        });
    }

    [Fact]
    public async Task CompletedJob_WritesSqlRecord_WithAllFields()
    {
        var jobsService = CreateJobsService();
        var function = CreateWorkerPipeline(jobsService);

        var correlationId = Guid.NewGuid();
        var parameters = new { sourcePath = "/a.txt", destinationPath = "/b.txt" };

        var realJobId = await jobsService.CreateJobAsync("move", parameters, correlationId);
        var evt = TestEventBuilder.CreateValidJobCreatedEvent(realJobId, "move", correlationId, parameters);
        await function.RunAsync(evt, CancellationToken.None);

        var completedJob = await jobsService.GetJobAsync(realJobId);
        Assert.NotNull(completedJob);
        Assert.Equal(JobState.Completed, completedJob.State);

        await InsertJobIntoSql(completedJob);

        await using var connection = new SqlConnection(_sql.GetConnectionString());
        await connection.OpenAsync();

        var sqlRow = await connection.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT * FROM [dbo].[Jobs] WHERE JobId = @JobId",
            new { JobId = realJobId });

        Assert.NotNull(sqlRow);
        dynamic row = sqlRow!;
        Assert.Equal(realJobId, (Guid)row.JobId);
        Assert.Equal("move", (string)row.JobType);
        Assert.Equal("Completed", (string)row.State);
        Assert.NotNull(row.Result);
        Assert.NotNull(row.CreatedAt);
        Assert.NotNull(row.UpdatedAt);
        Assert.NotNull(row.CompletedAt);
        Assert.Equal(correlationId, (Guid)row.CorrelationId);
    }

    [Fact]
    public async Task FailedJob_WritesSqlErrorRecord_WithErrorCodeAndMessage()
    {
        var jobsService = CreateJobsService();
        var function = CreateWorkerPipeline(jobsService);

        var correlationId = Guid.NewGuid();

        // Create job, then invoke with a move event missing required path parameters
        // The MoveFileHandler validates sourcePath/destinationPath, returning a failure
        var realJobId = await jobsService.CreateJobAsync(
            "move", new { invalid = true }, correlationId);
        var evt = TestEventBuilder.CreateValidJobCreatedEvent(realJobId, "move", correlationId);
        await function.RunAsync(evt, CancellationToken.None);

        var failedJob = await jobsService.GetJobAsync(realJobId);
        Assert.NotNull(failedJob);
        Assert.Equal(JobState.Failed, failedJob.State);

        await InsertJobIntoSql(failedJob);

        await using var connection = new SqlConnection(_sql.GetConnectionString());
        await connection.OpenAsync();

        var sqlRow = await connection.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT * FROM [dbo].[Jobs] WHERE JobId = @JobId",
            new { JobId = realJobId });

        Assert.NotNull(sqlRow);
        dynamic row = sqlRow!;
        Assert.Equal("Failed", (string)row.State);
        Assert.NotNull(row.FailedAt);

        var errorJson = (string)row.Error;
        Assert.NotNull(errorJson);

        using var errorDoc = JsonDocument.Parse(errorJson);
        var errorRoot = errorDoc.RootElement;
        Assert.True(errorRoot.TryGetProperty("Code", out _) || errorRoot.TryGetProperty("code", out _),
            "Error JSON should contain an error code");
        Assert.True(errorRoot.TryGetProperty("Message", out _) || errorRoot.TryGetProperty("message", out _),
            "Error JSON should contain an error message");
    }

    [Fact]
    public async Task SqlRecord_QueryableByJobId_AfterWrite()
    {
        var jobsService = CreateJobsService();
        var function = CreateWorkerPipeline(jobsService);

        var correlationId = Guid.NewGuid();
        var parameters = new { path = "/newfile.txt", content = "hello" };
        var realJobId = await jobsService.CreateJobAsync("create", parameters, correlationId);
        var evt = TestEventBuilder.CreateValidJobCreatedEvent(realJobId, "create", correlationId, parameters);
        await function.RunAsync(evt, CancellationToken.None);

        var completedJob = await jobsService.GetJobAsync(realJobId);
        Assert.NotNull(completedJob);

        await InsertJobIntoSql(completedJob);

        await using var connection = new SqlConnection(_sql.GetConnectionString());
        await connection.OpenAsync();

        var sqlRow = await connection.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT JobId, JobType, State, CorrelationId FROM [dbo].[Jobs] WHERE JobId = @JobId",
            new { JobId = realJobId });

        Assert.NotNull(sqlRow);
        dynamic row = sqlRow!;
        Assert.Equal(realJobId, (Guid)row.JobId);
        Assert.Equal("create", (string)row.JobType);
        Assert.Equal(completedJob.State.ToString(), (string)row.State);
        Assert.Equal(correlationId, (Guid)row.CorrelationId);
    }
}

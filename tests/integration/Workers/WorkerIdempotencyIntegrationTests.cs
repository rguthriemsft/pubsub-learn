using Azure.Messaging.EventGrid;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Polly;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Sql;
using PortalJobSystem.Workers.Functions;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.IntegrationTests.Fixtures;
using PortalJobSystem.Workers.Models;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Services;
using JobsServiceImpl = PortalJobSystem.JobsService.JobsService;

namespace PortalJobSystem.Workers.IntegrationTests;

/// <summary>
/// Integration tests validating idempotent event handling with real Redis state
/// (spec §4.1, Constitution §4.5, tasks T024–T026).
/// </summary>
public sealed class WorkerIdempotencyIntegrationTests :
    IClassFixture<RedisContainerFixture>,
    IClassFixture<SqlContainerFixture>
{
    private readonly IJobsService _jobsService;
    private readonly FileOperationFunction _function;
    private readonly List<EventGridEvent> _publishedEvents = [];
    private readonly string _sqlConnectionString;

    public WorkerIdempotencyIntegrationTests(
        RedisContainerFixture redisFixture,
        SqlContainerFixture sqlFixture)
    {
        var redis = redisFixture.CreateRedisJobRepository();
        _sqlConnectionString = sqlFixture.GetConnectionString();
        var sql = new SqlJobFallbackReader(
            new SqlJobFallbackReader.Options(_sqlConnectionString));
        _jobsService = new JobsServiceImpl(redis, sql, NullLogger<JobsServiceImpl>.Instance);

        var publisher = Substitute.For<IEventGridPublisher>();
        publisher
            .SendEventAsync(Arg.Do<EventGridEvent>(e => _publishedEvents.Add(e)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var validator = new EventValidator();
        var guard = new IdempotencyGuard(_jobsService, NullLogger<IdempotencyGuard>.Instance);
        var handler = new MoveFileHandler(NullLogger<MoveFileHandler>.Instance);
        var dispatcher = new OperationDispatcher([handler]);

        _function = new FileOperationFunction(
            validator, guard, dispatcher, _jobsService,
            publisher, ResiliencePipeline.Empty,
            NullLogger<FileOperationFunction>.Instance);
    }

    private static EventGridEvent CreateMoveEvent(Guid jobId, Guid correlationId) =>
        new($"/jobs/{jobId}",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(new
            {
                jobId,
                jobType = "move",
                correlationId,
                parameters = new
                {
                    sourcePath = "/docs/report.txt",
                    destinationPath = "/archive/report.txt"
                }
            }));

    [Fact]
    public async Task DuplicateEvent_IdempotencyGuardPreventsReprocessing_RedisStateUnchanged()
    {
        var correlationId = Guid.NewGuid();
        var parameters = new { sourcePath = "/docs/report.txt", destinationPath = "/archive/report.txt" };
        var jobId = await _jobsService.CreateJobAsync("move", parameters, correlationId);

        var evt = CreateMoveEvent(jobId, correlationId);

        // First invocation: processes to completion
        await _function.RunAsync(evt, CancellationToken.None);

        var jobAfterFirst = await _jobsService.GetJobAsync(jobId);
        Assert.NotNull(jobAfterFirst);
        Assert.Equal(JobState.Completed, jobAfterFirst.State);
        var updatedAtAfterFirst = jobAfterFirst.UpdatedAt;

        // Second invocation: idempotency guard blocks reprocessing
        await _function.RunAsync(evt, CancellationToken.None);

        var jobAfterSecond = await _jobsService.GetJobAsync(jobId);
        Assert.NotNull(jobAfterSecond);
        Assert.Equal(JobState.Completed, jobAfterSecond.State);
        Assert.Equal(updatedAtAfterFirst, jobAfterSecond.UpdatedAt);

        var completedCount = _publishedEvents
            .Count(e => e.EventType == EventTypes.JobCompleted);
        Assert.Equal(1, completedCount);
    }

    [Fact]
    public async Task DuplicateEvent_SqlRecordNotDuplicated()
    {
        var correlationId = Guid.NewGuid();
        var parameters = new { sourcePath = "/docs/report.txt", destinationPath = "/archive/report.txt" };
        var jobId = await _jobsService.CreateJobAsync("move", parameters, correlationId);

        var evt = CreateMoveEvent(jobId, correlationId);

        await _function.RunAsync(evt, CancellationToken.None);
        await _function.RunAsync(evt, CancellationToken.None);

        // SQL persistence is write-through from Redis; verify no duplicate rows
        await using var conn = new SqlConnection(_sqlConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "SELECT COUNT(*) FROM Jobs WHERE JobId = @JobId", conn);
        cmd.Parameters.AddWithValue("@JobId", jobId);
        var count = (int)(await cmd.ExecuteScalarAsync())!;

        Assert.True(count <= 1, $"Expected at most 1 SQL record for job {jobId}, found {count}");
    }
}

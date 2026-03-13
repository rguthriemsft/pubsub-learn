using Azure.Messaging.EventGrid;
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
using StackExchange.Redis;
using JobsServiceImpl = PortalJobSystem.JobsService.JobsService;

namespace PortalJobSystem.Workers.IntegrationTests;

/// <summary>
/// Integration tests validating Worker pipeline components correctly update job state
/// in Redis through the full processing lifecycle (spec §4.1, tasks T020–T023).
/// Uses direct class instantiation per research decision R2.
/// </summary>
public sealed class WorkerRedisIntegrationTests :
    IClassFixture<RedisContainerFixture>,
    IClassFixture<SqlContainerFixture>
{
    private readonly IJobsService _jobsService;
    private readonly FileOperationFunction _function;
    private readonly List<EventGridEvent> _publishedEvents = [];
    private readonly IDatabase _redisDb;

    public WorkerRedisIntegrationTests(
        RedisContainerFixture redisFixture,
        SqlContainerFixture sqlFixture)
    {
        var redis = redisFixture.CreateRedisJobRepository();
        var sql = new SqlJobFallbackReader(
            new SqlJobFallbackReader.Options(sqlFixture.GetConnectionString()));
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

        _redisDb = redisFixture.GetConnectionMultiplexer().GetDatabase();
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
    public async Task Worker_ValidJobCreatedEvent_TransitionsRedisState_SubmittedToProcessingToCompleted()
    {
        var correlationId = Guid.NewGuid();
        var parameters = new { sourcePath = "/docs/report.txt", destinationPath = "/archive/report.txt" };
        var jobId = await _jobsService.CreateJobAsync("move", parameters, correlationId);

        var evt = CreateMoveEvent(jobId, correlationId);
        await _function.RunAsync(evt, CancellationToken.None);

        var job = await _jobsService.GetJobAsync(jobId);
        Assert.NotNull(job);
        Assert.Equal(JobState.Completed, job.State);
        Assert.NotNull(job.CompletedAt);
    }

    [Fact]
    public async Task Worker_FailedOperation_TransitionsRedisState_ToFailed()
    {
        var correlationId = Guid.NewGuid();
        var jobId = await _jobsService.CreateJobAsync("move", new { }, correlationId);

        // Empty parameters → MoveFileHandler validation rejects (missing sourcePath)
        var evt = TestEventBuilder.CreateValidJobCreatedEvent(jobId, "move", correlationId);
        await _function.RunAsync(evt, CancellationToken.None);

        var job = await _jobsService.GetJobAsync(jobId);
        Assert.NotNull(job);
        Assert.Equal(JobState.Failed, job.State);
        Assert.NotNull(job.FailedAt);
        Assert.NotNull(job.Error);
    }

    [Fact]
    public async Task Worker_ExpiredJob_NotInRedis_AcknowledgesWithoutProcessing()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        // No pre-seeding — simulates TTL expiry
        var evt = CreateMoveEvent(jobId, correlationId);
        await _function.RunAsync(evt, CancellationToken.None);

        var exists = await _redisDb.KeyExistsAsync($"job:{jobId}");
        Assert.False(exists);
    }
}

using System.Diagnostics;
using System.Text.Json;
using Azure.Messaging.EventGrid;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Polly;
using Polly.Retry;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Sql;
using PortalJobSystem.Workers.Functions;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.IntegrationTests.Fixtures;
using PortalJobSystem.Workers.Models;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Services;
using StackExchange.Redis;
using JobsServiceImpl = PortalJobSystem.JobsService.JobsService;

namespace PortalJobSystem.Workers.IntegrationTests;

/// <summary>
/// Integration tests validating Worker error recovery when infrastructure becomes
/// unavailable during processing (spec §4.4, system spec §7.2, tasks T056–T058).
/// Uses IJobsService decorators to simulate mid-operation infrastructure failures
/// while keeping real Redis for job seeding and state verification.
/// </summary>
public sealed class WorkerErrorRecoveryTests :
    IClassFixture<RedisContainerFixture>,
    IClassFixture<SqlContainerFixture>
{
    private readonly IJobsService _realJobsService;
    private readonly List<EventGridEvent> _publishedEvents = [];
    private readonly IEventGridPublisher _publisher;

    public WorkerErrorRecoveryTests(
        RedisContainerFixture redisFixture,
        SqlContainerFixture sqlFixture)
    {
        var redis = redisFixture.CreateRedisJobRepository();
        var sql = new SqlJobFallbackReader(
            new SqlJobFallbackReader.Options(sqlFixture.GetConnectionString()));
        _realJobsService = new JobsServiceImpl(redis, sql, NullLogger<JobsServiceImpl>.Instance);

        _publisher = Substitute.For<IEventGridPublisher>();
        _publisher
            .SendEventAsync(Arg.Do<EventGridEvent>(e => _publishedEvents.Add(e)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private static ResiliencePipeline CreateTestRetryPipeline() =>
        new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromMilliseconds(100),
                MaxDelay = TimeSpan.FromMilliseconds(500),
                BackoffType = DelayBackoffType.Constant,
                UseJitter = false
            })
            .Build();

    private FileOperationFunction CreateFunction(
        IJobsService jobsService,
        ResiliencePipeline pipeline) =>
        new(
            new EventValidator(),
            new IdempotencyGuard(jobsService, NullLogger<IdempotencyGuard>.Instance),
            new OperationDispatcher([new MoveFileHandler(NullLogger<MoveFileHandler>.Instance)]),
            jobsService,
            _publisher,
            pipeline,
            NullLogger<FileOperationFunction>.Instance);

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
    public async Task RedisUnavailableMidProcessing_PollyRetries_ThenRecordsFailure_PublishesJobFailed()
    {
        var correlationId = Guid.NewGuid();
        var jobId = await _realJobsService.CreateJobAsync(
            "move",
            new { sourcePath = "/docs/report.txt", destinationPath = "/archive/report.txt" },
            correlationId);

        var writeAttemptCount = 0;
        var failingService = new RedisWriteFailingJobsService(
            _realJobsService, () => Interlocked.Increment(ref writeAttemptCount));

        var pipeline = CreateTestRetryPipeline();
        var function = CreateFunction(failingService, pipeline);

        var evt = CreateMoveEvent(jobId, correlationId);
        var stopwatch = Stopwatch.StartNew();
        await function.RunAsync(evt, CancellationToken.None);
        stopwatch.Stop();

        // Polly retries: 1 initial + 3 retries = 4 attempts per pipeline execution
        Assert.True(writeAttemptCount >= 4,
            $"Expected at least 4 write attempts (1 initial + 3 retries), got {writeAttemptCount}");

        // Retry delays: 3 retries × 100ms = 300ms minimum for one pipeline execution
        Assert.True(stopwatch.ElapsedMilliseconds >= 200,
            $"Expected retry delays >= 200ms, actual: {stopwatch.ElapsedMilliseconds}ms");

        // Job remains in Submitted state — the write to Processing was never committed
        var job = await _realJobsService.GetJobAsync(jobId);
        Assert.NotNull(job);
        Assert.Equal(JobState.Submitted, job.State);

        // JobFailed event published with REDIS_WRITE_FAILED error code
        var failedEvent = _publishedEvents.FirstOrDefault(
            e => e.EventType == EventTypes.JobFailed);
        Assert.NotNull(failedEvent);

        var eventData = failedEvent.Data.ToObjectFromJson<JsonElement>();
        Assert.Equal(jobId.ToString(), eventData.GetProperty("jobId").GetString());
        Assert.Equal(correlationId.ToString(), eventData.GetProperty("correlationId").GetString());
        Assert.Equal(ErrorCodes.RedisWriteFailed,
            eventData.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task SqlUnavailableDuringPersistence_WorkerHandlesGracefully_PublishesJobFailed()
    {
        var correlationId = Guid.NewGuid();
        var jobId = await _realJobsService.CreateJobAsync(
            "move",
            new { sourcePath = "/docs/report.txt", destinationPath = "/archive/report.txt" },
            correlationId);

        // First write (Submitted → Processing) succeeds; second write (Processing → Completed) fails
        var persistenceFailingService = new PersistenceFailingJobsService(
            _realJobsService, failOnWriteNumber: 2);

        var pipeline = CreateTestRetryPipeline();
        var function = CreateFunction(persistenceFailingService, pipeline);

        var evt = CreateMoveEvent(jobId, correlationId);
        var exception = await Record.ExceptionAsync(
            () => function.RunAsync(evt, CancellationToken.None));

        Assert.Null(exception);

        // Job reached Processing state before persistence failure
        var job = await _realJobsService.GetJobAsync(jobId);
        Assert.NotNull(job);
        Assert.Equal(JobState.Processing, job.State);

        // JobStarted event published before the failure
        Assert.Contains(_publishedEvents,
            e => e.EventType == EventTypes.JobStarted);

        // JobFailed event published with persistence error context
        var failedEvent = _publishedEvents.FirstOrDefault(
            e => e.EventType == EventTypes.JobFailed);
        Assert.NotNull(failedEvent);

        var eventData = failedEvent.Data.ToObjectFromJson<JsonElement>();
        Assert.Equal(jobId.ToString(), eventData.GetProperty("jobId").GetString());
        Assert.Equal(correlationId.ToString(), eventData.GetProperty("correlationId").GetString());
        Assert.Equal("move", eventData.GetProperty("jobType").GetString());
        Assert.True(eventData.TryGetProperty("error", out var errorElement),
            "JobFailed event should contain error details");
        Assert.Equal(ErrorCodes.SqlWriteFailed,
            errorElement.GetProperty("code").GetString());
    }

    /// <summary>
    /// Decorator that delegates reads to the real IJobsService but throws
    /// <see cref="RedisConnectionException"/> on every write, simulating
    /// Redis becoming unavailable after the initial state read succeeds.
    /// </summary>
    private sealed class RedisWriteFailingJobsService(
        IJobsService inner,
        Action? onWriteAttempt = null) : IJobsService
    {
        public Task<Guid> CreateJobAsync(string jobType, object parameters, Guid correlationId,
            CancellationToken cancellationToken = default) =>
            inner.CreateJobAsync(jobType, parameters, correlationId, cancellationToken);

        public Task<JobRecord?> GetJobAsync(Guid jobId,
            CancellationToken cancellationToken = default) =>
            inner.GetJobAsync(jobId, cancellationToken);

        public Task UpdateStateAsync(Guid jobId, JobState newState, object? stateData = null,
            CancellationToken cancellationToken = default)
        {
            onWriteAttempt?.Invoke();
            throw new RedisConnectionException(ConnectionFailureType.UnableToConnect,
                "Simulated Redis connection failure during write");
        }

        public Task<bool> TryDeleteAsync(Guid jobId,
            CancellationToken cancellationToken = default) =>
            inner.TryDeleteAsync(jobId, cancellationToken);

        public Task<(IReadOnlyList<JobRecord> Items, int TotalCount)> ListJobsAsync(
            int page, int pageSize, string? stateFilter,
            CancellationToken cancellationToken = default) =>
            inner.ListJobsAsync(page, pageSize, stateFilter, cancellationToken);

        public Task<Dictionary<JobState, int>> GetJobCountsByStateAsync(
            CancellationToken cancellationToken = default) =>
            inner.GetJobCountsByStateAsync(cancellationToken);

        public Task<int> ClearAllJobsAsync(CancellationToken cancellationToken = default) =>
            inner.ClearAllJobsAsync(cancellationToken);
    }

    /// <summary>
    /// Decorator that passes all reads through and succeeds for the first N-1 writes,
    /// but throws on the Nth write to simulate mid-operation persistence failure.
    /// </summary>
    private sealed class PersistenceFailingJobsService(
        IJobsService inner,
        int failOnWriteNumber) : IJobsService
    {
        private int _writeCount;

        public Task<Guid> CreateJobAsync(string jobType, object parameters, Guid correlationId,
            CancellationToken cancellationToken = default) =>
            inner.CreateJobAsync(jobType, parameters, correlationId, cancellationToken);

        public Task<JobRecord?> GetJobAsync(Guid jobId,
            CancellationToken cancellationToken = default) =>
            inner.GetJobAsync(jobId, cancellationToken);

        public Task UpdateStateAsync(Guid jobId, JobState newState, object? stateData = null,
            CancellationToken cancellationToken = default)
        {
            var count = Interlocked.Increment(ref _writeCount);
            if (count >= failOnWriteNumber)
                throw new InvalidOperationException(
                    "Simulated persistence failure during state update");
            return inner.UpdateStateAsync(jobId, newState, stateData, cancellationToken);
        }

        public Task<bool> TryDeleteAsync(Guid jobId,
            CancellationToken cancellationToken = default) =>
            inner.TryDeleteAsync(jobId, cancellationToken);

        public Task<(IReadOnlyList<JobRecord> Items, int TotalCount)> ListJobsAsync(
            int page, int pageSize, string? stateFilter,
            CancellationToken cancellationToken = default) =>
            inner.ListJobsAsync(page, pageSize, stateFilter, cancellationToken);

        public Task<Dictionary<JobState, int>> GetJobCountsByStateAsync(
            CancellationToken cancellationToken = default) =>
            inner.GetJobCountsByStateAsync(cancellationToken);

        public Task<int> ClearAllJobsAsync(CancellationToken cancellationToken = default) =>
            inner.ClearAllJobsAsync(cancellationToken);
    }
}

using System.Text.Json;
using Azure.Messaging.EventGrid;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Polly;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.Workers.Functions;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.Models;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Services;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class DurationTests
{
    private readonly IJobsService _jobsService = Substitute.For<IJobsService>();
    private readonly IEventGridPublisher _eventGridPublisher = Substitute.For<IEventGridPublisher>();
    private readonly IFileOperationHandler _handler = Substitute.For<IFileOperationHandler>();
    private readonly FileOperationFunction _sut;
    private readonly List<EventGridEvent> _publishedEvents = [];

    private readonly Guid _jobId = Guid.NewGuid();
    private readonly Guid _correlationId = Guid.NewGuid();

    public DurationTests()
    {
        _handler.JobType.Returns("move");

        _eventGridPublisher.SendEventAsync(
            Arg.Do<EventGridEvent>(e => _publishedEvents.Add(e)),
            Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var validator = new EventValidator();
        var idempotencyGuard = new IdempotencyGuard(
            _jobsService, NullLogger<IdempotencyGuard>.Instance);
        var dispatcher = new OperationDispatcher([_handler]);

        _sut = new FileOperationFunction(
            validator,
            idempotencyGuard,
            dispatcher,
            _jobsService,
            _eventGridPublisher,
            ResiliencePipeline.Empty,
            NullLogger<FileOperationFunction>.Instance);
    }

    private EventGridEvent CreateValidEvent()
    {
        var data = new
        {
            jobId = _jobId.ToString(),
            jobType = "move",
            correlationId = _correlationId.ToString(),
            parameters = new { sourcePath = "/a.txt", destinationPath = "/b.txt" }
        };

        return new EventGridEvent(
            $"/jobs/{_jobId}",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(data));
    }

    private void SetupSubmittedJob()
    {
        _jobsService.GetJobAsync(_jobId, Arg.Any<CancellationToken>())
            .Returns(new JobRecord
            {
                JobId = _jobId,
                JobType = "move",
                State = JobState.Submitted,
                Parameters = JsonSerializer.SerializeToElement(new { }),
                CorrelationId = _correlationId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow,
                Source = "redis"
            });
    }

    [Fact]
    public async Task JobCompletedEvent_ContainsDurationInIsoFormat()
    {
        SetupSubmittedJob();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(new OperationResult(JsonSerializer.SerializeToElement(new { })));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        var completed = _publishedEvents.Single(
            e => e.EventType == "PortalJobSystem.Jobs.JobCompleted");
        var data = completed.Data.ToObjectFromJson<JsonElement>();

        var duration = data.GetProperty("duration").GetString();
        Assert.NotNull(duration);
        Assert.StartsWith("PT", duration);
    }

    [Fact]
    public async Task JobCompletedEvent_ContainsCompletedAtTimestamp()
    {
        SetupSubmittedJob();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(new OperationResult(JsonSerializer.SerializeToElement(new { })));

        var before = DateTimeOffset.UtcNow;
        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);
        var after = DateTimeOffset.UtcNow;

        var completed = _publishedEvents.Single(
            e => e.EventType == "PortalJobSystem.Jobs.JobCompleted");
        var data = completed.Data.ToObjectFromJson<JsonElement>();

        var completedAt = DateTimeOffset.Parse(data.GetProperty("completedAt").GetString()!);
        Assert.InRange(completedAt, before, after);
    }

    [Fact]
    public async Task JobFailedEvent_ContainsDurationInIsoFormat()
    {
        SetupSubmittedJob();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<OperationResult>(
                new InvalidOperationException("Simulated failure")));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        var failed = _publishedEvents.Single(
            e => e.EventType == "PortalJobSystem.Jobs.JobFailed");
        var data = failed.Data.ToObjectFromJson<JsonElement>();

        var duration = data.GetProperty("duration").GetString();
        Assert.NotNull(duration);
        Assert.StartsWith("PT", duration);
    }

    [Fact]
    public async Task JobFailedEvent_ContainsErrorDetails()
    {
        SetupSubmittedJob();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<OperationResult>(
                new InvalidOperationException("Simulated failure")));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        var failed = _publishedEvents.Single(
            e => e.EventType == "PortalJobSystem.Jobs.JobFailed");
        var data = failed.Data.ToObjectFromJson<JsonElement>();

        var error = data.GetProperty("error");
        Assert.NotNull(error.GetProperty("code").GetString());
        Assert.NotNull(error.GetProperty("message").GetString());
    }

    [Fact]
    public async Task JobCompletedEvent_ContainsResultData()
    {
        SetupSubmittedJob();
        var resultPayload = new { destinationPath = "/c/d.txt", bytesProcessed = 42L };
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(new OperationResult(JsonSerializer.SerializeToElement(resultPayload)));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        var completed = _publishedEvents.Single(
            e => e.EventType == "PortalJobSystem.Jobs.JobCompleted");
        var data = completed.Data.ToObjectFromJson<JsonElement>();

        Assert.True(data.TryGetProperty("result", out _));
    }
}

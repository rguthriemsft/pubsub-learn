using System.Text.Json;
using Azure.Messaging.EventGrid;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Polly;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.Workers.Functions;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.Models;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Services;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class FileOperationFunctionErrorTests
{
    private readonly IJobsService _jobsService = Substitute.For<IJobsService>();
    private readonly IEventGridPublisher _eventGridPublisher = Substitute.For<IEventGridPublisher>();
    private readonly IFileOperationHandler _handler = Substitute.For<IFileOperationHandler>();
    private readonly FileOperationFunction _sut;

    private readonly Guid _jobId = Guid.NewGuid();
    private readonly Guid _correlationId = Guid.NewGuid();

    public FileOperationFunctionErrorTests()
    {
        _handler.JobType.Returns("move");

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
            parameters = new { sourcePath = "/a/b.txt", destinationPath = "/c/d.txt" }
        };

        return new EventGridEvent(
            $"/jobs/{_jobId}",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(data));
    }

    private void SetupJobInSubmittedState()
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
    public async Task HandlerThrowsKeyNotFoundException_TransitionsToFailedWithUnknownError()
    {
        SetupJobInSubmittedState();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Throws(new KeyNotFoundException("sourcePath"));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _jobsService.Received(1).UpdateStateAsync(
            _jobId, JobState.Failed, Arg.Any<object?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandlerThrowsKeyNotFoundException_PublishesJobFailedWithUnknownErrorCode()
    {
        SetupJobInSubmittedState();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Throws(new KeyNotFoundException("sourcePath"));

        var publishedEvents = new List<EventGridEvent>();
        _eventGridPublisher.SendEventAsync(
            Arg.Do<EventGridEvent>(e => publishedEvents.Add(e)),
            Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        var failedEvent = Assert.Single(publishedEvents,
            e => e.EventType == "PortalJobSystem.Jobs.JobFailed");

        var eventData = failedEvent.Data.ToObjectFromJson<JsonElement>();
        Assert.Equal("UNKNOWN_ERROR", eventData.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task HandlerReturnsFailureResult_TransitionsToFailed()
    {
        SetupJobInSubmittedState();
        var failureResult = OperationResult.Failure(new OperationError(
            ErrorCodes.InvalidParameters,
            "Missing required parameter 'sourcePath'.",
            "validation",
            false));
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(failureResult);

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _jobsService.Received(1).UpdateStateAsync(
            _jobId, JobState.Failed, Arg.Any<object?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandlerReturnsFailureResult_PublishesJobFailed()
    {
        SetupJobInSubmittedState();
        var failureResult = OperationResult.Failure(new OperationError(
            ErrorCodes.InvalidParameters,
            "Missing required parameter 'sourcePath'.",
            "validation",
            false));
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(failureResult);

        var publishedEvents = new List<EventGridEvent>();
        _eventGridPublisher.SendEventAsync(
            Arg.Do<EventGridEvent>(e => publishedEvents.Add(e)),
            Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        Assert.Contains(publishedEvents,
            e => e.EventType == "PortalJobSystem.Jobs.JobFailed");
    }

    [Fact]
    public async Task HandlerReturnsFailureResult_DoesNotTransitionToCompleted()
    {
        SetupJobInSubmittedState();
        var failureResult = OperationResult.Failure(new OperationError(
            ErrorCodes.InvalidParameters,
            "Missing required parameter 'sourcePath'.",
            "validation",
            false));
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(failureResult);

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _jobsService.DidNotReceive().UpdateStateAsync(
            _jobId, JobState.Completed, Arg.Any<object?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RedisThrowsOnSubmittedToProcessing_DoesNotExecuteHandler()
    {
        SetupJobInSubmittedState();
        _jobsService.UpdateStateAsync(
                _jobId, JobState.Processing, Arg.Any<object?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("Redis connection failed")));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _handler.DidNotReceive()
            .ExecuteAsync(Arg.Any<Guid>(), Arg.Any<JsonElement>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EventGridPublishFailsForJobStarted_ProcessingContinues()
    {
        SetupJobInSubmittedState();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(new OperationResult(JsonSerializer.SerializeToElement(new { destinationPath = "/c/d.txt" })));

        // JobStarted publish throws, but all other publishes succeed
        _eventGridPublisher.SendEventAsync(
                Arg.Is<EventGridEvent>(e => e.EventType == "PortalJobSystem.Jobs.JobStarted"),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("EventGrid unavailable")));

        _eventGridPublisher.SendEventAsync(
                Arg.Is<EventGridEvent>(e => e.EventType != "PortalJobSystem.Jobs.JobStarted"),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        // Handler should have been called despite JobStarted publish failure
        await _handler.Received(1)
            .ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>());

        // Job should still transition to Completed
        await _jobsService.Received(1).UpdateStateAsync(
            _jobId, JobState.Completed, Arg.Any<object?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EventGridPublishFailsForJobCompleted_StateAlreadyCompleted()
    {
        SetupJobInSubmittedState();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(new OperationResult(JsonSerializer.SerializeToElement(new { destinationPath = "/c/d.txt" })));

        // All publishes fail
        _eventGridPublisher.SendEventAsync(
                Arg.Any<EventGridEvent>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("EventGrid unavailable")));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        // State should still have been updated to Completed (before publish attempt)
        await _jobsService.Received(1).UpdateStateAsync(
            _jobId, JobState.Completed, Arg.Any<object?>(), Arg.Any<CancellationToken>());
    }
}

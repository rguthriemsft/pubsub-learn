using System.Text.Json;
using Azure.Messaging.EventGrid;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Polly;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Exceptions;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.Workers.Functions;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.Models;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Services;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class StateTransitionTests
{
    private readonly IJobsService _jobsService = Substitute.For<IJobsService>();
    private readonly IEventGridPublisher _eventGridPublisher = Substitute.For<IEventGridPublisher>();
    private readonly IFileOperationHandler _handler = Substitute.For<IFileOperationHandler>();
    private readonly FileOperationFunction _sut;

    private readonly Guid _jobId = Guid.NewGuid();
    private readonly Guid _correlationId = Guid.NewGuid();

    public StateTransitionTests()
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
    public async Task HappyPath_TransitionsToProcessingThenCompleted()
    {
        SetupJobInSubmittedState();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(new OperationResult(JsonSerializer.SerializeToElement(new { destinationPath = "/c/d.txt" })));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _jobsService.Received(1).UpdateStateAsync(
            _jobId, JobState.Processing, Arg.Any<object?>(), Arg.Any<CancellationToken>());
        await _jobsService.Received(1).UpdateStateAsync(
            _jobId, JobState.Completed, Arg.Any<object?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HappyPath_PublishesJobStartedAndJobCompleted()
    {
        SetupJobInSubmittedState();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Returns(new OperationResult(JsonSerializer.SerializeToElement(new { })));

        var publishedEvents = new List<EventGridEvent>();
        _eventGridPublisher.SendEventAsync(
            Arg.Do<EventGridEvent>(e => publishedEvents.Add(e)),
            Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        Assert.Contains(publishedEvents,
            e => e.EventType == "PortalJobSystem.Jobs.JobStarted");
        Assert.Contains(publishedEvents,
            e => e.EventType == "PortalJobSystem.Jobs.JobCompleted");
    }

    [Fact]
    public async Task FailurePath_HandlerThrows_TransitionsToProcessingThenFailed()
    {
        SetupJobInSubmittedState();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Simulated storage failure"));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _jobsService.Received(1).UpdateStateAsync(
            _jobId, JobState.Processing, Arg.Any<object?>(), Arg.Any<CancellationToken>());
        await _jobsService.Received(1).UpdateStateAsync(
            _jobId, JobState.Failed, Arg.Any<object?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FailurePath_HandlerThrows_PublishesJobFailed()
    {
        SetupJobInSubmittedState();
        _handler.ExecuteAsync(_jobId, Arg.Any<JsonElement>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Simulated storage failure"));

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
    public async Task ConcurrentModification_InvalidStateTransition_SkipsGracefully()
    {
        SetupJobInSubmittedState();
        _jobsService.UpdateStateAsync(
                _jobId, JobState.Processing, Arg.Any<object?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(
                new InvalidStateTransitionException(_jobId, JobState.Processing, JobState.Processing)));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _handler.DidNotReceive()
            .ExecuteAsync(Arg.Any<Guid>(), Arg.Any<JsonElement>(), Arg.Any<CancellationToken>());
        await _jobsService.DidNotReceive().UpdateStateAsync(
            _jobId, JobState.Completed, Arg.Any<object?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ConcurrentModification_ConcurrentStateTransition_SkipsGracefully()
    {
        SetupJobInSubmittedState();
        _jobsService.UpdateStateAsync(
                _jobId, JobState.Processing, Arg.Any<object?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(
                new ConcurrentStateTransitionException(_jobId, 3)));

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _handler.DidNotReceive()
            .ExecuteAsync(Arg.Any<Guid>(), Arg.Any<JsonElement>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InvalidEvent_DoesNotCallAnyService()
    {
        var invalidEvent = new EventGridEvent(
            "/jobs/test",
            "Wrong.EventType",
            "1.0",
            BinaryData.FromObjectAsJson(new { }));

        await _sut.RunAsync(invalidEvent, CancellationToken.None);

        await _jobsService.DidNotReceiveWithAnyArgs().GetJobAsync(default, default);
        await _jobsService.DidNotReceiveWithAnyArgs().UpdateStateAsync(default, default, default, default);
    }

    [Fact]
    public async Task IdempotencySkip_JobAlreadyProcessing_DoesNotTransition()
    {
        _jobsService.GetJobAsync(_jobId, Arg.Any<CancellationToken>())
            .Returns(new JobRecord
            {
                JobId = _jobId,
                JobType = "move",
                State = JobState.Processing,
                Parameters = JsonSerializer.SerializeToElement(new { }),
                CorrelationId = _correlationId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow,
                Source = "redis"
            });

        await _sut.RunAsync(CreateValidEvent(), CancellationToken.None);

        await _jobsService.DidNotReceiveWithAnyArgs()
            .UpdateStateAsync(default, default, default, default);
    }
}

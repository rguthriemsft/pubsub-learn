using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Text.Json;
using Azure.Messaging.EventGrid;
using Microsoft.Azure.Functions.Worker;
using Polly;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Exceptions;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.Workers.Diagnostics;
using PortalJobSystem.Workers.Models;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Services;

namespace PortalJobSystem.Workers.Functions;

/// <summary>
/// Event Grid trigger function that processes file operation jobs.
/// Orchestrates the full pipeline: validate → idempotency → state transitions → dispatch → publish events.
/// </summary>
public sealed class FileOperationFunction
{
    private readonly EventValidator _validator;
    private readonly IdempotencyGuard _idempotencyGuard;
    private readonly OperationDispatcher _dispatcher;
    private readonly IJobsService _jobsService;
    private readonly IEventGridPublisher _eventGridPublisher;
    private readonly ResiliencePipeline _resiliencePipeline;
    private readonly ILogger<FileOperationFunction> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="FileOperationFunction"/>.
    /// </summary>
    public FileOperationFunction(
        EventValidator validator,
        IdempotencyGuard idempotencyGuard,
        OperationDispatcher dispatcher,
        IJobsService jobsService,
        IEventGridPublisher eventGridPublisher,
        ResiliencePipeline resiliencePipeline,
        ILogger<FileOperationFunction> logger)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _idempotencyGuard = idempotencyGuard ?? throw new ArgumentNullException(nameof(idempotencyGuard));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _jobsService = jobsService ?? throw new ArgumentNullException(nameof(jobsService));
        _eventGridPublisher = eventGridPublisher ?? throw new ArgumentNullException(nameof(eventGridPublisher));
        _resiliencePipeline = resiliencePipeline ?? throw new ArgumentNullException(nameof(resiliencePipeline));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Processes a JobCreated event from Event Grid.
    /// </summary>
    [Function("FileOperationFunction")]
    public async Task RunAsync(
        [EventGridTrigger] EventGridEvent eventGridEvent,
        CancellationToken cancellationToken)
    {
        using var activity = WorkerActivitySource.Source.StartActivity("ProcessJobEvent");
        var stopwatch = Stopwatch.StartNew();

        // Step 2: Validate event envelope and data payload
        var validation = _validator.Validate(eventGridEvent);
        if (!validation.IsValid)
        {
            _logger.LogWarning("Invalid event received: {ValidationError}", validation.Error);
            activity?.SetStatus(ActivityStatusCode.Error, validation.Error);
            return;
        }

        var jobId = validation.JobId;
        var jobType = validation.JobType;
        var correlationId = validation.CorrelationId;
        var parameters = validation.Parameters;

        activity?.SetTag("job.id", jobId.ToString());
        activity?.SetTag("job.type", jobType);
        activity?.SetTag("job.correlationId", correlationId.ToString());

        // Set correlation ID logging scope for all subsequent log entries
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["JobId"] = jobId
        }))
        {
            _logger.LogInformation(
                "Processing {JobType} job {JobId} from event {EventId}",
                jobType, jobId, eventGridEvent.Id);

            try
            {
                await ProcessJobAsync(jobId, jobType, correlationId, parameters, stopwatch, cancellationToken);
                activity?.SetStatus(ActivityStatusCode.Ok);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Step 9.5: Top-level unhandled exception handler
                stopwatch.Stop();
                _logger.LogError(ex,
                    "Unhandled exception processing job {JobId}: {ExceptionMessage}",
                    jobId, ex.Message);

                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

                await TryTransitionToFailedAsync(jobId, new OperationError(
                    ErrorCodes.UnknownError,
                    "An unexpected error occurred during processing.",
                    "unknown",
                    false,
                    ex.Message), cancellationToken);

                await TryPublishJobFailedAsync(
                    jobId, jobType, correlationId, ErrorCodes.UnknownError,
                    "An unexpected error occurred during processing.",
                    stopwatch.Elapsed, cancellationToken);
            }
        }
    }

    private async Task ProcessJobAsync(
        Guid jobId,
        string jobType,
        Guid correlationId,
        JsonElement parameters,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        // Step 3: Idempotency check — read job state via IJobsService with retry
        bool shouldProcess;
        try
        {
            shouldProcess = await _resiliencePipeline.ExecuteAsync(
                async ct => await _idempotencyGuard.ShouldProcessAsync(jobId, ct),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to {Operation} for job {JobId}: {ExceptionMessage}",
                "check idempotency", jobId, ex.Message);
            return;
        }

        if (!shouldProcess)
        {
            return;
        }

        // Step 4: Transition state: Submitted → Processing with Polly retry
        try
        {
            await _resiliencePipeline.ExecuteAsync(
                async ct => await _jobsService.UpdateStateAsync(jobId, JobState.Processing, cancellationToken: ct),
                cancellationToken);

            _logger.LogInformation("Job {JobId} transitioned to {NewState}", jobId, JobState.Processing);
        }
        catch (ConcurrentStateTransitionException)
        {
            // Another instance is handling this job — idempotency race condition
            _logger.LogInformation("Job {JobId} already in {CurrentState}, skipping", jobId, JobState.Processing);
            return;
        }
        catch (InvalidStateTransitionException)
        {
            // Job state changed since idempotency check — another worker processed it
            _logger.LogInformation("Job {JobId} already in {CurrentState}, skipping", jobId, JobState.Processing);
            return;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Redis retries exhausted — persist error, publish JobFailed
            _logger.LogError(ex, "Failed to {Operation} for job {JobId}: {ExceptionMessage}",
                "transition to Processing", jobId, ex.Message);

            var error = new OperationError(
                ErrorCodes.RedisWriteFailed,
                "Failed to update job state after retries.",
                "infrastructure",
                true,
                ex.Message);

            await TryTransitionToFailedAsync(jobId, error, cancellationToken);
            await TryPublishJobFailedAsync(
                jobId, jobType, correlationId, error.Code, error.Message,
                stopwatch.Elapsed, cancellationToken);
            return;
        }

        // Step 5: Publish JobStarted event (best-effort — failure does not abort processing)
        await TryPublishJobStartedAsync(jobId, jobType, correlationId, cancellationToken);

        // Step 6: Route to operation handler by jobType
        var handler = _dispatcher.GetHandler(jobType);
        if (handler is null)
        {
            _logger.LogError("Job {JobId} failed with {ErrorCode}: {ErrorMessage}",
                jobId, ErrorCodes.InvalidParameters, $"No handler registered for jobType '{jobType}'");

            var error = new OperationError(
                ErrorCodes.InvalidParameters,
                $"No handler registered for jobType '{jobType}'.",
                "validation",
                false);

            await TransitionToFailedAndPublishAsync(
                jobId, jobType, correlationId, error, stopwatch, cancellationToken);
            return;
        }

        // Step 7: Execute file operation
        OperationResult result;
        try
        {
            using var executeActivity = WorkerActivitySource.Source.StartActivity($"Execute.{jobType}");
            result = await handler.ExecuteAsync(jobId, parameters, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Job {JobId} failed with {ErrorCode}: {ErrorMessage}",
                jobId, ErrorCodes.UnknownError, ex.Message);

            var error = new OperationError(
                ErrorCodes.UnknownError,
                "File operation failed unexpectedly.",
                "unknown",
                false,
                ex.Message);

            await TransitionToFailedAndPublishAsync(
                jobId, jobType, correlationId, error, stopwatch, cancellationToken);
            return;
        }

        // Step 6b: Check for handler validation failure
        if (!result.Success)
        {
            _logger.LogError("Job {JobId} failed with {ErrorCode}: {ErrorMessage}",
                jobId, result.Error!.Code, result.Error.Message);

            await TransitionToFailedAndPublishAsync(
                jobId, jobType, correlationId, result.Error, stopwatch, cancellationToken);
            return;
        }

        // Steps 8+9: Persist result and transition to Completed
        try
        {
            await _resiliencePipeline.ExecuteAsync(
                async ct => await _jobsService.UpdateStateAsync(
                    jobId, JobState.Completed, result.Data, ct),
                cancellationToken);

            _logger.LogInformation("Job {JobId} transitioned to {NewState}", jobId, JobState.Completed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to {Operation} for job {JobId}: {ExceptionMessage}",
                "persist result", jobId, ex.Message);

            var error = new OperationError(
                ErrorCodes.SqlWriteFailed,
                "Failed to persist operation result.",
                "infrastructure",
                true,
                ex.Message);

            await TryPublishJobFailedAsync(
                jobId, jobType, correlationId, error.Code, error.Message,
                stopwatch.Elapsed, cancellationToken);
            return;
        }

        // Step 10: Publish JobCompleted event
        stopwatch.Stop();
        var durationMs = stopwatch.ElapsedMilliseconds;

        _logger.LogInformation("Job {JobId} completed in {DurationMs}ms", jobId, durationMs);

        await TryPublishJobCompletedAsync(
            jobId, jobType, correlationId, result.Data, stopwatch.Elapsed, cancellationToken);
    }

    /// <summary>
    /// Transitions to Failed state and publishes JobFailed event.
    /// </summary>
    private async Task TransitionToFailedAndPublishAsync(
        Guid jobId,
        string jobType,
        Guid correlationId,
        OperationError error,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        await TryTransitionToFailedAsync(jobId, error, cancellationToken);

        stopwatch.Stop();
        await TryPublishJobFailedAsync(
            jobId, jobType, correlationId, error.Code, error.Message,
            stopwatch.Elapsed, cancellationToken);
    }

    /// <summary>
    /// Best-effort attempt to transition job to Failed state.
    /// </summary>
    private async Task TryTransitionToFailedAsync(
        Guid jobId,
        OperationError error,
        CancellationToken cancellationToken)
    {
        try
        {
            await _resiliencePipeline.ExecuteAsync(
                async ct => await _jobsService.UpdateStateAsync(
                    jobId, JobState.Failed, error, ct),
                cancellationToken);

            _logger.LogInformation("Job {JobId} transitioned to {NewState}", jobId, JobState.Failed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to {Operation} for job {JobId}: {ExceptionMessage}",
                "transition to Failed", jobId, ex.Message);
        }
    }

    /// <summary>
    /// Publishes a JobStarted event. Failure is logged but does not abort processing (spec §6.1 step 5).
    /// </summary>
    private async Task TryPublishJobStartedAsync(
        Guid jobId,
        string jobType,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        try
        {
            var startedEvent = new EventGridEvent(
                $"/jobs/{jobId}",
                EventTypes.JobStarted,
                EventTypes.DataVersion,
                BinaryData.FromObjectAsJson(new
                {
                    jobId = jobId.ToString(),
                    jobType,
                    correlationId = correlationId.ToString(),
                    startedAt = DateTimeOffset.UtcNow
                }));

            await _resiliencePipeline.ExecuteAsync(
                async ct => await _eventGridPublisher.SendEventAsync(startedEvent, ct),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish {EventType} for job {JobId}",
                EventTypes.JobStarted, jobId);
        }
    }

    /// <summary>
    /// Publishes a JobCompleted event with result data and duration (spec §6.1 step 10).
    /// </summary>
    private async Task TryPublishJobCompletedAsync(
        Guid jobId,
        string jobType,
        Guid correlationId,
        JsonElement resultData,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        try
        {
            var completedEvent = new EventGridEvent(
                $"/jobs/{jobId}",
                EventTypes.JobCompleted,
                EventTypes.DataVersion,
                BinaryData.FromObjectAsJson(new
                {
                    jobId = jobId.ToString(),
                    jobType,
                    correlationId = correlationId.ToString(),
                    completedAt = DateTimeOffset.UtcNow,
                    duration = duration.ToIsoDuration(),
                    result = resultData
                }));

            await _resiliencePipeline.ExecuteAsync(
                async ct => await _eventGridPublisher.SendEventAsync(completedEvent, ct),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish {EventType} for job {JobId}",
                EventTypes.JobCompleted, jobId);
        }
    }

    /// <summary>
    /// Publishes a JobFailed event with error details and duration (spec §6.1 failure path).
    /// </summary>
    private async Task TryPublishJobFailedAsync(
        Guid jobId,
        string jobType,
        Guid correlationId,
        string errorCode,
        string errorMessage,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        try
        {
            var failedEvent = new EventGridEvent(
                $"/jobs/{jobId}",
                EventTypes.JobFailed,
                EventTypes.DataVersion,
                BinaryData.FromObjectAsJson(new
                {
                    jobId = jobId.ToString(),
                    jobType,
                    correlationId = correlationId.ToString(),
                    failedAt = DateTimeOffset.UtcNow,
                    duration = duration.ToIsoDuration(),
                    error = new
                    {
                        code = errorCode,
                        message = errorMessage
                    }
                }));

            await _resiliencePipeline.ExecuteAsync(
                async ct => await _eventGridPublisher.SendEventAsync(failedEvent, ct),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish {EventType} for job {JobId}",
                EventTypes.JobFailed, jobId);
        }
    }
}

/// <summary>
/// Extension methods for formatting durations.
/// </summary>
internal static class TimeSpanExtensions
{
    /// <summary>
    /// Converts a <see cref="TimeSpan"/> to ISO 8601 duration format (e.g., PT45S, PT1M30S).
    /// </summary>
    public static string ToIsoDuration(this TimeSpan timeSpan)
    {
        if (timeSpan.TotalHours >= 1)
        {
            return $"PT{(int)timeSpan.TotalHours}H{timeSpan.Minutes}M{timeSpan.Seconds}S";
        }

        if (timeSpan.TotalMinutes >= 1)
        {
            return $"PT{(int)timeSpan.TotalMinutes}M{timeSpan.Seconds}S";
        }

        return $"PT{timeSpan.TotalSeconds:F0}S";
    }
}

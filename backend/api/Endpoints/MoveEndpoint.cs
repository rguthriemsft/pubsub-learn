using System.Diagnostics;
using Azure.Messaging.EventGrid;
using FastEndpoints;
using FileOperationsApi.Models.Requests;
using FileOperationsApi.Models.Responses;
using FileOperationsApi.Services;
using PortalJobSystem.JobsService;

namespace FileOperationsApi.Endpoints;

/// <summary>
/// Handles POST /api/files/move requests. Creates a move job via the Jobs Service,
/// publishes a JobCreated event to Event Grid, and returns 202 Accepted.
/// </summary>
public sealed class MoveEndpoint : Endpoint<MoveRequest, JobAcceptedResponse>
{
    private readonly IJobsService _jobsService;
    private readonly IEventGridPublisher _eventGridPublisher;
    private readonly ILogger<MoveEndpoint> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="MoveEndpoint"/>.
    /// </summary>
    public MoveEndpoint(
        IJobsService jobsService,
        IEventGridPublisher eventGridPublisher,
        ILogger<MoveEndpoint> logger)
    {
        _jobsService = jobsService;
        _eventGridPublisher = eventGridPublisher;
        _logger = logger;
    }

    /// <inheritdoc />
    public override void Configure()
    {
        Post("/move");
        Group<FileOperationsGroup>();
        AllowAnonymous();
    }

    /// <inheritdoc />
    public override async Task HandleAsync(MoveRequest req, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        var headerCorrelationId = ExtractCorrelationId();
        var correlationId = headerCorrelationId ?? Guid.NewGuid();
        var parameters = new { sourcePath = req.SourcePath, destinationPath = req.DestinationPath };

        Guid jobId;
        try
        {
            jobId = await _jobsService.CreateJobAsync("move", parameters, correlationId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create job — JobType={JobType}, CorrelationId={CorrelationId}", "move", correlationId);
            throw;
        }

        var eventCorrelationId = headerCorrelationId ?? jobId;
        var eventGridEvent = new EventGridEvent(
            $"/jobs/{jobId}",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(new
            {
                jobId = jobId.ToString(),
                jobType = "move",
                source = "/api/files/move",
                submittedAt = DateTimeOffset.UtcNow,
                submittedBy = "portal-user",
                parameters,
                correlationId = eventCorrelationId.ToString()
            }));

        try
        {
            await _eventGridPublisher.SendEventAsync(eventGridEvent, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event Grid publish failed — JobType={JobType}, JobId={JobId}", "move", jobId);
            await TryCleanupJobAsync(jobId, ct);
            throw;
        }

        stopwatch.Stop();
        _logger.LogInformation(
            "POST /api/files/move completed — JobType={JobType}, JobId={JobId}, Duration={Duration}ms",
            "move", jobId, stopwatch.ElapsedMilliseconds);

        await HttpContext.Response.SendAsync(new JobAcceptedResponse(
            jobId.ToString(),
            "move",
            "Submitted",
            $"/api/jobs/{jobId}/status"), 202, cancellation: ct);
    }

    private async Task TryCleanupJobAsync(Guid jobId, CancellationToken ct)
    {
        try
        {
            await _jobsService.TryDeleteAsync(jobId, ct);
        }
        catch (Exception cleanupEx)
        {
            _logger.LogError(cleanupEx, "Best-effort job cleanup also failed — JobId={JobId}", jobId);
        }
    }

    private Guid? ExtractCorrelationId()
    {
        var header = HttpContext.Request.Headers["X-Correlation-ID"].FirstOrDefault();
        if (!string.IsNullOrEmpty(header) && Guid.TryParse(header, out var parsed))
            return parsed;
        return null;
    }
}

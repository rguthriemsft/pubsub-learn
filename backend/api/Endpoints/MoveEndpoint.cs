using System.Diagnostics;
using Azure.Messaging.EventGrid;
using FastEndpoints;
using FileOperationsApi.Diagnostics;
using FileOperationsApi.Extensions;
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
    private readonly ApiMetrics _metrics;

    /// <summary>
    /// Initializes a new instance of <see cref="MoveEndpoint"/>.
    /// </summary>
    public MoveEndpoint(
        IJobsService jobsService,
        IEventGridPublisher eventGridPublisher,
        ILogger<MoveEndpoint> logger,
        ApiMetrics metrics)
    {
        _jobsService = jobsService;
        _eventGridPublisher = eventGridPublisher;
        _logger = logger;
        _metrics = metrics;
    }

    /// <inheritdoc />
    public override void Configure()
    {
        Post("/move");
        Group<FileOperationsGroup>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Move a file";
            s.Description = "Moves a file from source path to destination path. Creates an asynchronous job and returns 202 Accepted with a status URL.";
            s.ExampleRequest = new MoveRequest("/documents/report.pdf", "/archive/report.pdf");
            s.Response<JobAcceptedResponse>(202, "Job accepted and queued for processing.");
            s.Response(400, "Validation error — see errors object for details.");
        });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(MoveRequest req, CancellationToken ct)
    {
        using var activity = ApiActivitySource.Source.StartActivity("ProcessFileOperation");
        activity?.SetTag("operation.type", "move");

        var stopwatch = Stopwatch.StartNew();
        var correlationId = HttpContext.GetCorrelationId();
        var parameters = new { sourcePath = req.SourcePath, destinationPath = req.DestinationPath };

        Guid jobId;
        try
        {
            jobId = await _jobsService.CreateJobAsync("move", parameters, Guid.Parse(correlationId), ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create job — JobType={JobType}", "move");
            throw;
        }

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
                correlationId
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
        _metrics.RecordJobSubmitted("move");
        _metrics.RecordRequestDuration("/api/files/move", stopwatch.ElapsedMilliseconds);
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
}

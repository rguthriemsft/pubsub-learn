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
/// Handles POST /api/files/upload requests. Creates an upload job via the Jobs Service,
/// publishes a JobCreated event to Event Grid, and returns 202 Accepted.
/// </summary>
public sealed class UploadEndpoint : Endpoint<UploadRequest, JobAcceptedResponse>
{
    private readonly IJobsService _jobsService;
    private readonly IEventGridPublisher _eventGridPublisher;
    private readonly ILogger<UploadEndpoint> _logger;
    private readonly ApiMetrics _metrics;

    /// <summary>
    /// Initializes a new instance of <see cref="UploadEndpoint"/>.
    /// </summary>
    public UploadEndpoint(
        IJobsService jobsService,
        IEventGridPublisher eventGridPublisher,
        ILogger<UploadEndpoint> logger,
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
        Post("/upload");
        Group<FileOperationsGroup>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Upload a file from blob storage";
            s.Description = "Uploads a file from a staging blob reference to the destination path. Creates an asynchronous job and returns 202 Accepted.";
            s.ExampleRequest = new UploadRequest("/uploads/image.png", "staging/abc123/image.png");
            s.Response<JobAcceptedResponse>(202, "Job accepted and queued for processing.");
            s.Response(400, "Validation error — see errors object for details.");
        });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(UploadRequest req, CancellationToken ct)
    {
        using var activity = ApiActivitySource.Source.StartActivity("ProcessFileOperation");
        activity?.SetTag("operation.type", "upload");

        var stopwatch = Stopwatch.StartNew();
        var correlationId = HttpContext.GetCorrelationId();
        var parameters = new { destinationPath = req.DestinationPath, blobReference = req.BlobReference };

        Guid jobId;
        try
        {
            jobId = await _jobsService.CreateJobAsync("upload", parameters, Guid.Parse(correlationId), ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create job — JobType={JobType}", "upload");
            throw;
        }

        var eventGridEvent = new EventGridEvent(
            $"/jobs/{jobId}",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(new
            {
                jobId = jobId.ToString(),
                jobType = "upload",
                source = "/api/files/upload",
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
            _logger.LogError(ex, "Event Grid publish failed — JobType={JobType}, JobId={JobId}", "upload", jobId);
            await TryCleanupJobAsync(jobId, ct);
            throw;
        }

        stopwatch.Stop();
        _metrics.RecordJobSubmitted("upload");
        _metrics.RecordRequestDuration("/api/files/upload", stopwatch.ElapsedMilliseconds);
        _logger.LogInformation(
            "POST /api/files/upload completed — JobType={JobType}, JobId={JobId}, Duration={Duration}ms",
            "upload", jobId, stopwatch.ElapsedMilliseconds);

        await HttpContext.Response.SendAsync(new JobAcceptedResponse(
            jobId.ToString(),
            "upload",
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

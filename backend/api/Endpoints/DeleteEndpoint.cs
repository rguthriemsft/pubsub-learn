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
/// Handles POST /api/files/delete requests. Creates a delete job via the Jobs Service,
/// publishes a JobCreated event to Event Grid, and returns 202 Accepted.
/// </summary>
public sealed class DeleteEndpoint : Endpoint<DeleteRequest, JobAcceptedResponse>
{
    private readonly IJobsService _jobsService;
    private readonly IEventGridPublisher _eventGridPublisher;
    private readonly ILogger<DeleteEndpoint> _logger;
    private readonly ApiMetrics _metrics;

    /// <summary>
    /// Initializes a new instance of <see cref="DeleteEndpoint"/>.
    /// </summary>
    public DeleteEndpoint(
        IJobsService jobsService,
        IEventGridPublisher eventGridPublisher,
        ILogger<DeleteEndpoint> logger,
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
        Post("/delete");
        Group<FileOperationsGroup>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Delete a file";
            s.Description = "Deletes a file or folder at the specified path. Creates an asynchronous job and returns 202 Accepted.";
            s.ExampleRequest = new DeleteRequest("/documents/old-report.pdf");
            s.Response<JobAcceptedResponse>(202, "Job accepted and queued for processing.");
            s.Response(400, "Validation error — see errors object for details.");
        });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(DeleteRequest req, CancellationToken ct)
    {
        using var activity = ApiActivitySource.Source.StartActivity("ProcessFileOperation");
        activity?.SetTag("operation.type", "delete");

        var stopwatch = Stopwatch.StartNew();
        var correlationId = HttpContext.GetCorrelationId();
        var parameters = new { path = req.Path };

        Guid jobId;
        try
        {
            jobId = await _jobsService.CreateJobAsync("delete", parameters, Guid.Parse(correlationId), ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create job — JobType={JobType}", "delete");
            throw;
        }

        var eventGridEvent = new EventGridEvent(
            $"/jobs/{jobId}",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(new
            {
                jobId = jobId.ToString(),
                jobType = "delete",
                source = "/api/files/delete",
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
            _logger.LogError(ex, "Event Grid publish failed — JobType={JobType}, JobId={JobId}", "delete", jobId);
            await TryCleanupJobAsync(jobId, ct);
            throw;
        }

        stopwatch.Stop();
        _metrics.RecordJobSubmitted("delete");
        _metrics.RecordRequestDuration("/api/files/delete", stopwatch.ElapsedMilliseconds);
        _logger.LogInformation(
            "POST /api/files/delete completed — JobType={JobType}, JobId={JobId}, Duration={Duration}ms",
            "delete", jobId, stopwatch.ElapsedMilliseconds);

        await HttpContext.Response.SendAsync(new JobAcceptedResponse(
            jobId.ToString(),
            "delete",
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

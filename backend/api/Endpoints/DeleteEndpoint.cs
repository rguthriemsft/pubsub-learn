using System.Diagnostics;
using Azure.Messaging.EventGrid;
using FastEndpoints;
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

    /// <summary>
    /// Initializes a new instance of <see cref="DeleteEndpoint"/>.
    /// </summary>
    public DeleteEndpoint(
        IJobsService jobsService,
        IEventGridPublisher eventGridPublisher,
        ILogger<DeleteEndpoint> logger)
    {
        _jobsService = jobsService;
        _eventGridPublisher = eventGridPublisher;
        _logger = logger;
    }

    /// <inheritdoc />
    public override void Configure()
    {
        Post("/delete");
        Group<FileOperationsGroup>();
        AllowAnonymous();
    }

    /// <inheritdoc />
    public override async Task HandleAsync(DeleteRequest req, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        var headerCorrelationId = ExtractCorrelationId();
        var correlationId = headerCorrelationId ?? Guid.NewGuid();
        var parameters = new { path = req.Path };

        Guid jobId;
        try
        {
            jobId = await _jobsService.CreateJobAsync("delete", parameters, correlationId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create job — JobType={JobType}, CorrelationId={CorrelationId}", "delete", correlationId);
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
                jobType = "delete",
                source = "/api/files/delete",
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
            _logger.LogError(ex, "Event Grid publish failed — JobType={JobType}, JobId={JobId}", "delete", jobId);
            await TryCleanupJobAsync(jobId, ct);
            throw;
        }

        stopwatch.Stop();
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

    private Guid? ExtractCorrelationId()
    {
        var header = HttpContext.Request.Headers["X-Correlation-ID"].FirstOrDefault();
        if (!string.IsNullOrEmpty(header) && Guid.TryParse(header, out var parsed))
            return parsed;
        return null;
    }
}

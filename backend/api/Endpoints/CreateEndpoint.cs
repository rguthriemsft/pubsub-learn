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
/// Handles POST /api/files/create requests. Creates a file creation job via the Jobs Service,
/// publishes a JobCreated event to Event Grid, and returns 202 Accepted.
/// Content defaults to empty string when omitted (spec §7.4).
/// </summary>
public sealed class CreateEndpoint : Endpoint<CreateRequest, JobAcceptedResponse>
{
    private readonly IJobsService _jobsService;
    private readonly IEventGridPublisher _eventGridPublisher;
    private readonly ILogger<CreateEndpoint> _logger;
    private readonly ApiMetrics _metrics;

    /// <summary>
    /// Initializes a new instance of <see cref="CreateEndpoint"/>.
    /// </summary>
    public CreateEndpoint(
        IJobsService jobsService,
        IEventGridPublisher eventGridPublisher,
        ILogger<CreateEndpoint> logger,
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
        Post("/create");
        Group<FileOperationsGroup>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Create a file";
            s.Description = "Creates a new file at the specified path with optional content. Content defaults to empty string when omitted.";
            s.ExampleRequest = new CreateRequest("/documents/notes.txt", "Hello, world!");
            s.Response<JobAcceptedResponse>(202, "Job accepted and queued for processing.");
            s.Response(400, "Validation error — see errors object for details.");
        });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(CreateRequest req, CancellationToken ct)
    {
        using var activity = ApiActivitySource.Source.StartActivity("ProcessFileOperation");
        activity?.SetTag("operation.type", "create");

        var stopwatch = Stopwatch.StartNew();
        var correlationId = HttpContext.GetCorrelationId();
        var content = req.Content ?? "";
        var parameters = new { path = req.Path, content };

        Guid jobId;
        try
        {
            jobId = await _jobsService.CreateJobAsync("create", parameters, Guid.Parse(correlationId), ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create job — JobType={JobType}", "create");
            throw;
        }

        var eventGridEvent = new EventGridEvent(
            $"/jobs/{jobId}",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(new
            {
                jobId = jobId.ToString(),
                jobType = "create",
                source = "/api/files/create",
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
            _logger.LogError(ex, "Event Grid publish failed — JobType={JobType}, JobId={JobId}", "create", jobId);
            await TryCleanupJobAsync(jobId, ct);
            throw;
        }

        stopwatch.Stop();
        _metrics.RecordJobSubmitted("create");
        _metrics.RecordRequestDuration("/api/files/create", stopwatch.ElapsedMilliseconds);
        _logger.LogInformation(
            "POST /api/files/create completed — JobType={JobType}, JobId={JobId}, Duration={Duration}ms",
            "create", jobId, stopwatch.ElapsedMilliseconds);

        await HttpContext.Response.SendAsync(new JobAcceptedResponse(
            jobId.ToString(),
            "create",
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

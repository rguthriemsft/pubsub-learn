using System.Diagnostics;
using Azure.Messaging.EventGrid;
using FastEndpoints;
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

    /// <summary>
    /// Initializes a new instance of <see cref="CreateEndpoint"/>.
    /// </summary>
    public CreateEndpoint(
        IJobsService jobsService,
        IEventGridPublisher eventGridPublisher,
        ILogger<CreateEndpoint> logger)
    {
        _jobsService = jobsService;
        _eventGridPublisher = eventGridPublisher;
        _logger = logger;
    }

    /// <inheritdoc />
    public override void Configure()
    {
        Post("/create");
        Group<FileOperationsGroup>();
        AllowAnonymous();
    }

    /// <inheritdoc />
    public override async Task HandleAsync(CreateRequest req, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        var headerCorrelationId = ExtractCorrelationId();
        var correlationId = headerCorrelationId ?? Guid.NewGuid();
        var content = req.Content ?? "";
        var parameters = new { path = req.Path, content };

        var jobId = await _jobsService.CreateJobAsync("create", parameters, correlationId, ct);

        var eventCorrelationId = headerCorrelationId ?? jobId;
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
                correlationId = eventCorrelationId.ToString()
            }));

        await _eventGridPublisher.SendEventAsync(eventGridEvent, ct);

        stopwatch.Stop();
        _logger.LogInformation(
            "POST /api/files/create completed — JobType={JobType}, JobId={JobId}, Duration={Duration}ms",
            "create", jobId, stopwatch.ElapsedMilliseconds);

        await HttpContext.Response.SendAsync(new JobAcceptedResponse(
            jobId.ToString(),
            "create",
            "Submitted",
            $"/api/jobs/{jobId}/status"), 202, cancellation: ct);
    }

    private Guid? ExtractCorrelationId()
    {
        var header = HttpContext.Request.Headers["X-Correlation-ID"].FirstOrDefault();
        if (!string.IsNullOrEmpty(header) && Guid.TryParse(header, out var parsed))
            return parsed;
        return null;
    }
}

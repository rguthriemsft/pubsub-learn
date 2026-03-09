using System.Diagnostics;
using FastEndpoints;
using FileOperationsApi.Extensions;
using FileOperationsApi.Models.Requests;
using FileOperationsApi.Models.Responses;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;

namespace FileOperationsApi.Endpoints;

/// <summary>
/// Handles GET /api/jobs/{id}/status requests. Reads job state via the Jobs Service
/// and returns a mapped status response with state-dependent Cache-Control headers.
/// </summary>
public sealed class GetJobStatusEndpoint : Endpoint<JobStatusRequest, JobStatusResponse>
{
    private const string CacheControlTerminal = "max-age=3600, immutable";
    private const string CacheControlNonTerminal = "no-cache";
    private const string NotFoundType = "https://tools.ietf.org/html/rfc9110#section-15.5.5";
    private const string NotFoundTitle = "Job Not Found";
    private const int NotFoundStatus = 404;
    private const string BadRequestType = "https://tools.ietf.org/html/rfc9110#section-15.5.1";
    private const string BadRequestTitle = "Invalid Job ID";
    private const int BadRequestStatus = 400;

    private readonly IJobsService _jobsService;
    private readonly ILogger<GetJobStatusEndpoint> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="GetJobStatusEndpoint"/>.
    /// </summary>
    public GetJobStatusEndpoint(IJobsService jobsService, ILogger<GetJobStatusEndpoint> logger)
    {
        _jobsService = jobsService;
        _logger = logger;
    }

    /// <inheritdoc />
    public override void Configure()
    {
        Get("/{Id}/status");
        Group<JobsGroup>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Get job status";
            s.Description = "Retrieves the current status of a job by ID. Returns state-dependent response with appropriate cache headers.";
            s.Response<JobStatusResponse>(200, "Job found — current status returned.");
            s.Response(400, "Invalid job ID format.");
            s.Response(404, "Job not found.");
        });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(JobStatusRequest req, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();

        if (!Guid.TryParse(req.Id, out var jobId))
        {
            await SendProblemDetailsAsync(BadRequestType, BadRequestTitle, BadRequestStatus, ct);
            return;
        }

        JobRecord? job;
        try
        {
            job = await _jobsService.GetJobAsync(jobId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read job state — JobId={JobId}", jobId);
            throw;
        }

        if (job is null)
        {
            _logger.LogInformation(
                "GET /api/jobs/{JobId}/status — not found, Duration={Duration}ms",
                jobId, stopwatch.ElapsedMilliseconds);

            await SendProblemDetailsAsync(NotFoundType, NotFoundTitle, NotFoundStatus, ct);
            return;
        }

        var cacheControl = IsTerminalState(job.State) ? CacheControlTerminal : CacheControlNonTerminal;
        HttpContext.Response.Headers.CacheControl = cacheControl;

        var response = MapToResponse(job);

        stopwatch.Stop();
        _logger.LogInformation(
            "GET /api/jobs/{JobId}/status — State={State}, Duration={Duration}ms",
            jobId, job.State, stopwatch.ElapsedMilliseconds);

        await HttpContext.Response.SendAsync(response, 200, cancellation: ct);
    }

    private async Task SendProblemDetailsAsync(string type, string title, int status, CancellationToken ct)
    {
        HttpContext.Response.StatusCode = status;
        HttpContext.Response.ContentType = "application/problem+json";
        await HttpContext.Response.WriteAsJsonAsync(new
        {
            type,
            title,
            status
        }, options: null, contentType: "application/problem+json", cancellationToken: ct);
    }

    private static bool IsTerminalState(JobState state) =>
        state is JobState.Completed or JobState.Failed;

    private static JobStatusResponse MapToResponse(JobRecord job) =>
        new()
        {
            JobId = job.JobId.ToString(),
            JobType = job.JobType,
            State = job.State.ToString(),
            CreatedAt = job.CreatedAt,
            UpdatedAt = job.UpdatedAt,
            CompletedAt = job.State is JobState.Completed ? job.CompletedAt : null,
            FailedAt = job.State is JobState.Failed ? job.FailedAt : null,
            Result = job.State is JobState.Completed ? job.Result : null,
            Error = job.State is JobState.Failed ? job.Error : null
        };
}

using System.Diagnostics;
using FastEndpoints;
using FileOperationsApi.Models.Requests;
using FileOperationsApi.Models.Responses;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;

namespace FileOperationsApi.Endpoints;

/// <summary>
/// Handles GET /api/jobs requests. Returns a paginated list of recent jobs
/// with optional state filtering (read-operations spec §2.1).
/// </summary>
public sealed class ListJobsEndpoint : Endpoint<ListJobsRequest, ListJobsResponse>
{
    private const string CacheControlValue = "no-cache";

    private readonly IJobsService _jobsService;
    private readonly ILogger<ListJobsEndpoint> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="ListJobsEndpoint"/>.
    /// </summary>
    public ListJobsEndpoint(IJobsService jobsService, ILogger<ListJobsEndpoint> logger)
    {
        _jobsService = jobsService;
        _logger = logger;
    }

    /// <inheritdoc />
    public override void Configure()
    {
        Get("/");
        Group<JobsGroup>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "List recent jobs";
            s.Description = "Returns a paginated list of recent jobs sorted by creation time descending, with optional state filtering.";
            s.Response<ListJobsResponse>(200, "Paginated job list returned.");
            s.Response(400, "Invalid query parameters.");
        });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(ListJobsRequest req, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();

        (IReadOnlyList<JobRecord> items, int totalCount) result;
        try
        {
            result = await _jobsService.ListJobsAsync(req.Page, req.PageSize, req.State, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list jobs — Page={Page}, PageSize={PageSize}, State={State}",
                req.Page, req.PageSize, req.State);
            throw;
        }

        HttpContext.Response.Headers.CacheControl = CacheControlValue;

        var response = new ListJobsResponse
        {
            Items = result.items.Select(MapToStatusResponse).ToList(),
            TotalCount = result.totalCount,
            Page = req.Page,
            PageSize = req.PageSize
        };

        stopwatch.Stop();
        _logger.LogInformation(
            "GET /api/jobs — Page={Page}, PageSize={PageSize}, State={State}, TotalCount={TotalCount}, Duration={Duration}ms",
            req.Page, req.PageSize, req.State ?? "all", result.totalCount, stopwatch.ElapsedMilliseconds);

        await HttpContext.Response.SendAsync(response, 200, cancellation: ct);
    }

    private static JobStatusResponse MapToStatusResponse(JobRecord job) =>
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

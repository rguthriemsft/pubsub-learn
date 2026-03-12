using FastEndpoints;
using FileOperationsApi.Models.Responses;
using PortalJobSystem.JobsService;

namespace FileOperationsApi.Endpoints;

/// <summary>
/// Handles DELETE /api/jobs requests. Removes all job records and
/// returns the count of deleted jobs.
/// </summary>
public sealed class ClearAllJobsEndpoint : EndpointWithoutRequest<ClearAllJobsResponse>
{
    private readonly IJobsService _jobsService;
    private readonly ILogger<ClearAllJobsEndpoint> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="ClearAllJobsEndpoint"/>.
    /// </summary>
    public ClearAllJobsEndpoint(IJobsService jobsService, ILogger<ClearAllJobsEndpoint> logger)
    {
        _jobsService = jobsService;
        _logger = logger;
    }

    /// <inheritdoc />
    public override void Configure()
    {
        Delete("/");
        Group<JobsGroup>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Clear all jobs";
            s.Description = "Deletes all job records and returns the number of jobs removed.";
            s.Response<ClearAllJobsResponse>(200, "All jobs cleared.");
        });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(CancellationToken ct)
    {
        int deletedCount;
        try
        {
            deletedCount = await _jobsService.ClearAllJobsAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear all jobs");
            throw;
        }

        _logger.LogInformation("DELETE /api/jobs — Deleted {DeletedCount} jobs", deletedCount);

        await HttpContext.Response.SendAsync(new ClearAllJobsResponse { DeletedCount = deletedCount }, 200, cancellation: ct);
    }
}

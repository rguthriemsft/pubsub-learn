using System.Diagnostics;
using FastEndpoints;
using FileOperationsApi.Models.Responses;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;

namespace FileOperationsApi.Endpoints;

/// <summary>
/// Handles GET /api/files/status requests. Returns aggregate job counts
/// by state and system uptime (read-operations spec §2.2).
/// </summary>
public sealed class SystemStatusEndpoint : EndpointWithoutRequest<SystemStatusResponse>
{
    private const string CacheControlValue = "no-cache";

    private static readonly DateTimeOffset StartTime = DateTimeOffset.UtcNow;

    private readonly IJobsService _jobsService;
    private readonly ILogger<SystemStatusEndpoint> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="SystemStatusEndpoint"/>.
    /// </summary>
    public SystemStatusEndpoint(IJobsService jobsService, ILogger<SystemStatusEndpoint> logger)
    {
        _jobsService = jobsService;
        _logger = logger;
    }

    /// <inheritdoc />
    public override void Configure()
    {
        Get("/status");
        Group<FileOperationsGroup>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "System health summary";
            s.Description = "Returns aggregate job counts by state and system uptime.";
            s.Response<SystemStatusResponse>(200, "System status returned.");
        });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();

        Dictionary<JobState, int> counts;
        try
        {
            counts = await _jobsService.GetJobCountsByStateAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve job counts for system status");
            throw;
        }

        var uptime = DateTimeOffset.UtcNow - StartTime;
        var totalJobs = counts.Values.Sum();

        HttpContext.Response.Headers.CacheControl = CacheControlValue;

        var response = new SystemStatusResponse
        {
            TotalJobs = totalJobs,
            ByState = counts.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
            Uptime = FormatUptime(uptime)
        };

        stopwatch.Stop();
        _logger.LogInformation(
            "GET /api/files/status — TotalJobs={TotalJobs}, Duration={Duration}ms",
            totalJobs, stopwatch.ElapsedMilliseconds);

        await HttpContext.Response.SendAsync(response, 200, cancellation: ct);
    }

    private static string FormatUptime(TimeSpan uptime)
    {
        if (uptime.TotalDays >= 1)
            return $"{(int)uptime.TotalDays}d {uptime.Hours}h {uptime.Minutes}m";
        if (uptime.TotalHours >= 1)
            return $"{(int)uptime.TotalHours}h {uptime.Minutes}m {uptime.Seconds}s";
        return $"{uptime.Minutes}m {uptime.Seconds}s";
    }
}

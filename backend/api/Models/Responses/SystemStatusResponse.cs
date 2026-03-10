namespace FileOperationsApi.Models.Responses;

/// <summary>
/// Response model for GET /api/files/status (read-operations spec §2.2).
/// Contains aggregate job counts by state and system uptime.
/// </summary>
public sealed class SystemStatusResponse
{
    /// <summary>Total number of jobs across all states.</summary>
    public required int TotalJobs { get; init; }

    /// <summary>Job counts keyed by state name (Submitted, Processing, Completed, Failed).</summary>
    public required Dictionary<string, int> ByState { get; init; }

    /// <summary>System uptime as a duration string in hh:mm:ss format.</summary>
    public required string Uptime { get; init; }
}

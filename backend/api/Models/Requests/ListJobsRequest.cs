using FastEndpoints;

namespace FileOperationsApi.Models.Requests;

/// <summary>
/// Request model for GET /api/jobs (read-operations spec §2.1).
/// Query parameters are bound from the URL query string.
/// </summary>
public sealed class ListJobsRequest
{
    /// <summary>1-based page number. Default: 1.</summary>
    [QueryParam]
    public int Page { get; set; } = 1;

    /// <summary>Number of items per page (1–100). Default: 20.</summary>
    [QueryParam]
    public int PageSize { get; set; } = 20;

    /// <summary>Optional state filter: Submitted, Processing, Completed, or Failed.</summary>
    [QueryParam]
    public string? State { get; set; }
}

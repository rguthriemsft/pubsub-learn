namespace FileOperationsApi.Models.Responses;

/// <summary>
/// Paginated response for GET /api/jobs (read-operations spec §2.1).
/// Contains a page of job status items and pagination metadata.
/// </summary>
public sealed class ListJobsResponse
{
    /// <summary>The page of job status items.</summary>
    public required IReadOnlyList<JobStatusResponse> Items { get; init; }

    /// <summary>Total count of matching jobs (before pagination).</summary>
    public required int TotalCount { get; init; }

    /// <summary>The effective 1-based page number.</summary>
    public required int Page { get; init; }

    /// <summary>The effective page size.</summary>
    public required int PageSize { get; init; }
}

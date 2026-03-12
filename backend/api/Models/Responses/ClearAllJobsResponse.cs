namespace FileOperationsApi.Models.Responses;

/// <summary>
/// Response returned from DELETE /api/jobs indicating how many jobs were removed.
/// </summary>
public sealed class ClearAllJobsResponse
{
    /// <summary>The number of jobs deleted.</summary>
    public int DeletedCount { get; init; }
}

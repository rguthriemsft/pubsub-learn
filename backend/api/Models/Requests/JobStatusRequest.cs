namespace FileOperationsApi.Models.Requests;

/// <summary>
/// Request model for GET /api/jobs/{id}/status.
/// The <see cref="Id"/> is bound from the route path parameter.
/// </summary>
public sealed class JobStatusRequest
{
    /// <summary>Job ID in GUID v4 lowercase dashed format (36 characters).</summary>
    public string Id { get; set; } = string.Empty;
}

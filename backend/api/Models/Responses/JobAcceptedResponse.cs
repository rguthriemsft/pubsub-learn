namespace FileOperationsApi.Models.Responses;

/// <summary>
/// Response returned on 202 Accepted from all file operation endpoints.
/// Contains the job identifier and a URL for status polling.
/// </summary>
/// <param name="JobId">GUID v4, lowercase dashed format (36 characters).</param>
/// <param name="JobType">Operation type: move, create, upload, or delete.</param>
/// <param name="Status">Always "Submitted" at creation time.</param>
/// <param name="StatusUrl">Relative URL to poll for job status.</param>
public sealed record JobAcceptedResponse(
    string JobId,
    string JobType,
    string Status,
    string StatusUrl);

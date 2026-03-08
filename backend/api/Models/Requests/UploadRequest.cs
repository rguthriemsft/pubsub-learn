namespace FileOperationsApi.Models.Requests;

/// <summary>
/// Request body for the POST /api/files/upload endpoint.
/// Uploads a file from staging blob storage to a target location.
/// </summary>
/// <param name="DestinationPath">Target file path. Must be a valid path (spec §7.1).</param>
/// <param name="BlobReference">Reference to an existing blob in staging storage (spec §7.3).</param>
public sealed record UploadRequest(
    string DestinationPath,
    string BlobReference);

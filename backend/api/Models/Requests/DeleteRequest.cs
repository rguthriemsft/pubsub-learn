namespace FileOperationsApi.Models.Requests;

/// <summary>
/// Request body for the POST /api/files/delete endpoint.
/// Deletes a file or folder at the specified path.
/// </summary>
/// <param name="Path">Target file path. Must be a valid path (spec §7.1).</param>
public sealed record DeleteRequest(
    string Path);

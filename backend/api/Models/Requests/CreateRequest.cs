namespace FileOperationsApi.Models.Requests;

/// <summary>
/// Request body for the POST /api/files/create endpoint.
/// Creates a new file with optional content.
/// </summary>
/// <param name="Path">Target file path. Must be a valid path (spec §7.1).</param>
/// <param name="Content">File content. Defaults to empty string if omitted (spec §7.4).</param>
public sealed record CreateRequest(
    string Path,
    string? Content);

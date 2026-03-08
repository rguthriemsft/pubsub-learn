namespace FileOperationsApi.Models.Requests;

/// <summary>
/// Request body for the POST /api/files/move endpoint.
/// Moves a file or folder from one path to another.
/// </summary>
/// <param name="SourcePath">Source file path. Must be a valid path (spec §7.1).</param>
/// <param name="DestinationPath">Destination file path. Must differ from SourcePath (spec §7.2).</param>
public sealed record MoveRequest(
    string SourcePath,
    string DestinationPath);

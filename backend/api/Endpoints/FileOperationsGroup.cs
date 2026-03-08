using FastEndpoints;

namespace FileOperationsApi.Endpoints;

/// <summary>
/// Defines the /api/files route prefix group for all file operation endpoints.
/// Provides shared routing and OpenAPI metadata.
/// </summary>
public sealed class FileOperationsGroup : Group
{
    /// <summary>
    /// Configures the route group prefix and OpenAPI tag.
    /// </summary>
    public FileOperationsGroup()
    {
        Configure("/api/files", ep =>
        {
            ep.Description(x => x.WithTags("File Operations"));
        });
    }
}

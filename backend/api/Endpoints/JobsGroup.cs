using FastEndpoints;

namespace FileOperationsApi.Endpoints;

/// <summary>
/// Defines the /api/jobs route prefix group for job query endpoints.
/// Provides shared routing and OpenAPI metadata.
/// </summary>
public sealed class JobsGroup : Group
{
    /// <summary>
    /// Configures the route group prefix and OpenAPI tag.
    /// </summary>
    public JobsGroup()
    {
        Configure("/api/jobs", ep =>
        {
            ep.Description(x => x.WithTags("Jobs"));
        });
    }
}

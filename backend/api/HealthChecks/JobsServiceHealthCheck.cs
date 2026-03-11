using Microsoft.Extensions.Diagnostics.HealthChecks;
using PortalJobSystem.JobsService;

namespace FileOperationsApi.HealthChecks;

/// <summary>
/// Health check that verifies the Jobs Service (Redis) is accessible.
/// </summary>
public sealed class JobsServiceHealthCheck : IHealthCheck
{
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// Initializes a new instance of <see cref="JobsServiceHealthCheck"/>.
    /// </summary>
    public JobsServiceHealthCheck(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var jobsService = scope.ServiceProvider.GetRequiredService<IJobsService>();
            await jobsService.GetJobAsync(Guid.Empty, cancellationToken);
            return HealthCheckResult.Healthy("Jobs service is accessible");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Jobs service is not accessible", ex);
        }
    }
}

using Polly;
using Polly.Retry;

namespace PortalJobSystem.Workers.Resilience;

/// <summary>
/// Configures Polly v8 resilience pipelines for transient infrastructure retries (spec §9.4).
/// Applies to IJobsService calls, SQL writes, and Event Grid publishes — NOT file operations.
/// </summary>
public static class ResiliencePolicies
{
    /// <summary>
    /// The key used to register/resolve the infrastructure retry pipeline from DI.
    /// </summary>
    public const string InfrastructureRetryKey = "infrastructure-retry";

    /// <summary>
    /// Creates the standard infrastructure retry pipeline with exponential backoff and jitter.
    /// </summary>
    /// <returns>A configured <see cref="ResiliencePipeline"/>.</returns>
    public static ResiliencePipeline CreateInfrastructureRetryPipeline()
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromMilliseconds(500),
                MaxDelay = TimeSpan.FromSeconds(8),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true
            })
            .Build();
    }
}

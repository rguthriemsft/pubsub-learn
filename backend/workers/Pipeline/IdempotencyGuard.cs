using Microsoft.Extensions.Logging;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;

namespace PortalJobSystem.Workers.Pipeline;

/// <summary>
/// Checks job state before processing to ensure idempotent handling of
/// duplicate Event Grid deliveries (spec §8.1).
/// </summary>
public sealed class IdempotencyGuard
{
    private readonly IJobsService _jobsService;
    private readonly ILogger<IdempotencyGuard> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="IdempotencyGuard"/>.
    /// </summary>
    public IdempotencyGuard(IJobsService jobsService, ILogger<IdempotencyGuard> logger)
    {
        _jobsService = jobsService ?? throw new ArgumentNullException(nameof(jobsService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Checks whether the job should be processed.
    /// </summary>
    /// <param name="jobId">The job ID to check.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if the job should be processed (state is Submitted); <c>false</c> to skip.</returns>
    public async Task<bool> ShouldProcessAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await _jobsService.GetJobAsync(jobId, cancellationToken);

        if (job is null)
        {
            _logger.LogWarning("Job {JobId} not found, skipping", jobId);
            return false;
        }

        switch (job.State)
        {
            case JobState.Submitted:
                return true;

            case JobState.Processing:
            case JobState.Completed:
            case JobState.Failed:
                _logger.LogInformation("Job {JobId} already in {CurrentState}, skipping", jobId, job.State);
                return false;

            default:
                _logger.LogWarning("Job {JobId} in unexpected state {CurrentState}, skipping", jobId, job.State);
                return false;
        }
    }
}

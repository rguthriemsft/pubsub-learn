namespace PortalJobSystem.JobsService.Exceptions;

/// <summary>
/// Thrown when a state transition fails after exhausting optimistic
/// locking retries due to concurrent modifications.
/// </summary>
public sealed class ConcurrentStateTransitionException : InvalidOperationException
{
    /// <summary>The job ID that the transition was attempted on.</summary>
    public Guid JobId { get; }

    /// <summary>The number of retry attempts that were exhausted.</summary>
    public int AttemptsExhausted { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="ConcurrentStateTransitionException"/>.
    /// </summary>
    /// <param name="jobId">The job ID.</param>
    /// <param name="attemptsExhausted">The number of retry attempts exhausted.</param>
    public ConcurrentStateTransitionException(
        Guid jobId, int attemptsExhausted)
        : base($"Concurrent state transition conflict for job {jobId} after {attemptsExhausted} attempts")
    {
        JobId = jobId;
        AttemptsExhausted = attemptsExhausted;
    }
}

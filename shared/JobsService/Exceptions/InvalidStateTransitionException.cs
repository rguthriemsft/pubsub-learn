using PortalJobSystem.JobsService.Models;

namespace PortalJobSystem.JobsService.Exceptions;

/// <summary>
/// Thrown when a requested job state transition violates the state machine rules.
/// </summary>
public sealed class InvalidStateTransitionException : InvalidOperationException
{
    /// <summary>The job ID that the transition was attempted on.</summary>
    public Guid JobId { get; }

    /// <summary>The current state of the job at the time of the attempt.</summary>
    public JobState CurrentState { get; }

    /// <summary>The state that was requested but is not allowed.</summary>
    public JobState RequestedState { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="InvalidStateTransitionException"/>.
    /// </summary>
    /// <param name="jobId">The job ID.</param>
    /// <param name="currentState">The current state of the job.</param>
    /// <param name="requestedState">The requested (invalid) target state.</param>
    public InvalidStateTransitionException(
        Guid jobId, JobState currentState, JobState requestedState)
        : base($"Invalid state transition for job {jobId}: {currentState} → {requestedState}")
    {
        JobId = jobId;
        CurrentState = currentState;
        RequestedState = requestedState;
    }
}

namespace PortalJobSystem.JobsService.Models;

/// <summary>
/// Represents the lifecycle state of a job in the system.
/// State transitions are enforced by <see cref="StateMachine"/>.
/// </summary>
public enum JobState
{
    /// <summary>Job has been created and is awaiting processing.</summary>
    Submitted,

    /// <summary>Job is actively being processed by a worker.</summary>
    Processing,

    /// <summary>Job has completed successfully. Terminal state.</summary>
    Completed,

    /// <summary>Job has failed. Terminal state.</summary>
    Failed
}

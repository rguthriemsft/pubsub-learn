namespace PortalJobSystem.JobsService.Models;

/// <summary>
/// Pure validation logic for the job state machine.
/// Enforces the transition matrix defined in spec §6.
/// </summary>
public static class StateMachine
{
    /// <summary>
    /// Determines whether a state transition is valid per the state machine rules.
    /// </summary>
    /// <param name="currentState">The current state of the job.</param>
    /// <param name="newState">The requested target state.</param>
    /// <returns><c>true</c> if the transition is allowed; <c>false</c> otherwise.</returns>
    public static bool IsValidTransition(JobState currentState, JobState newState) =>
        (currentState, newState) switch
        {
            (JobState.Submitted, JobState.Processing) => true,
            (JobState.Processing, JobState.Completed) => true,
            (JobState.Processing, JobState.Failed) => true,
            _ => false
        };
}

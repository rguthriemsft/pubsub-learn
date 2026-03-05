# Contract: Custom Exceptions

**Feature**: Jobs Service
**Spec Reference**: §5.3

---

## InvalidStateTransitionException

Thrown when `UpdateStateAsync` detects an invalid state transition
per the state machine (spec §6).

```csharp
/// <summary>
/// Thrown when a requested job state transition violates the state machine rules.
/// </summary>
public sealed class InvalidStateTransitionException : InvalidOperationException
{
    public Guid JobId { get; }
    public JobState CurrentState { get; }
    public JobState RequestedState { get; }

    public InvalidStateTransitionException(
        Guid jobId, JobState currentState, JobState requestedState)
        : base($"Invalid state transition for job {jobId}: " +
               $"{currentState} → {requestedState}")
    {
        JobId = jobId;
        CurrentState = currentState;
        RequestedState = requestedState;
    }
}
```

## ConcurrentStateTransitionException

Thrown when `UpdateStateAsync` exhausts its WATCH/MULTI/EXEC retry
budget (3 attempts) due to concurrent modifications.

```csharp
/// <summary>
/// Thrown when a state transition fails after exhausting optimistic
/// locking retries due to concurrent modifications.
/// </summary>
public sealed class ConcurrentStateTransitionException : InvalidOperationException
{
    public Guid JobId { get; }
    public int AttemptsExhausted { get; }

    public ConcurrentStateTransitionException(
        Guid jobId, int attemptsExhausted)
        : base($"Concurrent state transition conflict for job {jobId} " +
               $"after {attemptsExhausted} attempts")
    {
        JobId = jobId;
        AttemptsExhausted = attemptsExhausted;
    }
}
```

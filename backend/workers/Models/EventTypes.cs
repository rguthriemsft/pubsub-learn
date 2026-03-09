namespace PortalJobSystem.Workers.Models;

/// <summary>
/// Event Grid event type constants for job lifecycle events (spec §9.1).
/// </summary>
public static class EventTypes
{
    /// <summary>Event type published when a job begins processing.</summary>
    public const string JobStarted = "PortalJobSystem.Jobs.JobStarted";

    /// <summary>Event type published when a job finishes successfully.</summary>
    public const string JobCompleted = "PortalJobSystem.Jobs.JobCompleted";

    /// <summary>Event type published when a job fails.</summary>
    public const string JobFailed = "PortalJobSystem.Jobs.JobFailed";

    /// <summary>Event type expected on incoming job creation events.</summary>
    public const string JobCreated = "PortalJobSystem.Jobs.JobCreated";

    /// <summary>The data version used for all published events.</summary>
    public const string DataVersion = "1.0";
}

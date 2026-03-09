using System.Diagnostics;

namespace PortalJobSystem.Workers.Diagnostics;

/// <summary>
/// Custom <see cref="ActivitySource"/> for the file workers project.
/// Emits trace spans for the job processing pipeline so they appear
/// in the Aspire Dashboard and any connected OpenTelemetry collector.
/// </summary>
public static class WorkerActivitySource
{
    /// <summary>
    /// The logical name for the worker activity source, used for OpenTelemetry registration.
    /// </summary>
    public const string Name = "PortalJobSystem.Workers";

    /// <summary>
    /// The shared <see cref="ActivitySource"/> instance for creating trace activities.
    /// </summary>
    public static readonly ActivitySource Source = new(Name);
}

using System.Diagnostics;

namespace FileOperationsApi.Diagnostics;

/// <summary>
/// Custom <see cref="ActivitySource"/> for the File Operations API.
/// Emits trace spans visible in the Aspire Dashboard and any connected OpenTelemetry collector.
/// </summary>
public static class ApiActivitySource
{
    /// <summary>
    /// The logical name for the API activity source, used for OpenTelemetry registration.
    /// </summary>
    public const string Name = "PortalJobSystem.Api";

    /// <summary>
    /// The shared <see cref="ActivitySource"/> instance for creating trace activities.
    /// </summary>
    public static readonly ActivitySource Source = new(Name);
}

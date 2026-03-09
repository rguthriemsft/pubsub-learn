using Azure.Messaging.EventGrid;

namespace PortalJobSystem.Workers.Services;

/// <summary>
/// Publishes lifecycle events (JobStarted, JobCompleted, JobFailed) to Azure Event Grid.
/// Worker-local copy of the interface — workers do NOT reference the API project.
/// </summary>
public interface IEventGridPublisher
{
    /// <summary>
    /// Publishes an event to the configured Event Grid topic.
    /// </summary>
    /// <param name="eventGridEvent">The event to publish.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SendEventAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default);
}

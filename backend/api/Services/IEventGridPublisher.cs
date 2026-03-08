using Azure.Messaging.EventGrid;

namespace FileOperationsApi.Services;

/// <summary>
/// Publishes <c>JobCreated</c> events to Azure Event Grid.
/// Abstracts the Event Grid SDK to support testing and DI.
/// </summary>
public interface IEventGridPublisher
{
    /// <summary>
    /// Publishes a <c>JobCreated</c> event to Event Grid.
    /// </summary>
    /// <param name="eventGridEvent">The event to publish.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SendEventAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default);
}

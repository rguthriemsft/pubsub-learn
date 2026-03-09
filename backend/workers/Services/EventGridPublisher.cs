using Azure.Messaging.EventGrid;

namespace PortalJobSystem.Workers.Services;

/// <summary>
/// Publishes events to Azure Event Grid using the <see cref="EventGridPublisherClient"/> SDK.
/// Registered as a singleton — the underlying client is thread-safe.
/// </summary>
public sealed class EventGridPublisher : IEventGridPublisher
{
    private readonly EventGridPublisherClient _client;

    /// <summary>
    /// Initializes a new instance of <see cref="EventGridPublisher"/>.
    /// </summary>
    /// <param name="client">The Azure SDK Event Grid publisher client.</param>
    public EventGridPublisher(EventGridPublisherClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public async Task SendEventAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default)
    {
        await _client.SendEventAsync(eventGridEvent, cancellationToken);
    }
}

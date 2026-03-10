using Azure.Messaging.EventGrid;

namespace FileOperationsApi.Services;

/// <summary>
/// Local development stub that logs events instead of publishing to Event Grid.
/// Registered when no <c>EventGrid:TopicEndpoint</c> is configured.
/// </summary>
public sealed class LocalEventGridPublisher : IEventGridPublisher
{
    private readonly ILogger<LocalEventGridPublisher> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="LocalEventGridPublisher"/>.
    /// </summary>
    public LocalEventGridPublisher(ILogger<LocalEventGridPublisher> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task SendEventAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Local Event Grid stub — EventType={EventType}, Subject={Subject}, Id={Id}",
            eventGridEvent.EventType,
            eventGridEvent.Subject,
            eventGridEvent.Id);
        return Task.CompletedTask;
    }
}

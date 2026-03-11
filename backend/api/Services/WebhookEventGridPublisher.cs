using System.Net.Http.Json;
using System.Text.Json;
using Azure.Messaging.EventGrid;

namespace FileOperationsApi.Services;

/// <summary>
/// Publishes events to Azure Functions Event Grid trigger via HTTP webhook.
/// Mimics real Azure Event Grid webhook delivery for local development and integration testing.
/// </summary>
public sealed class WebhookEventGridPublisher : IEventGridPublisher
{
    private readonly HttpClient _httpClient;
    private readonly string _webhookUrl;
    private readonly ILogger<WebhookEventGridPublisher> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="WebhookEventGridPublisher"/>.
    /// </summary>
    /// <param name="httpClient">HTTP client for webhook POST requests.</param>
    /// <param name="webhookUrl">Full webhook URL including function name query parameter.</param>
    /// <param name="logger">Logger instance.</param>
    public WebhookEventGridPublisher(
        HttpClient httpClient,
        string webhookUrl,
        ILogger<WebhookEventGridPublisher> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _webhookUrl = webhookUrl ?? throw new ArgumentNullException(nameof(webhookUrl));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task SendEventAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default)
    {
        // Azure Event Grid webhook format: JSON array of events
        var webhookPayload = new[]
        {
            new
            {
                id = eventGridEvent.Id,
                subject = eventGridEvent.Subject,
                eventType = eventGridEvent.EventType,
                dataVersion = eventGridEvent.DataVersion,
                eventTime = eventGridEvent.EventTime,
                data = JsonSerializer.Deserialize<JsonElement>(eventGridEvent.Data.ToString())
            }
        };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, _webhookUrl);
            request.Content = JsonContent.Create(webhookPayload);
            request.Headers.Add("aeg-event-type", "Notification");

            var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Webhook delivery failed — EventType={EventType}, Subject={Subject}, StatusCode={StatusCode}, Url={WebhookUrl}",
                    eventGridEvent.EventType,
                    eventGridEvent.Subject,
                    (int)response.StatusCode,
                    _webhookUrl);
            }
            else
            {
                _logger.LogInformation(
                    "Webhook delivered — EventType={EventType}, Subject={Subject}, Url={WebhookUrl}",
                    eventGridEvent.EventType,
                    eventGridEvent.Subject,
                    _webhookUrl);
            }
        }
        catch (Exception ex)
        {
            // Fire-and-forget behavior — log error but don't throw (matches LocalEventGridPublisher)
            _logger.LogError(ex,
                "Webhook delivery exception — EventType={EventType}, Subject={Subject}, Url={WebhookUrl}",
                eventGridEvent.EventType,
                eventGridEvent.Subject,
                _webhookUrl);
        }
    }
}

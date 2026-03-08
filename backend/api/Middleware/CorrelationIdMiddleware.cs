namespace FileOperationsApi.Middleware;

/// <summary>
/// Extracts the <c>X-Correlation-ID</c> request header or generates a new GUID.
/// Stores the value in <see cref="HttpContext.Items"/>, sets the response header,
/// and establishes an <see cref="ILogger"/> scope so all log entries include
/// the correlation ID.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="CorrelationIdMiddleware"/>.
    /// </summary>
    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Processes the HTTP request, extracting or generating a correlation ID.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var headerValue = context.Request.Headers["X-Correlation-ID"].FirstOrDefault();
        var correlationId = headerValue is not null && Guid.TryParse(headerValue, out _)
            ? headerValue
            : Guid.NewGuid().ToString();

        context.Items["CorrelationId"] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Correlation-ID"] = correlationId;
            return Task.CompletedTask;
        });

        using (_logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await _next(context);
        }
    }
}

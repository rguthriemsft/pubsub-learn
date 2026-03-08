namespace FileOperationsApi.Extensions;

/// <summary>
/// Extension methods for <see cref="HttpContext"/> providing safe access to middleware-set values.
/// </summary>
public static class HttpContextExtensions
{
    /// <summary>
    /// Retrieves the CorrelationId set by <c>CorrelationIdMiddleware</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when CorrelationId has not been set — indicates middleware ordering issue.
    /// </exception>
    public static string GetCorrelationId(this HttpContext context)
        => context.Items["CorrelationId"] as string
            ?? throw new InvalidOperationException("CorrelationId not set by middleware. Check middleware registration order.");
}

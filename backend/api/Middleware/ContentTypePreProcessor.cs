using System.Net;
using FastEndpoints;

namespace FileOperationsApi.Middleware;

/// <summary>
/// Global FastEndpoints pre-processor that returns 415 Unsupported Media Type
/// when the Content-Type header is present and its media type is not application/json (spec §5.4).
/// Media type parameters (e.g., charset=utf-8) are ignored.
/// </summary>
public sealed class ContentTypePreProcessor : IGlobalPreProcessor
{
    /// <inheritdoc />
    public async Task PreProcessAsync(IPreProcessorContext context, CancellationToken ct)
    {
        if (context.HttpContext.ResponseStarted())
            return;

        var contentType = context.HttpContext.Request.ContentType;
        if (contentType is null)
            return;

        var mediaType = contentType.Split(';', 2)[0].Trim();
        if (string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase))
            return;

        context.HttpContext.Response.StatusCode = (int)HttpStatusCode.UnsupportedMediaType;
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            type = "https://tools.ietf.org/html/rfc9110#section-15.5.16",
            title = "Unsupported Media Type",
            status = 415
        }, ct);

        context.HttpContext.MarkResponseStart();
    }
}

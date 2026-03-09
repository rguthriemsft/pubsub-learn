using System.Net;
using FastEndpoints;

namespace FileOperationsApi.Middleware;

/// <summary>
/// Global FastEndpoints pre-processor that returns 400 Bad Request
/// with "Request Body Required" when the request body is empty (spec §5.7).
/// Empty bodies must not reach the field validation step.
/// </summary>
public sealed class EmptyBodyPreProcessor : IGlobalPreProcessor
{
    /// <inheritdoc />
    public async Task PreProcessAsync(IPreProcessorContext context, CancellationToken ct)
    {
        if (context.HttpContext.ResponseStarted())
            return;

        var request = context.HttpContext.Request;

        // Only enforce body requirement for methods that carry a body (POST, PUT, PATCH)
        if (!HttpMethods.IsPost(request.Method) &&
            !HttpMethods.IsPut(request.Method) &&
            !HttpMethods.IsPatch(request.Method))
        {
            return;
        }
        if (request.ContentLength == 0 || (!request.Body.CanSeek && request.ContentLength is null or 0))
        {
            await SendEmptyBodyError(context.HttpContext, ct);
            return;
        }

        if (request.Body.CanSeek)
        {
            request.Body.Position = 0;
            if (request.Body.Length == 0)
            {
                await SendEmptyBodyError(context.HttpContext, ct);
                return;
            }

            request.Body.Position = 0;
        }
    }

    private static async Task SendEmptyBodyError(HttpContext httpContext, CancellationToken ct)
    {
        httpContext.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        httpContext.Response.ContentType = "application/json";
        await httpContext.Response.WriteAsJsonAsync(new
        {
            type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
            title = "Request Body Required",
            status = 400,
            errors = new Dictionary<string, string[]>
            {
                ["$"] = ["A non-empty JSON request body is required."]
            }
        }, ct);

        httpContext.MarkResponseStart();
    }
}

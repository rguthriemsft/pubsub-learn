using System.Text.Json;
using System.Threading.RateLimiting;
using FastEndpoints;
using FastEndpoints.Swagger;
using FileOperationsApi.Diagnostics;
using FileOperationsApi.HealthChecks;
using FileOperationsApi.Middleware;
using FileOperationsApi.Services;
using Microsoft.AspNetCore.RateLimiting;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Custom API metrics (spec: observability/telemetry.spec.md §3)
builder.Services.AddSingleton<ApiMetrics>();

// Register custom meter and activity source with OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics.AddMeter(ApiMetrics.MeterName))
    .WithTracing(tracing => tracing.AddSource(ApiActivitySource.Name));

builder.Services.AddHealthChecks()
    .AddCheck<JobsServiceHealthCheck>("jobs-service", tags: ["ready"]);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        if (allowedOrigins is null || allowedOrigins.Length == 0)
        {
            if (builder.Environment.IsDevelopment())
            {
                allowedOrigins = ["http://localhost:5173"];
            }
            else
            {
                throw new InvalidOperationException(
                    "Cors:AllowedOrigins must be configured in non-development environments.");
            }
        }
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddFastEndpoints();
builder.Services.SwaggerDocument(o =>
{
    o.DocumentSettings = s =>
    {
        s.Title = "File Operations API";
        s.Version = "v1";
        s.Description = "Asynchronous file operation endpoints for the Portal Job System. Supports move, create, upload, and delete operations.";
    };
});

// Jobs Service — Redis + SQL backed state management
builder.Services.AddJobsService(builder.Configuration);

// Event Grid publisher — priority: Webhook (local dev via Aspire) > Real EventGrid > Local stub
var eventGridEndpoint = builder.Configuration["EventGrid:TopicEndpoint"];
var webhookUrl = builder.Configuration["EventGrid:WebhookUrl"];

if (!string.IsNullOrWhiteSpace(webhookUrl))
{
    // Webhook delivery for local development (set by Aspire AppHost)
    builder.Services.AddHttpClient(nameof(WebhookEventGridPublisher), client =>
    {
        client.Timeout = TimeSpan.FromSeconds(10);
    });
    builder.Services.AddSingleton<IEventGridPublisher>(sp =>
    {
        var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
        var httpClient = httpClientFactory.CreateClient(nameof(WebhookEventGridPublisher));
        var logger = sp.GetRequiredService<ILogger<WebhookEventGridPublisher>>();
        return new WebhookEventGridPublisher(httpClient, webhookUrl, logger);
    });
}
else if (!string.IsNullOrWhiteSpace(eventGridEndpoint))
{
    // Real Azure Event Grid topic (production / Azure deployment)
    var key = builder.Configuration["EventGrid:TopicKey"]
        ?? throw new InvalidOperationException("EventGrid:TopicKey is required when TopicEndpoint is configured.");
    builder.Services.AddSingleton<IEventGridPublisher>(sp =>
    {
        var client = new Azure.Messaging.EventGrid.EventGridPublisherClient(
            new Uri(eventGridEndpoint),
            new Azure.AzureKeyCredential(key));
        return new EventGridPublisher(client);
    });
}
else
{
    // Local stub — logs events only
    builder.Services.AddSingleton<IEventGridPublisher, LocalEventGridPublisher>();
}

// Suppress X-Powered-By header
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10 MB
});

// Rate limiting — fixed-window policy with config-driven limits
var rateLimitSection = builder.Configuration.GetSection("RateLimiting");
builder.Services.AddRateLimiter(options =>
{
    var healthPaths = new HashSet<string>(["/health", "/alive", "/health/redis", "/health/ready"], StringComparer.OrdinalIgnoreCase);

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        if (healthPaths.Contains(context.Request.Path.Value ?? string.Empty))
        {
            return RateLimitPartition.GetNoLimiter("health");
        }

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitSection.GetValue("PermitLimit", 100),
                Window = TimeSpan.FromSeconds(rateLimitSection.GetValue("WindowSeconds", 60)),
                QueueLimit = rateLimitSection.GetValue("QueueLimit", 0)
            });
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            type = "https://tools.ietf.org/html/rfc6585#section-4",
            title = "Too Many Requests",
            status = 429
        }, cancellationToken);
    };
});

var app = builder.Build();

// Security headers — first in pipeline so every response is hardened (spec §security-hardening)
app.UseMiddleware<SecurityHeadersMiddleware>();

// Correlation ID middleware — extract from header or generate GUID (spec §6.2)
app.UseMiddleware<CorrelationIdMiddleware>();

// CORS must be before exception handler so error responses include CORS headers
app.UseCors();

// Cache-Control: no-store for error responses — use OnStarting to set headers before the response is flushed
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        if (context.Response.StatusCode >= 400)
        {
            context.Response.Headers.CacheControl = "no-store";
        }
        return Task.CompletedTask;
    });
    await next();
});

// Global exception handler for malformed JSON (spec §5.6)
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        if (exceptionFeature?.Error is JsonException or BadHttpRequestException)
        {
            context.Response.StatusCode = 400;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                title = "Malformed Request Body",
                status = 400,
                errors = new Dictionary<string, string[]>
                {
                    ["$"] = ["The JSON request body could not be parsed."]
                }
            });
        }
        else
        {
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                title = "Internal Server Error",
                status = 500
            });
        }
    });
});

app.UseRateLimiter();

app.UseFastEndpoints(c =>
{
    c.Errors.UseProblemDetails();
    c.Endpoints.Configurator = ep =>
    {
        ep.PreProcessor<ContentTypePreProcessor>(Order.Before);
        ep.PreProcessor<EmptyBodyPreProcessor>(Order.Before);
    };
});

app.UseSwaggerGen();

app.MapDefaultEndpoints();

// Health check endpoint — verifies Redis connectivity via IJobsService probe
app.MapGet("/health/redis", async (IJobsService jobsService, CancellationToken ct) =>
{
    try
    {
        await jobsService.GetJobAsync(Guid.Empty, ct);
        return Results.Ok(new { status = "healthy", checks = new { redis = "ok" } });
    }
    catch
    {
        return Results.Json(
            new { status = "unhealthy", checks = new { redis = "failed" } },
            statusCode: 503);
    }
}).WithTags("Health")
  .WithDescription("Verifies connectivity to Redis and returns health status.");

app.Run();

/// <summary>Enables WebApplicationFactory test host access.</summary>
public partial class Program { }

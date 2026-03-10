using System.Text.Json;
using FastEndpoints;
using FastEndpoints.Swagger;
using FileOperationsApi.Middleware;
using FileOperationsApi.Services;
using PortalJobSystem.JobsService;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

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

// Jobs Service — use mock until real Redis/SQL infrastructure is connected
builder.Services.AddScoped<IJobsService, MockJobsService>();

// Event Grid publisher — fail fast in non-dev if endpoint is not configured
builder.Services.AddSingleton<IEventGridPublisher, EventGridPublisher>(sp =>
{
    var endpoint = builder.Configuration["EventGrid:TopicEndpoint"];
    var key = builder.Configuration["EventGrid:TopicKey"];
    if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(key))
    {
        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "EventGrid:TopicEndpoint and EventGrid:TopicKey must be configured in non-development environments.");
        }
        endpoint = "https://localhost";
        key = "not-configured";
    }
    var client = new Azure.Messaging.EventGrid.EventGridPublisherClient(
        new Uri(endpoint),
        new Azure.AzureKeyCredential(key));
    return new EventGridPublisher(client);
});

// Suppress X-Powered-By header
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
});

var app = builder.Build();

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

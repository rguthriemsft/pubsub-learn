using Azure.Messaging.EventGrid;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Trace;
using Polly;
using PortalJobSystem.JobsService.Extensions;
using PortalJobSystem.Workers.Diagnostics;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Resilience;
using PortalJobSystem.Workers.Services;

var builder = FunctionsApplication.CreateBuilder(args);

// Azure Functions doesn't auto-load user-secrets; load explicitly for local development
builder.Configuration.AddUserSecrets<Program>(optional: true);

// Aspire ServiceDefaults — OpenTelemetry (traces, metrics, logs), health checks, service discovery
builder.AddServiceDefaults();

// Register the worker-specific ActivitySource so custom spans appear in the Aspire Dashboard
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(WorkerActivitySource.Name));

// Jobs Service — shared library for state management via Redis/SQL
builder.Services.AddJobsService(builder.Configuration);

// Event Grid publisher — fail fast if misconfigured in non-development environments
var eventGridEndpoint = builder.Configuration["EventGrid:TopicEndpoint"];
var eventGridKey = builder.Configuration["EventGrid:TopicKey"];
var isDevelopment = builder.Configuration["AZURE_FUNCTIONS_ENVIRONMENT"] == "Development";

if (string.IsNullOrWhiteSpace(eventGridEndpoint) || string.IsNullOrWhiteSpace(eventGridKey))
{
    if (!isDevelopment)
    {
        throw new InvalidOperationException(
            "EventGrid:TopicEndpoint and EventGrid:TopicKey are required in non-development environments. " +
            "Configure these settings in your Azure Functions app configuration.");
    }

    // Development fallback — allows local dev without EventGrid
    eventGridEndpoint ??= "https://localhost";
    eventGridKey ??= "not-configured";
}

builder.Services.AddSingleton<IEventGridPublisher>(sp =>
{
    var client = new EventGridPublisherClient(
        new Uri(eventGridEndpoint),
        new Azure.AzureKeyCredential(eventGridKey));
    return new EventGridPublisher(client);
});

// Polly resilience pipeline for transient infrastructure retries
builder.Services.AddSingleton(ResiliencePolicies.CreateInfrastructureRetryPipeline());

// Pipeline components
builder.Services.AddSingleton<EventValidator>();
builder.Services.AddScoped<IdempotencyGuard>();
builder.Services.AddSingleton<OperationDispatcher>();

// File operation handlers — registered as IFileOperationHandler for dispatch
builder.Services.AddSingleton<IFileOperationHandler, MoveFileHandler>();
builder.Services.AddSingleton<IFileOperationHandler, CreateFileHandler>();
builder.Services.AddSingleton<IFileOperationHandler, UploadFileHandler>();
builder.Services.AddSingleton<IFileOperationHandler, DeleteFileHandler>();

builder.Build().Run();

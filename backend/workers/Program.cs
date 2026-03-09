using Azure.Messaging.EventGrid;
using Microsoft.Azure.Functions.Worker.Builder;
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

// Aspire ServiceDefaults — OpenTelemetry (traces, metrics, logs), health checks, service discovery
builder.AddServiceDefaults();

// Register the worker-specific ActivitySource so custom spans appear in the Aspire Dashboard
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(WorkerActivitySource.Name));

// Jobs Service — shared library for state management via Redis/SQL
builder.Services.AddJobsService(builder.Configuration);

// Event Grid publisher — worker-local implementation
builder.Services.AddSingleton<IEventGridPublisher>(sp =>
{
    var endpoint = builder.Configuration["EventGrid:TopicEndpoint"] ?? "https://localhost";
    var key = builder.Configuration["EventGrid:TopicKey"] ?? "not-configured";
    var client = new EventGridPublisherClient(
        new Uri(endpoint),
        new Azure.AzureKeyCredential(key));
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

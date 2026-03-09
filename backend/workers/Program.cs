using Azure.Messaging.EventGrid;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Polly;
using PortalJobSystem.JobsService.Extensions;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Resilience;
using PortalJobSystem.Workers.Services;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        // Jobs Service — shared library for state management via Redis/SQL
        services.AddJobsService(context.Configuration);

        // Event Grid publisher — worker-local implementation
        services.AddSingleton<IEventGridPublisher>(sp =>
        {
            var endpoint = context.Configuration["EventGrid:TopicEndpoint"] ?? "https://localhost";
            var key = context.Configuration["EventGrid:TopicKey"] ?? "not-configured";
            var client = new EventGridPublisherClient(
                new Uri(endpoint),
                new Azure.AzureKeyCredential(key));
            return new EventGridPublisher(client);
        });

        // Polly resilience pipeline for transient infrastructure retries
        services.AddSingleton(ResiliencePolicies.CreateInfrastructureRetryPipeline());

        // Pipeline components
        services.AddSingleton<EventValidator>();
        services.AddScoped<IdempotencyGuard>();
        services.AddSingleton<OperationDispatcher>();

        // File operation handlers — registered as IFileOperationHandler for dispatch
        services.AddSingleton<IFileOperationHandler, MoveFileHandler>();
        services.AddSingleton<IFileOperationHandler, CreateFileHandler>();
        services.AddSingleton<IFileOperationHandler, UploadFileHandler>();
        services.AddSingleton<IFileOperationHandler, DeleteFileHandler>();
    })
    .Build();

host.Run();

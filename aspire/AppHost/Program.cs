var builder = DistributedApplication.CreateBuilder(args);

var redis = builder.AddRedis("redis")
    .WithoutHttpsCertificate();

var creationSql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SqlScripts", "init-jobs-table.sql"));

var sql = builder.AddSqlServer("sql")
    .AddDatabase("SqlDatabase", "portaldb")
    .WithCreationScript(creationSql);

var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator();

var blobs = storage.AddBlobs("AzureWebJobsStorage");

var api = builder.AddProject<Projects.FileOperationsApi>("file-operations-api")
    .WithReference(redis)
    .WithReference(sql)
    .WaitFor(redis)
    .WaitFor(sql)
    .WithEndpoint("https", e => e.Port = 7031)
    .WithExternalHttpEndpoints();

var workers = builder.AddProject<Projects.PortalJobSystem_Workers>("file-workers")
    .WithReference(redis)
    .WithReference(sql)
    .WithReference(blobs)
    .WaitFor(redis)
    .WaitFor(sql)
    .WaitFor(storage);

// For real Event Grid development: comment out WebhookUrl so the API publishes
// to the real Azure Event Grid Topic (configured via user-secrets).
// Uncomment for local-only webhook delivery without Azure resources.
// api.WithEnvironment("EventGrid__WebhookUrl",
//     "http://localhost:7071/runtime/webhooks/EventGrid?functionName=FileOperationFunction");
api.WaitFor(workers);

builder.AddViteApp("portal", "../../portal")
    .WithNpm()
    .WithReference(api)
    .WaitFor(api)
    .WithEndpoint("http", e => e.Port = 5173)
    .WithExternalHttpEndpoints();

builder.Build().Run();

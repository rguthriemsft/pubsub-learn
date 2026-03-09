var builder = DistributedApplication.CreateBuilder(args);

var redis = builder.AddRedis("redis");

var api = builder.AddProject<Projects.FileOperationsApi>("file-operations-api")
    .WithReference(redis);

var workers = builder.AddProject<Projects.PortalJobSystem_Workers>("file-workers")
    .WithReference(redis);

builder.Build().Run();

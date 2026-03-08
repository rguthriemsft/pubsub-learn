var builder = DistributedApplication.CreateBuilder(args);

var redis = builder.AddRedis("redis");

var api = builder.AddProject<Projects.FileOperationsApi>("file-operations-api")
    .WithReference(redis);

builder.Build().Run();

var builder = DistributedApplication.CreateBuilder(args);

var redis = builder.AddRedis("redis");

var sql = builder.AddSqlServer("sql")
    .AddDatabase("portaldb");

var api = builder.AddProject<Projects.FileOperationsApi>("file-operations-api")
    .WithReference(redis)
    .WithReference(sql)
    .WaitFor(redis)
    .WaitFor(sql);

var workers = builder.AddProject<Projects.PortalJobSystem_Workers>("file-workers")
    .WithReference(redis)
    .WithReference(sql)
    .WaitFor(redis)
    .WaitFor(sql);

builder.AddNpmApp("portal", "../../portal", "dev")
    .WithReference(api)
    .WaitFor(api)
    .WithHttpEndpoint(port: 5173, env: "PORT")
    .WithExternalHttpEndpoints();

builder.Build().Run();

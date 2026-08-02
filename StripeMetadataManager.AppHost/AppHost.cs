var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.StripeMetadataManager_Web>("web")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health");

builder.Build().Run();

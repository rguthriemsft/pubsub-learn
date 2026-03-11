using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FileOperations.Contract.Tests;

/// <summary>
/// Custom WebApplicationFactory that provides dummy connection strings for contract testing.
/// The real JobsService and EventGridPublisher are replaced via ConfigureTestServices in each test,
/// so these connection strings are never actually used — they just prevent AddJobsService from
/// throwing during DI registration.
/// </summary>
public class TestApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Redis", "localhost:6379");
        builder.UseSetting("ConnectionStrings:SqlDatabase",
            "Server=localhost;Database=test;TrustServerCertificate=True;");
    }
}

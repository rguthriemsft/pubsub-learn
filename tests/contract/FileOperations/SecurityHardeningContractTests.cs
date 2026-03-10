using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using PortalJobSystem.JobsService;

namespace FileOperations.Contract.Tests;

/// <summary>
/// Contract tests for security hardening: verifies security response headers
/// and rate limiting behaviour per the security-hardening spec.
/// </summary>
public class SecurityHardeningContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    /// <summary>Expected security headers and their values.</summary>
    private static readonly (string Header, string Value)[] SecurityHeaders =
    [
        ("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'"),
        ("X-Content-Type-Options", "nosniff"),
        ("X-Frame-Options", "DENY"),
        ("Referrer-Policy", "strict-origin-when-cross-origin"),
        ("Permissions-Policy", "camera=(), microphone=(), geolocation=()")
    ];

    public SecurityHardeningContractTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient CreateTestClient(int permitLimit = 100, int windowSeconds = 60)
    {
        var mockJobsService = Substitute.For<IJobsService>();

        return _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<IJobsService>(_ => mockJobsService);
            });
            builder.UseSetting("RateLimiting:PermitLimit", permitLimit.ToString());
            builder.UseSetting("RateLimiting:WindowSeconds", windowSeconds.ToString());
            builder.UseSetting("RateLimiting:QueueLimit", "0");
        }).CreateClient();
    }

    // --- Security headers on successful responses ---

    [Theory]
    [InlineData("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'")]
    [InlineData("X-Content-Type-Options", "nosniff")]
    [InlineData("X-Frame-Options", "DENY")]
    [InlineData("Referrer-Policy", "strict-origin-when-cross-origin")]
    [InlineData("Permissions-Policy", "camera=(), microphone=(), geolocation=()")]
    public async Task SuccessResponse_IncludesSecurityHeader(string header, string expectedValue)
    {
        var client = CreateTestClient();

        var response = await client.GetAsync("/api/files/status");

        Assert.True(response.Headers.Contains(header), $"Response missing header: {header}");
        Assert.Equal(expectedValue, response.Headers.GetValues(header).First());
    }

    // --- Security headers on error responses ---

    [Theory]
    [InlineData("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'")]
    [InlineData("X-Content-Type-Options", "nosniff")]
    [InlineData("X-Frame-Options", "DENY")]
    [InlineData("Referrer-Policy", "strict-origin-when-cross-origin")]
    [InlineData("Permissions-Policy", "camera=(), microphone=(), geolocation=()")]
    public async Task ErrorResponse_IncludesSecurityHeader(string header, string expectedValue)
    {
        var client = CreateTestClient();

        // GET on a POST-only endpoint triggers a 405
        var response = await client.GetAsync("/api/files/move");

        Assert.True((int)response.StatusCode >= 400, "Expected an error status code");
        Assert.True(response.Headers.Contains(header), $"Error response missing header: {header}");
        Assert.Equal(expectedValue, response.Headers.GetValues(header).First());
    }

    // --- Security headers on health endpoint ---

    [Theory]
    [InlineData("Content-Security-Policy")]
    [InlineData("X-Content-Type-Options")]
    [InlineData("X-Frame-Options")]
    [InlineData("Referrer-Policy")]
    [InlineData("Permissions-Policy")]
    public async Task HealthEndpoint_IncludesSecurityHeader(string header)
    {
        var client = CreateTestClient();

        var response = await client.GetAsync("/health");

        Assert.True(response.Headers.Contains(header) ||
                     response.Content.Headers.Contains(header),
                     $"Health endpoint missing header: {header}");
    }

    // --- Rate limiting returns 429 ---

    [Fact]
    public async Task RateLimiter_Returns429WhenLimitExceeded()
    {
        // Use a very tight limit so we can exceed it quickly
        var client = CreateTestClient(permitLimit: 2, windowSeconds: 60);

        HttpResponseMessage? rateLimitedResponse = null;

        for (var i = 0; i < 5; i++)
        {
            var response = await client.GetAsync("/api/files/status");
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                rateLimitedResponse = response;
                break;
            }
        }

        Assert.NotNull(rateLimitedResponse);
        Assert.Equal(HttpStatusCode.TooManyRequests, rateLimitedResponse!.StatusCode);
    }

    // --- 429 response body is problem details ---

    [Fact]
    public async Task RateLimiter_429ResponseContainsProblemDetails()
    {
        var client = CreateTestClient(permitLimit: 1, windowSeconds: 60);

        // First request consumes the single permit
        await client.GetAsync("/api/files/status");

        // Second request should be rate limited
        var response = await client.GetAsync("/api/files/status");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var body = JsonDocument.Parse(json).RootElement;
        Assert.Equal(429, body.GetProperty("status").GetInt32());
        Assert.Equal("Too Many Requests", body.GetProperty("title").GetString());
    }

    // --- Health endpoints are exempt from rate limiting ---

    [Fact]
    public async Task HealthEndpoint_NotRateLimited()
    {
        // Permit limit of 1 — API requests would be blocked after the first
        var client = CreateTestClient(permitLimit: 1, windowSeconds: 60);

        // Exhaust the API rate limit
        await client.GetAsync("/api/files/status");

        // Health endpoint should still respond successfully
        var response = await client.GetAsync("/health");

        Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    // --- Security headers present on 429 responses ---

    [Fact]
    public async Task RateLimitedResponse_IncludesSecurityHeaders()
    {
        var client = CreateTestClient(permitLimit: 1, windowSeconds: 60);

        // Exhaust rate limit
        await client.GetAsync("/api/files/status");

        var response = await client.GetAsync("/api/files/status");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);

        foreach (var (header, expectedValue) in SecurityHeaders)
        {
            Assert.True(response.Headers.Contains(header), $"429 response missing header: {header}");
            Assert.Equal(expectedValue, response.Headers.GetValues(header).First());
        }
    }
}

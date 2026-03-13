using Azure.Messaging.EventGrid;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Polly;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Sql;
using PortalJobSystem.Workers.Functions;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.IntegrationTests.Builders;
using PortalJobSystem.Workers.IntegrationTests.Fixtures;
using PortalJobSystem.Workers.Pipeline;
using PortalJobSystem.Workers.Services;
using JobsServiceImpl = PortalJobSystem.JobsService.JobsService;

namespace PortalJobSystem.Workers.IntegrationTests;

/// <summary>
/// Integration tests validating malformed and invalid event handling
/// (spec §2.12, Constitution §10.2, tasks T027–T031).
/// </summary>
public sealed class WorkerMalformedEventTests :
    IClassFixture<RedisContainerFixture>,
    IClassFixture<SqlContainerFixture>
{
    private readonly EventValidator _validator = new();
    private readonly FileOperationFunction _function;
    private readonly List<EventGridEvent> _publishedEvents = [];

    public WorkerMalformedEventTests(
        RedisContainerFixture redisFixture,
        SqlContainerFixture sqlFixture)
    {
        var redis = redisFixture.CreateRedisJobRepository();
        var sql = new SqlJobFallbackReader(
            new SqlJobFallbackReader.Options(sqlFixture.GetConnectionString()));
        var jobsService = new JobsServiceImpl(redis, sql, NullLogger<JobsServiceImpl>.Instance);

        var publisher = Substitute.For<IEventGridPublisher>();
        publisher
            .SendEventAsync(Arg.Do<EventGridEvent>(e => _publishedEvents.Add(e)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var guard = new IdempotencyGuard(jobsService, NullLogger<IdempotencyGuard>.Instance);
        var handler = new MoveFileHandler(NullLogger<MoveFileHandler>.Instance);
        var dispatcher = new OperationDispatcher([handler]);

        _function = new FileOperationFunction(
            _validator, guard, dispatcher, jobsService,
            publisher, ResiliencePipeline.Empty,
            NullLogger<FileOperationFunction>.Instance);
    }

    [Theory]
    [InlineData("jobId")]
    [InlineData("jobType")]
    [InlineData("correlationId")]
    [InlineData("parameters")]
    public void MissingRequiredEventFields_ValidationRejects(string fieldName)
    {
        var evt = TestEventBuilder.CreateJobCreatedEventMissingField(fieldName);

        var result = _validator.Validate(evt);

        Assert.False(result.IsValid);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void WrongEventType_ValidationRejects()
    {
        var evt = TestEventBuilder.CreateEventWithWrongType();

        var result = _validator.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("eventType", result.Error!);
    }

    [Fact]
    public void InvalidDataVersion_ValidationRejects()
    {
        var evt = TestEventBuilder.CreateEventWithInvalidVersion();

        var result = _validator.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("dataVersion", result.Error!);
    }

    [Fact]
    public async Task MalformedJsonPayload_GracefulErrorHandling()
    {
        var evt = TestEventBuilder.CreateMalformedPayload();

        // Pipeline should handle gracefully — no unhandled exception
        await _function.RunAsync(evt, CancellationToken.None);

        Assert.Empty(_publishedEvents);
    }
}

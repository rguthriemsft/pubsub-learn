using System.Diagnostics;
using System.Diagnostics.Metrics;
using FileOperationsApi.Diagnostics;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using PortalJobSystem.Workers.Diagnostics;

namespace PortalJobSystem.Observability.IntegrationTests;

public sealed class TelemetryValidationTests : IDisposable
{
    private readonly List<Activity> _exportedActivities = [];
    private readonly List<Metric> _exportedMetrics = [];
    private readonly TracerProvider _tracerProvider;
    private readonly MeterProvider _meterProvider;
    private readonly IMeterFactory _meterFactory;

    public TelemetryValidationTests()
    {
        _tracerProvider = Sdk.CreateTracerProviderBuilder()
            .AddSource(ApiActivitySource.Name)
            .AddSource(WorkerActivitySource.Name)
            .AddInMemoryExporter(_exportedActivities)
            .Build()!;

        _meterFactory = new TestMeterFactory();

        _meterProvider = Sdk.CreateMeterProviderBuilder()
            .AddMeter(ApiMetrics.MeterName)
            .AddInMemoryExporter(_exportedMetrics)
            .Build()!;
    }

    public void Dispose()
    {
        _tracerProvider.Dispose();
        _meterProvider.Dispose();
        if (_meterFactory is IDisposable disposable)
            disposable.Dispose();
    }

    [Fact]
    public void JobCreation_EmitsTraceSpan_WithCorrelationIdTag()
    {
        var correlationId = Guid.NewGuid();

        using var activity = ApiActivitySource.Source.StartActivity("CreateJob");
        Assert.NotNull(activity);
        activity.SetTag("correlationId", correlationId.ToString());
        activity.SetTag("job.type", "move");
        activity.SetStatus(ActivityStatusCode.Ok);
        activity.Stop();

        _tracerProvider.ForceFlush();

        var spans = _exportedActivities
            .Where(a => a.DisplayName == "CreateJob")
            .ToList();

        Assert.NotEmpty(spans);

        var span = spans.First();
        var tagValue = span.GetTagItem("correlationId")?.ToString();
        Assert.NotNull(tagValue);
        Assert.True(Guid.TryParse(tagValue, out var parsed));
        Assert.Equal(correlationId, parsed);
    }

    [Fact]
    public void WorkerProcessing_EmitsDurationMetric_ForFileOperation()
    {
        var apiMetrics = new ApiMetrics(_meterFactory);

        apiMetrics.RecordRequestDuration("files/move", 125.5);
        apiMetrics.RecordRequestDuration("files/move", 230.0);

        _meterProvider.ForceFlush();

        var durationMetrics = _exportedMetrics
            .Where(m => m.Name == "api.request.duration")
            .ToList();

        Assert.NotEmpty(durationMetrics);
    }

    [Fact]
    public void WorkerProcessing_EmitsTraceSpan_ForFileOperation()
    {
        using var activity = WorkerActivitySource.Source.StartActivity("ProcessJobEvent");
        Assert.NotNull(activity);

        var jobId = Guid.NewGuid();
        activity.SetTag("job.id", jobId.ToString());
        activity.SetTag("job.type", "move");

        using var executeActivity = WorkerActivitySource.Source.StartActivity("Execute.move");
        executeActivity?.SetStatus(ActivityStatusCode.Ok);
        executeActivity?.Stop();

        activity.SetStatus(ActivityStatusCode.Ok);
        activity.Stop();

        _tracerProvider.ForceFlush();

        var processSpans = _exportedActivities
            .Where(a => a.DisplayName == "ProcessJobEvent")
            .ToList();
        Assert.NotEmpty(processSpans);
        Assert.Equal(jobId.ToString(), processSpans.First().GetTagItem("job.id")?.ToString());

        var executeSpans = _exportedActivities
            .Where(a => a.DisplayName == "Execute.move")
            .ToList();
        Assert.NotEmpty(executeSpans);
    }

    [Fact]
    public void ErrorCondition_EmitsTraceSpan_WithErrorStatus()
    {
        using var activity = WorkerActivitySource.Source.StartActivity("ProcessJobEvent");
        Assert.NotNull(activity);

        var jobId = Guid.NewGuid();
        activity.SetTag("job.id", jobId.ToString());
        activity.SetTag("job.type", "move");
        activity.SetTag("job.correlationId", Guid.NewGuid().ToString());
        activity.SetStatus(ActivityStatusCode.Error, "FILE_NOT_FOUND: Source file does not exist");
        activity.Stop();

        _tracerProvider.ForceFlush();

        var errorSpans = _exportedActivities
            .Where(a => a.DisplayName == "ProcessJobEvent" && a.Status == ActivityStatusCode.Error)
            .ToList();

        Assert.NotEmpty(errorSpans);

        var span = errorSpans.First();
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Contains("FILE_NOT_FOUND", span.StatusDescription);
        Assert.NotNull(span.GetTagItem("job.id"));
        Assert.NotNull(span.GetTagItem("job.type"));
        Assert.NotNull(span.GetTagItem("job.correlationId"));
    }

    [Fact]
    public void CorrelationId_PresentInTraceContext_AcrossServiceBoundaries()
    {
        var correlationId = Guid.NewGuid();

        // Simulate API creating a span
        using var apiActivity = ApiActivitySource.Source.StartActivity(
            "CreateJob", ActivityKind.Server);
        Assert.NotNull(apiActivity);
        apiActivity.SetTag("correlationId", correlationId.ToString());

        var sharedTraceId = apiActivity.TraceId;

        // Simulate Worker processing under the same trace context
        using var workerActivity = WorkerActivitySource.Source.StartActivity(
            "ProcessJobEvent", ActivityKind.Consumer, apiActivity.Context);
        Assert.NotNull(workerActivity);
        workerActivity.SetTag("job.correlationId", correlationId.ToString());
        workerActivity.Stop();

        apiActivity.Stop();

        _tracerProvider.ForceFlush();

        var apiSpans = _exportedActivities
            .Where(a => a.Source.Name == ApiActivitySource.Name && a.DisplayName == "CreateJob")
            .ToList();
        var workerSpans = _exportedActivities
            .Where(a => a.Source.Name == WorkerActivitySource.Name && a.DisplayName == "ProcessJobEvent")
            .ToList();

        Assert.NotEmpty(apiSpans);
        Assert.NotEmpty(workerSpans);

        Assert.Equal(sharedTraceId, apiSpans.First().TraceId);
        Assert.Equal(sharedTraceId, workerSpans.First().TraceId);

        Assert.Equal(
            correlationId.ToString(),
            apiSpans.First().GetTagItem("correlationId")?.ToString());
        Assert.Equal(
            correlationId.ToString(),
            workerSpans.First().GetTagItem("job.correlationId")?.ToString());
    }

    /// <summary>
    /// Minimal IMeterFactory for creating meters in test context outside DI.
    /// </summary>
    private sealed class TestMeterFactory : IMeterFactory
    {
        private readonly List<Meter> _meters = [];

        public Meter Create(MeterOptions options)
        {
            var meter = new Meter(options.Name, options.Version);
            _meters.Add(meter);
            return meter;
        }

        public void Dispose()
        {
            foreach (var meter in _meters)
                meter.Dispose();
        }
    }
}

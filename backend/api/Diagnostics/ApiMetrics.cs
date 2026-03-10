using System.Diagnostics.Metrics;

namespace FileOperationsApi.Diagnostics;

/// <summary>
/// Custom OpenTelemetry metrics for the File Operations API.
/// Tracks job submissions, request durations, and active job counts.
/// </summary>
public sealed class ApiMetrics
{
    /// <summary>
    /// The meter name used for OpenTelemetry registration.
    /// </summary>
    public const string MeterName = "PortalJobSystem.Api";

    private readonly Counter<long> _jobsSubmitted;
    private readonly Counter<long> _jobsSubmittedByType;
    private readonly Histogram<double> _requestDuration;
    private readonly UpDownCounter<long> _activeJobs;

    /// <summary>
    /// Initializes a new instance of <see cref="ApiMetrics"/> using the provided meter factory.
    /// </summary>
    public ApiMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _jobsSubmitted = meter.CreateCounter<long>("jobs.submitted", "{job}", "Total job submissions");
        _jobsSubmittedByType = meter.CreateCounter<long>("jobs.submitted.by_type", "{job}", "Job submissions by operation type");
        _requestDuration = meter.CreateHistogram<double>("api.request.duration", "ms", "API request duration");
        _activeJobs = meter.CreateUpDownCounter<long>("jobs.active", "{job}", "Currently active jobs");
    }

    /// <summary>
    /// Records a job submission, incrementing total and per-type counters.
    /// </summary>
    public void RecordJobSubmitted(string operationType)
    {
        _jobsSubmitted.Add(1);
        _jobsSubmittedByType.Add(1, new KeyValuePair<string, object?>("operation_type", operationType));
    }

    /// <summary>
    /// Records the duration of an API request for the specified endpoint.
    /// </summary>
    public void RecordRequestDuration(string endpoint, double durationMs)
    {
        _requestDuration.Record(durationMs, new KeyValuePair<string, object?>("endpoint", endpoint));
    }

    /// <summary>Increments the active jobs gauge by one.</summary>
    public void IncrementActiveJobs() => _activeJobs.Add(1);

    /// <summary>Decrements the active jobs gauge by one.</summary>
    public void DecrementActiveJobs() => _activeJobs.Add(-1);
}

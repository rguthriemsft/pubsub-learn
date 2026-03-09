using Microsoft.Extensions.Logging;
using System.Text.Json;
using PortalJobSystem.Workers.Models;

namespace PortalJobSystem.Workers.Handlers;

/// <summary>
/// Simulated handler for "delete" file operations.
/// Logs the intended operation and returns a synthetic result (ADR-003).
/// </summary>
public sealed class DeleteFileHandler : IFileOperationHandler
{
    private readonly ILogger<DeleteFileHandler> _logger;

    /// <inheritdoc />
    public string JobType => "delete";

    /// <summary>
    /// Initializes a new instance of <see cref="DeleteFileHandler"/>.
    /// </summary>
    public DeleteFileHandler(ILogger<DeleteFileHandler> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Task<OperationResult> ExecuteAsync(
        Guid jobId,
        JsonElement parameters,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var path = parameters.GetProperty("path").GetString();

        _logger.LogInformation(
            "[Simulated] Deleting file at {Path} for job {JobId}",
            path, jobId);

        var resultData = JsonSerializer.SerializeToElement(new
        {
            path
        });

        return Task.FromResult(new OperationResult(resultData));
    }
}

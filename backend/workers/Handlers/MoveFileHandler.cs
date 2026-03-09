using Microsoft.Extensions.Logging;
using System.Text.Json;
using PortalJobSystem.Workers.Models;

namespace PortalJobSystem.Workers.Handlers;

/// <summary>
/// Simulated handler for "move" file operations.
/// Logs the intended operation and returns a synthetic result (ADR-003).
/// </summary>
public sealed class MoveFileHandler : IFileOperationHandler
{
    private readonly ILogger<MoveFileHandler> _logger;

    /// <inheritdoc />
    public string JobType => "move";

    /// <summary>
    /// Initializes a new instance of <see cref="MoveFileHandler"/>.
    /// </summary>
    public MoveFileHandler(ILogger<MoveFileHandler> logger)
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

        var sourcePath = parameters.GetProperty("sourcePath").GetString();
        var destinationPath = parameters.GetProperty("destinationPath").GetString();

        _logger.LogInformation(
            "[Simulated] Moving file from {SourcePath} to {DestinationPath} for job {JobId}",
            sourcePath, destinationPath, jobId);

        var resultData = JsonSerializer.SerializeToElement(new
        {
            destinationPath,
            bytesProcessed = 0L
        });

        return Task.FromResult(new OperationResult(resultData));
    }
}

using Microsoft.Extensions.Logging;
using System.Text.Json;
using PortalJobSystem.Workers.Models;
using PortalJobSystem.Workers.Pipeline;

namespace PortalJobSystem.Workers.Handlers;

/// <summary>
/// Simulated handler for "upload" file operations.
/// Logs the intended operation and returns a synthetic result (ADR-003).
/// </summary>
public sealed class UploadFileHandler : IFileOperationHandler
{
    private readonly ILogger<UploadFileHandler> _logger;

    /// <inheritdoc />
    public string JobType => "upload";

    /// <summary>
    /// Initializes a new instance of <see cref="UploadFileHandler"/>.
    /// </summary>
    public UploadFileHandler(ILogger<UploadFileHandler> logger)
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

        if (!PathValidator.TryGetValidPath(parameters, "destinationPath", out var destinationPath, out var error))
        {
            return Task.FromResult(OperationResult.Failure(new OperationError(
                ErrorCodes.InvalidParameters, error, "validation", false)));
        }

        if (!PathValidator.TryGetRequiredString(parameters, "blobReference", out var blobReference, out error))
        {
            return Task.FromResult(OperationResult.Failure(new OperationError(
                ErrorCodes.InvalidParameters, error, "validation", false)));
        }

        _logger.LogInformation(
            "[Simulated] Uploading from staging {BlobReference} to {DestinationPath} for job {JobId}",
            blobReference, destinationPath, jobId);

        var resultData = JsonSerializer.SerializeToElement(new
        {
            destinationPath,
            bytesUploaded = 0L
        });

        return Task.FromResult(new OperationResult(resultData));
    }
}

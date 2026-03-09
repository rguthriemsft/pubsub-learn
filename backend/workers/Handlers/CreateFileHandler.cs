using Microsoft.Extensions.Logging;
using System.Text.Json;
using PortalJobSystem.Workers.Models;
using PortalJobSystem.Workers.Pipeline;

namespace PortalJobSystem.Workers.Handlers;

/// <summary>
/// Simulated handler for "create" file operations.
/// Logs the intended operation and returns a synthetic result (ADR-003).
/// </summary>
public sealed class CreateFileHandler : IFileOperationHandler
{
    private readonly ILogger<CreateFileHandler> _logger;

    /// <inheritdoc />
    public string JobType => "create";

    /// <summary>
    /// Initializes a new instance of <see cref="CreateFileHandler"/>.
    /// </summary>
    public CreateFileHandler(ILogger<CreateFileHandler> logger)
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

        if (!PathValidator.TryGetValidPath(parameters, "path", out var path, out var error))
        {
            return Task.FromResult(OperationResult.Failure(new OperationError(
                ErrorCodes.InvalidParameters, error, "validation", false)));
        }

        var content = parameters.TryGetProperty("content", out var contentElement)
            ? contentElement.GetString() ?? ""
            : "";

        _logger.LogInformation(
            "[Simulated] Creating file at {Path} with {ContentLength} bytes for job {JobId}",
            path, content.Length, jobId);

        var resultData = JsonSerializer.SerializeToElement(new
        {
            path,
            bytesWritten = (long)content.Length
        });

        return Task.FromResult(new OperationResult(resultData));
    }
}

using System.Text.Json;
using PortalJobSystem.Workers.Models;

namespace PortalJobSystem.Workers.Handlers;

/// <summary>
/// Interface for file operation handlers.
/// Each handler is responsible for executing one job type (move, create, upload, delete).
/// </summary>
public interface IFileOperationHandler
{
    /// <summary>
    /// The job type this handler processes (e.g., "move", "create", "upload", "delete").
    /// </summary>
    string JobType { get; }

    /// <summary>
    /// Executes the file operation for the given job.
    /// </summary>
    /// <param name="jobId">The unique job identifier.</param>
    /// <param name="parameters">Operation-specific parameters from the event payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The operation result containing the outcome payload.</returns>
    Task<OperationResult> ExecuteAsync(
        Guid jobId,
        JsonElement parameters,
        CancellationToken cancellationToken);
}

using PortalJobSystem.Workers.Handlers;

namespace PortalJobSystem.Workers.Pipeline;

/// <summary>
/// Resolves the correct <see cref="IFileOperationHandler"/> by job type from DI (spec §6.1 step 6).
/// </summary>
public sealed class OperationDispatcher
{
    private readonly IReadOnlyDictionary<string, IFileOperationHandler> _handlers;

    /// <summary>
    /// Initializes a new instance of <see cref="OperationDispatcher"/>.
    /// </summary>
    /// <param name="handlers">All registered file operation handlers, keyed by job type.</param>
    public OperationDispatcher(IEnumerable<IFileOperationHandler> handlers)
    {
        ArgumentNullException.ThrowIfNull(handlers);

        _handlers = handlers.ToDictionary(
            h => h.JobType,
            h => h,
            StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Resolves the handler for the given job type.
    /// </summary>
    /// <param name="jobType">The job type to look up.</param>
    /// <returns>The handler, or <c>null</c> if no handler is registered for the job type.</returns>
    public IFileOperationHandler? GetHandler(string jobType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobType);

        return _handlers.TryGetValue(jobType, out var handler) ? handler : null;
    }
}

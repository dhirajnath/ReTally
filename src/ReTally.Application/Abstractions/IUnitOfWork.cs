namespace ReTally.Application.Abstractions;

/// <summary>
/// Runs a unit of work inside a single database transaction. Pending changes are
/// saved and committed only when the operation succeeds; any exception rolls back.
/// </summary>
public interface IUnitOfWork
{
    Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default);
}

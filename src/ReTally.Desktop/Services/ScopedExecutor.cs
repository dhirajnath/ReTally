using Microsoft.Extensions.DependencyInjection;

namespace ReTally.Desktop.Services;

/// <summary>
/// Runs unit-of-work operations in a fresh dependency injection scope. A scope owns one
/// <c>ReTallyDbContext</c>, so a short-lived scope per user action keeps change tracking
/// and transactions predictable while the desktop window stays open for hours.
/// </summary>
public sealed class ScopedExecutor
{
    private readonly IServiceScopeFactory _scopeFactory;

    public ScopedExecutor(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<TResult> RunAsync<TResult>(
        Func<IServiceProvider, CancellationToken, Task<TResult>> work,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        using var scope = _scopeFactory.CreateScope();
        return await work(scope.ServiceProvider, cancellationToken);
    }
}

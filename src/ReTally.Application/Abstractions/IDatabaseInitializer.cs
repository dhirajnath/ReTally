namespace ReTally.Application.Abstractions;

/// <summary>Creates or upgrades the local database schema at application startup.</summary>
public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

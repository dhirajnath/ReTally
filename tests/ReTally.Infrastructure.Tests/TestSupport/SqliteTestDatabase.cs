using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReTally.Application;
using ReTally.Application.Abstractions;
using ReTally.Infrastructure;

namespace ReTally.Infrastructure.Tests.TestSupport;

/// <summary>
/// A real SQLite database file plus a fully wired service provider, so the integration
/// tests exercise the same EF Core mapping, migrations and SQL as the desktop application.
/// </summary>
internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly string _directory;

    private SqliteTestDatabase()
    {
        _directory = Path.Combine(Path.GetTempPath(), "retally-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        DatabasePath = Path.Combine(_directory, "retally.db");
    }

    public string DatabasePath { get; }

    public ServiceProvider Services { get; private set; } = null!;

    public static async Task<SqliteTestDatabase> CreateAsync()
    {
        var database = new SqliteTestDatabase();

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddReTallyApplication();
        services.AddReTallyInfrastructure(database.DatabasePath);

        database.Services = services.BuildServiceProvider();
        await database.RunAsync(provider =>
            provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync());

        return database;
    }

    public async Task<TResult> RunAsync<TResult>(Func<IServiceProvider, Task<TResult>> work)
    {
        using var scope = Services.CreateScope();
        return await work(scope.ServiceProvider);
    }

    public async Task RunAsync(Func<IServiceProvider, Task> work)
    {
        using var scope = Services.CreateScope();
        await work(scope.ServiceProvider);
    }

    /// <summary>
    /// Throws away the service provider and opens the same database file again, which is
    /// how "close the app and start it again" is exercised in tests.
    /// </summary>
    public async Task RestartAsync()
    {
        await Services.DisposeAsync();
        SqliteConnection.ClearAllPools();

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddReTallyApplication();
        services.AddReTallyInfrastructure(DatabasePath);

        Services = services.BuildServiceProvider();
        await RunAsync(provider =>
            provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync());
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        SqliteConnection.ClearAllPools();

        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // A temporary file still held by the OS is safe to leave for the temp cleaner.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReTally.Application;
using ReTally.Application.Abstractions;
using ReTally.Desktop.Services;
using ReTally.Infrastructure;

namespace ReTally.Desktop.Tests.TestSupport;

/// <summary>
/// A real SQLite database plus the desktop executor, so view model tests exercise the
/// same dependency injection, migrations and services the application window uses.
/// </summary>
internal sealed class DesktopTestDatabase : IAsyncDisposable
{
    private readonly string _directory;

    private DesktopTestDatabase()
    {
        _directory = Path.Combine(Path.GetTempPath(), "retally-desktop-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        DatabasePath = Path.Combine(_directory, "retally.db");
    }

    public string DatabasePath { get; }

    public ServiceProvider Services { get; private set; } = null!;

    public ScopedExecutor Scopes => Services.GetRequiredService<ScopedExecutor>();

    public static async Task<DesktopTestDatabase> CreateAsync()
    {
        var database = new DesktopTestDatabase();
        await database.InitializeAsync();

        return database;
    }

    private async Task InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddReTallyApplication();
        services.AddReTallyInfrastructure(DatabasePath);
        services.AddSingleton<ScopedExecutor>();

        Services = services.BuildServiceProvider();

        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
    }

    public async Task<TResult> RunAsync<TResult>(Func<IServiceProvider, Task<TResult>> work)
    {
        using var scope = Services.CreateScope();
        return await work(scope.ServiceProvider);
    }

    public async Task RestartAsync()
    {
        await Services.DisposeAsync();
        SqliteConnection.ClearAllPools();

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddReTallyApplication();
        services.AddReTallyInfrastructure(DatabasePath);
        services.AddSingleton<ScopedExecutor>();

        Services = services.BuildServiceProvider();

        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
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
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

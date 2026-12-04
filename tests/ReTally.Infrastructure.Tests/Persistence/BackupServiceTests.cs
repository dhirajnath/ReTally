using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReTally.Application;
using ReTally.Application.Abstractions;
using ReTally.Application.Companies;
using ReTally.Infrastructure;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.Persistence;

public class BackupServiceTests
{
    [Fact]
    public async Task A_backup_file_can_be_opened_as_a_complete_database()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(new CreateCompanyRequest
            {
                Name = "Acme Traders",
                BooksBeginDate = new DateOnly(2026, 4, 1),
            }));

        var backupPath = Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "backup",
            "retally-backup.db");

        var saved = await database.RunAsync(provider =>
            provider.GetRequiredService<IDatabaseBackupService>().BackupAsync(backupPath));

        Assert.Equal(Path.GetFullPath(backupPath), saved);
        Assert.True(File.Exists(saved));

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddReTallyApplication();
        services.AddReTallyInfrastructure(saved);

        await using var restored = services.BuildServiceProvider();
        using (var scope = restored.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        }

        using var restoredScope = restored.CreateScope();
        var companies = await restoredScope.ServiceProvider
            .GetRequiredService<ICompanyService>()
            .ListAsync();

        var company = Assert.Single(companies);
        Assert.Equal("Acme Traders", company.Name);
        Assert.Equal("FY 2026-27", company.ActiveFinancialYearName);

        SqliteConnection.ClearAllPools();
    }

    [Fact]
    public async Task Backing_up_into_a_missing_folder_creates_it()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var backupPath = Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "nested",
            "deeper",
            "retally-backup.db");

        var saved = await database.RunAsync(provider =>
            provider.GetRequiredService<IDatabaseBackupService>().BackupAsync(backupPath));

        Assert.True(File.Exists(saved));
        Assert.True(new FileInfo(saved).Length > 0);
    }
}

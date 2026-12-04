using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Abstractions;
using ReTally.Infrastructure.Persistence;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.Persistence;

public class DatabaseSchemaTests
{
    [Fact]
    public async Task Startup_migrates_a_fresh_database_and_creates_every_table()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var tables = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>()
                .Database
                .SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
                .ToListAsync());

        Assert.Contains("Companies", tables);
        Assert.Contains("FinancialYears", tables);
        Assert.Contains("AuditEntries", tables);

        var applied = await database.RunAsync(async provider =>
            (await provider.GetRequiredService<ReTallyDbContext>()
                .Database
                .GetAppliedMigrationsAsync())
            .ToList());

        Assert.NotEmpty(applied);
    }

    [Fact]
    public async Task Startup_is_idempotent()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await database.RunAsync(async provider =>
        {
            var initializer = provider.GetRequiredService<IDatabaseInitializer>();
            await initializer.InitializeAsync();
            await initializer.InitializeAsync();
        });

        var companies = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>().Companies.CountAsync());

        Assert.Equal(0, companies);
    }
}

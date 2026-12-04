using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Abstractions;
using ReTally.Application.Companies;
using ReTally.Infrastructure.Persistence;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.Auditing;

public class AuditImmutabilityTests
{
    private static CreateCompanyRequest Request() => new()
    {
        Name = "Acme Traders",
        BooksBeginDate = new DateOnly(2026, 4, 1),
    };

    private static async Task CreateCompanyAsync(SqliteTestDatabase database)
    {
        await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(Request()));
    }

    [Fact]
    public async Task Entity_framework_cannot_modify_an_audit_entry()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await CreateCompanyAsync(database);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            database.RunAsync(async provider =>
            {
                var context = provider.GetRequiredService<ReTallyDbContext>();
                var entry = await context.AuditEntries.FirstAsync();
                context.Entry(entry).State = EntityState.Modified;
                await context.SaveChangesAsync();
            }));

        Assert.Contains("append-only", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Entity_framework_cannot_delete_an_audit_entry()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await CreateCompanyAsync(database);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            database.RunAsync(async provider =>
            {
                var context = provider.GetRequiredService<ReTallyDbContext>();
                var entry = await context.AuditEntries.FirstAsync();
                context.Entry(entry).State = EntityState.Deleted;
                await context.SaveChangesAsync();
            }));

        var count = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>().AuditEntries.CountAsync());

        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Raw_sql_cannot_update_an_audit_entry()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await CreateCompanyAsync(database);

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<ReTallyDbContext>()
                    .Database
                    .ExecuteSqlRawAsync("UPDATE \"AuditEntries\" SET \"Details\" = 'tampered';")));

        Assert.Contains("append-only", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Raw_sql_cannot_delete_an_audit_entry()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await CreateCompanyAsync(database);

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<ReTallyDbContext>()
                    .Database
                    .ExecuteSqlRawAsync("DELETE FROM \"AuditEntries\";")));

        Assert.Contains("append-only", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}

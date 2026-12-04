using Microsoft.EntityFrameworkCore;
using ReTally.Application.Abstractions;

namespace ReTally.Infrastructure.Persistence;

/// <summary>
/// Creates the SQLite database (if missing) and applies all pending migrations.
/// </summary>
public sealed class SqliteDatabaseInitializer : IDatabaseInitializer
{
    private readonly ReTallyDbContext _context;

    public SqliteDatabaseInitializer(ReTallyDbContext context)
    {
        _context = context;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _context.Database.MigrateAsync(cancellationToken);

        // Write-ahead logging keeps readers responsive while a voucher is being posted.
        await _context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
    }
}

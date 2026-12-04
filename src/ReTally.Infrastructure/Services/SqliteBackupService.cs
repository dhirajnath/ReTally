using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReTally.Application.Abstractions;
using ReTally.Infrastructure.Persistence;

namespace ReTally.Infrastructure.Services;

/// <summary>
/// Uses SQLite's online backup API, so the copy includes everything that is still in the
/// write-ahead log. A plain file copy while WAL is active could miss recent vouchers.
/// </summary>
internal sealed class SqliteBackupService : IDatabaseBackupService
{
    private readonly ReTallyDbContext _context;

    public SqliteBackupService(ReTallyDbContext context)
    {
        _context = context;
    }

    public async Task<string> BackupAsync(
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);

        var fullPath = Path.GetFullPath(destinationPath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var source = _context.Database.GetConnectionString()
            ?? throw new InvalidOperationException("The database connection is not configured.");

        // Fold any pending WAL pages back into the main file, then take the online copy.
        await _context.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(FULL);", cancellationToken);

        await using var sourceConnection = new SqliteConnection(
            new SqliteConnectionStringBuilder(source) { Mode = SqliteOpenMode.ReadWrite }.ToString());
        await using var destinationConnection = new SqliteConnection(
            new SqliteConnectionStringBuilder
            {
                DataSource = fullPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
            }.ToString());

        await sourceConnection.OpenAsync(cancellationToken);
        await destinationConnection.OpenAsync(cancellationToken);

        sourceConnection.BackupDatabase(destinationConnection);

        return fullPath;
    }
}

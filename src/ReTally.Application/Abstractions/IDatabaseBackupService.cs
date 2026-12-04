namespace ReTally.Application.Abstractions;

/// <summary>
/// Copies the live database to a safe backup file while the application keeps running.
/// </summary>
public interface IDatabaseBackupService
{
    Task<string> BackupAsync(string destinationPath, CancellationToken cancellationToken = default);
}

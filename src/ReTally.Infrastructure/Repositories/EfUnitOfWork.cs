using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReTally.Application.Abstractions;
using ReTally.Application.Common;
using ReTally.Infrastructure.Persistence;

namespace ReTally.Infrastructure.Repositories;

internal sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly ReTallyDbContext _context;

    public EfUnitOfWork(ReTallyDbContext context)
    {
        _context = context;
    }

    public async Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        // Join the ambient transaction when a caller already opened one.
        if (_context.Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await operation(cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new UniqueConstraintViolationException(
                "A record with the same unique value already exists.",
                ex);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is SqliteException sqlite
                && sqlite.SqliteErrorCode == 19
                && (sqlite.SqliteExtendedErrorCode is 1555 or 2067
                    || sqlite.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }
}

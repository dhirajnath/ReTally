using Microsoft.EntityFrameworkCore;
using ReTally.Application.Abstractions;
using ReTally.Domain.Accounting;
using ReTally.Infrastructure.Persistence;

namespace ReTally.Infrastructure.Repositories;

internal sealed class AccountingRepository : IAccountingRepository
{
    private readonly ReTallyDbContext _context;

    public AccountingRepository(ReTallyDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<AccountGroup>> ListGroupsAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AccountGroups
            .AsNoTracking()
            .Where(group => group.CompanyId == companyId)
            .OrderBy(group => group.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<AccountGroup?> GetGroupAsync(Guid groupId, CancellationToken cancellationToken = default)
    {
        return _context.AccountGroups.FirstOrDefaultAsync(group => group.Id == groupId, cancellationToken);
    }

    public Task<bool> GroupNameExistsAsync(
        Guid companyId,
        string name,
        Guid? excludeGroupId = null,
        CancellationToken cancellationToken = default)
    {
        return _context.AccountGroups.AnyAsync(
            group => group.CompanyId == companyId
                && group.Name == name
                && (excludeGroupId == null || group.Id != excludeGroupId),
            cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountLedgersByGroupAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var counts = await _context.Ledgers
            .Where(ledger => ledger.CompanyId == companyId)
            .GroupBy(ledger => ledger.AccountGroupId)
            .Select(group => new { GroupId = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return counts.ToDictionary(item => item.GroupId, item => item.Count);
    }

    public async Task<IReadOnlyList<Ledger>> ListLedgersAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Ledgers
            .AsNoTracking()
            .Where(ledger => ledger.CompanyId == companyId)
            .OrderBy(ledger => ledger.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> LedgerNameExistsAsync(
        Guid companyId,
        string name,
        CancellationToken cancellationToken = default)
    {
        return _context.Ledgers.AnyAsync(
            ledger => ledger.CompanyId == companyId && ledger.Name == name,
            cancellationToken);
    }

    public async Task<IReadOnlyList<LedgerOpeningBalance>> ListOpeningBalancesAsync(
        Guid financialYearId,
        CancellationToken cancellationToken = default)
    {
        return await _context.LedgerOpeningBalances
            .AsNoTracking()
            .Where(balance => balance.FinancialYearId == financialYearId)
            .ToListAsync(cancellationToken);
    }

    public void AddGroup(AccountGroup group) => _context.AccountGroups.Add(group);

    public void AddLedger(Ledger ledger) => _context.Ledgers.Add(ledger);

    public void AddOpeningBalance(LedgerOpeningBalance openingBalance)
        => _context.LedgerOpeningBalances.Add(openingBalance);
}

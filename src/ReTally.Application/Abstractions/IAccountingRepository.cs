using ReTally.Domain.Accounting;

namespace ReTally.Application.Abstractions;

/// <summary>
/// Persistence for accounting masters. Queries are always scoped by company so one
/// company's chart of accounts can never leak into another's.
/// </summary>
public interface IAccountingRepository
{
    Task<IReadOnlyList<AccountGroup>> ListGroupsAsync(
        Guid companyId,
        CancellationToken cancellationToken = default);

    Task<AccountGroup?> GetGroupAsync(Guid groupId, CancellationToken cancellationToken = default);

    Task<bool> GroupNameExistsAsync(
        Guid companyId,
        string name,
        Guid? excludeGroupId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> CountLedgersByGroupAsync(
        Guid companyId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Ledger>> ListLedgersAsync(
        Guid companyId,
        CancellationToken cancellationToken = default);

    Task<bool> LedgerNameExistsAsync(
        Guid companyId,
        string name,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LedgerOpeningBalance>> ListOpeningBalancesAsync(
        Guid financialYearId,
        CancellationToken cancellationToken = default);

    void AddGroup(AccountGroup group);

    void AddLedger(Ledger ledger);

    void AddOpeningBalance(LedgerOpeningBalance openingBalance);
}

using ReTally.Application.Accounting;

namespace ReTally.Application.Accounting;

public interface IAccountingService
{
    Task<IReadOnlyList<AccountGroupListItem>> ListGroupsAsync(
        Guid companyId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LedgerListItem>> ListLedgersAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken = default);

    Task<AccountGroupListItem> CreateGroupAsync(
        CreateAccountGroupRequest request,
        CancellationToken cancellationToken = default);

    Task<LedgerListItem> CreateLedgerAsync(
        CreateLedgerRequest request,
        CancellationToken cancellationToken = default);
}

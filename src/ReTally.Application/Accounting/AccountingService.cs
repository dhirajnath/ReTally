using System.Globalization;
using ReTally.Application.Abstractions;
using ReTally.Application.Common;
using ReTally.Domain.Accounting;
using ReTally.Domain.Auditing;
using ReTally.Domain.Common;
using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;

namespace ReTally.Application.Accounting;

public sealed class AccountingService : IAccountingService
{
    private readonly IAccountingRepository _accounting;
    private readonly ICompanyRepository _companies;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IClock _clock;

    public AccountingService(
        IAccountingRepository accounting,
        ICompanyRepository companies,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IClock clock)
    {
        _accounting = accounting;
        _companies = companies;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AccountGroupListItem>> ListGroupsAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        await RequireCompanyAsync(companyId, cancellationToken);

        var groups = await _accounting.ListGroupsAsync(companyId, cancellationToken);
        var counts = await _accounting.CountLedgersByGroupAsync(companyId, cancellationToken);

        return MapGroups(groups, counts);
    }

    public async Task<IReadOnlyList<LedgerListItem>> ListLedgersAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken = default)
    {
        var (company, year) = await ResolveYearAsync(companyId, financialYearId, cancellationToken);

        var ledgers = await _accounting.ListLedgersAsync(companyId, cancellationToken);
        var groups = await _accounting.ListGroupsAsync(companyId, cancellationToken);
        var balances = await _accounting.ListOpeningBalancesAsync(year.Id, cancellationToken);

        var groupMap = groups.ToDictionary(group => group.Id);
        var groupPaths = BuildHierarchyPaths(groups);
        var balanceMap = balances.ToDictionary(balance => balance.LedgerId);

        return ledgers
            .OrderBy(ledger => ledger.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(ledger =>
            {
                var group = groupMap.TryGetValue(ledger.AccountGroupId, out var found) ? found : null;
                var balance = balanceMap.GetValueOrDefault(ledger.Id);
                var groupPath = group is null
                    ? "Unassigned"
                    : groupPaths[group.Id];

                return new LedgerListItem(
                    ledger.Id,
                    ledger.Name,
                    ledger.AccountGroupId,
                    group?.Name ?? "Unassigned",
                    groupPath,
                    Display(group?.Classification),
                    balance?.Amount ?? 0m,
                    FormatBalance(balance),
                    year.Name,
                    ledger.IsBillWise,
                    ledger.MaintainCostCentres,
                    ledger.MaintainCostCentres
                        ? string.IsNullOrWhiteSpace(ledger.DefaultCostCentre)
                            ? "Cost centres on"
                            : ledger.DefaultCostCentre!
                        : "Not maintained");
            })
            .ToList();
    }

    public Task<AccountGroupListItem> CreateGroupAsync(
        CreateAccountGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteAsync(
            async token =>
            {
                var company = await RequireCompanyAsync(request.CompanyId, token);

                AccountGroup? parent = null;
                if (request.ParentGroupId is { } parentId)
                {
                    parent = await _accounting.GetGroupAsync(parentId, token)
                        ?? throw new DomainException("The selected parent group no longer exists.");

                    if (parent.CompanyId != company.Id)
                    {
                        throw new DomainException("The parent group belongs to another company.");
                    }
                }

                var name = request.Name?.Trim() ?? string.Empty;
                if (name.Length == 0)
                {
                    throw new DomainException("Account group name is required.");
                }

                if (await _accounting.GroupNameExistsAsync(company.Id, name, null, token))
                {
                    throw new DomainException($"An account group named '{name}' already exists in this company.");
                }

                var now = _clock.UtcNow;
                var group = AccountGroup.Create(
                    company.Id,
                    name,
                    parent,
                    request.Classification,
                    now);

                _accounting.AddGroup(group);

                _audit.Record(
                    company.Id,
                    nameof(AccountGroup),
                    group.Id,
                    AuditAction.Created,
                    parent is null
                        ? $"Created {Display(group.Classification).ToLowerInvariant()} group '{group.Name}'."
                        : $"Created group '{group.Name}' under '{parent.Name}'.");

                return MapGroup(group, parent, hierarchyPath: null, ledgerCount: 0);
            },
            cancellationToken);
    }

    public Task<LedgerListItem> CreateLedgerAsync(
        CreateLedgerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteAsync(
            async token =>
            {
                var (company, year) = await ResolveYearAsync(
                    request.CompanyId,
                    request.FinancialYearId,
                    token);

                var group = await _accounting.GetGroupAsync(request.AccountGroupId, token)
                    ?? throw new DomainException("The selected account group no longer exists.");

                if (group.CompanyId != company.Id)
                {
                    throw new DomainException("The account group belongs to another company.");
                }

                year.EnsurePostingAllowed(year.StartDate, "Opening balances");

                var name = request.Name?.Trim() ?? string.Empty;
                if (name.Length == 0)
                {
                    throw new DomainException("Ledger name is required.");
                }

                if (await _accounting.LedgerNameExistsAsync(company.Id, name, token))
                {
                    throw new DomainException($"A ledger named '{name}' already exists in this company.");
                }

                var now = _clock.UtcNow;
                var ledger = Ledger.Create(
                    company.Id,
                    name,
                    group.Id,
                    request.IsBillWise,
                    request.MaintainCostCentres,
                    request.DefaultCostCentre,
                    now);

                var openingBalance = LedgerOpeningBalance.Create(
                    company.Id,
                    year.Id,
                    ledger.Id,
                    request.OpeningBalance,
                    request.OpeningBalanceType,
                    now);

                _accounting.AddLedger(ledger);
                _accounting.AddOpeningBalance(openingBalance);

                _audit.Record(
                    company.Id,
                    nameof(Ledger),
                    ledger.Id,
                    AuditAction.Created,
                    $"Created ledger '{ledger.Name}' under '{group.Name}' with an opening " +
                    $"{FormatBalance(openingBalance)} balance for {year.Name}.");

                return MapLedger(ledger, group, openingBalance, year);
            },
            cancellationToken);
    }

    private async Task<(Company Company, FinancialYear Year)> ResolveYearAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken)
    {
        var company = await RequireCompanyAsync(companyId, cancellationToken);

        var year = financialYearId == Guid.Empty
            ? company.ActiveFinancialYear
                ?? throw new DomainException("The company has no active financial year.")
            : await _companies.GetFinancialYearAsync(financialYearId, cancellationToken)
                ?? throw new DomainException("The selected financial year no longer exists.");

        if (year.CompanyId != company.Id)
        {
            throw new DomainException("The selected financial year belongs to another company.");
        }

        return (company, year);
    }

    private async Task<Company> RequireCompanyAsync(Guid companyId, CancellationToken cancellationToken)
    {
        if (companyId == Guid.Empty)
        {
            throw new DomainException("A company must be selected.");
        }

        return await _companies.GetByIdAsync(companyId, cancellationToken)
            ?? throw new DomainException("The selected company no longer exists.");
    }

    private static IReadOnlyList<AccountGroupListItem> MapGroups(
        IReadOnlyList<AccountGroup> groups,
        IReadOnlyDictionary<Guid, int> ledgerCounts)
    {
        var paths = BuildHierarchyPaths(groups);
        var groupMap = groups.ToDictionary(group => group.Id);
        var parents = groups.ToDictionary(group => group.Id, group => group.ParentGroupId);

        return groups
            .Select(group => MapGroup(
                group,
                group.ParentGroupId is { } parentId && groupMap.TryGetValue(parentId, out var parent)
                    ? parent
                    : null,
                paths[group.Id],
                ledgerCounts.GetValueOrDefault(group.Id)))
            .OrderBy(item => item.HierarchyPath, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static AccountGroupListItem MapGroup(
        AccountGroup group,
        AccountGroup? parent,
        string? hierarchyPath,
        int ledgerCount)
        => new(
            group.Id,
            group.ParentGroupId,
            group.Name,
            parent?.Name ?? string.Empty,
            hierarchyPath ?? (parent is null ? group.Name : $"{parent.Name} / {group.Name}"),
            Display(group.Classification),
            ledgerCount);

    private static LedgerListItem MapLedger(
        Ledger ledger,
        AccountGroup group,
        LedgerOpeningBalance? balance,
        FinancialYear year)
        => new(
            ledger.Id,
            ledger.Name,
            ledger.AccountGroupId,
            group.Name,
            group.Name,
            Display(group.Classification),
            balance?.Amount ?? 0m,
            FormatBalance(balance),
            year.Name,
            ledger.IsBillWise,
            ledger.MaintainCostCentres,
            ledger.MaintainCostCentres
                ? string.IsNullOrWhiteSpace(ledger.DefaultCostCentre)
                    ? "Cost centres on"
                    : ledger.DefaultCostCentre!
                : "Not maintained");

    /// <summary>Builds "Assets / Current Assets / Cash &amp; Bank" style paths for every group.</summary>
    private static Dictionary<Guid, string> BuildHierarchyPaths(IReadOnlyList<AccountGroup> groups)
    {
        var byId = groups.ToDictionary(group => group.Id);
        var paths = new Dictionary<Guid, string>(groups.Count);

        string Resolve(Guid groupId, HashSet<Guid> visiting)
        {
            if (paths.TryGetValue(groupId, out var existing))
            {
                return existing;
            }

            if (!byId.TryGetValue(groupId, out var group) || !visiting.Add(groupId))
            {
                return string.Empty;
            }

            var path = group.ParentGroupId is { } parentId
                ? $"{Resolve(parentId, visiting)} / {group.Name}"
                : group.Name;

            visiting.Remove(groupId);
            paths[groupId] = path;
            return path;
        }

        foreach (var group in groups)
        {
            Resolve(group.Id, []);
        }

        return paths;
    }

    private static string FormatBalance(LedgerOpeningBalance? balance)
    {
        if (balance is null)
        {
            return "0.00";
        }

        var amount = balance.Amount.ToString("N2", CultureInfo.InvariantCulture);
        return $"{amount} {(balance.BalanceType == BalanceType.Debit ? "Dr" : "Cr")}";
    }

    private static string Display(AccountClassification? classification) => classification switch
    {
        AccountClassification.Asset => "Asset",
        AccountClassification.Liability => "Liability",
        AccountClassification.Equity => "Equity",
        AccountClassification.Income => "Income",
        AccountClassification.Expense => "Expense",
        _ => "Unclassified",
    };
}

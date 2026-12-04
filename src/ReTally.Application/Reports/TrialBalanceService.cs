using System.Globalization;
using ReTally.Application.Abstractions;
using ReTally.Domain.Accounting;
using ReTally.Domain.Common;
using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;

namespace ReTally.Application.Reports;

/// <summary>
/// Builds the trial balance from opening balances and every posted voucher of the
/// selected year. All money stays in <see cref="decimal"/>; nothing is rounded until
/// it is formatted for display.
/// </summary>
public sealed class TrialBalanceService : ITrialBalanceService
{
    private readonly ICompanyRepository _companies;
    private readonly IAccountingRepository _accounting;
    private readonly IVoucherRepository _vouchers;

    public TrialBalanceService(
        ICompanyRepository companies,
        IAccountingRepository accounting,
        IVoucherRepository vouchers)
    {
        _companies = companies;
        _accounting = accounting;
        _vouchers = vouchers;
    }

    public async Task<TrialBalanceReport> GetAsync(
        Guid companyId,
        Guid financialYearId = default,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
        {
            throw new DomainException("A company must be selected.");
        }

        var company = await _companies.GetByIdAsync(companyId, cancellationToken)
            ?? throw new DomainException("The selected company no longer exists.");

        var year = await ResolveYearAsync(company, financialYearId, cancellationToken);

        var ledgers = await _accounting.ListLedgersAsync(company.Id, cancellationToken);
        var groups = await _accounting.ListGroupsAsync(company.Id, cancellationToken);
        var openings = await _accounting.ListOpeningBalancesAsync(year.Id, cancellationToken);
        var vouchers = await _vouchers.ListAsync(company.Id, year.Id, cancellationToken);

        var groupPaths = BuildHierarchyPaths(groups);
        var groupMap = groups.ToDictionary(group => group.Id);

        var openingMap = openings.ToDictionary(
            balance => balance.LedgerId,
            balance => balance.BalanceType == BalanceType.Debit ? balance.Amount : -balance.Amount);

        var movements = new Dictionary<Guid, (decimal Debit, decimal Credit)>();
        foreach (var voucher in vouchers)
        {
            foreach (var line in voucher.Lines)
            {
                var current = movements.GetValueOrDefault(line.LedgerId);
                movements[line.LedgerId] = (current.Debit + line.Debit, current.Credit + line.Credit);
            }
        }

        var rows = ledgers
            .Select(ledger =>
            {
                var group = groupMap.GetValueOrDefault(ledger.AccountGroupId);
                var groupPath = group is null ? "Unassigned" : groupPaths[group.Id];

                var opening = openingMap.GetValueOrDefault(ledger.Id);
                var movement = movements.GetValueOrDefault(ledger.Id);
                var closing = opening + movement.Debit - movement.Credit;

                return new TrialBalanceRow(
                    ledger.Id,
                    ledger.Name,
                    groupPath,
                    Display(group?.Classification),
                    opening > 0 ? opening : 0m,
                    opening < 0 ? -opening : 0m,
                    movement.Debit,
                    movement.Credit,
                    closing > 0 ? closing : 0m,
                    closing < 0 ? -closing : 0m);
            })
            .OrderBy(row => row.GroupPath, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(row => row.LedgerName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new TrialBalanceReport(
            company.Name,
            year.Name,
            $"{year.StartDate:dd MMM yyyy} to {year.EndDate:dd MMM yyyy}",
            rows,
            rows.Sum(row => row.OpeningDebit),
            rows.Sum(row => row.OpeningCredit),
            rows.Sum(row => row.PeriodDebit),
            rows.Sum(row => row.PeriodCredit),
            rows.Sum(row => row.ClosingDebit),
            rows.Sum(row => row.ClosingCredit));
    }

    private async Task<FinancialYear> ResolveYearAsync(
        Company company,
        Guid financialYearId,
        CancellationToken cancellationToken)
    {
        var year = financialYearId == Guid.Empty
            ? company.ActiveFinancialYear
                ?? throw new DomainException("The company has no active financial year.")
            : await _companies.GetFinancialYearAsync(financialYearId, cancellationToken)
                ?? throw new DomainException("The selected financial year no longer exists.");

        if (year.CompanyId != company.Id)
        {
            throw new DomainException("The selected financial year belongs to another company.");
        }

        return year;
    }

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

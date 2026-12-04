using ReTally.Domain.Accounting;

namespace ReTally.Application.Accounting;

/// <summary>Read model for the chart of accounts tree.</summary>
public sealed record AccountGroupListItem(
    Guid Id,
    Guid? ParentGroupId,
    string Name,
    string ParentName,
    string HierarchyPath,
    string ClassificationDisplay,
    int LedgerCount)
{
    public bool IsPrimary => ParentGroupId is null;

    public string LedgerCountDisplay => LedgerCount == 1 ? "1 ledger" : $"{LedgerCount} ledgers";
}

/// <summary>Read model for the ledger list of one financial year.</summary>
public sealed record LedgerListItem(
    Guid Id,
    string Name,
    Guid AccountGroupId,
    string GroupName,
    string GroupPath,
    string ClassificationDisplay,
    decimal OpeningBalance,
    string OpeningBalanceDisplay,
    string FinancialYearName,
    bool IsBillWise,
    bool MaintainCostCentres,
    string CostCentreDisplay)
{
    public string BillWiseDisplay => IsBillWise ? "Bill-wise" : "Not bill-wise";
}

public sealed record CreateAccountGroupRequest(
    Guid CompanyId,
    string Name,
    Guid? ParentGroupId,
    AccountClassification? Classification);

public sealed record CreateLedgerRequest
{
    public Guid CompanyId { get; init; }

    /// <summary>Leave empty to use the company's active financial year.</summary>
    public Guid FinancialYearId { get; init; }

    public string Name { get; init; } = string.Empty;

    public Guid AccountGroupId { get; init; }

    public decimal OpeningBalance { get; init; }

    public BalanceType OpeningBalanceType { get; init; } = BalanceType.Debit;

    public bool IsBillWise { get; init; }

    public bool MaintainCostCentres { get; init; }

    public string? DefaultCostCentre { get; init; }
}

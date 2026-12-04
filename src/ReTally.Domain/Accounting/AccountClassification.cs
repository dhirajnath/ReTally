namespace ReTally.Domain.Accounting;

/// <summary>
/// The five fundamental account types. Every group (and therefore every ledger)
/// carries exactly one classification; sub-groups inherit their parent's.
/// </summary>
public enum AccountClassification
{
    Asset = 0,
    Liability = 1,
    Equity = 2,
    Income = 3,
    Expense = 4,
}

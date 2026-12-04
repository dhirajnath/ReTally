using System.Globalization;

namespace ReTally.Application.Reports;

/// <summary>One ledger's opening, movements and closing balance for a year.</summary>
public sealed record TrialBalanceRow(
    Guid LedgerId,
    string LedgerName,
    string GroupPath,
    string ClassificationDisplay,
    decimal OpeningDebit,
    decimal OpeningCredit,
    decimal PeriodDebit,
    decimal PeriodCredit,
    decimal ClosingDebit,
    decimal ClosingCredit)
{
    public string OpeningDebitDisplay => Format(OpeningDebit);

    public string OpeningCreditDisplay => Format(OpeningCredit);

    public string PeriodDebitDisplay => Format(PeriodDebit);

    public string PeriodCreditDisplay => Format(PeriodCredit);

    public string ClosingDebitDisplay => Format(ClosingDebit);

    public string ClosingCreditDisplay => Format(ClosingCredit);

    private static string Format(decimal amount)
        => amount == 0m ? string.Empty : amount.ToString("N2", CultureInfo.InvariantCulture);
}

/// <summary>
/// Trial balance for one financial year: opening balances plus every posted voucher,
/// totalled by ledger with debit and credit columns.
/// </summary>
public sealed record TrialBalanceReport(
    string CompanyName,
    string FinancialYearName,
    string PeriodDisplay,
    IReadOnlyList<TrialBalanceRow> Rows,
    decimal TotalOpeningDebit,
    decimal TotalOpeningCredit,
    decimal TotalPeriodDebit,
    decimal TotalPeriodCredit,
    decimal TotalClosingDebit,
    decimal TotalClosingCredit)
{
    public bool IsBalanced => TotalClosingDebit == TotalClosingCredit;

    public decimal Difference => TotalClosingDebit - TotalClosingCredit;

    public string DifferenceDisplay => Math.Abs(Difference).ToString("N2", CultureInfo.InvariantCulture);

    public string StatusDisplay => IsBalanced
        ? "Debit and credit totals agree"
        : $"Totals do not agree by {DifferenceDisplay}";

    public string TotalOpeningDebitDisplay => TotalOpeningDebit.ToString("N2", CultureInfo.InvariantCulture);

    public string TotalOpeningCreditDisplay => TotalOpeningCredit.ToString("N2", CultureInfo.InvariantCulture);

    public string TotalPeriodDebitDisplay => TotalPeriodDebit.ToString("N2", CultureInfo.InvariantCulture);

    public string TotalPeriodCreditDisplay => TotalPeriodCredit.ToString("N2", CultureInfo.InvariantCulture);

    public string TotalClosingDebitDisplay => TotalClosingDebit.ToString("N2", CultureInfo.InvariantCulture);

    public string TotalClosingCreditDisplay => TotalClosingCredit.ToString("N2", CultureInfo.InvariantCulture);
}

using System.Globalization;
using ReTally.Domain.Vouchers;

namespace ReTally.Application.Vouchers;

/// <summary>One requested posting, as entered in the voucher dialog.</summary>
public sealed record VoucherLineRequest(Guid LedgerId, decimal Debit, decimal Credit);

public sealed record CreateVoucherRequest
{
    public Guid CompanyId { get; init; }

    /// <summary>Leave empty to post to the company's active financial year.</summary>
    public Guid FinancialYearId { get; init; }

    public VoucherType VoucherType { get; init; } = VoucherType.Payment;

    public DateOnly Date { get; init; }

    public string? Narration { get; init; }

    public IReadOnlyList<VoucherLineRequest> Lines { get; init; } = [];
}

/// <summary>One line of a posted voucher, ready for display.</summary>
public sealed record VoucherLineListItem(
    Guid LedgerId,
    string LedgerName,
    string GroupName,
    decimal Debit,
    decimal Credit)
{
    public string DebitDisplay => Debit == 0
        ? string.Empty
        : Debit.ToString("N2", CultureInfo.InvariantCulture);

    public string CreditDisplay => Credit == 0
        ? string.Empty
        : Credit.ToString("N2", CultureInfo.InvariantCulture);
}

/// <summary>Read model for the voucher register of one financial year.</summary>
public sealed record VoucherListItem(
    Guid Id,
    string Number,
    string TypeDisplay,
    DateOnly Date,
    string DateDisplay,
    string Particulars,
    decimal Amount,
    string AmountDisplay,
    string FinancialYearName,
    IReadOnlyList<VoucherLineListItem> Lines)
{
    public string LineCountDisplay => Lines.Count == 1 ? "1 line" : $"{Lines.Count} lines";
}

/// <summary>Naming rules for voucher types: register labels and number prefixes.</summary>
public static class VoucherTypeDisplay
{
    public static string Name(VoucherType voucherType) => voucherType switch
    {
        VoucherType.Payment => "Payment",
        VoucherType.Receipt => "Receipt",
        VoucherType.Journal => "Journal",
        VoucherType.Contra => "Contra",
        _ => "Voucher",
    };

    public static string Prefix(VoucherType voucherType) => voucherType switch
    {
        VoucherType.Payment => "PMT",
        VoucherType.Receipt => "RCT",
        VoucherType.Journal => "JRN",
        VoucherType.Contra => "CTR",
        _ => "VCH",
    };

    public static string Number(VoucherType voucherType, int number)
        => $"{Prefix(voucherType)}-{number:0000}";
}

using System.Globalization;
using ReTally.Domain.Common;

namespace ReTally.Domain.Vouchers;

/// <summary>
/// An immutable double-entry document. A voucher belongs to one company and one
/// financial year, carries at least two lines and must balance: total debits equal
/// total credits. Posting is never partial, because the voucher and its lines are
/// saved in a single database transaction by the application service.
/// </summary>
public sealed class Voucher : Entity
{
    public const decimal MaxAmount = 999_999_999_999.99m;
    public const int MaxNarrationLength = 500;

    private readonly List<VoucherLine> _lines = [];

    // Required by Entity Framework Core.
    private Voucher()
    {
    }

    public Guid CompanyId { get; private set; }

    public Guid FinancialYearId { get; private set; }

    public VoucherType VoucherType { get; private set; }

    /// <summary>Sequence within the company, financial year and voucher type.</summary>
    public int Number { get; private set; }

    public DateOnly Date { get; private set; }

    public string? Narration { get; private set; }

    public DateTime CreatedUtc { get; private set; }

    public IReadOnlyList<VoucherLine> Lines => _lines;

    public decimal TotalDebit => _lines.Sum(line => line.Debit);

    public decimal TotalCredit => _lines.Sum(line => line.Credit);

    /// <summary>The posting amount, which is the debit total once the voucher balances.</summary>
    public decimal Amount => TotalDebit;

    public bool IsBalanced => TotalDebit == TotalCredit;

    public static Voucher Create(
        Guid companyId,
        Guid financialYearId,
        VoucherType voucherType,
        int number,
        DateOnly date,
        string? narration,
        IEnumerable<VoucherLineDraft> lines,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (companyId == Guid.Empty)
        {
            throw new DomainException("A voucher must belong to a company.");
        }

        if (financialYearId == Guid.Empty)
        {
            throw new DomainException("A voucher must belong to a financial year.");
        }

        if (!Enum.IsDefined(voucherType))
        {
            throw new DomainException("Select a voucher type: payment, receipt, journal or contra.");
        }

        if (number <= 0)
        {
            throw new DomainException("A voucher number must be positive.");
        }

        if (date == default)
        {
            throw new DomainException("Voucher date is required.");
        }

        var drafts = lines.ToList();
        if (drafts.Count < 2)
        {
            throw new DomainException("A voucher needs at least two lines.");
        }

        var voucher = new Voucher
        {
            CompanyId = companyId,
            FinancialYearId = financialYearId,
            VoucherType = voucherType,
            Number = number,
            Date = date,
            Narration = Guard.OptionalText(narration, "Narration", MaxNarrationLength),
            CreatedUtc = utcNow,
        };

        for (var index = 0; index < drafts.Count; index++)
        {
            var draft = drafts[index];
            voucher._lines.Add(VoucherLine.Create(
                voucher.Id,
                index + 1,
                draft.LedgerId,
                draft.Debit,
                draft.Credit));
        }

        if (!voucher.IsBalanced)
        {
            throw new DomainException(
                $"Voucher is not balanced: debit {Format(voucher.TotalDebit)} and " +
                $"credit {Format(voucher.TotalCredit)}. Both sides must be equal.");
        }

        return voucher;
    }

    private static string Format(decimal amount) => amount.ToString("N2", CultureInfo.InvariantCulture);
}

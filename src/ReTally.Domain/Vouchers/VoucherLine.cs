using ReTally.Domain.Common;

namespace ReTally.Domain.Vouchers;

/// <summary>
/// One side of a voucher: exactly one ledger with either a debit amount or a credit
/// amount. Voucher lines are created with their voucher and are never edited
/// afterwards, so a posted document always matches its audit record.
/// </summary>
public sealed class VoucherLine : Entity
{
    // Required by Entity Framework Core.
    private VoucherLine()
    {
    }

    public Guid VoucherId { get; private set; }

    /// <summary>1-based position of the line inside its voucher.</summary>
    public int LineNumber { get; private set; }

    public Guid LedgerId { get; private set; }

    /// <summary>Non-negative. Exactly one of <see cref="Debit"/> and <see cref="Credit"/> is above zero.</summary>
    public decimal Debit { get; private set; }

    public decimal Credit { get; private set; }

    internal static VoucherLine Create(
        Guid voucherId,
        int lineNumber,
        Guid ledgerId,
        decimal debit,
        decimal credit)
    {
        if (voucherId == Guid.Empty)
        {
            throw new DomainException("A voucher line must belong to a voucher.");
        }

        if (ledgerId == Guid.Empty)
        {
            throw new DomainException("Select a ledger for every voucher line.");
        }

        if (debit < 0 || credit < 0)
        {
            throw new DomainException("Voucher amounts cannot be negative. Enter the amount on the debit or credit side.");
        }

        if (debit > 0 && credit > 0)
        {
            throw new DomainException("A voucher line cannot carry both a debit and a credit amount.");
        }

        if (debit == 0 && credit == 0)
        {
            throw new DomainException("Every voucher line needs a debit or a credit amount.");
        }

        var amount = debit > 0 ? debit : credit;

        if (decimal.Round(amount, 2) != amount)
        {
            throw new DomainException("Voucher amounts cannot have more than two decimal places.");
        }

        if (amount > Voucher.MaxAmount)
        {
            throw new DomainException($"A voucher amount cannot exceed {Voucher.MaxAmount:N2}.");
        }

        return new VoucherLine
        {
            VoucherId = voucherId,
            LineNumber = lineNumber,
            LedgerId = ledgerId,
            Debit = debit,
            Credit = credit,
        };
    }
}

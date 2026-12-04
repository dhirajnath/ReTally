using ReTally.Domain.Common;

namespace ReTally.Domain.Accounting;

/// <summary>
/// A ledger's opening balance for one financial year. Keeping the balance per year
/// (instead of on the ledger) isolates each accounting period: switching years never
/// rewrites history, and a closed year's opening balance cannot be changed.
/// </summary>
public sealed class LedgerOpeningBalance : Entity
{
    public const decimal MaxAmount = 999_999_999_999.99m;

    // Required by Entity Framework Core.
    private LedgerOpeningBalance()
    {
    }

    public Guid CompanyId { get; private set; }

    public Guid FinancialYearId { get; private set; }

    public Guid LedgerId { get; private set; }

    /// <summary>Always non-negative; the side is given by <see cref="BalanceType"/>.</summary>
    public decimal Amount { get; private set; }

    public BalanceType BalanceType { get; private set; }

    public DateTime CreatedUtc { get; private set; }

    public DateTime UpdatedUtc { get; private set; }

    public static LedgerOpeningBalance Create(
        Guid companyId,
        Guid financialYearId,
        Guid ledgerId,
        decimal amount,
        BalanceType balanceType,
        DateTime utcNow)
    {
        if (companyId == Guid.Empty)
        {
            throw new DomainException("An opening balance must belong to a company.");
        }

        if (financialYearId == Guid.Empty)
        {
            throw new DomainException("An opening balance must belong to a financial year.");
        }

        if (ledgerId == Guid.Empty)
        {
            throw new DomainException("An opening balance must belong to a ledger.");
        }

        ValidateAmount(amount);

        return new LedgerOpeningBalance
        {
            CompanyId = companyId,
            FinancialYearId = financialYearId,
            LedgerId = ledgerId,
            Amount = amount,
            BalanceType = balanceType,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };
    }

    public void Update(decimal amount, BalanceType balanceType, DateTime utcNow)
    {
        ValidateAmount(amount);
        Amount = amount;
        BalanceType = balanceType;
        UpdatedUtc = utcNow;
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount < 0)
        {
            throw new DomainException("An opening balance cannot be negative. Choose the debit or credit side instead.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw new DomainException("An opening balance cannot have more than two decimal places.");
        }

        if (amount > MaxAmount)
        {
            throw new DomainException($"An opening balance cannot exceed {MaxAmount:N2}.");
        }
    }
}

using ReTally.Domain.Common;

namespace ReTally.Domain.Accounting;

/// <summary>
/// The account a transaction is posted to. A ledger belongs to one account group;
/// its classification is therefore always the group's.
/// </summary>
public sealed class Ledger : Entity
{
    private const int MaxNameLength = 60;
    private const int MaxCostCentreLength = 60;

    // Required by Entity Framework Core.
    private Ledger()
    {
    }

    public Guid CompanyId { get; private set; }

    public Guid AccountGroupId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>When true the ledger keeps bill-by-bill references for its balances.</summary>
    public bool IsBillWise { get; private set; }

    /// <summary>When true each posting to this ledger may carry a cost centre.</summary>
    public bool MaintainCostCentres { get; private set; }

    /// <summary>The cost centre suggested for new postings; optional.</summary>
    public string? DefaultCostCentre { get; private set; }

    public DateTime CreatedUtc { get; private set; }

    public DateTime UpdatedUtc { get; private set; }

    public static Ledger Create(
        Guid companyId,
        string name,
        Guid accountGroupId,
        bool isBillWise,
        bool maintainCostCentres,
        string? defaultCostCentre,
        DateTime utcNow)
    {
        if (companyId == Guid.Empty)
        {
            throw new DomainException("A ledger must belong to a company.");
        }

        if (accountGroupId == Guid.Empty)
        {
            throw new DomainException("Every ledger must belong to an account group.");
        }

        var resolvedName = Guard.RequiredText(name, "Ledger name", MaxNameLength);

        return new Ledger
        {
            CompanyId = companyId,
            AccountGroupId = accountGroupId,
            Name = resolvedName,
            IsBillWise = isBillWise,
            MaintainCostCentres = maintainCostCentres,
            DefaultCostCentre = NormalizeCostCentre(maintainCostCentres, defaultCostCentre),
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };
    }

    public void UpdateSettings(
        bool isBillWise,
        bool maintainCostCentres,
        string? defaultCostCentre,
        DateTime utcNow)
    {
        IsBillWise = isBillWise;
        MaintainCostCentres = maintainCostCentres;
        DefaultCostCentre = NormalizeCostCentre(maintainCostCentres, defaultCostCentre);
        UpdatedUtc = utcNow;
    }

    private static string? NormalizeCostCentre(bool maintainCostCentres, string? defaultCostCentre)
    {
        if (!maintainCostCentres)
        {
            if (!string.IsNullOrWhiteSpace(defaultCostCentre))
            {
                throw new DomainException(
                    "Clear the default cost centre or enable cost centres for this ledger.");
            }

            return null;
        }

        return Guard.OptionalText(defaultCostCentre, "Default cost centre", MaxCostCentreLength);
    }
}

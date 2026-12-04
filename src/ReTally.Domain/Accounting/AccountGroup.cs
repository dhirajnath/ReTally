using ReTally.Domain.Common;

namespace ReTally.Domain.Accounting;

/// <summary>
/// A node in a company's chart of accounts. A group without a parent is a primary
/// group and chooses its classification; every sub-group inherits the classification
/// of its parent so the hierarchy stays consistent.
/// </summary>
public sealed class AccountGroup : Entity
{
    private const int MaxNameLength = 60;

    // Required by Entity Framework Core.
    private AccountGroup()
    {
    }

    public Guid CompanyId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Null for a primary group.</summary>
    public Guid? ParentGroupId { get; private set; }

    public AccountClassification Classification { get; private set; }

    public DateTime CreatedUtc { get; private set; }

    public DateTime UpdatedUtc { get; private set; }

    public bool IsPrimary => ParentGroupId is null;

    public static AccountGroup Create(
        Guid companyId,
        string name,
        AccountGroup? parent,
        AccountClassification? classification,
        DateTime utcNow)
    {
        if (companyId == Guid.Empty)
        {
            throw new DomainException("An account group must belong to a company.");
        }

        var resolvedName = Guard.RequiredText(name, "Account group name", MaxNameLength);

        if (parent is not null && parent.CompanyId != companyId)
        {
            throw new DomainException("A sub-group must belong to the same company as its parent group.");
        }

        if (parent is not null && classification is { } requested && requested != parent.Classification)
        {
            throw new DomainException("A sub-group inherits the classification of its parent group.");
        }

        var resolvedClassification = parent?.Classification
            ?? classification
            ?? throw new DomainException(
                "Select a classification: asset, liability, equity, income or expense.");

        return new AccountGroup
        {
            CompanyId = companyId,
            Name = resolvedName,
            ParentGroupId = parent?.Id,
            Classification = resolvedClassification,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };
    }

    public void Rename(string name, DateTime utcNow)
    {
        Name = Guard.RequiredText(name, "Account group name", MaxNameLength);
        UpdatedUtc = utcNow;
    }
}

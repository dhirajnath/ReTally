using ReTally.Domain.Accounting;
using ReTally.Domain.Common;

namespace ReTally.Domain.Tests.Accounting;

public class AccountGroupTests
{
    private static readonly DateTime Now = new(2026, 4, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void A_primary_group_requires_a_classification()
    {
        var exception = Assert.Throws<DomainException>(() =>
            AccountGroup.Create(CompanyId, "Assets", null, null, Now));

        Assert.Contains("classification", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_primary_group_uses_the_selected_classification()
    {
        var group = AccountGroup.Create(
            CompanyId,
            "  Current Assets  ",
            null,
            AccountClassification.Asset,
            Now);

        Assert.Equal("Current Assets", group.Name);
        Assert.Equal(AccountClassification.Asset, group.Classification);
        Assert.True(group.IsPrimary);
        Assert.Null(group.ParentGroupId);
    }

    [Fact]
    public void A_sub_group_inherits_the_parent_classification()
    {
        var parent = AccountGroup.Create(CompanyId, "Liabilities", null, AccountClassification.Liability, Now);

        var child = AccountGroup.Create(CompanyId, "Duties & Taxes", parent, null, Now);

        Assert.Equal(AccountClassification.Liability, child.Classification);
        Assert.Equal(parent.Id, child.ParentGroupId);
        Assert.False(child.IsPrimary);
    }

    [Fact]
    public void A_sub_group_cannot_override_its_parents_classification()
    {
        var parent = AccountGroup.Create(CompanyId, "Income", null, AccountClassification.Income, Now);

        Assert.Throws<DomainException>(() =>
            AccountGroup.Create(CompanyId, "Sales", parent, AccountClassification.Asset, Now));
    }

    [Fact]
    public void A_parent_from_another_company_is_rejected()
    {
        var foreignParent = AccountGroup.Create(
            Guid.NewGuid(),
            "Assets",
            null,
            AccountClassification.Asset,
            Now);

        Assert.Throws<DomainException>(() =>
            AccountGroup.Create(CompanyId, "Cash", foreignParent, null, Now));
    }

    [Fact]
    public void A_group_name_is_required()
    {
        Assert.Throws<DomainException>(() =>
            AccountGroup.Create(CompanyId, "   ", null, AccountClassification.Asset, Now));
    }

    [Fact]
    public void Rename_trims_and_updates_the_timestamp()
    {
        var group = AccountGroup.Create(CompanyId, "Assets", null, AccountClassification.Asset, Now);
        var later = Now.AddDays(2);

        group.Rename("  Fixed Assets ", later);

        Assert.Equal("Fixed Assets", group.Name);
        Assert.Equal(later, group.UpdatedUtc);
    }
}

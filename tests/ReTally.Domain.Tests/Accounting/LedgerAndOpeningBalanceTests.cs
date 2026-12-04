using ReTally.Domain.Accounting;
using ReTally.Domain.Common;

namespace ReTally.Domain.Tests.Accounting;

public class LedgerAndOpeningBalanceTests
{
    private static readonly DateTime Now = new(2026, 4, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid GroupId = Guid.NewGuid();
    private static readonly Guid YearId = Guid.NewGuid();

    [Fact]
    public void A_ledger_requires_an_account_group()
    {
        Assert.Throws<DomainException>(() =>
            Ledger.Create(CompanyId, "Cash", Guid.Empty, false, false, null, Now));
    }

    [Fact]
    public void A_ledger_keeps_bill_wise_and_cost_centre_settings()
    {
        var ledger = Ledger.Create(CompanyId, "Cash", GroupId, true, true, " Head Office ", Now);

        Assert.Equal("Cash", ledger.Name);
        Assert.True(ledger.IsBillWise);
        Assert.True(ledger.MaintainCostCentres);
        Assert.Equal("Head Office", ledger.DefaultCostCentre);
    }

    [Fact]
    public void A_default_cost_centre_requires_cost_centres_to_be_enabled()
    {
        Assert.Throws<DomainException>(() =>
            Ledger.Create(CompanyId, "Cash", GroupId, false, false, "Head Office", Now));
    }

    [Fact]
    public void Updating_settings_clears_the_cost_centre_when_they_are_turned_off()
    {
        var ledger = Ledger.Create(CompanyId, "Cash", GroupId, true, true, "Head Office", Now);

        ledger.UpdateSettings(isBillWise: false, maintainCostCentres: false, defaultCostCentre: null, Now);

        Assert.False(ledger.IsBillWise);
        Assert.False(ledger.MaintainCostCentres);
        Assert.Null(ledger.DefaultCostCentre);
    }

    [Fact]
    public void An_opening_balance_keeps_the_side_and_exact_decimal_amount()
    {
        var balance = LedgerOpeningBalance.Create(
            CompanyId,
            YearId,
            Guid.NewGuid(),
            1250.50m,
            BalanceType.Credit,
            Now);

        Assert.Equal(1250.50m, balance.Amount);
        Assert.Equal(BalanceType.Credit, balance.BalanceType);
        Assert.Equal(YearId, balance.FinancialYearId);
    }

    [Fact]
    public void A_negative_opening_balance_is_rejected()
    {
        Assert.Throws<DomainException>(() => LedgerOpeningBalance.Create(
            CompanyId, YearId, Guid.NewGuid(), -1m, BalanceType.Debit, Now));
    }

    [Fact]
    public void An_opening_balance_with_paise_only_is_rejected_beyond_two_decimals()
    {
        Assert.Throws<DomainException>(() => LedgerOpeningBalance.Create(
            CompanyId, YearId, Guid.NewGuid(), 10.005m, BalanceType.Debit, Now));
    }

    [Fact]
    public void An_opening_balance_cannot_exceed_the_supported_amount()
    {
        Assert.Throws<DomainException>(() => LedgerOpeningBalance.Create(
            CompanyId,
            YearId,
            Guid.NewGuid(),
            LedgerOpeningBalance.MaxAmount + 0.01m,
            BalanceType.Debit,
            Now));
    }

    [Fact]
    public void Updating_an_opening_balance_validates_the_new_amount()
    {
        var balance = LedgerOpeningBalance.Create(
            CompanyId, YearId, Guid.NewGuid(), 0m, BalanceType.Debit, Now);

        Assert.Throws<DomainException>(() => balance.Update(-5m, BalanceType.Credit, Now));

        balance.Update(99.99m, BalanceType.Credit, Now);
        Assert.Equal(99.99m, balance.Amount);
        Assert.Equal(BalanceType.Credit, balance.BalanceType);
    }
}

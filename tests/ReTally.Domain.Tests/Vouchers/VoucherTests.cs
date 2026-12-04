using ReTally.Domain.Common;
using ReTally.Domain.Vouchers;

namespace ReTally.Domain.Tests.Vouchers;

public class VoucherTests
{
    private static readonly DateTime Now = new(2026, 4, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid YearId = Guid.NewGuid();
    private static readonly Guid CashLedger = Guid.NewGuid();
    private static readonly Guid SalesLedger = Guid.NewGuid();

    private static VoucherLineDraft Debit(Guid ledgerId, decimal amount) => new(ledgerId, amount, 0m);

    private static VoucherLineDraft Credit(Guid ledgerId, decimal amount) => new(ledgerId, 0m, amount);

    private static Voucher BalancedVoucher(IEnumerable<VoucherLineDraft>? lines = null) =>
        Voucher.Create(
            CompanyId,
            YearId,
            VoucherType.Receipt,
            1,
            new DateOnly(2026, 4, 10),
            "  Cash sale  ",
            lines ?? [Debit(CashLedger, 1250.50m), Credit(SalesLedger, 1250.50m)],
            Now);

    [Fact]
    public void A_balanced_voucher_keeps_its_lines_and_totals()
    {
        var voucher = BalancedVoucher();

        Assert.Equal(CompanyId, voucher.CompanyId);
        Assert.Equal(YearId, voucher.FinancialYearId);
        Assert.Equal(VoucherType.Receipt, voucher.VoucherType);
        Assert.Equal(1, voucher.Number);
        Assert.Equal("Cash sale", voucher.Narration);
        Assert.Equal(2, voucher.Lines.Count);
        Assert.Equal(1250.50m, voucher.TotalDebit);
        Assert.Equal(1250.50m, voucher.TotalCredit);
        Assert.Equal(1250.50m, voucher.Amount);
        Assert.True(voucher.IsBalanced);
        Assert.Equal([1, 2], voucher.Lines.Select(line => line.LineNumber));
        Assert.All(voucher.Lines, line => Assert.Equal(voucher.Id, line.VoucherId));
    }

    [Fact]
    public void An_unbalanced_voucher_is_rejected()
    {
        var exception = Assert.Throws<DomainException>(() => BalancedVoucher(
            [Debit(CashLedger, 500m), Credit(SalesLedger, 499.99m)]));

        Assert.Contains("not balanced", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_voucher_needs_at_least_two_lines()
    {
        Assert.Throws<DomainException>(() => BalancedVoucher([Debit(CashLedger, 100m)]));
    }

    [Fact]
    public void A_line_cannot_carry_both_sides()
    {
        Assert.Throws<DomainException>(() => BalancedVoucher(
            [new VoucherLineDraft(CashLedger, 100m, 100m), Credit(SalesLedger, 100m)]));
    }

    [Fact]
    public void A_line_needs_an_amount()
    {
        Assert.Throws<DomainException>(() => BalancedVoucher(
            [new VoucherLineDraft(CashLedger, 0m, 0m), Credit(SalesLedger, 100m)]));
    }

    [Fact]
    public void A_line_needs_a_ledger()
    {
        Assert.Throws<DomainException>(() => BalancedVoucher(
            [Debit(Guid.Empty, 100m), Credit(SalesLedger, 100m)]));
    }

    [Fact]
    public void Negative_amounts_are_rejected()
    {
        Assert.Throws<DomainException>(() => BalancedVoucher(
            [new VoucherLineDraft(CashLedger, -100m, 0m), Credit(SalesLedger, 100m)]));
    }

    [Fact]
    public void Amounts_with_more_than_two_decimal_places_are_rejected()
    {
        Assert.Throws<DomainException>(() => BalancedVoucher(
            [Debit(CashLedger, 100.005m), Credit(SalesLedger, 100.005m)]));
    }

    [Fact]
    public void Amounts_above_the_supported_maximum_are_rejected()
    {
        var tooLarge = Voucher.MaxAmount + 0.01m;

        Assert.Throws<DomainException>(() => BalancedVoucher(
            [Debit(CashLedger, tooLarge), Credit(SalesLedger, tooLarge)]));
    }

    [Fact]
    public void A_voucher_requires_a_known_type_and_a_positive_number()
    {
        Assert.Throws<DomainException>(() => Voucher.Create(
            CompanyId,
            YearId,
            (VoucherType)99,
            1,
            new DateOnly(2026, 4, 10),
            null,
            [Debit(CashLedger, 10m), Credit(SalesLedger, 10m)],
            Now));

        Assert.Throws<DomainException>(() => Voucher.Create(
            CompanyId,
            YearId,
            VoucherType.Payment,
            0,
            new DateOnly(2026, 4, 10),
            null,
            [Debit(CashLedger, 10m), Credit(SalesLedger, 10m)],
            Now));
    }

    [Fact]
    public void A_voucher_requires_a_date()
    {
        Assert.Throws<DomainException>(() => Voucher.Create(
            CompanyId,
            YearId,
            VoucherType.Payment,
            1,
            default,
            null,
            [Debit(CashLedger, 10m), Credit(SalesLedger, 10m)],
            Now));
    }

    [Fact]
    public void A_narration_cannot_exceed_the_supported_length()
    {
        var longNarration = new string('x', Voucher.MaxNarrationLength + 1);

        Assert.Throws<DomainException>(() => Voucher.Create(
            CompanyId,
            YearId,
            VoucherType.Payment,
            1,
            new DateOnly(2026, 4, 10),
            longNarration,
            [Debit(CashLedger, 10m), Credit(SalesLedger, 10m)],
            Now));
    }
}

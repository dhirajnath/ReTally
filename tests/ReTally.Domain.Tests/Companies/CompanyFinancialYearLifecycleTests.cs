using ReTally.Domain.Common;
using ReTally.Domain.Companies;

namespace ReTally.Domain.Tests.Companies;

public class CompanyFinancialYearLifecycleTests
{
    private static readonly DateTime Now = new(2026, 4, 10, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void CloseFinancialYear_rejects_the_active_year()
    {
        var company = CreateCompany();
        var active = company.ActiveFinancialYear!;

        var error = Assert.Throws<DomainException>(() => company.CloseFinancialYear(active.Id, Now));

        Assert.Contains("cannot be closed", error.Message, StringComparison.Ordinal);
        Assert.False(active.IsClosed);
        Assert.True(active.IsActive);
    }

    [Fact]
    public void CloseFinancialYear_closes_an_inactive_year_and_leaves_the_active_one_open()
    {
        var company = CreateCompany();
        var first = company.FinancialYears[0];
        var second = company.AddFinancialYear(
            new DateOnly(2027, 4, 1),
            new DateOnly(2028, 3, 31),
            null,
            Now);

        var closedAt = Now.AddMonths(2);
        company.CloseFinancialYear(first.Id, closedAt);

        Assert.True(first.IsClosed);
        Assert.False(first.IsActive);
        Assert.Equal(closedAt, first.ClosedUtc);
        Assert.Same(second, company.ActiveFinancialYear);
        Assert.Equal(closedAt, company.UpdatedUtc);
    }

    [Fact]
    public void CloseFinancialYear_rejects_a_year_that_is_already_closed()
    {
        var company = CreateCompany();
        var first = company.FinancialYears[0];
        company.AddFinancialYear(new DateOnly(2027, 4, 1), new DateOnly(2028, 3, 31), null, Now);
        company.CloseFinancialYear(first.Id, Now);

        var error = Assert.Throws<DomainException>(() => company.CloseFinancialYear(first.Id, Now));

        Assert.Contains("already closed", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CloseFinancialYear_rejects_an_unknown_year()
    {
        var company = CreateCompany();

        var error = Assert.Throws<DomainException>(
            () => company.CloseFinancialYear(Guid.CreateVersion7(), Now));

        Assert.Contains("does not belong to this company", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_closed_year_cannot_be_made_active_again()
    {
        var company = CreateCompany();
        var first = company.FinancialYears[0];
        company.AddFinancialYear(new DateOnly(2027, 4, 1), new DateOnly(2028, 3, 31), null, Now);
        company.CloseFinancialYear(first.Id, Now);

        var error = Assert.Throws<DomainException>(() => company.SetActiveFinancialYear(first.Id, Now));

        Assert.Contains("closed", error.Message, StringComparison.Ordinal);
        Assert.False(first.IsActive);
    }

    private static Company CreateCompany() => Company.Create(
        new CompanyDetails
        {
            Name = "Acme Traders",
            BooksBeginDate = new DateOnly(2026, 4, 1),
        },
        Now);
}

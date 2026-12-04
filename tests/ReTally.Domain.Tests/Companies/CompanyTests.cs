using ReTally.Domain.Common;
using ReTally.Domain.Companies;

namespace ReTally.Domain.Tests.Companies;

public class CompanyTests
{
    private static readonly DateTime Now = new(2026, 4, 10, 9, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly BooksBegin = new(2026, 4, 1);

    [Fact]
    public void Create_requires_a_company_name()
    {
        var details = BaseDetails() with { Name = "   " };

        var error = Assert.Throws<DomainException>(() => Company.Create(details, Now));

        Assert.Equal("Company name is required.", error.Message);
    }

    [Fact]
    public void Create_trims_the_name_and_defaults_to_inr()
    {
        var company = Company.Create(BaseDetails() with { Name = "  Acme Traders  " }, Now);

        Assert.Equal("Acme Traders", company.Name);
        Assert.Equal("INR", company.BaseCurrencyCode);
        Assert.Equal(BooksBegin, company.BooksBeginDate);
        Assert.Equal(Now, company.CreatedUtc);
        Assert.Equal(Now, company.UpdatedUtc);
        Assert.NotEqual(Guid.Empty, company.Id);
    }

    [Fact]
    public void Create_opens_the_first_financial_year_from_the_books_begin_date()
    {
        var company = Company.Create(BaseDetails(), Now);

        var year = Assert.Single(company.FinancialYears);
        Assert.Equal("FY 2026-27", year.Name);
        Assert.Equal(new DateOnly(2026, 4, 1), year.StartDate);
        Assert.Equal(new DateOnly(2027, 3, 31), year.EndDate);
        Assert.True(year.IsActive);
        Assert.Same(year, company.ActiveFinancialYear);
        Assert.Equal(company.Id, year.CompanyId);
    }

    [Fact]
    public void Create_requires_a_books_begin_date()
    {
        var details = BaseDetails() with { BooksBeginDate = default };

        var error = Assert.Throws<DomainException>(() => Company.Create(details, Now));

        Assert.Equal("Books beginning date is required.", error.Message);
    }

    [Fact]
    public void Create_accepts_a_valid_gstin_and_pan()
    {
        var details = BaseDetails() with { Gstin = "02abcde1234f1z5", Pan = "abcde1234f" };

        var company = Company.Create(details, Now);

        Assert.Equal("02ABCDE1234F1Z5", company.Gstin);
        Assert.Equal("ABCDE1234F", company.Pan);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("02ABCDE1234F1Z")]
    [InlineData("02ABCDE1234F1Z55")]
    public void Create_rejects_an_invalid_gstin(string gstin)
    {
        var details = BaseDetails() with { Gstin = gstin };

        Assert.Throws<DomainException>(() => Company.Create(details, Now));
    }

    [Fact]
    public void Create_rejects_an_invalid_pan()
    {
        var details = BaseDetails() with { Pan = "ABCDE1234" };

        Assert.Throws<DomainException>(() => Company.Create(details, Now));
    }

    [Theory]
    [InlineData("a@b")]
    [InlineData("no-at-sign")]
    [InlineData("two@@example.com")]
    public void Create_rejects_an_invalid_email(string email)
    {
        var details = BaseDetails() with { Email = email };

        Assert.Throws<DomainException>(() => Company.Create(details, Now));
    }

    [Fact]
    public void Create_rejects_an_invalid_currency_code()
    {
        var details = BaseDetails() with { BaseCurrencyCode = "RUPEE" };

        Assert.Throws<DomainException>(() => Company.Create(details, Now));
    }

    [Fact]
    public void AddFinancialYear_rejects_an_overlapping_period()
    {
        var company = Company.Create(BaseDetails(), Now);

        var error = Assert.Throws<DomainException>(() =>
            company.AddFinancialYear(new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31), null, Now));

        Assert.Contains("already covers", error.Message, StringComparison.Ordinal);
        Assert.Single(company.FinancialYears);
    }

    [Fact]
    public void AddFinancialYear_activates_the_new_year_and_deactivates_the_old_one()
    {
        var company = Company.Create(BaseDetails(), Now);

        var next = company.AddFinancialYear(
            new DateOnly(2027, 4, 1),
            new DateOnly(2028, 3, 31),
            null,
            Now);

        Assert.Equal(2, company.FinancialYears.Count);
        Assert.True(next.IsActive);
        Assert.Same(next, company.ActiveFinancialYear);
        Assert.All(
            company.FinancialYears.Where(year => year.Id != next.Id),
            year => Assert.False(year.IsActive));
        Assert.Equal("FY 2027-28", next.Name);
    }

    [Fact]
    public void SetActiveFinancialYear_switches_the_open_period()
    {
        var company = Company.Create(BaseDetails(), Now);
        var first = company.FinancialYears[0];
        var next = company.AddFinancialYear(
            new DateOnly(2027, 4, 1),
            new DateOnly(2028, 3, 31),
            null,
            Now);

        company.SetActiveFinancialYear(first.Id, Now);

        Assert.True(first.IsActive);
        Assert.False(next.IsActive);
        Assert.Same(first, company.ActiveFinancialYear);
    }

    private static CompanyDetails BaseDetails() => new()
    {
        Name = "Acme Traders",
        BooksBeginDate = BooksBegin,
        Country = "India",
    };
}

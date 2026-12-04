using ReTally.Domain.Common;
using ReTally.Domain.FinancialYears;

namespace ReTally.Domain.Tests.FinancialYears;

public class FinancialYearTests
{
    private static readonly DateTime Now = new(2026, 4, 10, 9, 30, 0, DateTimeKind.Utc);
    private static readonly Guid CompanyId = Guid.CreateVersion7();

    [Fact]
    public void CreateFromStart_builds_a_twelve_month_year()
    {
        var year = FinancialYear.CreateFromStart(CompanyId, new DateOnly(2026, 4, 1), Now);

        Assert.Equal("FY 2026-27", year.Name);
        Assert.Equal(new DateOnly(2026, 4, 1), year.StartDate);
        Assert.Equal(new DateOnly(2027, 3, 31), year.EndDate);
        Assert.True(year.IsActive);
        Assert.False(year.IsClosed);
        Assert.Equal(CompanyId, year.CompanyId);
    }

    [Fact]
    public void CreateFromStart_names_a_non_april_year_with_its_dates()
    {
        var year = FinancialYear.CreateFromStart(CompanyId, new DateOnly(2026, 1, 1), Now);

        Assert.Equal("01 Jan 2026 - 31 Dec 2026", year.Name);
    }

    [Fact]
    public void Create_rejects_an_end_date_before_the_start_date()
    {
        var error = Assert.Throws<DomainException>(() => FinancialYear.Create(
            CompanyId,
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 3, 31),
            null,
            Now));

        Assert.Contains("before the start date", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_rejects_a_year_shorter_than_a_month()
    {
        Assert.Throws<DomainException>(() => FinancialYear.Create(
            CompanyId,
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 10),
            null,
            Now));
    }

    [Fact]
    public void Create_rejects_a_year_without_a_company()
    {
        Assert.Throws<DomainException>(() =>
            FinancialYear.CreateFromStart(Guid.Empty, new DateOnly(2026, 4, 1), Now));
    }

    [Theory]
    [InlineData("2026-04-01", "2026-12-31", true)]
    [InlineData("2027-01-01", "2027-03-31", true)]
    [InlineData("2025-04-01", "2026-03-31", false)]
    [InlineData("2027-04-01", "2028-03-31", false)]
    [InlineData("2024-04-01", "2025-03-31", false)]
    public void Overlaps_detects_shared_days(string start, string end, bool expected)
    {
        var year = FinancialYear.CreateFromStart(CompanyId, new DateOnly(2026, 4, 1), Now);

        var overlaps = year.Overlaps(DateOnly.Parse(start), DateOnly.Parse(end));

        Assert.Equal(expected, overlaps);
    }

    [Fact]
    public void Close_marks_the_year_closed_and_inactive()
    {
        var year = FinancialYear.CreateFromStart(CompanyId, new DateOnly(2026, 4, 1), Now);
        var closedAt = Now.AddMonths(18);

        year.Close(closedAt);

        Assert.True(year.IsClosed);
        Assert.False(year.IsActive);
        Assert.Equal(closedAt, year.ClosedUtc);
    }
}

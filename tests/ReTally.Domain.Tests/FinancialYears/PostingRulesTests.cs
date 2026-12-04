using ReTally.Domain.Common;
using ReTally.Domain.FinancialYears;

namespace ReTally.Domain.Tests.FinancialYears;

public class PostingRulesTests
{
    private static readonly DateTime Now = new(2026, 4, 1, 9, 0, 0, DateTimeKind.Utc);

    private static FinancialYear Year() => FinancialYear.Create(
        Guid.NewGuid(),
        new DateOnly(2026, 4, 1),
        new DateOnly(2027, 3, 31),
        null,
        Now);

    [Fact]
    public void Posting_inside_an_open_year_is_allowed()
    {
        var year = Year();

        year.EnsurePostingAllowed(new DateOnly(2026, 4, 1));
        year.EnsurePostingAllowed(new DateOnly(2027, 3, 31));
    }

    [Fact]
    public void Posting_outside_the_year_is_rejected()
    {
        var year = Year();

        var exception = Assert.Throws<DomainException>(
            () => year.EnsurePostingAllowed(new DateOnly(2027, 4, 1)));

        Assert.Contains("falls outside", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Posting_to_a_closed_year_is_rejected()
    {
        var year = Year();
        year.Close(Now);

        var exception = Assert.Throws<DomainException>(
            () => year.EnsurePostingAllowed(new DateOnly(2026, 6, 1)));

        Assert.Contains("closed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}

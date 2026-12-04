using ReTally.Domain.Common;

namespace ReTally.Domain.FinancialYears;

/// <summary>
/// An accounting period belonging to a company. Financial years are never deleted;
/// they are closed so that historical data and audit trails remain intact.
/// </summary>
public sealed class FinancialYear : Entity
{
    private const int MinDays = 28;
    private const int MaxDays = 731;

    // Required by Entity Framework Core.
    private FinancialYear()
    {
    }

    public Guid CompanyId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsClosed { get; private set; }

    public DateTime? ClosedUtc { get; private set; }

    public DateTime CreatedUtc { get; private set; }

    /// <summary>Creates a standard twelve month year beginning on <paramref name="startDate"/>.</summary>
    public static FinancialYear CreateFromStart(Guid companyId, DateOnly startDate, DateTime utcNow)
    {
        var endDate = startDate.AddYears(1).AddDays(-1);
        return Create(companyId, startDate, endDate, null, utcNow);
    }

    public static FinancialYear Create(
        Guid companyId,
        DateOnly startDate,
        DateOnly endDate,
        string? name,
        DateTime utcNow)
    {
        if (companyId == Guid.Empty)
        {
            throw new DomainException("A financial year must belong to a company.");
        }

        if (endDate < startDate)
        {
            throw new DomainException("Financial year end date cannot be before the start date.");
        }

        var days = endDate.DayNumber - startDate.DayNumber + 1;
        if (days is < MinDays or > MaxDays)
        {
            throw new DomainException(
                $"A financial year must be between {MinDays} and {MaxDays} days long.");
        }

        var resolvedName = string.IsNullOrWhiteSpace(name)
            ? BuildName(startDate, endDate)
            : Guard.RequiredText(name, "Financial year name", 40);

        return new FinancialYear
        {
            CompanyId = companyId,
            Name = resolvedName,
            StartDate = startDate,
            EndDate = endDate,
            IsActive = true,
            IsClosed = false,
            CreatedUtc = utcNow,
        };
    }

    public bool Overlaps(DateOnly startDate, DateOnly endDate)
        => startDate <= EndDate && StartDate <= endDate;

    public bool Contains(DateOnly date) => date >= StartDate && date <= EndDate;

    /// <summary>
    /// Guards any write (voucher, opening balance, adjustment) against a period that is
    /// closed or does not include the posting date.
    /// </summary>
    public void EnsurePostingAllowed(DateOnly postingDate, string documentKind = "Transactions")
    {
        if (IsClosed)
        {
            throw new DomainException(
                $"Financial year '{Name}' is closed. {documentKind} cannot be posted to it.");
        }

        if (!Contains(postingDate))
        {
            throw new DomainException(
                $"{postingDate:dd MMM yyyy} falls outside financial year '{Name}' " +
                $"({StartDate:dd MMM yyyy} to {EndDate:dd MMM yyyy}).");
        }
    }

    /// <summary>Marks the year as closed. A closed year can no longer be the active year.</summary>
    public void Close(DateTime utcNow)
    {
        IsClosed = true;
        IsActive = false;
        ClosedUtc = utcNow;
    }

    internal void Activate()
    {
        if (IsClosed)
        {
            throw new DomainException($"Financial year '{Name}' is closed and cannot be reopened.");
        }

        IsActive = true;
    }

    internal void Deactivate() => IsActive = false;

    public static string BuildName(DateOnly startDate, DateOnly endDate)
    {
        var isStandardYear = startDate is { Month: 4, Day: 1 } && endDate.Month == 3 && endDate.Day == 31;
        return isStandardYear
            ? $"FY {startDate.Year}-{endDate.Year % 100:00}"
            : $"{startDate:dd MMM yyyy} - {endDate:dd MMM yyyy}";
    }
}

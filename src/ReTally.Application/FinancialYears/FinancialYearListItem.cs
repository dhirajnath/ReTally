namespace ReTally.Application.FinancialYears;

/// <summary>Read model for a company's financial years. Detached from the persistence context.</summary>
public sealed record FinancialYearListItem(
    Guid Id,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsActive,
    bool IsClosed,
    DateTime? ClosedUtc)
{
    public string RangeDisplay => $"{StartDate:dd MMM yyyy} - {EndDate:dd MMM yyyy}";

    public int DayCount => EndDate.DayNumber - StartDate.DayNumber + 1;

    public string StatusDisplay => IsClosed ? "Closed" : IsActive ? "Active" : "Not active";

    public string ClosedDisplay => ClosedUtc is { } closed ? closed.ToLocalTime().ToString("dd MMM yyyy, HH:mm") : "-";

    public bool CanActivate => !IsActive && !IsClosed;

    public bool CanClose => !IsActive && !IsClosed;
}

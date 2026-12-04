namespace ReTally.Application.FinancialYears;

/// <summary>Input for opening a new financial year. The domain validates the period.</summary>
public sealed record AddFinancialYearRequest
{
    public DateOnly StartDate { get; init; }

    public DateOnly EndDate { get; init; }

    /// <summary>Optional label; the period dates are used when this is blank.</summary>
    public string? Name { get; init; }
}

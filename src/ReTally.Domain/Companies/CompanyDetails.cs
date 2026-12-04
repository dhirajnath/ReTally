namespace ReTally.Domain.Companies;

/// <summary>
/// Unvalidated input for creating a company. The domain factory
/// (<see cref="Company.Create"/>) is the single place that validates and normalizes it.
/// </summary>
public sealed record CompanyDetails
{
    public required string Name { get; init; }

    public string? MailingName { get; init; }

    public string? AddressLine1 { get; init; }

    public string? AddressLine2 { get; init; }

    public string? City { get; init; }

    public string? State { get; init; }

    public string? Pincode { get; init; }

    public string? Country { get; init; }

    public string? Phone { get; init; }

    public string? Email { get; init; }

    public string? Gstin { get; init; }

    public string? Pan { get; init; }

    public DateOnly BooksBeginDate { get; init; }

    public string? BaseCurrencyCode { get; init; }
}

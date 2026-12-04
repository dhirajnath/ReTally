namespace ReTally.Application.Companies;

/// <summary>Read model for company lists and headers. Detached from the persistence context.</summary>
public sealed record CompanyListItem(
    Guid Id,
    string Name,
    string? MailingName,
    string BaseCurrencyCode,
    string ActiveFinancialYearName,
    DateOnly FinancialYearStart,
    DateOnly FinancialYearEnd,
    int FinancialYearCount,
    DateOnly BooksBeginDate,
    DateTime CreatedUtc)
{
    public string FinancialYearRange => $"{FinancialYearStart:dd MMM yyyy} - {FinancialYearEnd:dd MMM yyyy}";

    public string BooksBeginDisplay => BooksBeginDate.ToString("dd MMM yyyy");

    public string CreatedDisplay => CreatedUtc.ToLocalTime().ToString("dd MMM yyyy, HH:mm");
}

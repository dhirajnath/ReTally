using System.Text.RegularExpressions;
using ReTally.Domain.Common;
using ReTally.Domain.FinancialYears;

namespace ReTally.Domain.Companies;

/// <summary>
/// A company (the top level accounting entity). A company owns one or more
/// financial years; exactly one of them is active at a time.
/// </summary>
public sealed class Company : Entity
{
    private const int MaxNameLength = 100;
    private const int MaxTextLength = 200;

    private static readonly Regex BaseCurrencyPattern = new("^[A-Z]{3}$", RegexOptions.Compiled);
    private static readonly Regex GstinPattern = new(
        "^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$",
        RegexOptions.Compiled);
    private static readonly Regex PanPattern = new("^[A-Z]{5}[0-9]{4}[A-Z]$", RegexOptions.Compiled);

    private readonly List<FinancialYear> _financialYears = [];

    // Required by Entity Framework Core.
    private Company()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public string? MailingName { get; private set; }

    public string? AddressLine1 { get; private set; }

    public string? AddressLine2 { get; private set; }

    public string? City { get; private set; }

    public string? State { get; private set; }

    public string? Pincode { get; private set; }

    public string? Country { get; private set; }

    public string? Phone { get; private set; }

    public string? Email { get; private set; }

    public string? Gstin { get; private set; }

    public string? Pan { get; private set; }

    /// <summary>First day of the company's books. Drives the initial financial year.</summary>
    public DateOnly BooksBeginDate { get; private set; }

    public string BaseCurrencyCode { get; private set; } = "INR";

    public DateTime CreatedUtc { get; private set; }

    public DateTime UpdatedUtc { get; private set; }

    /// <summary>Financial years ordered by start date, oldest first.</summary>
    public IReadOnlyList<FinancialYear> FinancialYears => _financialYears;

    public FinancialYear? ActiveFinancialYear => _financialYears.FirstOrDefault(year => year.IsActive);

    public static Company Create(CompanyDetails details, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(details);

        var name = Guard.RequiredText(details.Name, "Company name", MaxNameLength);
        var currency = NormalizeCurrency(details.BaseCurrencyCode);
        var booksBegin = details.BooksBeginDate == default
            ? throw new DomainException("Books beginning date is required.")
            : details.BooksBeginDate;

        if (booksBegin.Year is < 1900 or > 2200)
        {
            throw new DomainException("Books beginning date must be between 1900 and 2200.");
        }

        var company = new Company
        {
            Name = name,
            MailingName = Guard.OptionalText(details.MailingName, "Mailing name", MaxNameLength),
            AddressLine1 = Guard.OptionalText(details.AddressLine1, "Address line 1", MaxTextLength),
            AddressLine2 = Guard.OptionalText(details.AddressLine2, "Address line 2", MaxTextLength),
            City = Guard.OptionalText(details.City, "City", MaxTextLength),
            State = Guard.OptionalText(details.State, "State", MaxTextLength),
            Pincode = Guard.OptionalText(details.Pincode, "PIN code", 20),
            Country = Guard.OptionalText(details.Country, "Country", MaxTextLength),
            Phone = Guard.OptionalText(details.Phone, "Phone", 40),
            Email = NormalizeEmail(details.Email),
            Gstin = NormalizeGstin(details.Gstin),
            Pan = NormalizePan(details.Pan),
            BooksBeginDate = booksBegin,
            BaseCurrencyCode = currency,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        var firstYear = FinancialYear.CreateFromStart(company.Id, booksBegin, utcNow);
        company._financialYears.Add(firstYear);

        return company;
    }

    /// <summary>Adds a new active financial year, rejecting any overlap with existing years.</summary>
    public FinancialYear AddFinancialYear(DateOnly startDate, DateOnly endDate, string? name, DateTime utcNow)
    {
        if (_financialYears.Any(year => year.Overlaps(startDate, endDate)))
        {
            throw new DomainException(
                $"A financial year already covers {startDate:dd MMM yyyy} to {endDate:dd MMM yyyy}.");
        }

        var financialYear = FinancialYear.Create(Id, startDate, endDate, name, utcNow);

        foreach (var existing in _financialYears)
        {
            existing.Deactivate();
        }

        _financialYears.Add(financialYear);
        _financialYears.Sort(static (left, right) => left.StartDate.CompareTo(right.StartDate));
        UpdatedUtc = utcNow;
        return financialYear;
    }

    /// <summary>
    /// Closes a financial year permanently. The active year cannot be closed, so a
    /// company always keeps one open period to post vouchers against.
    /// </summary>
    public void CloseFinancialYear(Guid financialYearId, DateTime utcNow)
    {
        var target = _financialYears.FirstOrDefault(year => year.Id == financialYearId)
            ?? throw new DomainException("The selected financial year does not belong to this company.");

        if (target.IsClosed)
        {
            throw new DomainException($"Financial year '{target.Name}' is already closed.");
        }

        if (target.IsActive)
        {
            throw new DomainException(
                $"Financial year '{target.Name}' is active and cannot be closed. Activate another year first.");
        }

        target.Close(utcNow);
        UpdatedUtc = utcNow;
    }

    public void SetActiveFinancialYear(Guid financialYearId, DateTime utcNow)
    {
        var target = _financialYears.FirstOrDefault(year => year.Id == financialYearId)
            ?? throw new DomainException("The selected financial year does not belong to this company.");

        foreach (var existing in _financialYears)
        {
            existing.Deactivate();
        }

        target.Activate();
        UpdatedUtc = utcNow;
    }

    private static string NormalizeCurrency(string? value)
    {
        var currency = string.IsNullOrWhiteSpace(value) ? "INR" : value.Trim().ToUpperInvariant();
        if (!BaseCurrencyPattern.IsMatch(currency))
        {
            throw new DomainException("Base currency must be a three letter ISO code, for example INR.");
        }

        return currency;
    }

    private static string? NormalizeGstin(string? value)
    {
        var gstin = Guard.OptionalText(value, "GSTIN", 15);
        if (gstin is null)
        {
            return null;
        }

        gstin = gstin.ToUpperInvariant();
        if (!GstinPattern.IsMatch(gstin))
        {
            throw new DomainException("GSTIN must be a valid 15 character Indian GST number.");
        }

        return gstin;
    }

    private static string? NormalizePan(string? value)
    {
        var pan = Guard.OptionalText(value, "PAN", 10);
        if (pan is null)
        {
            return null;
        }

        pan = pan.ToUpperInvariant();
        if (!PanPattern.IsMatch(pan))
        {
            throw new DomainException("PAN must be a valid 10 character number, for example ABCDE1234F.");
        }

        return pan;
    }

    private static string? NormalizeEmail(string? value)
    {
        var email = Guard.OptionalText(value, "Email", MaxTextLength);
        if (email is null)
        {
            return null;
        }

        var at = email.IndexOf('@');
        if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1 || email.Contains(' '))
        {
            throw new DomainException("Email address is not valid.");
        }

        var domain = email[(at + 1)..];
        var lastDot = domain.LastIndexOf('.');
        if (lastDot <= 0 || lastDot == domain.Length - 1 || email.Contains("..", StringComparison.Ordinal))
        {
            throw new DomainException("Email address is not valid.");
        }

        return email;
    }
}

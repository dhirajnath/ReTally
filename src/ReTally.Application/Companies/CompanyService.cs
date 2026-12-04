using ReTally.Application.Abstractions;
using ReTally.Application.Common;
using ReTally.Domain.Auditing;
using ReTally.Domain.Common;
using ReTally.Domain.Companies;

namespace ReTally.Application.Companies;

public sealed class CompanyService : ICompanyService
{
    private readonly ICompanyRepository _companies;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public CompanyService(
        ICompanyRepository companies,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IClock clock,
        ICurrentUser currentUser)
    {
        _companies = companies;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _clock = clock;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<CompanyListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        var companies = await _companies.ListAsync(cancellationToken);
        return companies.Select(Map).ToList();
    }

    public async Task<CompanyListItem?> GetAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var company = await _companies.GetByIdAsync(companyId, cancellationToken);
        return company is null ? null : Map(company);
    }

    public async Task<CompanyListItem> CreateAsync(
        CreateCompanyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            throw new DomainException("Company name is required.");
        }

        if (await _companies.ExistsByNameAsync(name, cancellationToken))
        {
            throw new DuplicateCompanyNameException(name);
        }

        var now = _clock.UtcNow;
        var details = new CompanyDetails
        {
            Name = name,
            MailingName = request.MailingName,
            AddressLine1 = request.AddressLine1,
            AddressLine2 = request.AddressLine2,
            City = request.City,
            State = request.State,
            Pincode = request.Pincode,
            Country = request.Country,
            Phone = request.Phone,
            Email = request.Email,
            Gstin = request.Gstin,
            Pan = request.Pan,
            BooksBeginDate = request.BooksBeginDate,
            BaseCurrencyCode = request.BaseCurrencyCode,
        };

        var company = Company.Create(details, now);

        try
        {
            await _unitOfWork.ExecuteAsync(
            _ =>
            {
                _companies.Add(company);

                var financialYear = company.ActiveFinancialYear
                    ?? throw new DomainException("A company must have an active financial year.");

                _audit.Record(
                    company.Id,
                    nameof(Company),
                    company.Id,
                    AuditAction.Created,
                    $"Created company '{company.Name}' with financial year '{financialYear.Name}' " +
                    $"({financialYear.StartDate:dd MMM yyyy} to {financialYear.EndDate:dd MMM yyyy}).");

                return Task.FromResult(true);
            },
            cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // The unique index on Companies.Name is the last line of defence against two
            // windows creating the same company at the same moment.
            throw new DuplicateCompanyNameException(name);
        }

        return Map(company);
    }

    private static CompanyListItem Map(Company company)
    {
        var financialYear = company.ActiveFinancialYear
            ?? company.FinancialYears.OrderBy(year => year.StartDate).LastOrDefault()
            ?? throw new DomainException($"Company '{company.Name}' has no financial year.");

        return new CompanyListItem(
            company.Id,
            company.Name,
            company.MailingName,
            company.BaseCurrencyCode,
            financialYear.Name,
            financialYear.StartDate,
            financialYear.EndDate,
            company.FinancialYears.Count,
            company.BooksBeginDate,
            company.CreatedUtc);
    }
}

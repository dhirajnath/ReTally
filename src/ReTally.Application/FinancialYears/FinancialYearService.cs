using ReTally.Application.Abstractions;
using ReTally.Application.Common;
using ReTally.Domain.Auditing;
using ReTally.Domain.Common;
using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;

namespace ReTally.Application.FinancialYears;

public sealed class FinancialYearService : IFinancialYearService
{
    private readonly ICompanyRepository _companies;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IClock _clock;

    public FinancialYearService(
        ICompanyRepository companies,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IClock clock)
    {
        _companies = companies;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _clock = clock;
    }

    public async Task<IReadOnlyList<FinancialYearListItem>> ListAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var company = await RequireCompanyAsync(companyId, cancellationToken);
        return Map(company);
    }

    public Task<IReadOnlyList<FinancialYearListItem>> AddAsync(
        Guid companyId,
        AddFinancialYearRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteAsync(
            async token =>
            {
                var company = await RequireCompanyAsync(companyId, token);
                var now = _clock.UtcNow;

                var year = company.AddFinancialYear(request.StartDate, request.EndDate, request.Name, now);
                _companies.AddFinancialYear(year);

                _audit.Record(
                    company.Id,
                    nameof(FinancialYear),
                    year.Id,
                    AuditAction.Created,
                    $"Opened financial year '{year.Name}' " +
                    $"({year.StartDate:dd MMM yyyy} to {year.EndDate:dd MMM yyyy}) and set it active.");

                return Map(company);
            },
            cancellationToken);
    }

    public Task<IReadOnlyList<FinancialYearListItem>> SetActiveAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken = default)
    {
        return _unitOfWork.ExecuteAsync(
            async token =>
            {
                var company = await RequireCompanyAsync(companyId, token);
                var year = FindYear(company, financialYearId);
                var now = _clock.UtcNow;

                company.SetActiveFinancialYear(financialYearId, now);

                _audit.Record(
                    company.Id,
                    nameof(FinancialYear),
                    year.Id,
                    AuditAction.Updated,
                    $"Set financial year '{year.Name}' ({year.StartDate:dd MMM yyyy} to " +
                    $"{year.EndDate:dd MMM yyyy}) as the active period.");

                return Map(company);
            },
            cancellationToken);
    }

    public Task<IReadOnlyList<FinancialYearListItem>> CloseAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken = default)
    {
        return _unitOfWork.ExecuteAsync(
            async token =>
            {
                var company = await RequireCompanyAsync(companyId, token);
                var year = FindYear(company, financialYearId);
                var now = _clock.UtcNow;

                company.CloseFinancialYear(financialYearId, now);

                _audit.Record(
                    company.Id,
                    nameof(FinancialYear),
                    year.Id,
                    AuditAction.Closed,
                    $"Closed financial year '{year.Name}' " +
                    $"({year.StartDate:dd MMM yyyy} to {year.EndDate:dd MMM yyyy}).");

                return Map(company);
            },
            cancellationToken);
    }

    private async Task<Company> RequireCompanyAsync(Guid companyId, CancellationToken cancellationToken)
    {
        if (companyId == Guid.Empty)
        {
            throw new DomainException("A company must be selected.");
        }

        return await _companies.GetByIdAsync(companyId, cancellationToken)
            ?? throw new DomainException("The selected company no longer exists.");
    }

    private static FinancialYear FindYear(Company company, Guid financialYearId)
        => company.FinancialYears.FirstOrDefault(year => year.Id == financialYearId)
            ?? throw new DomainException("The selected financial year does not belong to this company.");

    private static IReadOnlyList<FinancialYearListItem> Map(Company company)
        => company.FinancialYears
            .OrderBy(year => year.StartDate)
            .Select(year => new FinancialYearListItem(
                year.Id,
                year.Name,
                year.StartDate,
                year.EndDate,
                year.IsActive,
                year.IsClosed,
                year.ClosedUtc))
            .ToList();
}

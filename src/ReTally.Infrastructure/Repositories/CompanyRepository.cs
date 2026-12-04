using Microsoft.EntityFrameworkCore;
using ReTally.Application.Abstractions;
using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;
using ReTally.Infrastructure.Persistence;

namespace ReTally.Infrastructure.Repositories;

internal sealed class CompanyRepository : ICompanyRepository
{
    private readonly ReTallyDbContext _context;

    public CompanyRepository(ReTallyDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Company>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Companies
            .AsNoTracking()
            .Include(company => company.FinancialYears)
            .OrderBy(company => company.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Company?> GetByIdAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        return _context.Companies
            .Include(company => company.FinancialYears)
            .FirstOrDefaultAsync(company => company.Id == companyId, cancellationToken);
    }

    public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        // The Name column uses NOCASE collation, so this comparison is case-insensitive.
        return _context.Companies.AnyAsync(company => company.Name == name, cancellationToken);
    }

    public Task<FinancialYear?> GetFinancialYearAsync(
        Guid financialYearId,
        CancellationToken cancellationToken = default)
    {
        return _context.FinancialYears
            .FirstOrDefaultAsync(year => year.Id == financialYearId, cancellationToken);
    }

    public void Add(Company company) => _context.Companies.Add(company);

    public void AddFinancialYear(FinancialYear financialYear)
        => _context.FinancialYears.Add(financialYear);
}

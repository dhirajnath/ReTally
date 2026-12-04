using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;

namespace ReTally.Application.Abstractions;

public interface ICompanyRepository
{
    Task<IReadOnlyList<Company>> ListAsync(CancellationToken cancellationToken = default);

    Task<Company?> GetByIdAsync(Guid companyId, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<FinancialYear?> GetFinancialYearAsync(
        Guid financialYearId,
        CancellationToken cancellationToken = default);

    void Add(Company company);

    /// <summary>
    /// Registers a financial year produced by <see cref="Company.AddFinancialYear"/> as new.
    /// Entities use client generated keys, so a child added to a tracked aggregate must be
    /// added explicitly; otherwise EF Core assumes it already exists and issues an update.
    /// </summary>
    void AddFinancialYear(FinancialYear financialYear);
}

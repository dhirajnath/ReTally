namespace ReTally.Application.Companies;

public interface ICompanyService
{
    Task<IReadOnlyList<CompanyListItem>> ListAsync(CancellationToken cancellationToken = default);

    Task<CompanyListItem?> GetAsync(Guid companyId, CancellationToken cancellationToken = default);

    Task<CompanyListItem> CreateAsync(
        CreateCompanyRequest request,
        CancellationToken cancellationToken = default);
}

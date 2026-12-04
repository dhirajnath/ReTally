namespace ReTally.Application.Reports;

public interface ITrialBalanceService
{
    Task<TrialBalanceReport> GetAsync(
        Guid companyId,
        Guid financialYearId = default,
        CancellationToken cancellationToken = default);
}

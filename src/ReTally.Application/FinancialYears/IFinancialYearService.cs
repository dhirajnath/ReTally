namespace ReTally.Application.FinancialYears;

public interface IFinancialYearService
{
    Task<IReadOnlyList<FinancialYearListItem>> ListAsync(
        Guid companyId,
        CancellationToken cancellationToken = default);

    /// <summary>Opens a new financial year and makes it the active period.</summary>
    Task<IReadOnlyList<FinancialYearListItem>> AddAsync(
        Guid companyId,
        AddFinancialYearRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Switches the active period to an existing, still open year.</summary>
    Task<IReadOnlyList<FinancialYearListItem>> SetActiveAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken = default);

    /// <summary>Closes a year permanently. Closed years can never become active again.</summary>
    Task<IReadOnlyList<FinancialYearListItem>> CloseAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken = default);
}

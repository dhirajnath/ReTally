namespace ReTally.Application.Vouchers;

public interface IVoucherService
{
    /// <summary>Vouchers of the selected (or active) financial year, oldest first.</summary>
    Task<IReadOnlyList<VoucherListItem>> ListAsync(
        Guid companyId,
        Guid financialYearId = default,
        CancellationToken cancellationToken = default);

    /// <summary>Posts a balanced voucher inside one database transaction.</summary>
    Task<VoucherListItem> CreateAsync(
        CreateVoucherRequest request,
        CancellationToken cancellationToken = default);
}

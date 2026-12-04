using ReTally.Domain.Vouchers;

namespace ReTally.Application.Abstractions;

/// <summary>Persistence for vouchers. Every query is scoped by company and year.</summary>
public interface IVoucherRepository
{
    Task<IReadOnlyList<Voucher>> ListAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken = default);

    /// <summary>Highest voucher number used so far, or 0 when the series is empty.</summary>
    Task<int> GetLastNumberAsync(
        Guid companyId,
        Guid financialYearId,
        VoucherType voucherType,
        CancellationToken cancellationToken = default);

    void Add(Voucher voucher);
}

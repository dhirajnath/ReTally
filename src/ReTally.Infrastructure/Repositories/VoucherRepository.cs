using Microsoft.EntityFrameworkCore;
using ReTally.Application.Abstractions;
using ReTally.Domain.Vouchers;
using ReTally.Infrastructure.Persistence;

namespace ReTally.Infrastructure.Repositories;

internal sealed class VoucherRepository : IVoucherRepository
{
    private readonly ReTallyDbContext _context;

    public VoucherRepository(ReTallyDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Voucher>> ListAsync(
        Guid companyId,
        Guid financialYearId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Vouchers
            .AsNoTracking()
            .Include(voucher => voucher.Lines)
            .Where(voucher => voucher.CompanyId == companyId
                && voucher.FinancialYearId == financialYearId)
            .OrderBy(voucher => voucher.Date)
            .ThenBy(voucher => voucher.Number)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetLastNumberAsync(
        Guid companyId,
        Guid financialYearId,
        VoucherType voucherType,
        CancellationToken cancellationToken = default)
    {
        var numbers = _context.Vouchers
            .Where(voucher => voucher.CompanyId == companyId
                && voucher.FinancialYearId == financialYearId
                && voucher.VoucherType == voucherType)
            .Select(voucher => (int?)voucher.Number);

        return await numbers.MaxAsync(cancellationToken) ?? 0;
    }

    public void Add(Voucher voucher) => _context.Vouchers.Add(voucher);
}

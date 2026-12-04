using ReTally.Application.Abstractions;
using ReTally.Application.Common;
using ReTally.Domain.Accounting;
using ReTally.Domain.Auditing;
using ReTally.Domain.Common;
using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;
using ReTally.Domain.Vouchers;

namespace ReTally.Application.Vouchers;

public sealed class VoucherService : IVoucherService
{
    private readonly IVoucherRepository _vouchers;
    private readonly IAccountingRepository _accounting;
    private readonly ICompanyRepository _companies;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IClock _clock;

    public VoucherService(
        IVoucherRepository vouchers,
        IAccountingRepository accounting,
        ICompanyRepository companies,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IClock clock)
    {
        _vouchers = vouchers;
        _accounting = accounting;
        _companies = companies;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _clock = clock;
    }

    public async Task<IReadOnlyList<VoucherListItem>> ListAsync(
        Guid companyId,
        Guid financialYearId = default,
        CancellationToken cancellationToken = default)
    {
        var company = await RequireCompanyAsync(companyId, cancellationToken);
        var year = await ResolveYearAsync(company, financialYearId, cancellationToken);

        var vouchers = await _vouchers.ListAsync(company.Id, year.Id, cancellationToken);
        var ledgers = await _accounting.ListLedgersAsync(company.Id, cancellationToken);
        var groups = await _accounting.ListGroupsAsync(company.Id, cancellationToken);

        var ledgerMap = ledgers.ToDictionary(ledger => ledger.Id);
        var groupMap = groups.ToDictionary(group => group.Id);

        return vouchers
            .Select(voucher => Map(voucher, ledgerMap, groupMap, year))
            .ToList();
    }

    public Task<VoucherListItem> CreateAsync(
        CreateVoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteAsync(
            async token =>
            {
                var company = await RequireCompanyAsync(request.CompanyId, token);
                var year = await ResolveYearAsync(company, request.FinancialYearId, token);

                // Closed years and dates outside the year are rejected before anything is written.
                year.EnsurePostingAllowed(request.Date, "Vouchers");

                if (request.Lines is null || request.Lines.Count < 2)
                {
                    throw new DomainException("A voucher needs at least two lines.");
                }

                var ledgers = await _accounting.ListLedgersAsync(company.Id, token);
                var ledgerMap = ledgers.ToDictionary(ledger => ledger.Id);

                foreach (var line in request.Lines)
                {
                    if (line.LedgerId == Guid.Empty)
                    {
                        throw new DomainException("Select a ledger for every voucher line.");
                    }

                    if (!ledgerMap.ContainsKey(line.LedgerId))
                    {
                        throw new DomainException(
                            "A voucher line uses a ledger that belongs to another company or no longer exists.");
                    }
                }

                var drafts = request.Lines
                    .Select(line => new VoucherLineDraft(line.LedgerId, line.Debit, line.Credit))
                    .ToList();

                var lastNumber = await _vouchers.GetLastNumberAsync(
                    company.Id,
                    year.Id,
                    request.VoucherType,
                    token);

                var voucher = Voucher.Create(
                    company.Id,
                    year.Id,
                    request.VoucherType,
                    lastNumber + 1,
                    request.Date,
                    request.Narration,
                    drafts,
                    _clock.UtcNow);

                _vouchers.Add(voucher);

                var groups = await _accounting.ListGroupsAsync(company.Id, token);
                var groupMap = groups.ToDictionary(group => group.Id);

                _audit.Record(
                    company.Id,
                    nameof(Voucher),
                    voucher.Id,
                    AuditAction.Created,
                    $"Posted {VoucherTypeDisplay.Name(voucher.VoucherType).ToLowerInvariant()} voucher " +
                    $"{VoucherTypeDisplay.Number(voucher.VoucherType, voucher.Number)} dated " +
                    $"{voucher.Date:dd MMM yyyy} for {voucher.Amount:N2} across {voucher.Lines.Count} lines.");

                return Map(voucher, ledgerMap, groupMap, year);
            },
            cancellationToken);
    }

    private async Task<FinancialYear> ResolveYearAsync(
        Company company,
        Guid financialYearId,
        CancellationToken cancellationToken)
    {
        var year = financialYearId == Guid.Empty
            ? company.ActiveFinancialYear
                ?? throw new DomainException("The company has no active financial year.")
            : await _companies.GetFinancialYearAsync(financialYearId, cancellationToken)
                ?? throw new DomainException("The selected financial year no longer exists.");

        if (year.CompanyId != company.Id)
        {
            throw new DomainException("The selected financial year belongs to another company.");
        }

        return year;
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

    private static VoucherListItem Map(
        Voucher voucher,
        IReadOnlyDictionary<Guid, Ledger> ledgerMap,
        IReadOnlyDictionary<Guid, AccountGroup> groupMap,
        FinancialYear year)
    {
        var lines = voucher.Lines
            .OrderBy(line => line.LineNumber)
            .Select(line =>
            {
                var ledger = ledgerMap.GetValueOrDefault(line.LedgerId);
                var group = ledger is null ? null : groupMap.GetValueOrDefault(ledger.AccountGroupId);

                return new VoucherLineListItem(
                    line.LedgerId,
                    ledger?.Name ?? "Unknown ledger",
                    group?.Name ?? "Unassigned",
                    line.Debit,
                    line.Credit);
            })
            .ToList();

        var particulars = string.IsNullOrWhiteSpace(voucher.Narration)
            ? lines.FirstOrDefault()?.LedgerName ?? "Voucher"
            : voucher.Narration!;

        return new VoucherListItem(
            voucher.Id,
            VoucherTypeDisplay.Number(voucher.VoucherType, voucher.Number),
            VoucherTypeDisplay.Name(voucher.VoucherType),
            voucher.Date,
            voucher.Date.ToString("dd MMM yyyy"),
            particulars,
            voucher.Amount,
            voucher.Amount.ToString("N2"),
            year.Name,
            lines);
    }
}

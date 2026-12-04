using Microsoft.EntityFrameworkCore;
using ReTally.Domain.Accounting;
using ReTally.Domain.Auditing;
using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;
using ReTally.Domain.Vouchers;

namespace ReTally.Infrastructure.Persistence;

public sealed class ReTallyDbContext : DbContext
{
    public ReTallyDbContext(DbContextOptions<ReTallyDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();

    public DbSet<FinancialYear> FinancialYears => Set<FinancialYear>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<AccountGroup> AccountGroups => Set<AccountGroup>();

    public DbSet<Ledger> Ledgers => Set<Ledger>();

    public DbSet<LedgerOpeningBalance> LedgerOpeningBalances => Set<LedgerOpeningBalance>();

    public DbSet<Voucher> Vouchers => Set<Voucher>();

    public DbSet<VoucherLine> VoucherLines => Set<VoucherLine>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        GuardAuditTrail();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        GuardAuditTrail();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// The audit trail is append-only. Database triggers enforce this too, but rejecting
    /// the change before it reaches SQLite gives a clear application error.
    /// </summary>
    private void GuardAuditTrail()
    {
        foreach (var entry in ChangeTracker.Entries<AuditEntry>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException(
                    "Audit entries are append-only and cannot be modified or deleted.");
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReTallyDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

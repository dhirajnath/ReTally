using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReTally.Domain.Accounting;
using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;

namespace ReTally.Infrastructure.Persistence.Configurations;

internal sealed class LedgerOpeningBalanceConfiguration : IEntityTypeConfiguration<LedgerOpeningBalance>
{
    public void Configure(EntityTypeBuilder<LedgerOpeningBalance> builder)
    {
        builder.ToTable("LedgerOpeningBalances");

        builder.HasKey(balance => balance.Id);

        builder.Property(balance => balance.CompanyId).IsRequired();
        builder.Property(balance => balance.FinancialYearId).IsRequired();
        builder.Property(balance => balance.LedgerId).IsRequired();

        // SQLite stores decimal as TEXT to keep every digit; the money handling itself is
        // done with decimal in .NET, never with floating point.
        builder.Property(balance => balance.Amount)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(balance => balance.BalanceType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(10);

        builder.Property(balance => balance.CreatedUtc).IsRequired();
        builder.Property(balance => balance.UpdatedUtc).IsRequired();

        builder.HasIndex(balance => new { balance.LedgerId, balance.FinancialYearId }).IsUnique();
        builder.HasIndex(balance => balance.FinancialYearId);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(balance => balance.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(balance => balance.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<FinancialYear>()
            .WithMany()
            .HasForeignKey(balance => balance.FinancialYearId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

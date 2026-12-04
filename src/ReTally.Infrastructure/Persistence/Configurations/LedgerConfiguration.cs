using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReTally.Domain.Accounting;
using ReTally.Domain.Companies;

namespace ReTally.Infrastructure.Persistence.Configurations;

internal sealed class LedgerConfiguration : IEntityTypeConfiguration<Ledger>
{
    public void Configure(EntityTypeBuilder<Ledger> builder)
    {
        builder.ToTable("Ledgers");

        builder.HasKey(ledger => ledger.Id);

        builder.Property(ledger => ledger.CompanyId).IsRequired();
        builder.Property(ledger => ledger.AccountGroupId).IsRequired();

        builder.Property(ledger => ledger.Name)
            .IsRequired()
            .HasMaxLength(60)
            .UseCollation("NOCASE");

        builder.Property(ledger => ledger.DefaultCostCentre).HasMaxLength(60);

        builder.Property(ledger => ledger.CreatedUtc).IsRequired();
        builder.Property(ledger => ledger.UpdatedUtc).IsRequired();

        builder.HasIndex(ledger => new { ledger.CompanyId, ledger.Name }).IsUnique();
        builder.HasIndex(ledger => ledger.AccountGroupId);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(ledger => ledger.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<AccountGroup>()
            .WithMany()
            .HasForeignKey(ledger => ledger.AccountGroupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReTally.Domain.Accounting;
using ReTally.Domain.Vouchers;

namespace ReTally.Infrastructure.Persistence.Configurations;

internal sealed class VoucherLineConfiguration : IEntityTypeConfiguration<VoucherLine>
{
    public void Configure(EntityTypeBuilder<VoucherLine> builder)
    {
        // The check constraint makes the single-side rule true even for hand written SQL.
        // SQLite keeps decimal columns as text, so the amounts are cast before comparing.
        builder.ToTable("VoucherLines", table =>
            table.HasCheckConstraint(
                "CK_VoucherLines_Single_Side",
                "CAST(\"Debit\" AS REAL) >= 0 AND CAST(\"Credit\" AS REAL) >= 0 AND " +
                "((CAST(\"Debit\" AS REAL) > 0 AND CAST(\"Credit\" AS REAL) = 0) OR " +
                "(CAST(\"Credit\" AS REAL) > 0 AND CAST(\"Debit\" AS REAL) = 0))"));

        builder.HasKey(line => line.Id);

        builder.Property(line => line.VoucherId).IsRequired();
        builder.Property(line => line.LineNumber).IsRequired();
        builder.Property(line => line.LedgerId).IsRequired();

        builder.Property(line => line.Debit)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(line => line.Credit)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.HasIndex(line => new { line.VoucherId, line.LineNumber }).IsUnique();
        builder.HasIndex(line => line.LedgerId);

        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(line => line.LedgerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

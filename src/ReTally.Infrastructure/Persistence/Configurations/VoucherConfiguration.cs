using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReTally.Domain.Companies;
using ReTally.Domain.FinancialYears;
using ReTally.Domain.Vouchers;

namespace ReTally.Infrastructure.Persistence.Configurations;

internal sealed class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
{
    public void Configure(EntityTypeBuilder<Voucher> builder)
    {
        builder.ToTable("Vouchers", table =>
            table.HasCheckConstraint("CK_Vouchers_Number_Positive", "\"Number\" > 0"));

        builder.HasKey(voucher => voucher.Id);

        builder.Property(voucher => voucher.CompanyId).IsRequired();
        builder.Property(voucher => voucher.FinancialYearId).IsRequired();

        builder.Property(voucher => voucher.VoucherType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(voucher => voucher.Number).IsRequired();
        builder.Property(voucher => voucher.Date).IsRequired();
        builder.Property(voucher => voucher.Narration).HasMaxLength(Voucher.MaxNarrationLength);
        builder.Property(voucher => voucher.CreatedUtc).IsRequired();

        // Numbers are unique inside a company, year and type, so two vouchers can never
        // share a printed number even if they are posted at the same moment.
        builder.HasIndex(voucher => new
            {
                voucher.CompanyId,
                voucher.FinancialYearId,
                voucher.VoucherType,
                voucher.Number,
            })
            .IsUnique();

        builder.HasMany(voucher => voucher.Lines)
            .WithOne()
            .HasForeignKey(line => line.VoucherId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(voucher => voucher.Lines)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(voucher => voucher.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<FinancialYear>()
            .WithMany()
            .HasForeignKey(voucher => voucher.FinancialYearId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

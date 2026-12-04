using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReTally.Domain.Companies;

namespace ReTally.Infrastructure.Persistence.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");

        builder.HasKey(company => company.Id);

        builder.Property(company => company.Name)
            .IsRequired()
            .HasMaxLength(100)
            .UseCollation("NOCASE");

        builder.HasIndex(company => company.Name).IsUnique();

        builder.Property(company => company.MailingName).HasMaxLength(100);
        builder.Property(company => company.AddressLine1).HasMaxLength(200);
        builder.Property(company => company.AddressLine2).HasMaxLength(200);
        builder.Property(company => company.City).HasMaxLength(200);
        builder.Property(company => company.State).HasMaxLength(200);
        builder.Property(company => company.Pincode).HasMaxLength(20);
        builder.Property(company => company.Country).HasMaxLength(200);
        builder.Property(company => company.Phone).HasMaxLength(40);
        builder.Property(company => company.Email).HasMaxLength(200);
        builder.Property(company => company.Gstin).HasMaxLength(15);
        builder.Property(company => company.Pan).HasMaxLength(10);

        builder.Property(company => company.BaseCurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(company => company.BooksBeginDate).IsRequired();
        builder.Property(company => company.CreatedUtc).IsRequired();
        builder.Property(company => company.UpdatedUtc).IsRequired();

        builder.HasMany(company => company.FinancialYears)
            .WithOne()
            .HasForeignKey(year => year.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(company => company.FinancialYears)
            .HasField("_financialYears")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

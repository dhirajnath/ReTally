using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReTally.Domain.FinancialYears;

namespace ReTally.Infrastructure.Persistence.Configurations;

internal sealed class FinancialYearConfiguration : IEntityTypeConfiguration<FinancialYear>
{
    public void Configure(EntityTypeBuilder<FinancialYear> builder)
    {
        builder.ToTable("FinancialYears", table =>
        {
            table.HasCheckConstraint("CK_FinancialYears_Dates", "\"EndDate\" >= \"StartDate\"");
        });

        builder.HasKey(year => year.Id);

        builder.Property(year => year.CompanyId).IsRequired();

        builder.Property(year => year.Name)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(year => year.StartDate).IsRequired();
        builder.Property(year => year.EndDate).IsRequired();
        builder.Property(year => year.CreatedUtc).IsRequired();

        builder.HasIndex(year => new { year.CompanyId, year.StartDate }).IsUnique();
    }
}

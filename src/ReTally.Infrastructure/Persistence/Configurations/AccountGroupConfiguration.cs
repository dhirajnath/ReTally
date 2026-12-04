using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReTally.Domain.Accounting;
using ReTally.Domain.Companies;

namespace ReTally.Infrastructure.Persistence.Configurations;

internal sealed class AccountGroupConfiguration : IEntityTypeConfiguration<AccountGroup>
{
    public void Configure(EntityTypeBuilder<AccountGroup> builder)
    {
        builder.ToTable("AccountGroups", table =>
        {
            table.HasCheckConstraint(
                "CK_AccountGroups_NotItsOwnParent",
                "\"ParentGroupId\" IS NULL OR \"ParentGroupId\" <> \"Id\"");
        });

        builder.HasKey(group => group.Id);

        builder.Property(group => group.CompanyId).IsRequired();

        builder.Property(group => group.Name)
            .IsRequired()
            .HasMaxLength(60)
            .UseCollation("NOCASE");

        builder.Property(group => group.Classification)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(group => group.CreatedUtc).IsRequired();
        builder.Property(group => group.UpdatedUtc).IsRequired();

        builder.HasIndex(group => new { group.CompanyId, group.Name }).IsUnique();
        builder.HasIndex(group => group.ParentGroupId);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(group => group.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<AccountGroup>()
            .WithMany()
            .HasForeignKey(group => group.ParentGroupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

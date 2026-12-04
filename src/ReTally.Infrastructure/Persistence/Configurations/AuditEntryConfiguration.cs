using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReTally.Domain.Auditing;

namespace ReTally.Infrastructure.Persistence.Configurations;

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");

        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.EntityName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(entry => entry.Action).IsRequired();

        builder.Property(entry => entry.Details)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(entry => entry.UserName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(entry => entry.OccurredUtc).IsRequired();

        builder.HasIndex(entry => entry.OccurredUtc);
        builder.HasIndex(entry => new { entry.EntityName, entry.EntityId });
    }
}

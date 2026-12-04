using ReTally.Domain.Auditing;
using ReTally.Domain.Common;

namespace ReTally.Domain.Tests.Auditing;

public class AuditEntryTests
{
    private static readonly DateTime Now = new(2026, 4, 10, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_records_who_changed_what_and_when()
    {
        var entityId = Guid.CreateVersion7();
        var companyId = Guid.CreateVersion7();

        var entry = AuditEntry.Create(
            companyId,
            "Company",
            entityId,
            AuditAction.Created,
            "  Created company 'Acme'. ",
            "dnsip",
            Now);

        Assert.Equal(companyId, entry.CompanyId);
        Assert.Equal("Company", entry.EntityName);
        Assert.Equal(entityId, entry.EntityId);
        Assert.Equal(AuditAction.Created, entry.Action);
        Assert.Equal("Created company 'Acme'.", entry.Details);
        Assert.Equal("dnsip", entry.UserName);
        Assert.Equal(Now, entry.OccurredUtc);
    }

    [Fact]
    public void Create_requires_details()
    {
        Assert.Throws<DomainException>(() => AuditEntry.Create(
            null,
            "Company",
            Guid.CreateVersion7(),
            AuditAction.Created,
            " ",
            "dnsip",
            Now));
    }

    [Fact]
    public void Create_falls_back_to_the_system_user_and_clears_an_empty_company_id()
    {
        var entry = AuditEntry.Create(
            Guid.Empty,
            "Company",
            Guid.CreateVersion7(),
            AuditAction.Updated,
            "Renamed.",
            "  ",
            Now);

        Assert.Null(entry.CompanyId);
        Assert.Equal("system", entry.UserName);
    }
}

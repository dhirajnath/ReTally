using ReTally.Domain.Common;

namespace ReTally.Domain.Auditing;

/// <summary>
/// An append-only record of a change. Rows are never updated or deleted through the
/// application, which keeps the audit history trustworthy.
/// </summary>
public sealed class AuditEntry
{
    private AuditEntry()
    {
    }

    public long Id { get; private set; }

    public Guid? CompanyId { get; private set; }

    public string EntityName { get; private set; } = string.Empty;

    public Guid EntityId { get; private set; }

    public AuditAction Action { get; private set; }

    public string Details { get; private set; } = string.Empty;

    public string UserName { get; private set; } = string.Empty;

    public DateTime OccurredUtc { get; private set; }

    public static AuditEntry Create(
        Guid? companyId,
        string entityName,
        Guid entityId,
        AuditAction action,
        string details,
        string userName,
        DateTime occurredUtc)
    {
        var name = Guard.RequiredText(entityName, "Entity name", 100);
        var detail = Guard.RequiredText(details, "Audit detail", 2000);
        var user = string.IsNullOrWhiteSpace(userName) ? "system" : userName.Trim();

        return new AuditEntry
        {
            CompanyId = companyId == Guid.Empty ? null : companyId,
            EntityName = name,
            EntityId = entityId,
            Action = action,
            Details = detail,
            UserName = user.Length > 100 ? user[..100] : user,
            OccurredUtc = occurredUtc,
        };
    }
}

using ReTally.Domain.Auditing;

namespace ReTally.Application.Abstractions;

/// <summary>
/// Writes audit records. Implementations only append; the trail is never modified.
/// Records are staged on the same unit of work as the change they describe.
/// </summary>
public interface IAuditTrail
{
    void Record(
        Guid? companyId,
        string entityName,
        Guid entityId,
        AuditAction action,
        string details);
}

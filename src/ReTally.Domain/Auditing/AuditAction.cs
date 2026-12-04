namespace ReTally.Domain.Auditing;

/// <summary>Kinds of changes recorded in the immutable audit trail.</summary>
public enum AuditAction
{
    Created = 1,
    Updated = 2,
    Deleted = 3,
    Closed = 4,
    Restored = 5,
}

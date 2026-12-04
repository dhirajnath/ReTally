namespace ReTally.Domain.Common;

/// <summary>
/// Base class for persisted domain entities. Identity is a sequential ("version 7")
/// GUID so that inserts stay index friendly while remaining generated in code.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
}

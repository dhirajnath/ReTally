namespace ReTally.Application.Common;

/// <summary>Supplies the current UTC time so behaviour can be tested deterministically.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

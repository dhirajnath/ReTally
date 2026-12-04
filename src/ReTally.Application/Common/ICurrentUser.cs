namespace ReTally.Application.Common;

/// <summary>Identifies the operator for audit records.</summary>
public interface ICurrentUser
{
    string UserName { get; }
}

public sealed class WindowsCurrentUser : ICurrentUser
{
    public string UserName => Environment.UserName;
}

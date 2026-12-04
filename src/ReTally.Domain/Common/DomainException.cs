namespace ReTally.Domain.Common;

/// <summary>
/// Raised when a business rule defined in the domain is violated.
/// Never used for infrastructure failures.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

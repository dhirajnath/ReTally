namespace ReTally.Application.Common;

/// <summary>
/// Raised when the database rejects a write because a unique constraint was violated.
/// The infrastructure layer translates provider specific errors into this exception so
/// application services can turn them into friendly messages.
/// </summary>
public sealed class UniqueConstraintViolationException : Exception
{
    public UniqueConstraintViolationException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

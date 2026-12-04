namespace ReTally.Domain.Common;

/// <summary>
/// Small validation helpers that keep every domain factory consistent about
/// trimming, required fields and maximum lengths.
/// </summary>
internal static class Guard
{
    public static string RequiredText(string? value, string fieldName, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException($"{fieldName} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{fieldName} cannot be longer than {maxLength} characters.");
        }

        return trimmed;
    }

    public static string? OptionalText(string? value, string fieldName, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{fieldName} cannot be longer than {maxLength} characters.");
        }

        return trimmed;
    }
}

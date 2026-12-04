using ReTally.Domain.Common;

namespace ReTally.Application.Companies;

/// <summary>Raised when a company name is already used (compared case-insensitively).</summary>
public sealed class DuplicateCompanyNameException : DomainException
{
    public DuplicateCompanyNameException(string name)
        : base($"A company named '{name}' already exists.")
    {
        Name = name;
    }

    public string Name { get; }
}

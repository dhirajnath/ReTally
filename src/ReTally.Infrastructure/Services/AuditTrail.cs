using ReTally.Application.Abstractions;
using ReTally.Application.Common;
using ReTally.Domain.Auditing;
using ReTally.Infrastructure.Persistence;

namespace ReTally.Infrastructure.Services;

internal sealed class AuditTrail : IAuditTrail
{
    private readonly ReTallyDbContext _context;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public AuditTrail(ReTallyDbContext context, IClock clock, ICurrentUser currentUser)
    {
        _context = context;
        _clock = clock;
        _currentUser = currentUser;
    }

    public void Record(
        Guid? companyId,
        string entityName,
        Guid entityId,
        AuditAction action,
        string details)
    {
        var entry = AuditEntry.Create(
            companyId,
            entityName,
            entityId,
            action,
            details,
            _currentUser.UserName,
            _clock.UtcNow);

        _context.AuditEntries.Add(entry);
    }
}

using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Domain.Audit;

namespace StudentSystem.Application.Common;

public sealed class AuditHelper
{
    private readonly IAuditLogRepository _auditLogs;
    private readonly IClock _clock;

    public AuditHelper(IAuditLogRepository auditLogs, IClock clock)
    {
        _auditLogs = auditLogs;
        _clock = clock;
    }

    public Task RecordAsync(
        Guid actorId,
        string entityType,
        Guid entityId,
        string action,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var log = AuditLog.Create(actorId, entityType, entityId, action, reason, _clock.UtcNow);
        return _auditLogs.AddAsync(log, cancellationToken);
    }
}

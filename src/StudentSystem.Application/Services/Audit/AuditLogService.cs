using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Audit;

namespace StudentSystem.Application.Services.Audit;

public sealed record SearchAuditLogsQuery(
    string? EntityType,
    Guid? EntityId,
    Guid? ActorId,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    int Page = 1,
    int PageSize = 20);

public sealed record AuditLogDto(
    Guid Id,
    Guid ActorId,
    string EntityType,
    Guid EntityId,
    string Action,
    string? Reason,
    DateTimeOffset CreatedAtUtc);

public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> SearchAsync(SearchAuditLogsQuery query, CancellationToken cancellationToken = default);
}

public sealed class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _auditLogs;

    public AuditLogService(IAuditLogRepository auditLogs)
    {
        _auditLogs = auditLogs;
    }

    public async Task<PagedResult<AuditLogDto>> SearchAsync(SearchAuditLogsQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var (items, total) = await _auditLogs.SearchAsync(
            query.EntityType,
            query.EntityId,
            query.ActorId,
            query.FromUtc,
            query.ToUtc,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<AuditLogDto>(items.Select(Map).ToList(), page, pageSize, total);
    }

    private static AuditLogDto Map(AuditLog l) =>
        new(l.Id, l.ActorId, l.EntityType, l.EntityId, l.Action, l.Reason, l.CreatedAtUtc);
}

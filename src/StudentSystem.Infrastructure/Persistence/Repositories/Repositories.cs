using Microsoft.EntityFrameworkCore;
using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Audit;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Progress;
using StudentSystem.Domain.Users;

namespace StudentSystem.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly StudentSystemDbContext _db;
    public UserRepository(StudentSystemDbContext db) => _db = db;

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _db.Users.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _db.Users.AnyAsync(x => x.Email == email, cancellationToken);

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, UserRole? role, bool? isActive, CancellationToken cancellationToken = default)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (role.HasValue)
            query = query.Where(x => x.Role == role.Value);
        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        _db.Users.AddAsync(user, cancellationToken).AsTask();
}

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly StudentSystemDbContext _db;
    public RefreshTokenRepository(StudentSystemDbContext db) => _db = db;

    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        _db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(
        Guid userId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
    {
        var tokens = await _db.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        return tokens.Where(t => t.ExpiresAtUtc > nowUtc).ToList();
    }

    public Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default) =>
        _db.RefreshTokens.AddAsync(token, cancellationToken).AsTask();
}

public sealed class InternshipPeriodRepository : IInternshipPeriodRepository
{
    private readonly StudentSystemDbContext _db;
    public InternshipPeriodRepository(StudentSystemDbContext db) => _db = db;

    public Task<InternshipPeriod?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.InternshipPeriods.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<InternshipPeriod>> GetAllAsync(
        InternshipPeriodStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _db.InternshipPeriods.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        return await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
    }

    public Task AddAsync(InternshipPeriod period, CancellationToken cancellationToken = default) =>
        _db.InternshipPeriods.AddAsync(period, cancellationToken).AsTask();
}

public sealed class OpportunityRepository : IOpportunityRepository
{
    private readonly StudentSystemDbContext _db;
    public OpportunityRepository(StudentSystemDbContext db) => _db = db;

    public Task<InternshipOpportunity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.InternshipOpportunities.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<InternshipOpportunity>> GetByPeriodIdAsync(Guid periodId, CancellationToken cancellationToken = default) =>
        await _db.InternshipOpportunities.Where(x => x.PeriodId == periodId).ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<InternshipOpportunity> Items, int TotalCount)> SearchAsync(
        string? keyword,
        Guid? periodId,
        string? location,
        string? field,
        InternshipOpportunityStatus? status,
        bool onlyAvailable,
        bool restrictToPublishedOrStudentId,
        Guid? studentId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.InternshipOpportunities.AsNoTracking().AsQueryable();

        if (restrictToPublishedOrStudentId && studentId.HasValue)
        {
            var appliedOppIds = _db.Applications
                .Where(a => a.StudentId == studentId.Value)
                .Select(a => a.OpportunityId);

            query = query.Where(o => o.Status == InternshipOpportunityStatus.Published || appliedOppIds.Contains(o.Id));
        }

        if (periodId.HasValue)
            query = query.Where(x => x.PeriodId == periodId.Value);

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        if (onlyAvailable)
            query = query.Where(x => x.Status == InternshipOpportunityStatus.Published && x.AcceptedCount < x.Quota);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var rawKw = keyword.Trim();
            var kw = rawKw.ToLower();
            query = query.Where(x =>
                x.Title.Contains(rawKw) || x.Title.ToLower().Contains(kw) ||
                x.Organization.Contains(rawKw) || x.Organization.ToLower().Contains(kw) ||
                x.Description.Contains(rawKw) || x.Description.ToLower().Contains(kw));
        }

        if (!string.IsNullOrWhiteSpace(location))
        {
            var rawLoc = location.Trim();
            var loc = rawLoc.ToLower();
            query = query.Where(x => x.Location.Contains(rawLoc) || x.Location.ToLower().Contains(loc));
        }

        if (!string.IsNullOrWhiteSpace(field))
        {
            var rawField = field.Trim();
            var f = rawField.ToLower();
            query = query.Where(x => x.Field.Contains(rawField) || x.Field.ToLower().Contains(f));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task AddAsync(InternshipOpportunity opportunity, CancellationToken cancellationToken = default) =>
        _db.InternshipOpportunities.AddAsync(opportunity, cancellationToken).AsTask();
}

public sealed class ApplicationRepository : IApplicationRepository
{
    private readonly StudentSystemDbContext _db;
    public ApplicationRepository(StudentSystemDbContext db) => _db = db;

    public Task<Domain.Applications.Application?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Applications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> HasActiveApplicationForOpportunityAsync(Guid studentId, Guid opportunityId, CancellationToken cancellationToken = default) =>
        _db.Applications.AnyAsync(
            x => x.StudentId == studentId &&
                 x.OpportunityId == opportunityId &&
                 (x.Status == ApplicationStatus.Draft ||
                  x.Status == ApplicationStatus.Submitted ||
                  x.Status == ApplicationStatus.UnderReview ||
                  x.Status == ApplicationStatus.Accepted),
            cancellationToken);

    public Task<int> CountActiveApplicationsInPeriodAsync(Guid studentId, Guid periodId, CancellationToken cancellationToken = default) =>
        _db.Applications.CountAsync(
            x => x.StudentId == studentId &&
                 x.PeriodId == periodId &&
                 (x.Status == ApplicationStatus.Draft ||
                  x.Status == ApplicationStatus.Submitted ||
                  x.Status == ApplicationStatus.UnderReview),
            cancellationToken);

    public Task<bool> HasPendingApplicationsInPeriodAsync(Guid periodId, CancellationToken cancellationToken = default) =>
        _db.Applications.AnyAsync(
            x => x.PeriodId == periodId &&
                 (x.Status == ApplicationStatus.Submitted || x.Status == ApplicationStatus.UnderReview),
            cancellationToken);

    public async Task<IReadOnlyList<Domain.Applications.Application>> GetPendingByStudentInPeriodAsync(
        Guid studentId, Guid periodId, Guid? excludeApplicationId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Applications.Where(
            x => x.StudentId == studentId &&
                 x.PeriodId == periodId &&
                 (x.Status == ApplicationStatus.Draft ||
                  x.Status == ApplicationStatus.Submitted ||
                  x.Status == ApplicationStatus.UnderReview));

        if (excludeApplicationId.HasValue)
            query = query.Where(x => x.Id != excludeApplicationId.Value);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Domain.Applications.Application> Items, int TotalCount)> GetPagedAsync(
        Guid? studentId,
        Guid? periodId,
        Guid? opportunityId,
        ApplicationStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Applications.AsNoTracking().AsQueryable();

        if (studentId.HasValue)
            query = query.Where(x => x.StudentId == studentId.Value);
        if (periodId.HasValue)
            query = query.Where(x => x.PeriodId == periodId.Value);
        if (opportunityId.HasValue)
            query = query.Where(x => x.OpportunityId == opportunityId.Value);
        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task AddAsync(Domain.Applications.Application application, CancellationToken cancellationToken = default) =>
        _db.Applications.AddAsync(application, cancellationToken).AsTask();
}

public sealed class PlacementRepository : IPlacementRepository
{
    private readonly StudentSystemDbContext _db;
    public PlacementRepository(StudentSystemDbContext db) => _db = db;

    public Task<Placement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Placements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> HasActivePlacementInPeriodAsync(Guid studentId, Guid periodId, CancellationToken cancellationToken = default) =>
        _db.Placements.AnyAsync(
            x => x.StudentId == studentId &&
                 x.PeriodId == periodId &&
                 (x.Status == PlacementStatus.InProgress ||
                  x.Status == PlacementStatus.AwaitingEvaluation ||
                  x.Status == PlacementStatus.Completed),
            cancellationToken);

    public Task<bool> HasUnfinishedPlacementsInPeriodAsync(Guid periodId, CancellationToken cancellationToken = default) =>
        _db.Placements.AnyAsync(
            x => x.PeriodId == periodId &&
                 (x.Status == PlacementStatus.PendingConfirmation ||
                  x.Status == PlacementStatus.InProgress ||
                  x.Status == PlacementStatus.AwaitingEvaluation),
            cancellationToken);

    public async Task<IReadOnlyList<Placement>> GetOtherPendingConfirmationsInPeriodAsync(
        Guid studentId, Guid periodId, Guid excludePlacementId, CancellationToken cancellationToken = default)
    {
        return await _db.Placements
            .Where(x => x.StudentId == studentId &&
                        x.PeriodId == periodId &&
                        x.Id != excludePlacementId &&
                        x.Status == PlacementStatus.PendingConfirmation)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Placement> Items, int TotalCount)> GetPagedAsync(
        Guid? studentId,
        Guid? periodId,
        PlacementStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Placements.AsNoTracking().AsQueryable();

        if (studentId.HasValue)
            query = query.Where(x => x.StudentId == studentId.Value);
        if (periodId.HasValue)
            query = query.Where(x => x.PeriodId == periodId.Value);
        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task AddAsync(Placement placement, CancellationToken cancellationToken = default) =>
        _db.Placements.AddAsync(placement, cancellationToken).AsTask();
}

public sealed class ProgressEntryRepository : IProgressEntryRepository
{
    private readonly StudentSystemDbContext _db;
    public ProgressEntryRepository(StudentSystemDbContext db) => _db = db;

    public Task<ProgressEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.ProgressEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ProgressEntry>> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default) =>
        await _db.ProgressEntries
            .AsNoTracking()
            .Where(x => x.PlacementId == placementId)
            .OrderByDescending(x => x.EntryDate)
            .ThenByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public Task AddAsync(ProgressEntry entry, CancellationToken cancellationToken = default) =>
        _db.ProgressEntries.AddAsync(entry, cancellationToken).AsTask();
}

public sealed class EvaluationRepository : IEvaluationRepository
{
    private readonly StudentSystemDbContext _db;
    public EvaluationRepository(StudentSystemDbContext db) => _db = db;

    public Task<Evaluation?> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default) =>
        _db.Evaluations.FirstOrDefaultAsync(x => x.PlacementId == placementId, cancellationToken);

    public Task<bool> ExistsByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default) =>
        _db.Evaluations.AnyAsync(x => x.PlacementId == placementId, cancellationToken);

    public Task AddAsync(Evaluation evaluation, CancellationToken cancellationToken = default) =>
        _db.Evaluations.AddAsync(evaluation, cancellationToken).AsTask();
}

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly StudentSystemDbContext _db;
    public AuditLogRepository(StudentSystemDbContext db) => _db = db;

    public Task AddAsync(AuditLog log, CancellationToken cancellationToken = default) =>
        _db.AuditLogs.AddAsync(log, cancellationToken).AsTask();

    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> SearchAsync(
        string? entityType,
        Guid? entityId,
        Guid? actorId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(x => x.EntityType == entityType.Trim());
        if (entityId.HasValue)
            query = query.Where(x => x.EntityId == entityId.Value);
        if (actorId.HasValue)
            query = query.Where(x => x.ActorId == actorId.Value);
        if (fromUtc.HasValue)
            query = query.Where(x => x.CreatedAtUtc >= fromUtc.Value);
        if (toUtc.HasValue)
            query = query.Where(x => x.CreatedAtUtc <= toUtc.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}

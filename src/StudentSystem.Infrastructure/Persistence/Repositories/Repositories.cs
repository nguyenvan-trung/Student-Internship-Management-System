using Microsoft.EntityFrameworkCore;
using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Attendance;
using StudentSystem.Domain.Audit;
using StudentSystem.Domain.Companies;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.FinalReports;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Programs;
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

    public Task<User?> GetByStudentCodeAsync(string studentCode, CancellationToken cancellationToken = default) =>
        _db.Users.FirstOrDefaultAsync(x => x.StudentCode == studentCode, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _db.Users.AnyAsync(x => x.Email == email, cancellationToken);

    public Task<bool> ExistsByStudentCodeAsync(string studentCode, Guid? excludeUserId = null, CancellationToken cancellationToken = default) =>
        _db.Users.AnyAsync(x => x.StudentCode == studentCode && (!excludeUserId.HasValue || x.Id != excludeUserId.Value), cancellationToken);

    public async Task<IReadOnlyList<User>> GetAllStudentsAsync(Guid? trainingProgramId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Users.AsNoTracking().Where(x => x.Role == UserRole.Student);
        if (trainingProgramId.HasValue)
            query = query.Where(x => x.TrainingProgramId == trainingProgramId.Value);
        return await query.ToListAsync(cancellationToken);
    }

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

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedStudentsAsync(
        string? keyword, Guid? trainingProgramId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _db.Users.AsNoTracking().Where(x => x.Role == UserRole.Student);
        if (trainingProgramId.HasValue)
            query = query.Where(x => x.TrainingProgramId == trainingProgramId.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var raw = keyword.Trim();
            var lower = raw.ToLower();
            query = query.Where(x =>
                x.FullName.Contains(raw) || x.FullName.ToLower().Contains(lower) ||
                x.Email.ToLower().Contains(lower) ||
                (x.StudentCode != null && x.StudentCode.ToLower().Contains(lower)));
        }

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

public sealed class TrainingProgramRepository : ITrainingProgramRepository
{
    private readonly StudentSystemDbContext _db;
    public TrainingProgramRepository(StudentSystemDbContext db) => _db = db;

    public Task<TrainingProgram?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.TrainingPrograms.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<TrainingProgram?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        _db.TrainingPrograms.FirstOrDefaultAsync(x => x.Code == code, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        _db.TrainingPrograms.AnyAsync(x => x.Code == code, cancellationToken);

    public async Task<IReadOnlyList<TrainingProgram>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _db.TrainingPrograms.AsNoTracking().OrderBy(x => x.Code).ToListAsync(cancellationToken);

    public Task AddAsync(TrainingProgram program, CancellationToken cancellationToken = default) =>
        _db.TrainingPrograms.AddAsync(program, cancellationToken).AsTask();
}

public sealed class CompanyRepository : ICompanyRepository
{
    private readonly StudentSystemDbContext _db;
    public CompanyRepository(StudentSystemDbContext db) => _db = db;

    public Task<Company?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Companies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Company?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        _db.Companies.FirstOrDefaultAsync(x => x.Code == code, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        _db.Companies.AnyAsync(x => x.Code == code, cancellationToken);

    public async Task<IReadOnlyList<Company>> GetAllAsync(string? keyword = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Companies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var raw = keyword.Trim();
            var lower = raw.ToLower();
            query = query.Where(x =>
                x.Code.ToLower().Contains(lower) ||
                x.Name.Contains(raw) || x.Name.ToLower().Contains(lower));
        }

        return await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    public Task AddAsync(Company company, CancellationToken cancellationToken = default) =>
        _db.Companies.AddAsync(company, cancellationToken).AsTask();
}

public sealed class InternshipPeriodRepository : IInternshipPeriodRepository
{
    private readonly StudentSystemDbContext _db;
    public InternshipPeriodRepository(StudentSystemDbContext db) => _db = db;

    public Task<InternshipPeriod?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.InternshipPeriods.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<InternshipPeriod?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
        _db.InternshipPeriods.FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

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

    public async Task<IReadOnlyList<InternshipOpportunity>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _db.InternshipOpportunities.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InternshipOpportunity>> GetByPeriodIdAsync(Guid periodId, CancellationToken cancellationToken = default) =>
        await _db.InternshipOpportunities.Where(x => x.PeriodId == periodId).ToListAsync(cancellationToken);

    public async Task<int> SumAcceptedCountByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await _db.InternshipOpportunities
            .Where(x => x.CompanyId == companyId)
            .SumAsync(x => x.AcceptedCount, cancellationToken);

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

    public async Task<IReadOnlyList<Placement>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _db.Placements.AsNoTracking().ToListAsync(cancellationToken);

    public Task<bool> HasActivePlacementInPeriodAsync(Guid studentId, Guid periodId, CancellationToken cancellationToken = default) =>
        _db.Placements.AnyAsync(
            x => x.StudentId == studentId &&
                 x.PeriodId == periodId &&
                 (x.Status == PlacementStatus.InProgress ||
                  x.Status == PlacementStatus.AwaitingEvaluation ||
                  x.Status == PlacementStatus.Completed),
            cancellationToken);

    public async Task<IReadOnlyList<Placement>> GetActivePlacementsByStudentAcrossAllPeriodsAsync(
        Guid studentId, Guid? excludePlacementId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Placements.AsNoTracking().Where(
            x => x.StudentId == studentId &&
                 (x.Status == PlacementStatus.InProgress ||
                  x.Status == PlacementStatus.AwaitingEvaluation ||
                  x.Status == PlacementStatus.Completed));

        if (excludePlacementId.HasValue)
            query = query.Where(x => x.Id != excludePlacementId.Value);

        return await query.ToListAsync(cancellationToken);
    }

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
        Guid? companySupervisorId,
        Guid? lecturerSupervisorId,
        Guid? periodId,
        PlacementStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Placements.AsNoTracking().AsQueryable();

        if (studentId.HasValue)
            query = query.Where(x => x.StudentId == studentId.Value);
        if (companySupervisorId.HasValue)
            query = query.Where(x => x.SupervisorId == companySupervisorId.Value);
        if (lecturerSupervisorId.HasValue)
            query = query.Where(x => x.LecturerSupervisorId == lecturerSupervisorId.Value);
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

    public async Task<IReadOnlyList<ProgressEntry>> GetLateEntriesAsync(IEnumerable<Guid>? placementIds = null, CancellationToken cancellationToken = default)
    {
        var query = _db.ProgressEntries.AsNoTracking().Where(x => x.IsLate);
        if (placementIds is not null)
        {
            var idList = placementIds.ToList();
            query = query.Where(x => idList.Contains(x.PlacementId));
        }

        return await query.OrderByDescending(x => x.SubmittedAtUtc).ToListAsync(cancellationToken);
    }

    public Task AddAsync(ProgressEntry entry, CancellationToken cancellationToken = default) =>
        _db.ProgressEntries.AddAsync(entry, cancellationToken).AsTask();
}

public sealed class AttendanceRepository : IAttendanceRepository
{
    private readonly StudentSystemDbContext _db;
    public AttendanceRepository(StudentSystemDbContext db) => _db = db;

    public Task<AttendanceRecord?> GetByPlacementAndDateAsync(Guid placementId, DateOnly date, CancellationToken cancellationToken = default) =>
        _db.AttendanceRecords.FirstOrDefaultAsync(x => x.PlacementId == placementId && x.Date == date, cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecord>> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default) =>
        await _db.AttendanceRecords
            .AsNoTracking()
            .Where(x => x.PlacementId == placementId)
            .OrderByDescending(x => x.Date)
            .ToListAsync(cancellationToken);

    public Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken = default) =>
        _db.AttendanceRecords.AddAsync(record, cancellationToken).AsTask();
}

public sealed class FinalReportRepository : IFinalReportRepository
{
    private readonly StudentSystemDbContext _db;
    public FinalReportRepository(StudentSystemDbContext db) => _db = db;

    public Task<FinalReport?> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default) =>
        _db.FinalReports.FirstOrDefaultAsync(x => x.PlacementId == placementId, cancellationToken);

    public Task AddAsync(FinalReport report, CancellationToken cancellationToken = default) =>
        _db.FinalReports.AddAsync(report, cancellationToken).AsTask();
}

public sealed class EvaluationRepository : IEvaluationRepository
{
    private readonly StudentSystemDbContext _db;
    public EvaluationRepository(StudentSystemDbContext db) => _db = db;

    public Task<Evaluation?> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default) =>
        _db.Evaluations.FirstOrDefaultAsync(x => x.PlacementId == placementId, cancellationToken);

    public async Task<IReadOnlyList<Evaluation>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _db.Evaluations.AsNoTracking().ToListAsync(cancellationToken);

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

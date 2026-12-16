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

namespace StudentSystem.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByStudentCodeAsync(string studentCode, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsByStudentCodeAsync(string studentCode, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllStudentsAsync(Guid? trainingProgramId = null, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, UserRole? role, bool? isActive, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedStudentsAsync(
        string? keyword, Guid? trainingProgramId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default);
}

public interface ITrainingProgramRepository
{
    Task<TrainingProgram?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TrainingProgram?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TrainingProgram>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(TrainingProgram program, CancellationToken cancellationToken = default);
}

public interface ICompanyRepository
{
    Task<Company?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Company?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Company>> GetAllAsync(string? keyword = null, CancellationToken cancellationToken = default);
    Task AddAsync(Company company, CancellationToken cancellationToken = default);
}

public interface IInternshipPeriodRepository
{
    Task<InternshipPeriod?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InternshipPeriod?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InternshipPeriod>> GetAllAsync(InternshipPeriodStatus? status = null, CancellationToken cancellationToken = default);
    Task AddAsync(InternshipPeriod period, CancellationToken cancellationToken = default);
}

public interface IOpportunityRepository
{
    Task<InternshipOpportunity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InternshipOpportunity>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InternshipOpportunity>> GetByPeriodIdAsync(Guid periodId, CancellationToken cancellationToken = default);
    Task<int> SumAcceptedCountByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<InternshipOpportunity> Items, int TotalCount)> SearchAsync(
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
        CancellationToken cancellationToken = default);
    Task AddAsync(InternshipOpportunity opportunity, CancellationToken cancellationToken = default);
}

public interface IApplicationRepository
{
    Task<Domain.Applications.Application?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> HasActiveApplicationForOpportunityAsync(Guid studentId, Guid opportunityId, CancellationToken cancellationToken = default);
    Task<int> CountActiveApplicationsInPeriodAsync(Guid studentId, Guid periodId, CancellationToken cancellationToken = default);
    Task<bool> HasPendingApplicationsInPeriodAsync(Guid periodId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Domain.Applications.Application>> GetPendingByStudentInPeriodAsync(
        Guid studentId, Guid periodId, Guid? excludeApplicationId = null, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Domain.Applications.Application> Items, int TotalCount)> GetPagedAsync(
        Guid? studentId,
        Guid? periodId,
        Guid? opportunityId,
        ApplicationStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(Domain.Applications.Application application, CancellationToken cancellationToken = default);
}

public interface IPlacementRepository
{
    Task<Placement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Placement>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> HasActivePlacementInPeriodAsync(Guid studentId, Guid periodId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Placement>> GetActivePlacementsByStudentAcrossAllPeriodsAsync(
        Guid studentId, Guid? excludePlacementId = null, CancellationToken cancellationToken = default);
    Task<bool> HasUnfinishedPlacementsInPeriodAsync(Guid periodId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Placement>> GetOtherPendingConfirmationsInPeriodAsync(
        Guid studentId, Guid periodId, Guid excludePlacementId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Placement> Items, int TotalCount)> GetPagedAsync(
        Guid? studentId,
        Guid? companySupervisorId,
        Guid? lecturerSupervisorId,
        Guid? periodId,
        PlacementStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(Placement placement, CancellationToken cancellationToken = default);
}

public interface IProgressEntryRepository
{
    Task<ProgressEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProgressEntry>> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProgressEntry>> GetLateEntriesAsync(IEnumerable<Guid>? placementIds = null, CancellationToken cancellationToken = default);
    Task AddAsync(ProgressEntry entry, CancellationToken cancellationToken = default);
}

public interface IAttendanceRepository
{
    Task<AttendanceRecord?> GetByPlacementAndDateAsync(Guid placementId, DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken = default);
}

public interface IFinalReportRepository
{
    Task<FinalReport?> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task AddAsync(FinalReport report, CancellationToken cancellationToken = default);
}

public interface IEvaluationRepository
{
    Task<Evaluation?> GetByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Evaluation>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsByPlacementIdAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task AddAsync(Evaluation evaluation, CancellationToken cancellationToken = default);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog log, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> SearchAsync(
        string? entityType,
        Guid? entityId,
        Guid? actorId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

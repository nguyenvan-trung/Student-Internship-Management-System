using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Attendance;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Attendance;

public sealed record UpsertAttendanceCommand(DateOnly Date, AttendanceStatus Status, string? Note);

public sealed record AttendanceRecordDto(
    Guid Id,
    Guid PlacementId,
    Guid StudentId,
    DateOnly Date,
    AttendanceStatus Status,
    string? Note,
    Guid RecordedById,
    DateTimeOffset RecordedAtUtc);

public sealed record AttendanceSummaryDto(
    Guid PlacementId,
    int TotalDays,
    int PresentCount,
    int AbsentCount,
    int ExcusedCount,
    IReadOnlyList<AttendanceRecordDto> Records);

public interface IAttendanceService
{
    Task<AttendanceSummaryDto> GetByPlacementAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> UpsertAsync(Guid placementId, UpsertAttendanceCommand command, CancellationToken cancellationToken = default);
}

public sealed class AttendanceService : IAttendanceService
{
    private readonly IPlacementRepository _placements;
    private readonly IAttendanceRepository _attendance;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public AttendanceService(
        IPlacementRepository placements,
        IAttendanceRepository attendance,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _placements = placements;
        _attendance = attendance;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<AttendanceSummaryDto> GetByPlacementAsync(Guid placementId, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        EnsureCanReadPlacement(placement);

        var records = await _attendance.GetByPlacementIdAsync(placementId, cancellationToken);
        return new AttendanceSummaryDto(
            placementId,
            records.Count,
            records.Count(r => r.Status == AttendanceStatus.Present),
            records.Count(r => r.Status == AttendanceStatus.Absent),
            records.Count(r => r.Status == AttendanceStatus.Excused),
            records.Select(Map).ToList());
    }

    public async Task<AttendanceRecordDto> UpsertAsync(Guid placementId, UpsertAttendanceCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        EnsureCanManageAttendance(placement);

        if (placement.Status != PlacementStatus.InProgress)
            throw new ConflictException(
                $"Chỉ được điểm danh khi đợt thực tập đang ở trạng thái InProgress (hiện tại: {placement.Status}).",
                "placement_not_in_progress");

        var now = _clock.UtcNow;
        var existing = await _attendance.GetByPlacementAndDateAsync(placementId, command.Date, cancellationToken);
        AttendanceRecord record;

        if (existing is null)
        {
            record = AttendanceRecord.Create(placementId, placement.StudentId, command.Date, command.Status, command.Note, _currentUser.UserId, now);
            await _attendance.AddAsync(record, cancellationToken);
        }
        else
        {
            existing.Update(command.Status, command.Note, _currentUser.UserId, now);
            record = existing;
        }

        await _audit.RecordAsync(_currentUser.UserId, nameof(AttendanceRecord), record.Id, "UpsertAttendance", $"{command.Date}:{command.Status}", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(record);
    }

    private void EnsureCanReadPlacement(Placement placement)
    {
        switch (_currentUser.Role)
        {
            case UserRole.Student when placement.StudentId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không có quyền xem điểm danh của sinh viên khác.", "idor_forbidden");
            case UserRole.CompanySupervisor when placement.SupervisorId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
            case UserRole.LecturerSupervisor when placement.LecturerSupervisorId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
        }
    }

    private void EnsureCanManageAttendance(Placement placement)
    {
        switch (_currentUser.Role)
        {
            case UserRole.InternshipCoordinator:
                return;
            case UserRole.CompanySupervisor when placement.SupervisorId == _currentUser.UserId:
                return;
            case UserRole.LecturerSupervisor when placement.LecturerSupervisorId == _currentUser.UserId:
                return;
            default:
                throw new ForbiddenException("Bạn không có quyền ghi điểm danh cho đợt thực tập này.", "attendance_forbidden");
        }
    }

    private static AttendanceRecordDto Map(AttendanceRecord r) =>
        new(r.Id, r.PlacementId, r.StudentId, r.Date, r.Status, r.Note, r.RecordedById, r.RecordedAtUtc);
}

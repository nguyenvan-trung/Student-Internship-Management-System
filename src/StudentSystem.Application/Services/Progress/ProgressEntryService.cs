using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Progress;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Progress;

public sealed record CreateProgressEntryCommand(
    DateOnly EntryDate,
    string WorkSummary,
    decimal HoursSpent,
    int? WeekNumber = null,
    DateTimeOffset? DueDateUtc = null);

public sealed record UpdateProgressEntryCommand(
    DateOnly EntryDate,
    string WorkSummary,
    decimal HoursSpent,
    int? WeekNumber = null,
    DateTimeOffset? DueDateUtc = null);

public sealed record AddProgressFeedbackCommand(string Feedback);

public sealed record ProgressEntryDto(
    Guid Id,
    Guid PlacementId,
    DateOnly EntryDate,
    int? WeekNumber,
    DateTimeOffset? DueDateUtc,
    DateTimeOffset SubmittedAtUtc,
    bool IsLate,
    string WorkSummary,
    decimal HoursSpent,
    string? Feedback,
    Guid? FeedbackById,
    DateTimeOffset? FeedbackAtUtc,
    DateTimeOffset CreatedAtUtc);

public interface IProgressEntryService
{
    Task<IReadOnlyList<ProgressEntryDto>> GetByPlacementAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task<ProgressEntryDto> CreateAsync(Guid placementId, CreateProgressEntryCommand command, CancellationToken cancellationToken = default);
    Task<ProgressEntryDto> UpdateAsync(Guid placementId, Guid entryId, UpdateProgressEntryCommand command, CancellationToken cancellationToken = default);
    Task<ProgressEntryDto> AddFeedbackAsync(Guid placementId, Guid entryId, AddProgressFeedbackCommand command, CancellationToken cancellationToken = default);
}

public sealed class ProgressEntryService : IProgressEntryService
{
    private readonly IPlacementRepository _placements;
    private readonly IProgressEntryRepository _entries;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public ProgressEntryService(
        IPlacementRepository placements,
        IProgressEntryRepository entries,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _placements = placements;
        _entries = entries;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ProgressEntryDto>> GetByPlacementAsync(Guid placementId, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        EnsureCanReadPlacement(placement);

        var entries = await _entries.GetByPlacementIdAsync(placementId, cancellationToken);
        return entries.Select(Map).ToList();
    }

    public async Task<ProgressEntryDto> CreateAsync(Guid placementId, CreateProgressEntryCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        if (placement.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền thêm nhật ký vào đợt thực tập của sinh viên khác.", "idor_forbidden");

        if (placement.Status != PlacementStatus.InProgress)
            throw new ConflictException(
                $"Chỉ được thêm nhật ký tiến độ khi đợt thực tập đang ở trạng thái InProgress (hiện tại: {placement.Status}).",
                "placement_not_in_progress");

        var entry = ProgressEntry.Create(
            placementId,
            command.EntryDate,
            command.WorkSummary,
            command.HoursSpent,
            _clock.UtcNow,
            command.WeekNumber,
            command.DueDateUtc);

        await _entries.AddAsync(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(entry);
    }

    public async Task<ProgressEntryDto> UpdateAsync(Guid placementId, Guid entryId, UpdateProgressEntryCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        if (placement.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền sửa nhật ký của sinh viên khác.", "idor_forbidden");

        if (placement.Status != PlacementStatus.InProgress)
            throw new ConflictException(
                $"Không thể sửa nhật ký khi đợt thực tập đang ở trạng thái {placement.Status}.",
                "placement_not_in_progress");

        var entry = await _entries.GetByIdAsync(entryId, cancellationToken);
        if (entry is null || entry.PlacementId != placementId)
            throw new NotFoundException("Không tìm thấy mục nhật ký tiến độ.", "progress_entry_not_found");

        entry.Update(command.EntryDate, command.WorkSummary, command.HoursSpent, command.WeekNumber, command.DueDateUtc, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(entry);
    }

    public async Task<ProgressEntryDto> AddFeedbackAsync(Guid placementId, Guid entryId, AddProgressFeedbackCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        EnsureCanGiveFeedback(placement);

        if (placement.Status is PlacementStatus.Completed or PlacementStatus.Cancelled)
            throw new ConflictException(
                $"Không thể phản hồi nhật ký khi đợt thực tập đã ở trạng thái {placement.Status}.",
                "placement_closed");

        var entry = await _entries.GetByIdAsync(entryId, cancellationToken);
        if (entry is null || entry.PlacementId != placementId)
            throw new NotFoundException("Không tìm thấy mục nhật ký tiến độ.", "progress_entry_not_found");

        entry.AddFeedback(command.Feedback, _currentUser.UserId, _clock.UtcNow);
        await _audit.RecordAsync(_currentUser.UserId, nameof(ProgressEntry), entry.Id, "AddProgressFeedback", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(entry);
    }

    private void EnsureCanReadPlacement(Placement placement)
    {
        switch (_currentUser.Role)
        {
            case UserRole.Student when placement.StudentId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không có quyền xem nhật ký tiến độ của sinh viên khác.", "idor_forbidden");
            case UserRole.CompanySupervisor when placement.SupervisorId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
            case UserRole.LecturerSupervisor when placement.LecturerSupervisorId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
        }
    }

    private void EnsureCanGiveFeedback(Placement placement)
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
                throw new ForbiddenException("Bạn không được phân công phản hồi nhật ký cho đợt thực tập này.", "supervisor_not_assigned");
        }
    }

    private static ProgressEntryDto Map(ProgressEntry e) =>
        new(e.Id, e.PlacementId, e.EntryDate, e.WeekNumber, e.DueDateUtc, e.SubmittedAtUtc, e.IsLate,
            e.WorkSummary, e.HoursSpent, e.Feedback, e.FeedbackById, e.FeedbackAtUtc, e.CreatedAtUtc);
}

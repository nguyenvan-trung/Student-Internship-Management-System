using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Attendance;

public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    Excused = 3
}

public sealed class AttendanceRecord : Entity
{
    public Guid PlacementId { get; private set; }
    public Guid StudentId { get; private set; }
    public DateOnly Date { get; private set; }
    public AttendanceStatus Status { get; private set; }
    public string? Note { get; private set; }
    public Guid RecordedById { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }

    private AttendanceRecord() { }

    public static AttendanceRecord Create(
        Guid placementId,
        Guid studentId,
        DateOnly date,
        AttendanceStatus status,
        string? note,
        Guid recordedById,
        DateTimeOffset recordedAtUtc)
    {
        return new AttendanceRecord
        {
            Id = Guid.NewGuid(),
            PlacementId = placementId,
            StudentId = studentId,
            Date = date,
            Status = status,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            RecordedById = recordedById,
            RecordedAtUtc = recordedAtUtc
        };
    }

    public void Update(AttendanceStatus status, string? note, Guid recordedById, DateTimeOffset recordedAtUtc)
    {
        if (!Enum.IsDefined(status))
            throw new BusinessRuleException("Trạng thái điểm danh không hợp lệ.", "invalid_attendance_status");

        Status = status;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        RecordedById = recordedById;
        RecordedAtUtc = recordedAtUtc;
    }
}

using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.FinalReports;

public enum FinalReportStatus
{
    Submitted = 1,
    RevisionRequested = 2,
    Approved = 3
}

public sealed class FinalReport : AggregateRoot
{
    public Guid PlacementId { get; private set; }
    public Guid StudentId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? AttachmentUrl { get; private set; }
    public DateTimeOffset? DueDateUtc { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public bool IsLate { get; private set; }
    public FinalReportStatus Status { get; private set; }
    public Guid? ReviewerId { get; private set; }
    public string? ReviewFeedback { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }

    private FinalReport() { }

    public static FinalReport SubmitNew(
        Guid placementId,
        Guid studentId,
        string title,
        string content,
        string? attachmentUrl,
        DateTimeOffset? dueDateUtc,
        DateTimeOffset nowUtc)
    {
        Validate(title, content, attachmentUrl);

        return new FinalReport
        {
            Id = Guid.NewGuid(),
            PlacementId = placementId,
            StudentId = studentId,
            Title = title.Trim(),
            Content = content.Trim(),
            AttachmentUrl = string.IsNullOrWhiteSpace(attachmentUrl) ? null : attachmentUrl.Trim(),
            DueDateUtc = dueDateUtc,
            SubmittedAtUtc = nowUtc,
            IsLate = dueDateUtc.HasValue && nowUtc > dueDateUtc.Value,
            Status = FinalReportStatus.Submitted
        };
    }

    public void Resubmit(string title, string content, string? attachmentUrl, DateTimeOffset nowUtc)
    {
        if (Status == FinalReportStatus.Approved)
            throw new ConflictException("Không thể sửa báo cáo cuối kỳ đã được phê duyệt.", "final_report_already_approved");

        Validate(title, content, attachmentUrl);

        Title = title.Trim();
        Content = content.Trim();
        AttachmentUrl = string.IsNullOrWhiteSpace(attachmentUrl) ? null : attachmentUrl.Trim();
        SubmittedAtUtc = nowUtc;
        IsLate = DueDateUtc.HasValue && nowUtc > DueDateUtc.Value;
        Status = FinalReportStatus.Submitted;
    }

    public void Review(FinalReportStatus decision, string? feedback, Guid reviewerId, DateTimeOffset nowUtc)
    {
        if (decision is not (FinalReportStatus.Approved or FinalReportStatus.RevisionRequested))
            throw new BusinessRuleException("Quyết định xét báo cáo chỉ có thể là Approved hoặc RevisionRequested.", "invalid_report_review_decision");

        if (decision == FinalReportStatus.RevisionRequested && string.IsNullOrWhiteSpace(feedback))
            throw new BusinessRuleException("Yêu cầu chỉnh sửa báo cáo bắt buộc phải kèm nhận xét.", "review_feedback_required");

        Status = decision;
        ReviewerId = reviewerId;
        ReviewFeedback = string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
        ReviewedAtUtc = nowUtc;
    }

    private static void Validate(string title, string content, string? attachmentUrl)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new BusinessRuleException("Tiêu đề báo cáo cuối kỳ không được để trống.", "invalid_report_title");
        if (string.IsNullOrWhiteSpace(content) || content.Trim().Length < 20)
            throw new BusinessRuleException("Nội dung báo cáo cuối kỳ phải có tối thiểu 20 ký tự.", "invalid_report_content");

        if (!string.IsNullOrWhiteSpace(attachmentUrl))
        {
            var trimmed = attachmentUrl.Trim();
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                throw new BusinessRuleException(
                    "Đường dẫn đính kèm không hợp lệ. Vui lòng nhập link HTTPS hợp lệ từ Google Drive (ví dụ: https://drive.google.com/file/d/...).",
                    "invalid_attachment_url");
            }

            var host = uri.Host.ToLowerInvariant();
            var isAllowedCloudHost =
                host == "drive.google.com" ||
                host == "docs.google.com" ||
                host == "onedrive.live.com" ||
                host == "1drv.ms" ||
                host.EndsWith(".sharepoint.com", StringComparison.Ordinal);

            if (!isAllowedCloudHost)
            {
                throw new BusinessRuleException(
                    "Chỉ chấp nhận link chia sẻ từ Google Drive / Google Docs hoặc OneDrive (ví dụ: https://drive.google.com/file/d/...).",
                    "invalid_attachment_url");
            }
        }
    }
}

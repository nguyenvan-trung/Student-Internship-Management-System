import { useState, type FormEvent } from 'react';
import { CheckCircle2, ExternalLink, FileCheck2, Link2, RotateCcw, Send } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type FinalReportResponse, type FinalReportStatus, type PeriodResponse, type PlacementResponse } from '@/api/types';
import { useAsync } from '@/lib/data';
import { fmtDateTime } from '@/lib/format';
import { Button, Card, Input, Pill, SectionTitle, Textarea } from '@/components/ui';
import { useOverlay } from '@/components/overlay';

const REPORT_STATUS: Record<FinalReportStatus, { label: string; color: string }> = {
  Submitted: { label: 'Đã nộp · Chờ duyệt', color: '#2563EB' },
  RevisionRequested: { label: 'Yêu cầu chỉnh sửa', color: '#D97706' },
  Approved: { label: 'Đã phê duyệt', color: '#059669' },
};

export function FinalReportPanel({
  placement,
  period,
  isStudent,
  canReview,
  onChanged,
}: {
  placement: PlacementResponse;
  period: PeriodResponse | null;
  isStudent: boolean;
  canReview: boolean;
  onChanged?: () => void;
}) {
  const { toast } = useOverlay();
  const q = useAsync(async () => {
    try {
      return await api.finalReports.get(placement.id);
    } catch (e) {
      if (e instanceof ApiError && e.status === 404) return null;
      throw e;
    }
  }, [placement.id]);

  const report: FinalReportResponse | null = q.data ?? null;

  const [title, setTitle] = useState('');
  const [content, setContent] = useState('');
  const [attachmentUrl, setAttachmentUrl] = useState('');
  const [reviewFeedback, setReviewFeedback] = useState('');
  const [err, setErr] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const canSubmit =
    isStudent &&
    (placement.status === 'InProgress' || placement.status === 'AwaitingEvaluation') &&
    report?.status !== 'Approved';

  const submitReport = async (e: FormEvent) => {
    e.preventDefault();
    setErr(null);
    const trimmedUrl = attachmentUrl.trim();
    if (trimmedUrl) {
      if (!/^https:\/\/(drive\.google\.com|docs\.google\.com|onedrive\.live\.com|1drv\.ms|[a-z0-9.-]+\.sharepoint\.com)\//i.test(trimmedUrl)) {
        setErr('Đường dẫn đính kèm không hợp lệ. Vui lòng nhập link HTTPS hợp lệ từ Google Drive / Google Docs hoặc OneDrive (ví dụ: https://drive.google.com/file/d/...).');
        return;
      }
    }
    setBusy(true);
    try {
      await api.finalReports.submit(placement.id, {
        title: (title || report?.title || '').trim(),
        content: (content || report?.content || '').trim(),
        attachmentUrl: trimmedUrl || null,
      });
      toast('success', 'Đã nộp báo cáo cuối kỳ');
      q.reload();
      onChanged?.();
    } catch (ex) {
      setErr(ex instanceof ApiError ? ex.message : 'Không thể nộp báo cáo cuối kỳ.');
    } finally {
      setBusy(false);
    }
  };

  const doReview = async (decision: FinalReportStatus) => {
    setErr(null);
    if (decision === 'RevisionRequested' && !reviewFeedback.trim()) {
      setErr('Vui lòng nhập nhận xét khi yêu cầu sinh viên chỉnh sửa báo cáo.');
      return;
    }
    setBusy(true);
    try {
      await api.finalReports.review(placement.id, { decision, feedback: reviewFeedback.trim() || null });
      toast('success', decision === 'Approved' ? 'Đã phê duyệt báo cáo cuối kỳ' : 'Đã gửi yêu cầu chỉnh sửa');
      setReviewFeedback('');
      q.reload();
      onChanged?.();
    } catch (ex) {
      setErr(ex instanceof ApiError ? ex.message : 'Không thể xét duyệt báo cáo.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card as="section" className="pad-lg" aria-label="Báo cáo cuối kỳ">
      <SectionTitle title="Báo cáo cuối kỳ & Link Google Drive (S26 · S27)" icon={FileCheck2} />

      {period?.finalReportDeadlineUtc && (
        <div className="small dim" style={{ marginBottom: 12 }}>
          Hạn nộp báo cáo cuối kỳ: <strong>{fmtDateTime(period.finalReportDeadlineUtc)}</strong> (Bắt buộc được phê duyệt trước khi chấm điểm & chốt hoàn tất).
        </div>
      )}

      {err && (
        <div className="banner banner--error" role="alert" style={{ marginBottom: 14 }}>
          {err}
        </div>
      )}

      {report ? (
        <div className="col gap-12" style={{ marginBottom: 16 }}>
          <div className="row between wrap gap-8">
            <strong style={{ fontSize: 16 }}>{report.title}</strong>
            <div className="row gap-8">
              <Pill color={REPORT_STATUS[report.status].color}>{REPORT_STATUS[report.status].label}</Pill>
              {report.isLate && <Pill color="#E11D48">Nộp muộn</Pill>}
            </div>
          </div>
          <p style={{ margin: 0, whiteSpace: 'pre-wrap' }}>{report.content}</p>
          {report.attachmentUrl && (
            <a href={report.attachmentUrl} target="_blank" rel="noreferrer" className="row gap-6 small" style={{ fontWeight: 600 }}>
              <Link2 size={15} /> Mở tệp báo cáo trên Google Drive / OneDrive <ExternalLink size={13} />
            </a>
          )}
          <div className="small dim">Nộp lúc: {fmtDateTime(report.submittedAtUtc)}</div>
          {report.reviewFeedback && (
            <div className="glass" style={{ padding: 12, borderRadius: 12 }}>
              <div className="small dim" style={{ fontWeight: 700 }}>
                Nhận xét của người hướng dẫn / cán bộ:
              </div>
              <div>{report.reviewFeedback}</div>
            </div>
          )}
        </div>
      ) : (
        <div className="small dim" style={{ marginBottom: 14 }}>
          Chưa có báo cáo cuối kỳ nào được nộp cho đợt thực tập này.
        </div>
      )}

      {canSubmit && (
        <form className="col gap-12" onSubmit={submitReport}>
          <Input
            label="Tiêu đề báo cáo *"
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder={report?.title ?? 'VD: Báo cáo tổng kết thực tập kỳ Xuân 2027'}
            required
          />
          <Textarea
            label="Tóm tắt nội dung báo cáo (tối thiểu 20 ký tự) *"
            rows={3}
            value={content}
            onChange={(e) => setContent(e.target.value)}
            placeholder="Tóm tắt các hạng mục đã thực hiện, kết quả đạt được và bài học kinh nghiệm…"
            required
          />
          <Input
            label="Link Google Drive / OneDrive (tùy chọn — bắt buộc https://drive.google.com/...)"
            icon={Link2}
            value={attachmentUrl}
            onChange={(e) => setAttachmentUrl(e.target.value)}
            placeholder="https://drive.google.com/file/d/..."
            hint="Chia sẻ tệp PDF/Word trên Google Drive ở chế độ 'Bất kỳ ai có liên kết đều xem được' rồi dán link vào đây."
          />
          <div>
            <Button type="submit" variant="primary" icon={Send} loading={busy}>
              {report ? 'Nộp lại báo cáo' : 'Nộp báo cáo cuối kỳ'}
            </Button>
          </div>
        </form>
      )}

      {canReview && report && report.status !== 'Approved' && placement.status !== 'Completed' && placement.status !== 'Cancelled' && (
        <div className="col gap-12" style={{ marginTop: 16, paddingTop: 16, borderTop: '1px solid var(--border)' }}>
          <Textarea
            label="Nhận xét xét duyệt báo cáo"
            rows={2}
            value={reviewFeedback}
            onChange={(e) => setReviewFeedback(e.target.value)}
            placeholder="Nhập góp ý (bắt buộc nếu yêu cầu chỉnh sửa)…"
          />
          <div className="row gap-10 wrap">
            <Button variant="primary" icon={CheckCircle2} loading={busy} onClick={() => doReview('Approved')}>
              Phê duyệt (Approved)
            </Button>
            <Button variant="ghost" icon={RotateCcw} loading={busy} onClick={() => doReview('RevisionRequested')}>
              Yêu cầu chỉnh sửa
            </Button>
          </div>
        </div>
      )}
    </Card>
  );
}

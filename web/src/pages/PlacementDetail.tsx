import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { motion } from 'motion/react';
import {
  Ban,
  Building2,
  CalendarCheck2,
  CalendarRange,
  CheckCircle2,
  ClipboardList,
  Contact,
  Download,
  ExternalLink,
  Flag,
  MailQuestion,
  MapPin,
  Rocket,
  Trophy,
  UserCog,
  UserRound,
} from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type EvaluationResponse } from '@/api/types';
import { useAuth } from '@/lib/auth';
import { periodProgress, useAsync } from '@/lib/data';
import { fmtDate, fmtDateTime, shortId } from '@/lib/format';
import { fieldIcon, placementStatus } from '@/lib/theme';
import { Stepper } from '@/components/charts';
import {
  Button,
  Card,
  CompanyMark,
  ErrorState,
  InfoRow,
  Input,
  Modal,
  PageHeader,
  ProgressRing,
  SectionTitle,
  Skeleton,
  StatusBadge,
  Tag,
} from '@/components/ui';
import { useAction, useOverlay } from '@/components/overlay';
import { Journal } from '@/components/placement/Journal';
import { EvaluationPanel } from '@/components/placement/EvaluationPanel';
import { AttendancePanel } from '@/components/placement/AttendancePanel';
import { FinalReportPanel } from '@/components/placement/FinalReportPanel';

const STEPS = [
  { label: 'Chờ xác nhận', icon: MailQuestion },
  { label: 'Đang thực tập', icon: Rocket },
  { label: 'Chờ đánh giá', icon: ClipboardList },
  { label: 'Hoàn tất', icon: Trophy },
];
const FLOW = ['PendingConfirmation', 'InProgress', 'AwaitingEvaluation', 'Completed'] as const;

export default function PlacementDetail() {
  const { id = '' } = useParams();
  const nav = useNavigate();
  const { user } = useAuth();
  const role = user?.role === 'Student' ? 'student' : 'coordinator';
  const isCoordinatorOrAdmin = user?.role === 'InternshipCoordinator' || user?.role === 'SystemAdministrator';
  const canManagePlacement = user?.role === 'InternshipCoordinator' || user?.role === 'CompanySupervisor' || user?.role === 'LecturerSupervisor';
  const { confirm, celebrate, toast } = useOverlay();
  const { busy, run } = useAction();
  const [supOpen, setSupOpen] = useState(false);

  const q = useAsync(async () => {
    const p = await api.placements.get(id);
    const [opp, period, evaluation] = await Promise.all([
      api.opportunities.get(p.opportunityId).catch(() => null),
      api.periods.get(p.periodId).catch(() => null),
      api.evaluations.get(p.id).catch((e) => {
        if (e instanceof ApiError && (e.status === 404 || e.status === 403)) return null;
        throw e;
      }) as Promise<EvaluationResponse | null>,
    ]);
    return { p, opp, period, evaluation };
  }, [id]);

  const back = { label: 'Đợt thực tập', onClick: () => nav('/placements') };

  if (q.loading && !q.data) {
    return (
      <div className="col gap-20">
        <Skeleton h={90} r={20} />
        <div className="grid grid-main">
          <div className="col gap-20">
            <Skeleton h={140} r={20} />
            <Skeleton h={360} r={20} />
          </div>
          <Skeleton h={420} r={20} />
        </div>
      </div>
    );
  }
  if (q.error || !q.data) {
    return (
      <div>
        <PageHeader title="Đợt thực tập" back={back} />
        <Card>
          <ErrorState error={q.error} onRetry={q.reload} />
        </Card>
      </div>
    );
  }

  const { p, opp, period, evaluation } = q.data;
  const cancelled = p.status === 'Cancelled';
  const stepIdx = cancelled ? Math.max(0, p.confirmedAtUtc ? 1 : 0) : FLOW.indexOf(p.status as (typeof FLOW)[number]);
  const prog = periodProgress(period ?? undefined);
  const ended = p.status === 'Completed' || cancelled;

  const doConfirm = async () => {
    const r = await confirm({
      title: 'Xác nhận tham gia thực tập?',
      text: `Bạn sẽ bắt đầu thực tập tại ${opp?.organization ?? 'doanh nghiệp'}. Các hồ sơ khác đang chờ trong cùng kỳ sẽ được rút tự động.`,
      confirmLabel: 'Xác nhận tham gia',
    });
    if (!r.ok) return;
    const res = await run('confirm', () => api.placements.confirm(p.id), 'Đã xác nhận tham gia thực tập');
    if (res) {
      celebrate();
      q.reload();
    }
  };

  const doCancel = async () => {
    const r = await confirm({
      title: role === 'student' ? 'Từ chối vị trí thực tập?' : 'Hủy đợt thực tập?',
      text: 'Thao tác này không thể hoàn tác. Chỉ tiêu của vị trí sẽ được trả lại.',
      confirmLabel: role === 'student' ? 'Từ chối' : 'Hủy đợt thực tập',
      danger: true,
      reason: { label: 'Lý do', required: true, placeholder: 'Nêu ngắn gọn lý do…' },
    });
    if (!r.ok) return;
    const res = await run('cancel', () => api.placements.cancel(p.id, r.reason), 'Đã hủy đợt thực tập');
    if (res) q.reload();
  };

  const doStartEval = async () => {
    const r = await confirm({
      title: 'Chuyển sang đánh giá?',
      text: 'Sinh viên sẽ không thể thêm hoặc sửa nhật ký sau bước này.',
      confirmLabel: 'Chuyển sang đánh giá',
    });
    if (!r.ok) return;
    const res = await run('eval', () => api.placements.startEvaluation(p.id), 'Đã chuyển sang chờ đánh giá');
    if (res) q.reload();
  };

  const doComplete = async () => {
    const r = await confirm({
      title: 'Chốt hoàn tất đợt thực tập?',
      text: `Kết quả ${evaluation ? `${evaluation.totalScore.toFixed(2)} điểm — ${evaluation.outcome === 'Pass' ? 'Đạt' : 'Không đạt'}` : ''} sẽ được công bố cho sinh viên và không thể sửa.`,
      confirmLabel: 'Chốt hoàn tất',
    });
    if (!r.ok) return;
    const res = await run('complete', () => api.placements.complete(p.id), 'Đã chốt hoàn tất đợt thực tập');
    if (res) {
      celebrate();
      q.reload();
    }
  };

  const actions = (
    <div className="col gap-8">
      {role === 'student' && p.status === 'PendingConfirmation' && (
        <>
          <Button variant="primary" size="lg" block icon={CheckCircle2} loading={busy === 'confirm'} onClick={doConfirm}>
            Xác nhận tham gia
          </Button>
          <Button variant="danger" block icon={Ban} loading={busy === 'cancel'} onClick={doCancel}>
            Từ chối / Hủy
          </Button>
        </>
      )}
      {role === 'coordinator' && (
        <>
          {p.status === 'InProgress' && (
            <Button variant="primary" block icon={ClipboardList} loading={busy === 'eval'} onClick={doStartEval}>
              Chuyển sang đánh giá
            </Button>
          )}
          {p.status === 'AwaitingEvaluation' && (
            <>
              <Button variant="success" block icon={Flag} loading={busy === 'complete'} disabled={!evaluation} onClick={doComplete}>
                Chốt hoàn tất
              </Button>
              {!evaluation && <span className="small muted">Lưu phiếu đánh giá bên dưới trước khi chốt hoàn tất.</span>}
            </>
          )}
          {!ended && (
            <Button block icon={UserCog} onClick={() => setSupOpen(true)}>
              {p.supervisorName ? 'Đổi người hướng dẫn' : 'Phân công người hướng dẫn'}
            </Button>
          )}
          {!ended && (
            <Button variant="danger" block icon={Ban} loading={busy === 'cancel'} onClick={doCancel}>
              Hủy đợt thực tập
            </Button>
          )}
        </>
      )}
      {ended && (
        <div className={`banner ${cancelled ? 'banner--error' : 'banner--info'}`}>
          {cancelled ? 'Đợt thực tập đã bị hủy.' : `Đã hoàn tất lúc ${fmtDateTime(p.completedAtUtc)}.`}
        </div>
      )}
      {role === 'student' && p.status === 'InProgress' && <span className="small muted">Ghi nhật ký mỗi ngày làm việc ở mục bên trái.</span>}
      {role === 'student' && p.status === 'AwaitingEvaluation' && <span className="small muted">Cán bộ đang đánh giá. Kết quả sẽ hiển thị khi được chốt.</span>}
    </div>
  );

  return (
    <div>
      <PageHeader
        back={back}
        eyebrow={`Đợt thực tập #${shortId(p.id)}`}
        title={
          <span className="row gap-16" style={{ alignItems: 'center' }}>
            <CompanyMark name={opp?.organization ?? '?'} size={52} icon={opp ? fieldIcon(opp.field) : undefined} />
            <span className="col" style={{ gap: 4 }}>
              <span>{opp?.title ?? 'Vị trí thực tập'}</span>
              <span className="small dim" style={{ fontWeight: 500, letterSpacing: 0 }}>
                {opp?.organization ?? '—'}
              </span>
            </span>
          </span>
        }
        actions={
          <>
            <StatusBadge meta={placementStatus[p.status]} />
            {opp && (
              <Button size="sm" variant="ghost" iconRight={ExternalLink} onClick={() => nav(`/opportunities/${opp.id}`)}>
                Xem vị trí
              </Button>
            )}
            {isCoordinatorOrAdmin && (
              <Button
                size="sm"
                variant="ghost"
                icon={Download}
                onClick={async () => {
                  try {
                    const { blob, filename } = await api.xml.exportPlacement(p.id);
                    const url = URL.createObjectURL(blob);
                    const a = document.createElement('a');
                    a.href = url;
                    a.download = filename;
                    a.click();
                    URL.revokeObjectURL(url);
                    toast('success', 'Đã xuất hồ sơ XML', filename);
                  } catch (ex) {
                    toast('error', ex instanceof ApiError ? ex.message : 'Không thể xuất XML.');
                  }
                }}
              >
                Xuất XML
              </Button>
            )}
          </>
        }
      />

      <div className="grid grid-main">
        <div className="col gap-20" style={{ minWidth: 0 }}>
          <Card className="pad-lg">
            <Stepper steps={STEPS} current={stepIdx} failed={cancelled} />
            {cancelled && p.cancelReason && (
              <motion.div initial={{ opacity: 0, y: -6 }} animate={{ opacity: 1, y: 0 }} className="banner banner--error mt-24">
                <strong>Lý do hủy:</strong> {p.cancelReason}
              </motion.div>
            )}
            {role === 'student' && p.status === 'PendingConfirmation' && (
              <motion.div initial={{ opacity: 0, y: -6 }} animate={{ opacity: 1, y: 0 }} className="banner banner--info mt-24">
                Chúc mừng! Hồ sơ của bạn đã được nhận. Hãy xác nhận tham gia để bắt đầu thực tập.
              </motion.div>
            )}
          </Card>

          {p.status !== 'PendingConfirmation' && !(cancelled && !p.confirmedAtUtc) && (
            <>
              <Journal placement={p} role={role} minDate={period?.startDateUtc.slice(0, 10)} />
              <AttendancePanel placement={p} canManage={canManagePlacement} />
              <FinalReportPanel
                placement={p}
                period={period}
                isStudent={role === 'student'}
                canReview={canManagePlacement}
                onChanged={q.reload}
              />
            </>
          )}

          {(p.status === 'AwaitingEvaluation' || p.status === 'Completed' || (role === 'coordinator' && p.status === 'InProgress') || (role === 'student' && p.status === 'InProgress')) && (
            <EvaluationPanel placement={p} role={role} evaluation={evaluation} onSaved={q.reload} />
          )}
        </div>

        <div className="col gap-20" style={{ minWidth: 0 }}>
          <Card className="pad-lg">
            <SectionTitle title="Thao tác" />
            {actions}
          </Card>

          {period && (
            <Card className="pad-lg">
              <SectionTitle title="Tiến độ kỳ thực tập" icon={CalendarRange} />
              <div className="row gap-20" style={{ alignItems: 'center' }}>
                <ProgressRing value={prog} size={112} stroke={10} label={`Đã qua ${Math.round(prog * 100)}% thời gian kỳ thực tập`}>
                  <div>
                    <div style={{ fontSize: 24, fontWeight: 800 }}>{Math.round(prog * 100)}%</div>
                    <div className="small muted">thời gian</div>
                  </div>
                </ProgressRing>
                <div className="col gap-4" style={{ minWidth: 0 }}>
                  <strong>{period.name}</strong>
                  <span className="small dim">
                    {fmtDate(period.startDateUtc)} → {fmtDate(period.endDateUtc)}
                  </span>
                </div>
              </div>
            </Card>
          )}

          <Card className="pad-lg">
            <SectionTitle title="Thông tin" />
            <div className="col" style={{ gap: 0 }}>
              {opp && (
                <>
                  <InfoRow icon={Building2} label="Doanh nghiệp">
                    {opp.organization}
                  </InfoRow>
                  <InfoRow icon={MapPin} label="Địa điểm">
                    {opp.location}
                  </InfoRow>
                </>
              )}
              <InfoRow icon={UserRound} label="Sinh viên">
                <span className="mono">SV-{shortId(p.studentId)}</span>
              </InfoRow>
              <InfoRow icon={UserCog} label="Người hướng dẫn DN">
                {p.supervisorName ?? <span className="muted">Chưa phân công</span>}
              </InfoRow>
              {p.lecturerSupervisorName && (
                <InfoRow icon={UserCog} label="Giảng viên HD">
                  {p.lecturerSupervisorName}
                </InfoRow>
              )}
              {p.supervisorContact && (
                <InfoRow icon={Contact} label="Liên hệ">
                  {p.supervisorContact}
                </InfoRow>
              )}
              <InfoRow icon={CalendarCheck2} label="Xác nhận tham gia">
                {p.confirmedAtUtc ? fmtDateTime(p.confirmedAtUtc) : <span className="muted">—</span>}
              </InfoRow>
              <InfoRow icon={Trophy} label="Hoàn tất">
                {p.completedAtUtc ? fmtDateTime(p.completedAtUtc) : <span className="muted">—</span>}
              </InfoRow>
            </div>
            {opp && (
              <div className="row wrap gap-8 mt-16">
                <Tag>{opp.field}</Tag>
                <Tag>Tạo {fmtDate(p.createdAtUtc)}</Tag>
              </div>
            )}
          </Card>
        </div>
      </div>

      <SupervisorModal
        open={supOpen}
        placementId={p.id}
        initialName={p.supervisorName ?? ''}
        initialContact={p.supervisorContact ?? ''}
        onClose={() => setSupOpen(false)}
        onSaved={() => {
          setSupOpen(false);
          q.reload();
        }}
      />
    </div>
  );
}

function SupervisorModal({
  open,
  placementId,
  initialName,
  initialContact,
  onClose,
  onSaved,
}: {
  open: boolean;
  placementId: string;
  initialName: string;
  initialContact: string;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { toast } = useOverlay();
  const [name, setName] = useState(initialName);
  const [contact, setContact] = useState(initialContact);
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});
  const [busy, setBusy] = useState(false);
  const [wasOpen, setWasOpen] = useState(false);
  if (open !== wasOpen) {
    setWasOpen(open);
    if (open) {
      setName(initialName);
      setContact(initialContact);
      setErrors({});
    }
  }

  const save = async () => {
    if (!name.trim()) {
      setErrors({ supervisorName: 'Nhập tên người hướng dẫn.' });
      return;
    }
    setBusy(true);
    try {
      await api.placements.assignSupervisor(placementId, name.trim(), contact.trim());
      toast('success', 'Đã cập nhật người hướng dẫn', name.trim());
      onSaved();
    } catch (err) {
      if (err instanceof ApiError && err.errors) {
        setErrors({ supervisorName: err.fieldError('supervisorName'), supervisorContact: err.fieldError('supervisorContact') });
      } else toast('error', 'Không lưu được', err instanceof Error ? err.message : undefined);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Người hướng dẫn"
      subtitle="Người phụ trách sinh viên tại doanh nghiệp."
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            Hủy
          </Button>
          <Button variant="primary" loading={busy} onClick={save}>
            Lưu
          </Button>
        </>
      }
    >
      <div className="col gap-16">
        <Input
          label="Họ và tên"
          icon={UserRound}
          value={name}
          placeholder="Ví dụ: Nguyễn Văn An"
          onChange={(e) => {
            setName(e.target.value);
            setErrors((x) => ({ ...x, supervisorName: undefined }));
          }}
          error={errors.supervisorName}
        />
        <Input
          label="Liên hệ"
          icon={Contact}
          value={contact}
          placeholder="Email hoặc số điện thoại"
          onChange={(e) => setContact(e.target.value)}
          error={errors.supervisorContact}
        />
      </div>
    </Modal>
  );
}

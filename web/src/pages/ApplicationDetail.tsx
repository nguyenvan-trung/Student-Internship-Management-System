import { t } from '@/lib/i18n';
import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { motion } from 'motion/react';
import {
  ArrowRight,
  Building2,
  CheckCircle2,
  FileEdit,
  Flag,
  Hourglass,
  MapPin,
  MessageSquareQuote,
  PlayCircle,
  Rocket,
  Save,
  Send,
  Undo2,
  XCircle,
  type LucideIcon,
} from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type ApplicationResponse, type OpportunityResponse, type PeriodResponse } from '@/api/types';
import { useAuth, isCoordinator, isStudent } from '@/lib/auth';
import { useAsync } from '@/lib/data';
import { applicationStatus, colors, fieldIcon } from '@/lib/theme';
import { fmtDate, fmtDateTime, relative, shortId } from '@/lib/format';
import { Button, Card, CompanyMark, ErrorState, InfoRow, PageHeader, SectionTitle, Skeleton, StatusBadge, Tag, Textarea } from '@/components/ui';
import { Stepper, Timeline } from '@/components/charts';
import { useAction, useOverlay } from '@/components/overlay';

interface Data {
  a: ApplicationResponse;
  o: OpportunityResponse | null;
  period: PeriodResponse | null;
}

export default function ApplicationDetail() {
  const { id = '' } = useParams();
  const { user } = useAuth();
  const student = isStudent(user);
  const coord = isCoordinator(user);
  const nav = useNavigate();
  const { confirm, celebrate, toast } = useOverlay();
  const { busy, run } = useAction();
  const [letter, setLetter] = useState('');
  const [letterErr, setLetterErr] = useState<string>();
  const [saving, setSaving] = useState(false);

  const q = useAsync<Data>(async () => {
    const a = await api.applications.get(id);
    const [o, period] = await Promise.all([api.opportunities.get(a.opportunityId).catch(() => null), api.periods.get(a.periodId).catch(() => null)]);
    return { a, o, period };
  }, [id]);

  useEffect(() => {
    if (q.data) setLetter(q.data.a.coverLetter);
  }, [q.data]);

  const back = { label: t('Hồ sơ ứng tuyển'), onClick: () => nav('/applications') };

  if (q.error)
    return (
      <>
        <PageHeader title={t('Chi tiết hồ sơ')} back={back} />
        <div className="glass">
          <ErrorState error={q.error} onRetry={q.reload} />
        </div>
      </>
    );
  if (!q.data)
    return (
      <div className="col gap-20">
        <Skeleton h={60} w={360} />
        <Skeleton h={130} r={20} />
        <div className="grid grid-main">
          <Skeleton h={360} r={20} />
          <Skeleton h={360} r={20} />
        </div>
      </div>
    );

  const { a, o, period } = q.data;
  const meta = applicationStatus[a.status];
  const dirty = letter !== a.coverLetter;

  // Stepper
  const steps: { label: string; icon: LucideIcon }[] = [
    { label: t('Nháp'), icon: FileEdit },
    { label: t('Đã nộp'), icon: Send },
    { label: t('Đang xét'), icon: Hourglass },
    {
      label: a.status === 'Rejected' ? t('Từ chối') : a.status === 'Withdrawn' ? t('Đã rút') : a.status === 'Accepted' ? t('Được nhận') : t('Kết quả'),
      icon: a.status === 'Rejected' ? XCircle : a.status === 'Withdrawn' ? Undo2 : Flag,
    },
  ];
  const current =
    a.status === 'Draft'
      ? 0
      : a.status === 'Submitted'
        ? 1
        : a.status === 'UnderReview'
          ? 2
          : 3;
  const failed = a.status === 'Rejected' || a.status === 'Withdrawn';
  const finished = a.status === 'Accepted';

  // Timeline (newest first)
  const tl: { title: string; time?: string; text?: string; color: string; icon: LucideIcon }[] = [];
  tl.push({ title: t('Tạo hồ sơ nháp'), time: fmtDateTime(a.createdAtUtc), color: colors.textDim, icon: FileEdit });
  if (a.submittedAtUtc) tl.push({ title: t('Đã nộp hồ sơ'), time: fmtDateTime(a.submittedAtUtc), color: colors.blue, icon: Send });
  if (a.status === 'UnderReview') tl.push({ title: t('Cán bộ đang xét duyệt'), text: t('Kết quả sẽ được cập nhật tại đây.'), color: colors.amber, icon: Hourglass });
  if (a.status === 'Accepted')
    tl.push({ title: t('Được nhận thực tập'), time: fmtDateTime(a.reviewedAtUtc), text: a.reviewReason ?? undefined, color: colors.green, icon: CheckCircle2 });
  if (a.status === 'Rejected')
    tl.push({ title: t('Hồ sơ bị từ chối'), time: fmtDateTime(a.reviewedAtUtc), text: a.reviewReason ?? undefined, color: colors.red, icon: XCircle });
  if (a.status === 'Withdrawn')
    tl.push({ title: t('Sinh viên đã rút hồ sơ'), text: a.reviewReason ? t('Lý do: {reason}', { reason: a.reviewReason }) : undefined, color: colors.textMuted, icon: Undo2 });
  tl.reverse();

  const after = async (r: unknown) => {
    if (r) await q.reload();
  };

  const saveLetter = async () => {
    setSaving(true);
    try {
      await api.applications.update(a.id, letter);
      toast('success', t('Đã lưu thư giới thiệu'));
      await q.reload();
    } catch (e) {
      if (e instanceof ApiError) setLetterErr(e.fieldError('coverLetter'));
      toast('error', t('Chưa lưu được'), e instanceof Error ? e.message : undefined);
    } finally {
      setSaving(false);
    }
  };

  const submit = async () => {
    if (letter.trim().length < 20) {
      setLetterErr(t('Thư giới thiệu cần ít nhất 20 ký tự trước khi nộp.'));
      return;
    }
    const c = await confirm({ title: t('Nộp hồ sơ?'), text: t('Sau khi nộp, bạn không thể sửa thư giới thiệu nữa.'), confirmLabel: t('Nộp hồ sơ') });
    if (!c.ok) return;
    const r = await run(
      'submit',
      async () => {
        if (dirty) await api.applications.update(a.id, letter);
        return api.applications.submit(a.id);
      },
      t('Đã nộp hồ sơ!'),
    );
    if (r) celebrate();
    await after(r);
  };

  const withdraw = async () => {
    const c = await confirm({
      title: t('Rút hồ sơ này?'),
      text: t('Hồ sơ sẽ chuyển sang “Đã rút” và không thể khôi phục. Bạn có thể nộp hồ sơ mới nếu vị trí còn nhận.'),
      confirmLabel: t('Rút hồ sơ'),
      danger: true,
      reason: { label: t('Lý do (không bắt buộc)'), placeholder: t('VD: Đã nhận vị trí khác') },
    });
    if (!c.ok) return;
    await after(await run('withdraw', () => api.applications.withdraw(a.id, c.reason || undefined), t('Đã rút hồ sơ')));
  };

  const startReview = async () => after(await run('start', () => api.applications.startReview(a.id), t('Đã chuyển sang “Đang xét”')));

  const accept = async () => {
    const c = await confirm({
      title: t('Duyệt nhận sinh viên?'),
      text: o
        ? t('Hệ thống sẽ tạo đợt thực tập chờ sinh viên xác nhận và trừ 1 chỉ tiêu của “{title}”.', { title: o.title })
        : t('Hệ thống sẽ tạo đợt thực tập chờ sinh viên xác nhận.'),
      confirmLabel: t('Duyệt nhận'),
      reason: { label: t('Ghi chú cho sinh viên (không bắt buộc)'), placeholder: t('VD: Chúc mừng! Vui lòng xác nhận trong 3 ngày.') },
    });
    if (!c.ok) return;
    const r = await run('accept', () => api.applications.review(a.id, 'Accept', c.reason || undefined), t('Đã duyệt nhận hồ sơ'));
    if (r) celebrate();
    await after(r);
  };

  const reject = async () => {
    const c = await confirm({
      title: t('Từ chối hồ sơ?'),
      text: t('Sinh viên sẽ nhận được lý do bạn nhập dưới đây.'),
      confirmLabel: t('Từ chối'),
      danger: true,
      reason: { label: t('Lý do từ chối'), required: true, placeholder: t('VD: Chưa đáp ứng yêu cầu về React.') },
    });
    if (!c.ok) return;
    await after(await run('reject', () => api.applications.review(a.id, 'Reject', c.reason), t('Đã từ chối hồ sơ')));
  };

  const canWithdraw = student && ['Draft', 'Submitted', 'UnderReview'].includes(a.status);
  const FieldIcon = o ? fieldIcon(o.field) : Building2;

  return (
    <>
      <PageHeader
        back={back}
        eyebrow={t('Hồ sơ #{id}', { id: shortId(a.id) })}
        title={o?.title ?? t('Hồ sơ ứng tuyển')}
        subtitle={
          <span className="row gap-8 wrap">
            <StatusBadge meta={meta} />
            <span className="small muted">{t('Cập nhật {time}', { time: relative(a.reviewedAtUtc ?? a.submittedAtUtc ?? a.createdAtUtc) })}</span>
          </span>
        }
        actions={
          <>
            {student && a.status === 'Draft' && (
              <Button variant="primary" icon={Send} loading={busy === 'submit'} disabled={!!busy} onClick={submit}>
                {t('Nộp hồ sơ')}
              </Button>
            )}
            {canWithdraw && (
              <Button variant="danger" icon={Undo2} loading={busy === 'withdraw'} disabled={!!busy} onClick={withdraw}>
                {t('Rút hồ sơ')}
              </Button>
            )}
            {coord && a.status === 'Submitted' && (
              <Button variant="primary" icon={PlayCircle} loading={busy === 'start'} disabled={!!busy} onClick={startReview}>
                {t('Bắt đầu xét duyệt')}
              </Button>
            )}
            {coord && (a.status === 'Submitted' || a.status === 'UnderReview') && (
              <>
                <Button variant="danger" icon={XCircle} loading={busy === 'reject'} disabled={!!busy} onClick={reject}>
                  {t('Từ chối')}
                </Button>
                {a.status === 'UnderReview' && (
                  <Button variant="success" icon={CheckCircle2} loading={busy === 'accept'} disabled={!!busy} onClick={accept}>
                    {t('Duyệt nhận')}
                  </Button>
                )}
              </>
            )}
            {a.status === 'Accepted' && a.createdPlacementId && (
              <Button variant="primary" icon={Rocket} iconRight={ArrowRight} onClick={() => nav(`/placements/${a.createdPlacementId}`)}>
                {t('Xem đợt thực tập')}
              </Button>
            )}
          </>
        }
      />

      <Card className="pad-lg" style={{ marginBottom: 24 }}>
        <Stepper steps={steps} current={finished ? 4 : current} failed={failed} />
        {finished && (
          <motion.div
            initial={{ opacity: 0, y: 8 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ delay: 0.6 }}
            className="row gap-8"
            style={{ justifyContent: 'center', marginTop: 18, color: colors.green, fontWeight: 700 }}
          >
            <CheckCircle2 size={18} aria-hidden /> {t('Chúc mừng! Hồ sơ đã được nhận.')}
          </motion.div>
        )}
      </Card>

      <div className="grid grid-main">
        <div className="col gap-20">
          {a.reviewReason && (a.status === 'Accepted' || a.status === 'Rejected') && (
            <motion.div initial={{ opacity: 0, scale: 0.98 }} animate={{ opacity: 1, scale: 1 }}>
              <Card className="pad-lg" style={{ borderColor: a.status === 'Accepted' ? 'rgba(5, 150, 105, .35)' : 'rgba(225, 29, 72, .35)' }}>
                <SectionTitle title={a.status === 'Accepted' ? t('Lời nhắn từ cán bộ') : t('Lý do từ chối')} icon={MessageSquareQuote} />
                <p className="pre" style={{ fontSize: 15.5, lineHeight: 1.7 }}>
                  “{a.reviewReason}”
                </p>
              </Card>
            </motion.div>
          )}

          <Card className="pad-lg" as="section" aria-label={t('Thư giới thiệu')}>
            <SectionTitle
              title={t('Thư giới thiệu')}
              icon={FileEdit}
              action={student && a.status === 'Draft' ? <span className="small muted">{t('Bạn có thể chỉnh sửa khi hồ sơ còn là nháp')}</span> : undefined}
            />
            {student && a.status === 'Draft' ? (
              <div className="col gap-16">
                <Textarea
                  label={t('Nội dung')}
                  value={letter}
                  onChange={(e) => {
                    setLetter(e.target.value);
                    setLetterErr(undefined);
                  }}
                  maxLength={4000}
                  error={letterErr}
                  style={{ minHeight: 240 }}
                />
                <div className="row gap-8" style={{ justifyContent: 'flex-end' }}>
                  <Button variant="ghost" disabled={!dirty || saving} onClick={() => setLetter(a.coverLetter)}>
                    {t('Hoàn tác')}
                  </Button>
                  <Button icon={Save} loading={saving} disabled={!dirty} onClick={saveLetter}>
                    {t('Lưu nháp')}
                  </Button>
                </div>
              </div>
            ) : a.coverLetter ? (
              <p className="dim pre" style={{ lineHeight: 1.75 }}>
                {a.coverLetter}
              </p>
            ) : (
              <p className="muted">{t('Hồ sơ không kèm thư giới thiệu.')}</p>
            )}
          </Card>

          <Card className="pad-lg" as="section" aria-label={t('Lịch sử')}>
            <SectionTitle title={t('Lịch sử hồ sơ')} icon={Hourglass} />
            <Timeline items={tl} />
          </Card>
        </div>

        <div className="col gap-20" style={{ position: 'sticky', top: 96, alignSelf: 'start' }}>
          {o ? (
            <Card hover className="pad-lg" onClick={() => nav(`/opportunities/${o.id}`)} aria-label={t('Mở vị trí {title}', { title: o.title })}>
              <div className="tiny" style={{ marginBottom: 12 }}>
                {t('Vị trí ứng tuyển')}
              </div>
              <div className="row">
                <CompanyMark name={o.organization} size={52} />
                <div className="col grow" style={{ gap: 2 }}>
                  <strong>{o.title}</strong>
                  <span className="small dim">{o.organization}</span>
                </div>
                <ArrowRight size={18} color="var(--text-muted)" aria-hidden />
              </div>
              <div className="row gap-8 wrap mt-16">
                <Tag icon={MapPin}>{o.location}</Tag>
                <Tag icon={FieldIcon}>{o.field}</Tag>
              </div>
              <div className="row between small mt-16">
                <span className="dim">{t('Chỉ tiêu còn lại')}</span>
                <strong>
                  {o.remainingSlots}/{o.quota}
                </strong>
              </div>
            </Card>
          ) : (
            <Card className="pad">
              <p className="dim small">{t('Vị trí của hồ sơ này không còn hiển thị.')}</p>
            </Card>
          )}

          <Card className="pad">
            <InfoRow icon={FileEdit} label={t('Mã hồ sơ')}>
              <span className="mono">#{shortId(a.id)}</span>
            </InfoRow>
            {coord && (
              <InfoRow icon={Building2} label={t('Sinh viên')}>
                <span className="mono">{shortId(a.studentId)}</span>
              </InfoRow>
            )}
            <InfoRow icon={Send} label={t('Ngày nộp')}>
              {a.submittedAtUtc ? fmtDateTime(a.submittedAtUtc) : t('Chưa nộp')}
            </InfoRow>
            {period && (
              <InfoRow icon={Flag} label={t('Kỳ thực tập')}>
                {period.name}
                <div className="small muted" style={{ fontWeight: 400 }}>
                  {t('Hạn nộp {date}', { date: fmtDate(period.applicationDeadlineUtc) })}
                </div>
              </InfoRow>
            )}
          </Card>
        </div>
      </div>
    </>
  );
}

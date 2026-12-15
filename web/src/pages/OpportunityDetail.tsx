import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { motion } from 'motion/react';
import {
  ArrowRight,
  Building2,
  CalendarClock,
  CalendarRange,
  CheckCircle2,
  ClipboardList,
  Edit3,
  FileText,
  Lock,
  MapPin,
  Megaphone,
  Save,
  Send,
  Target,
  Users,
} from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type ApplicationResponse, type OpportunityResponse, type PeriodResponse } from '@/api/types';
import { useAuth, isCoordinator, isStudent } from '@/lib/auth';
import { useAsync } from '@/lib/data';
import { applicationStatus, fieldIcon, gradientCss, hashGradient, opportunityStatus, periodStatus } from '@/lib/theme';
import { countdown, fmtDate, relative, shortId } from '@/lib/format';
import {
  Button,
  Card,
  CompanyMark,
  CountUp,
  Drawer,
  EmptyState,
  ErrorState,
  InfoRow,
  PageHeader,
  ProgressRing,
  SectionTitle,
  Skeleton,
  StatusBadge,
  Tag,
  Textarea,
} from '@/components/ui';
import { useAction, useOverlay } from '@/components/overlay';
import { OpportunityFormDrawer, slotColor } from '@/components/opp';

interface Data {
  o: OpportunityResponse;
  period: PeriodResponse | null;
  apps: ApplicationResponse[];
  periods: PeriodResponse[];
}

export default function OpportunityDetail() {
  const { id = '' } = useParams();
  const { user } = useAuth();
  const student = isStudent(user);
  const coord = isCoordinator(user);
  const nav = useNavigate();
  const { confirm, celebrate } = useOverlay();
  const { busy, run } = useAction();
  const [applyOpen, setApplyOpen] = useState(false);
  const [editOpen, setEditOpen] = useState(false);

  const q = useAsync<Data>(async () => {
    const o = await api.opportunities.get(id);
    const [period, apps, periods] = await Promise.all([
      api.periods.get(o.periodId).catch(() => null),
      student || coord ? api.applications.list({ opportunityId: id, pageSize: 100 }).then((p) => p.items).catch(() => []) : Promise.resolve([]),
      coord ? api.periods.list().catch(() => []) : Promise.resolve([] as PeriodResponse[]),
    ]);
    return { o, period, apps, periods };
  }, [id]);

  if (q.error)
    return (
      <>
        <PageHeader title="Chi tiết vị trí" back={{ label: 'Vị trí thực tập', onClick: () => nav('/opportunities') }} />
        <div className="glass">
          <ErrorState error={q.error} onRetry={q.reload} />
        </div>
      </>
    );
  if (!q.data)
    return (
      <div className="col gap-20">
        <Skeleton h={220} r={28} />
        <div className="grid grid-main">
          <Skeleton h={380} r={20} />
          <Skeleton h={380} r={20} />
        </div>
      </div>
    );

  const { o, period, apps } = q.data;
  const g = hashGradient(o.organization);
  const FieldIcon = fieldIcon(o.field);
  const sc = slotColor(o);
  const active = apps.find((a) => !['Withdrawn', 'Rejected'].includes(a.status));
  const mine = active ?? apps[0];
  const deadline = period?.applicationDeadlineUtc;
  const deadlineOpen = !!deadline && new Date(deadline).getTime() > Date.now() && period?.status === 'Open';
  const canApply = student && o.status === 'Published' && o.remainingSlots > 0 && !active && deadlineOpen;

  const publish = async () => {
    const r = await run('publish', () => api.opportunities.publish(o.id), 'Đã công bố vị trí');
    if (r) q.reload();
  };
  const close = async () => {
    const c = await confirm({
      title: 'Đóng vị trí này?',
      text: 'Sinh viên sẽ không thể nộp hồ sơ mới cho vị trí. Hồ sơ đã nộp vẫn được giữ nguyên.',
      confirmLabel: 'Đóng vị trí',
      danger: true,
    });
    if (!c.ok) return;
    const r = await run('close', () => api.opportunities.close(o.id), 'Đã đóng vị trí');
    if (r) q.reload();
  };

  return (
    <>
      <button className="row gap-4 small dim" onClick={() => nav('/opportunities')} style={{ marginBottom: 14 }}>
        ← Vị trí thực tập
      </button>

      {/* Hero */}
      <motion.section
        initial={{ opacity: 0, y: 16 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.5, ease: [0.2, 0.8, 0.2, 1] }}
        className="glass"
        style={{ overflow: 'hidden', marginBottom: 24, borderRadius: 28 }}
      >
        <div style={{ position: 'relative', height: 150, background: gradientCss(g, 120), overflow: 'hidden' }}>
          <motion.div
            aria-hidden
            animate={{ x: ['-10%', '10%', '-10%'] }}
            transition={{ duration: 16, repeat: Infinity, ease: 'easeInOut' }}
            style={{
              position: 'absolute',
              inset: '-40%',
              background: 'radial-gradient(circle at 30% 40%, rgba(9, 9, 11, 0.28), transparent 35%), radial-gradient(circle at 70% 70%, rgba(0, 0, 0, 0.075), transparent 40%)',
            }}
          />
          <div
            aria-hidden
            style={{
              position: 'absolute',
              inset: 0,
              backgroundImage: 'linear-gradient(rgba(9, 9, 11, 0.064) 1px, transparent 1px), linear-gradient(90deg, rgba(9, 9, 11, 0.064) 1px, transparent 1px)',
              backgroundSize: '32px 32px',
              maskImage: 'linear-gradient(180deg, black, transparent)',
            }}
          />
          <FieldIcon size={180} aria-hidden style={{ position: 'absolute', right: 30, top: -10, opacity: 0.18, color: '#fff' }} />
          <div style={{ position: 'absolute', inset: 0, background: 'linear-gradient(180deg, transparent 30%, rgba(255, 255, 255, .9))' }} />
        </div>
        <div className="row wrap gap-20" style={{ padding: '0 28px 26px', marginTop: -46, position: 'relative', alignItems: 'flex-end' }}>
          <motion.div initial={{ scale: 0.6, rotate: -10 }} animate={{ scale: 1, rotate: 0 }} transition={{ type: 'spring', stiffness: 240, damping: 16, delay: 0.15 }}>
            <div style={{ padding: 4, borderRadius: 30, background: 'rgba(255, 255, 255, .9)' }}>
              <CompanyMark name={o.organization} size={88} />
            </div>
          </motion.div>
          <div className="col grow" style={{ gap: 6, minWidth: 260 }}>
            <div className="row gap-8 wrap">
              <StatusBadge meta={opportunityStatus[o.status]} />
              {period && <StatusBadge meta={{ ...periodStatus[period.status], label: `Kỳ: ${periodStatus[period.status].label}` }} size="sm" />}
            </div>
            <h1 className="h1">{o.title}</h1>
            <div className="row wrap gap-8">
              <Tag icon={Building2}>{o.organization}</Tag>
              <Tag icon={MapPin}>{o.location}</Tag>
              <Tag icon={FieldIcon}>{o.field}</Tag>
              {period && <Tag icon={CalendarRange}>{period.name}</Tag>}
            </div>
          </div>
        </div>
      </motion.section>

      <div className="grid grid-main">
        {/* Main column */}
        <div className="col gap-20">
          <div className="grid grid-3" style={{ gap: 16 }}>
            {[
              { label: 'Chỉ tiêu', value: o.quota, icon: Target, color: '#52525B' },
              { label: 'Đã nhận', value: o.acceptedCount, icon: Users, color: '#0891B2' },
              { label: 'Còn trống', value: o.remainingSlots, icon: CheckCircle2, color: sc },
            ].map((s, i) => (
              <motion.div key={s.label} initial={{ opacity: 0, y: 12 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.1 + i * 0.07 }}>
                <Card className="pad">
                  <div className="row between">
                    <span className="small dim" style={{ fontWeight: 600 }}>
                      {s.label}
                    </span>
                    <s.icon size={18} color={s.color} aria-hidden />
                  </div>
                  <div style={{ fontSize: 30, fontWeight: 800, color: i === 2 ? s.color : undefined }}>
                    <CountUp value={s.value} />
                  </div>
                </Card>
              </motion.div>
            ))}
          </div>

          <Card className="pad-lg" as="section" aria-label="Mô tả công việc">
            <SectionTitle title="Mô tả công việc" icon={FileText} />
            <p className="dim pre" style={{ lineHeight: 1.75 }}>
              {o.description || 'Đơn vị chưa cung cấp mô tả.'}
            </p>
          </Card>
          <Card className="pad-lg" as="section" aria-label="Yêu cầu">
            <SectionTitle title="Yêu cầu ứng viên" icon={ClipboardList} />
            {o.requirements ? (
              <ul className="col gap-8" style={{ margin: 0, padding: 0, listStyle: 'none' }}>
                {o.requirements
                  .split(/\n|;|•/)
                  .map((s) => s.replace(/^[-*\s]+/, '').trim())
                  .filter(Boolean)
                  .map((r, i) => (
                    <motion.li key={i} initial={{ opacity: 0, x: -8 }} animate={{ opacity: 1, x: 0 }} transition={{ delay: 0.2 + i * 0.05 }} className="row-start dim">
                      <CheckCircle2 size={17} color="#059669" style={{ flex: 'none', marginTop: 3 }} aria-hidden />
                      <span>{r}</span>
                    </motion.li>
                  ))}
              </ul>
            ) : (
              <p className="dim">Không có yêu cầu đặc biệt.</p>
            )}
          </Card>

          {coord && (
            <Card className="pad-lg" as="section" aria-label="Ứng viên">
              <SectionTitle title={`Hồ sơ ứng tuyển (${apps.length})`} icon={Users} />
              {apps.length === 0 ? (
                <EmptyState title="Chưa có hồ sơ nào" text="Khi sinh viên nộp hồ sơ cho vị trí này, chúng sẽ xuất hiện tại đây." />
              ) : (
                <ul className="col gap-8" style={{ margin: 0, padding: 0, listStyle: 'none' }}>
                  {apps.map((a, i) => (
                    <motion.li key={a.id} initial={{ opacity: 0, y: 6 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: i * 0.04 }}>
                      <Link
                        to={`/applications/${a.id}`}
                        className="row glass--hover"
                        style={{ padding: '12px 14px', borderRadius: 14, border: '1px solid var(--border)', background: 'var(--surface)' }}
                      >
                        <span className="mono dim">#{shortId(a.id)}</span>
                        <span className="grow small dim">Sinh viên {shortId(a.studentId)}</span>
                        <span className="small muted hide-mobile">{relative(a.submittedAtUtc ?? a.createdAtUtc)}</span>
                        <StatusBadge meta={applicationStatus[a.status]} size="sm" />
                        <ArrowRight size={16} color="var(--text-muted)" aria-hidden />
                      </Link>
                    </motion.li>
                  ))}
                </ul>
              )}
            </Card>
          )}
        </div>

        {/* Side panel */}
        <div className="col gap-20" style={{ position: 'sticky', top: 96, alignSelf: 'start' }}>
          <Card className="pad-lg">
            <div className="row gap-20">
              <ProgressRing value={o.quota ? o.acceptedCount / o.quota : 0} size={112} colors={[sc, '#18181B']} label={`Đã nhận ${o.acceptedCount} trên ${o.quota}`}>
                <div>
                  <div style={{ fontSize: 24, fontWeight: 800 }}>{o.remainingSlots}</div>
                  <div className="small muted">chỗ trống</div>
                </div>
              </ProgressRing>
              <div className="col gap-4">
                <strong>{o.remainingSlots > 0 ? 'Còn nhận hồ sơ' : 'Đã đủ chỉ tiêu'}</strong>
                <span className="small dim">
                  {o.acceptedCount}/{o.quota} sinh viên đã được nhận.
                </span>
              </div>
            </div>
            {deadline && <DeadlineBox deadline={deadline} open={deadlineOpen} />}

            <div className="col gap-8 mt-16">
              {student &&
                (mine && active ? (
                  <div className="col gap-8">
                    <div className="banner banner--info row between">
                      <span>Bạn đã có hồ sơ cho vị trí này.</span>
                      <StatusBadge meta={applicationStatus[mine.status]} size="sm" />
                    </div>
                    <Button variant="primary" block iconRight={ArrowRight} onClick={() => nav(`/applications/${mine.id}`)}>
                      Xem hồ sơ của tôi
                    </Button>
                  </div>
                ) : canApply ? (
                  <Button variant="primary" size="lg" block icon={Send} onClick={() => setApplyOpen(true)}>
                    Ứng tuyển ngay
                  </Button>
                ) : (
                  <div className="banner banner--warn" style={{ marginBottom: 0 }}>
                    {o.status !== 'Published'
                      ? 'Vị trí không còn nhận hồ sơ.'
                      : o.remainingSlots <= 0
                        ? 'Vị trí đã đủ chỉ tiêu.'
                        : 'Đã hết hạn nộp hồ sơ của kỳ này.'}
                  </div>
                ))}
              {coord && (
                <>
                  <Button block icon={Edit3} onClick={() => setEditOpen(true)} disabled={o.status === 'Closed'}>
                    Chỉnh sửa
                  </Button>
                  {o.status === 'Draft' && (
                    <Button block variant="primary" icon={Megaphone} loading={busy === 'publish'} onClick={publish}>
                      Công bố
                    </Button>
                  )}
                  {o.status === 'Published' && (
                    <Button block variant="danger" icon={Lock} loading={busy === 'close'} onClick={close}>
                      Đóng vị trí
                    </Button>
                  )}
                </>
              )}
            </div>
          </Card>

          <Card className="pad">
            <InfoRow icon={Building2} label="Đơn vị">
              {o.organization}
            </InfoRow>
            <InfoRow icon={MapPin} label="Địa điểm">
              {o.location}
            </InfoRow>
            {period && (
              <>
                <InfoRow icon={CalendarRange} label="Thời gian thực tập">
                  {fmtDate(period.startDateUtc)} – {fmtDate(period.endDateUtc)}
                </InfoRow>
                <InfoRow icon={ClipboardList} label="Giới hạn hồ sơ / sinh viên">
                  {period.maxApplicationsPerStudent} hồ sơ
                </InfoRow>
              </>
            )}
            <InfoRow icon={CalendarClock} label="Đăng lúc">
              {fmtDate(o.createdAtUtc)}
            </InfoRow>
          </Card>
        </div>
      </div>

      {student && (
        <ApplyDrawer
          open={applyOpen}
          onClose={() => setApplyOpen(false)}
          o={o}
          onDone={(a, submitted) => {
            if (submitted) celebrate();
            nav(`/applications/${a.id}`);
          }}
        />
      )}
      {coord && (
        <OpportunityFormDrawer open={editOpen} onClose={() => setEditOpen(false)} editing={o} periods={q.data.periods} onSaved={() => q.reload()} />
      )}
    </>
  );
}

function DeadlineBox({ deadline, open }: { deadline: string; open: boolean }) {
  const [, tick] = useState(0);
  useEffect(() => {
    if (!open) return;
    const t = setInterval(() => tick((x) => x + 1), 1000);
    return () => clearInterval(t);
  }, [open]);
  const c = countdown(deadline);
  return (
    <div className="mt-16" style={{ padding: 14, borderRadius: 16, background: 'rgba(217, 119, 6, .08)', border: '1px solid rgba(217, 119, 6, .25)' }}>
      <div className="row between small">
        <span className="row gap-8" style={{ color: '#B45309', fontWeight: 600 }}>
          <CalendarClock size={15} aria-hidden /> Hạn nộp hồ sơ
        </span>
        <span className="dim">{fmtDate(deadline)}</span>
      </div>
      {open ? (
        <div className="row mt-8" style={{ gap: 8 }} aria-label={`Còn ${c.days} ngày ${c.hours} giờ ${c.minutes} phút`}>
          {[
            [c.days, 'ngày'],
            [c.hours, 'giờ'],
            [c.minutes, 'phút'],
            [c.seconds, 'giây'],
          ].map(([v, l]) => (
            <div key={l as string} className="col" style={{ flex: 1, alignItems: 'center', gap: 0, padding: '8px 0', borderRadius: 12, background: 'rgba(0, 0, 0, 0.075)' }}>
              <motion.strong key={v as number} initial={{ y: -8, opacity: 0 }} animate={{ y: 0, opacity: 1 }} style={{ fontSize: 20, fontVariantNumeric: 'tabular-nums' }}>
                {String(v).padStart(2, '0')}
              </motion.strong>
              <span className="small muted">{l}</span>
            </div>
          ))}
        </div>
      ) : (
        <p className="small dim mt-8">Đã hết hạn nộp hồ sơ.</p>
      )}
    </div>
  );
}

function ApplyDrawer({
  open,
  onClose,
  o,
  onDone,
}: {
  open: boolean;
  onClose: () => void;
  o: OpportunityResponse;
  onDone: (a: ApplicationResponse, submitted: boolean) => void;
}) {
  const { toast, confirm } = useOverlay();
  const [letter, setLetter] = useState('');
  const [err, setErr] = useState<string>();
  const [busy, setBusy] = useState<'draft' | 'submit' | null>(null);

  useEffect(() => {
    if (open) setErr(undefined);
  }, [open]);

  const go = async (submit: boolean) => {
    if (submit) {
      if (letter.trim().length < 20) {
        setErr('Thư giới thiệu cần ít nhất 20 ký tự trước khi nộp.');
        return;
      }
      const c = await confirm({
        title: 'Nộp hồ sơ?',
        text: `Sau khi nộp, bạn không thể sửa thư giới thiệu cho vị trí “${o.title}”.`,
        confirmLabel: 'Nộp hồ sơ',
      });
      if (!c.ok) return;
    }
    setBusy(submit ? 'submit' : 'draft');
    let created: ApplicationResponse | null = null;
    try {
      created = await api.applications.create(o.id, letter);
      if (submit) {
        const a = await api.applications.submit(created.id);
        toast('success', 'Đã nộp hồ sơ!', 'Cán bộ điều phối sẽ sớm xét duyệt hồ sơ của bạn.');
        onDone(a, true);
      } else {
        toast('success', 'Đã lưu nháp', 'Bạn có thể chỉnh sửa và nộp sau.');
        onDone(created, false);
      }
      onClose();
    } catch (e) {
      if (e instanceof ApiError) setErr(e.fieldError('coverLetter'));
      if (created) {
        toast('error', 'Đã lưu nháp nhưng chưa nộp được', e instanceof Error ? e.message : undefined);
        onDone(created, false);
        onClose();
      } else toast('error', 'Không tạo được hồ sơ', e instanceof Error ? e.message : undefined);
    } finally {
      setBusy(null);
    }
  };

  return (
    <Drawer
      open={open}
      onClose={onClose}
      title="Ứng tuyển vị trí"
      subtitle={`${o.title} · ${o.organization}`}
      footer={
        <>
          <Button icon={Save} loading={busy === 'draft'} disabled={!!busy} onClick={() => go(false)}>
            Lưu nháp
          </Button>
          <Button variant="primary" icon={Send} loading={busy === 'submit'} disabled={!!busy} onClick={() => go(true)}>
            Nộp hồ sơ
          </Button>
        </>
      }
    >
      <div className="col gap-16">
        <div className="row glass" style={{ padding: 14, borderRadius: 16 }}>
          <CompanyMark name={o.organization} size={44} />
          <div className="col" style={{ gap: 0 }}>
            <strong>{o.title}</strong>
            <span className="small dim">
              {o.organization} · {o.location}
            </span>
          </div>
        </div>
        <Textarea
          label="Thư giới thiệu"
          placeholder="Giới thiệu ngắn về bản thân, kinh nghiệm liên quan và lý do bạn phù hợp với vị trí này…"
          value={letter}
          onChange={(e) => {
            setLetter(e.target.value);
            setErr(undefined);
          }}
          maxLength={4000}
          error={err}
          hint="Mẹo: nêu 1–2 dự án cụ thể và kỹ năng khớp với yêu cầu."
          style={{ minHeight: 260 }}
        />
        <div className="banner banner--info">Lưu nháp để chỉnh sửa sau. Hồ sơ đã nộp sẽ được chuyển cho cán bộ điều phối xét duyệt.</div>
      </div>
    </Drawer>
  );
}

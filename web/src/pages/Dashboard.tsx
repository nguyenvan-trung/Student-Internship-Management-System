import { useEffect, useState, type ReactNode } from 'react';
import { Link, useNavigate } from 'react-router';
import { motion } from 'motion/react';
import {
  ArrowRight,
  Briefcase,
  CalendarClock,
  CheckCircle2,
  ClipboardCheck,
  Clock,
  FilePlus2,
  FileText,
  Flame,
  Hourglass,
  NotebookPen,
  Rocket,
  ScrollText,
  ShieldCheck,
  Sparkles,
  Target,
  Trophy,
  UserCheck,
  UserX,
  Users,
  type LucideIcon,
} from 'lucide-react';
import { api } from '@/api/endpoints';
import type {
  ApplicationResponse,
  AuditLogResponse,
  OpportunityResponse,
  PeriodResponse,
  PlacementResponse,
  ProgressEntryResponse,
  UserResponse,
} from '@/api/types';
import { useAuth } from '@/lib/auth';
import { loadOpportunityMap, periodProgress, useAsync } from '@/lib/data';
import { countdown, fmtDate, firstName, greeting, relative, shortId, todayDateOnly } from '@/lib/format';
import { applicationStatus, colors, fieldIcon, placementStatus, roleMeta, tint } from '@/lib/theme';
import { auditMeta, entityLabel } from '@/lib/audit';
import { Avatar, Bar, Button, Card, CompanyMark, ErrorState, IconTile, ProgressRing, SectionTitle, Skeleton, StatCard, StatusBadge, Tag, stagger } from '@/components/ui';
import { BarList, Donut, Timeline } from '@/components/charts';
import { t } from '@/lib/i18n';

export default function Dashboard() {
  const { user } = useAuth();
  if (!user) return null;
  if (user.role === 'Student') return <StudentHome />;
  if (user.role === 'InternshipCoordinator') return <CoordinatorHome />;
  return <AdminHome />;
}

/* ================================================================ shared */

function Hello({ subtitle, right }: { subtitle: ReactNode; right?: ReactNode }) {
  const { user } = useAuth();
  if (!user) return null;
  const name = user.role === 'Student' ? firstName(user.fullName) : user.fullName.replace(/\s*\(.*\)/, '');
  const rm = roleMeta[user.role];
  return (
    <div className="row wrap between gap-16" style={{ marginBottom: 28, alignItems: 'flex-end' }}>
      <div className="col gap-8">
        <motion.div initial={{ opacity: 0, y: 8 }} animate={{ opacity: 1, y: 0 }} className="row gap-8 small" style={{ color: rm.color, fontWeight: 600 }}>
          <rm.icon size={15} aria-hidden /> {rm.label}
        </motion.div>
        <motion.h1 className="h1" initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.05 }}>
          {greeting()}, <span className="grad-text">{name}</span>
          <motion.span
            style={{ display: 'inline-block', marginLeft: 10, transformOrigin: '70% 70%' }}
            animate={{ rotate: [0, 18, -8, 18, 0] }}
            transition={{ duration: 1.6, delay: 0.6 }}
            aria-hidden
          >
            👋
          </motion.span>
        </motion.h1>
        <motion.p className="dim" initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ delay: 0.15 }}>
          {subtitle}
        </motion.p>
      </div>
      {right}
    </div>
  );
}

function Countdown({ to, label }: { to: string; label: string }) {
  const [, tick] = useState(0);
  useEffect(() => {
    const iv = setInterval(() => tick((x) => x + 1), 1000);
    return () => clearInterval(iv);
  }, []);
  const c = countdown(to);
  const units: [number, string][] = [
    [c.days, t('ngày')],
    [c.hours, t('giờ')],
    [c.minutes, t('phút')],
    [c.seconds, t('giây')],
  ];
  return (
    <div className="col gap-8" role="timer" aria-label={t('{label}: còn {days} ngày {hours} giờ', { label, days: c.days, hours: c.hours })}>
      <span className="tiny">{label}</span>
      <div className="row gap-8">
        {units.map(([v, u]) => (
          <div key={u} className="col" style={{ alignItems: 'center', gap: 4 }}>
            <div
              style={{
                minWidth: 54,
                height: 56,
                borderRadius: 14,
                display: 'grid',
                placeItems: 'center',
                fontSize: 26,
                fontWeight: 800,
                fontVariantNumeric: 'tabular-nums',
                background: 'linear-gradient(180deg, rgba(9, 9, 11, 0.08), rgba(9, 9, 11, 0.024))',
                border: '1px solid var(--border-2)',
                overflow: 'hidden',
                position: 'relative',
              }}
            >
              <motion.span key={v} initial={{ y: -24, opacity: 0 }} animate={{ y: 0, opacity: 1 }} transition={{ type: 'spring', stiffness: 400, damping: 26 }}>
                {String(v).padStart(2, '0')}
              </motion.span>
              <span aria-hidden style={{ position: 'absolute', left: 0, right: 0, top: '50%', height: 1, background: 'rgba(0, 0, 0, 0.105)' }} />
            </div>
            <span className="small muted">{u}</span>
          </div>
        ))}
      </div>
    </div>
  );
}

interface Todo {
  icon: LucideIcon;
  color: string;
  title: string;
  text: string;
  to: string;
  cta: string;
}

function TodoList({ todos, empty }: { todos: Todo[]; empty: string }) {
  if (!todos.length)
    return (
      <div className="row gap-16" style={{ padding: '8px 4px' }}>
        <IconTile icon={CheckCircle2} color={colors.green} size={44} />
        <div>
          <strong>{t('Mọi thứ đều ổn!')}</strong>
          <p className="small dim">{empty}</p>
        </div>
      </div>
    );
  return (
    <motion.ul variants={stagger.container} initial="hidden" animate="show" className="col gap-8" style={{ listStyle: 'none', margin: 0, padding: 0 }}>
      {todos.map((td) => (
        <motion.li key={td.title + td.to} variants={stagger.item}>
          <Link to={td.to} className="todo">
            <IconTile icon={td.icon} color={td.color} size={42} />
            <div className="col grow" style={{ gap: 2 }}>
              <strong style={{ fontSize: 14 }}>{td.title}</strong>
              <span className="small dim">{td.text}</span>
            </div>
            <span className="row gap-4 small" style={{ color: td.color, fontWeight: 700 }}>
              {td.cta} <ArrowRight size={15} aria-hidden />
            </span>
          </Link>
        </motion.li>
      ))}
    </motion.ul>
  );
}

function DashSkeleton() {
  return (
    <div className="col gap-20" aria-busy="true" aria-label={t('Đang tải')}>
      <Skeleton h={60} w={420} />
      <div className="grid grid-4">
        {[0, 1, 2, 3].map((i) => (
          <Skeleton key={i} h={130} r={20} />
        ))}
      </div>
      <div className="grid grid-main">
        <Skeleton h={340} r={20} />
        <Skeleton h={340} r={20} />
      </div>
    </div>
  );
}

/* ================================================================ Student */

interface StudentData {
  periods: PeriodResponse[];
  apps: ApplicationResponse[];
  placements: PlacementResponse[];
  entries: ProgressEntryResponse[];
  opps: Record<string, OpportunityResponse>;
}

function StudentHome() {
  const nav = useNavigate();
  const q = useAsync<StudentData>(async () => {
    const [periods, apps, placements] = await Promise.all([
      api.periods.list(),
      api.applications.list({ pageSize: 100 }),
      api.placements.list({ pageSize: 50 }),
    ]);
    const active = placements.items.find((p) => p.status === 'InProgress' || p.status === 'AwaitingEvaluation');
    const entries = active ? await api.progress.list(active.id).catch(() => []) : [];
    const opps = await loadOpportunityMap([...apps.items.map((a) => a.opportunityId), ...placements.items.map((p) => p.opportunityId)]);
    return { periods, apps: apps.items, placements: placements.items, entries, opps };
  });

  if (q.error) return <ErrorState error={q.error} onRetry={q.reload} />;
  if (!q.data) return <DashSkeleton />;
  const { periods, apps, placements, entries, opps } = q.data;

  const open = periods.find((p) => p.status === 'Open');
  const deadlineSoon = open && new Date(open.applicationDeadlineUtc).getTime() > Date.now() ? open : undefined;
  const active = placements.find((p) => p.status === 'InProgress' || p.status === 'AwaitingEvaluation') ?? placements.find((p) => p.status === 'PendingConfirmation');
  const activeOpp = active ? opps[active.opportunityId] : undefined;
  const activePeriod = active ? periods.find((p) => p.id === active.periodId) : undefined;
  const hours = entries.reduce((s, e) => s + e.hoursSpent, 0);
  const count = (s: ApplicationResponse['status'][]) => apps.filter((a) => s.includes(a.status)).length;
  const appliedIds = new Set(apps.map((a) => a.opportunityId));
  const suggestions = Object.values(opps)
    .filter((o) => o.status === 'Published' && o.remainingSlots > 0 && !appliedIds.has(o.id) && (!open || o.periodId === open.id))
    .slice(0, 3);

  const todos: Todo[] = [];
  placements
    .filter((p) => p.status === 'PendingConfirmation')
    .forEach((p) =>
      todos.push({
        icon: Rocket,
        color: colors.amber,
        title: t('Xác nhận tham gia thực tập'),
        text: t('{org} đang chờ bạn xác nhận.', { org: opps[p.opportunityId]?.organization ?? t('Doanh nghiệp') }),
        to: `/placements/${p.id}`,
        cta: t('Xác nhận'),
      }),
    );
  if (active?.status === 'InProgress' && !entries.some((e) => e.entryDate === todayDateOnly()))
    todos.push({ icon: NotebookPen, color: colors.cyan, title: t('Ghi nhật ký hôm nay'), text: t('Bạn chưa ghi lại công việc của ngày hôm nay.'), to: `/placements/${active.id}`, cta: t('Ghi ngay') });
  apps
    .filter((a) => a.status === 'Draft')
    .forEach((a) =>
      todos.push({
        icon: FilePlus2,
        color: colors.primary,
        title: t('Hoàn tất hồ sơ nháp'),
        text: t('{title} chưa được nộp.', { title: opps[a.opportunityId]?.title ?? t('Hồ sơ') }),
        to: `/applications/${a.id}`,
        cta: t('Nộp hồ sơ'),
      }),
    );
  placements
    .filter((p) => p.status === 'Completed')
    .slice(0, 1)
    .forEach((p) => todos.push({ icon: Trophy, color: colors.green, title: t('Đã có kết quả đánh giá'), text: t('Xem điểm tổng kết và nhận xét của cán bộ.'), to: `/placements/${p.id}`, cta: t('Xem') }));

  return (
    <>
      <Hello
        subtitle={active ? t('Bạn đang thực tập tại {org}. Cố lên nhé!', { org: activeOpp?.organization ?? '—' }) : t('Hãy bắt đầu bằng việc tìm một vị trí thực tập phù hợp.')}
        right={deadlineSoon ? <Countdown to={deadlineSoon.applicationDeadlineUtc} label={t('Hạn nộp hồ sơ · {name}', { name: deadlineSoon.name })} /> : undefined}
      />

      <div className="grid grid-4" style={{ marginBottom: 20 }}>
        <StatCard icon={FileText} color={colors.blue} label={t('Hồ sơ đã gửi')} value={count(['Submitted', 'UnderReview', 'Accepted', 'Rejected'])} sub={t('{n} bản nháp', { n: count(['Draft']) })} onClick={() => nav('/applications')} />
        <StatCard icon={Hourglass} color={colors.amber} label={t('Đang chờ xét')} value={count(['Submitted', 'UnderReview'])} sub={t('Nhà trường sẽ phản hồi sớm')} delay={0.05} onClick={() => nav('/applications?status=UnderReview')} />
        <StatCard icon={CheckCircle2} color={colors.green} label={t('Được nhận')} value={count(['Accepted'])} sub={t('Chúc mừng bạn!')} delay={0.1} onClick={() => nav('/applications?status=Accepted')} />
        <StatCard icon={Clock} color={colors.cyan} label={t('Giờ thực tập')} value={hours} decimals={hours % 1 ? 1 : 0} sub={t('{n} ngày đã ghi', { n: entries.length })} delay={0.15} onClick={active ? () => nav(`/placements/${active.id}`) : undefined} />
      </div>

      <div className="grid grid-main">
        <div className="col gap-20">
          {active && activeOpp ? (
            <Card hover onClick={() => nav(`/placements/${active.id}`)} className="pad-lg" style={{ overflow: 'hidden' }}>
              <div aria-hidden style={{ position: 'absolute', inset: 0, background: `radial-gradient(600px 200px at 0% 0%, ${tint(placementStatus[active.status].color, 0.18)}, transparent)` }} />
              <div className="row wrap gap-24" style={{ position: 'relative' }}>
                <ProgressRing value={periodProgress(activePeriod)} size={128} label={t('Tiến độ kỳ thực tập')}>
                  <div>
                    <div style={{ fontSize: 26, fontWeight: 800 }}>{Math.round(periodProgress(activePeriod) * 100)}%</div>
                    <div className="small muted">{t('thời gian')}</div>
                  </div>
                </ProgressRing>
                <div className="col grow" style={{ minWidth: 240 }}>
                  <div className="row gap-8 wrap">
                    <StatusBadge meta={placementStatus[active.status]} />
                    <span className="small muted">{activePeriod?.name}</span>
                  </div>
                  <h2 className="h2">{activeOpp.title}</h2>
                  <div className="row gap-8 wrap">
                    <Tag icon={Briefcase}>{activeOpp.organization}</Tag>
                    <Tag icon={Target}>{activeOpp.location}</Tag>
                    {active.supervisorName && <Tag icon={UserCheck}>{active.supervisorName}</Tag>}
                  </div>
                  <div className="row gap-16 small dim">
                    <span>
                      {fmtDate(activePeriod?.startDateUtc)} → {fmtDate(activePeriod?.endDateUtc)}
                    </span>
                  </div>
                </div>
                <Button variant="primary" iconRight={ArrowRight}>
                  {t('Mở nhật ký')}
                </Button>
              </div>
            </Card>
          ) : (
            <Card className="pad-lg" style={{ overflow: 'hidden' }}>
              <div aria-hidden style={{ position: 'absolute', right: -40, top: -40, width: 240, height: 240, borderRadius: '50%', background: 'var(--grad)', opacity: 0.25, filter: 'blur(50px)' }} />
              <div className="row wrap gap-24" style={{ position: 'relative' }}>
                <IconTile icon={Sparkles} color={colors.pink} size={64} />
                <div className="col grow" style={{ minWidth: 220, gap: 4 }}>
                  <h2 className="h2">{t('Tìm vị trí thực tập mơ ước')}</h2>
                  <p className="dim">{open ? t('{name} đang mở, còn tối đa {n} hồ sơ mỗi sinh viên.', { name: open.name, n: open.maxApplicationsPerStudent }) : t('Hiện chưa có kỳ thực tập nào đang mở.')}</p>
                </div>
                <Button variant="primary" iconRight={ArrowRight} onClick={() => nav('/opportunities')}>
                  {t('Khám phá ngay')}
                </Button>
              </div>
            </Card>
          )}

          <Card className="pad">
            <SectionTitle title={t('Hồ sơ gần đây')} icon={FileText} action={<Link to="/applications" className="small dim">{t('Xem tất cả →')}</Link>} />
            {apps.length === 0 ? (
              <p className="dim small">{t('Bạn chưa có hồ sơ nào.')}</p>
            ) : (
              <motion.ul variants={stagger.container} initial="hidden" animate="show" className="col gap-4" style={{ listStyle: 'none', margin: 0, padding: 0 }}>
                {[...apps]
                  .sort((a, b) => b.createdAtUtc.localeCompare(a.createdAtUtc))
                  .slice(0, 5)
                  .map((a) => {
                    const o = opps[a.opportunityId];
                    return (
                      <motion.li key={a.id} variants={stagger.item}>
                        <Link to={`/applications/${a.id}`} className="todo">
                          <CompanyMark name={o?.organization ?? '?'} size={42} icon={o ? fieldIcon(o.field) : undefined} />
                          <div className="col grow" style={{ gap: 0 }}>
                            <strong style={{ fontSize: 14 }}>{o?.title ?? t('Vị trí thực tập')}</strong>
                            <span className="small muted">
                              {o?.organization} · {relative(a.submittedAtUtc ?? a.createdAtUtc)}
                            </span>
                          </div>
                          <StatusBadge meta={applicationStatus[a.status]} size="sm" />
                        </Link>
                      </motion.li>
                    );
                  })}
              </motion.ul>
            )}
          </Card>
        </div>

        <div className="col gap-20">
          <Card className="pad">
            <SectionTitle title={t('Việc cần làm')} icon={Flame} />
            <TodoList todos={todos} empty={t('Không có việc nào cần xử lý ngay.')} />
          </Card>
          <Card className="pad">
            <SectionTitle title={t('Gợi ý cho bạn')} icon={Sparkles} action={<Link to="/opportunities" className="small dim">{t('Thêm →')}</Link>} />
            {suggestions.length === 0 ? (
              <p className="small dim">{t('Chưa có gợi ý mới.')}</p>
            ) : (
              <div className="col gap-8">
                {suggestions.map((o, i) => (
                  <motion.div key={o.id} initial={{ opacity: 0, x: 12 }} animate={{ opacity: 1, x: 0 }} transition={{ delay: 0.2 + i * 0.08 }}>
                    <Link to={`/opportunities/${o.id}`} className="todo">
                      <CompanyMark name={o.organization} size={40} icon={fieldIcon(o.field)} />
                      <div className="col grow" style={{ gap: 0 }}>
                        <strong style={{ fontSize: 13.5 }}>{o.title}</strong>
                        <span className="small muted">
                          {t('{org} · còn {left}/{quota} chỗ', { org: o.organization, left: o.remainingSlots, quota: o.quota })}
                        </span>
                      </div>
                    </Link>
                  </motion.div>
                ))}
              </div>
            )}
          </Card>
        </div>
      </div>
    </>
  );
}

/* ================================================================ Coordinator */

interface CoordData {
  periods: PeriodResponse[];
  apps: ApplicationResponse[];
  placements: PlacementResponse[];
  opps: Record<string, OpportunityResponse>;
  audit: AuditLogResponse[];
}

function CoordinatorHome() {
  const nav = useNavigate();
  const q = useAsync<CoordData>(async () => {
    const [periods, apps, placements, audit] = await Promise.all([
      api.periods.list(),
      api.applications.list({ pageSize: 200 }),
      api.placements.list({ pageSize: 200 }),
      api.audit.search({ pageSize: 6 }).catch(() => ({ items: [] as AuditLogResponse[] })),
    ]);
    const opps = await loadOpportunityMap(apps.items.map((a) => a.opportunityId));
    return { periods, apps: apps.items, placements: placements.items, opps, audit: audit.items };
  });

  if (q.error) return <ErrorState error={q.error} onRetry={q.reload} />;
  if (!q.data) return <DashSkeleton />;
  const { periods, apps, placements, opps, audit } = q.data;
  const open = periods.find((p) => p.status === 'Open');
  const queue = apps.filter((a) => a.status === 'Submitted' || a.status === 'UnderReview').sort((a, b) => (a.submittedAtUtc ?? '').localeCompare(b.submittedAtUtc ?? ''));
  const pc = (s: PlacementResponse['status']) => placements.filter((p) => p.status === s).length;
  const published = Object.values(opps).filter((o) => o.status === 'Published');
  const appsByStatus = (['Submitted', 'UnderReview', 'Accepted', 'Rejected', 'Withdrawn', 'Draft'] as const).map((s) => ({
    label: applicationStatus[s].label,
    value: apps.filter((a) => a.status === s).length,
    color: applicationStatus[s].color,
    icon: applicationStatus[s].icon,
  }));

  return (
    <>
      <Hello
        subtitle={queue.length ? t('Có {n} hồ sơ đang chờ bạn xét duyệt.', { n: queue.length }) : t('Không có hồ sơ nào đang chờ — tuyệt vời!')}
        right={
          open ? (
            <Countdown to={open.applicationDeadlineUtc} label={t('Hạn nộp · {name}', { name: open.name })} />
          ) : (
            <Button variant="primary" icon={CalendarClock} onClick={() => nav('/periods?new=1')}>
              {t('Tạo kỳ thực tập')}
            </Button>
          )
        }
      />

      <div className="grid grid-4" style={{ marginBottom: 20 }}>
        <StatCard icon={Hourglass} color={colors.amber} label={t('Hồ sơ chờ xét')} value={queue.length} sub={t('{n} hồ sơ mới', { n: apps.filter((a) => a.status === 'Submitted').length })} onClick={() => nav('/applications?status=Submitted')} />
        <StatCard icon={Rocket} color={colors.cyan} label={t('Đang thực tập')} value={pc('InProgress')} sub={t('{n} chờ xác nhận', { n: pc('PendingConfirmation') })} delay={0.05} onClick={() => nav('/placements')} />
        <StatCard icon={ClipboardCheck} color={colors.pink} label={t('Chờ đánh giá')} value={pc('AwaitingEvaluation')} sub={t('{n} đã hoàn tất', { n: pc('Completed') })} delay={0.1} onClick={() => nav('/placements')} />
        <StatCard icon={Briefcase} color={colors.green} label={t('Vị trí đang tuyển')} value={published.length} sub={t('{n} chỗ còn trống', { n: published.reduce((s, o) => s + o.remainingSlots, 0) })} delay={0.15} onClick={() => nav('/opportunities')} />
      </div>

      <div className="grid grid-main">
        <div className="col gap-20">
          <Card className="pad">
            <SectionTitle title={t('Hàng đợi xét duyệt')} icon={Hourglass} action={<Link to="/applications?status=Submitted" className="small dim">{t('Mở danh sách →')}</Link>} />
            {queue.length === 0 ? (
              <TodoList todos={[]} empty={t('Không có hồ sơ nào chờ xét duyệt.')} />
            ) : (
              <motion.ul variants={stagger.container} initial="hidden" animate="show" className="col gap-4" style={{ listStyle: 'none', margin: 0, padding: 0 }}>
                {queue.slice(0, 6).map((a) => {
                  const o = opps[a.opportunityId];
                  return (
                    <motion.li key={a.id} variants={stagger.item}>
                      <Link to={`/applications/${a.id}`} className="todo">
                        <Avatar name={`SV ${shortId(a.studentId)}`} size={40} />
                        <div className="col grow" style={{ gap: 0 }}>
                          <strong style={{ fontSize: 14 }}>
                            {t('Sinh viên #{id} · {title}', { id: shortId(a.studentId), title: o?.title ?? '—' })}
                          </strong>
                          <span className="small muted">
                            {t('{org} · nộp {time}', { org: o?.organization, time: relative(a.submittedAtUtc) })}
                          </span>
                        </div>
                        <StatusBadge meta={applicationStatus[a.status]} size="sm" />
                      </Link>
                    </motion.li>
                  );
                })}
              </motion.ul>
            )}
          </Card>

          <div className="grid grid-2">
            <Card className="pad">
              <SectionTitle title={t('Đợt thực tập theo trạng thái')} icon={Rocket} />
              <Donut
                label={t('Số đợt thực tập theo trạng thái')}
                size={160}
                data={(Object.keys(placementStatus) as PlacementResponse['status'][]).map((s) => ({ label: placementStatus[s].label, value: pc(s), color: placementStatus[s].color }))}
                center={
                  <div>
                    <div style={{ fontSize: 28, fontWeight: 800 }}>{placements.length}</div>
                    <div className="small muted">{t('đợt')}</div>
                  </div>
                }
              />
            </Card>
            <Card className="pad">
              <SectionTitle title={t('Hồ sơ theo trạng thái')} icon={FileText} />
              <BarList data={appsByStatus} label={t('Số hồ sơ theo trạng thái')} />
            </Card>
          </div>
        </div>

        <div className="col gap-20">
          {open && (
            <Card className="pad">
              <SectionTitle title={t('Kỳ đang mở')} icon={CalendarClock} action={<Link to="/periods" className="small dim">{t('Quản lý →')}</Link>} />
              <strong>{open.name}</strong>
              <p className="small dim mt-4">
                {fmtDate(open.startDateUtc)} → {fmtDate(open.endDateUtc)}
              </p>
              <div className="mt-16">
                <div className="row between small">
                  <span className="dim">{t('Tiến độ thời gian')}</span>
                  <strong>{Math.round(periodProgress(open) * 100)}%</strong>
                </div>
                <div className="mt-8">
                  <Bar value={periodProgress(open)} />
                </div>
              </div>
            </Card>
          )}
          <Card className="pad">
            <SectionTitle title={t('Hoạt động gần đây')} icon={ScrollText} action={<Link to="/audit" className="small dim">{t('Tất cả →')}</Link>} />
            <AuditFeed items={audit} />
          </Card>
        </div>
      </div>
    </>
  );
}

/* ================================================================ Admin */

interface AdminData {
  users: UserResponse[];
  audit: AuditLogResponse[];
  periods: PeriodResponse[];
  oppCount: number;
}

function AdminHome() {
  const nav = useNavigate();
  const q = useAsync<AdminData>(async () => {
    const [users, audit, periods, opps] = await Promise.all([
      api.users.list({ pageSize: 200 }),
      api.audit.search({ pageSize: 8 }),
      api.periods.list(),
      api.opportunities.search({ pageSize: 1 }),
    ]);
    return { users: users.items, audit: audit.items, periods, oppCount: opps.totalCount };
  });
  if (q.error) return <ErrorState error={q.error} onRetry={q.reload} />;
  if (!q.data) return <DashSkeleton />;
  const { users, audit, periods, oppCount } = q.data;
  const active = users.filter((u) => u.isActive).length;
  const roles = (['Student', 'InternshipCoordinator', 'SystemAdministrator', 'CompanySupervisor'] as const).map((r) => ({
    label: roleMeta[r].label,
    value: users.filter((u) => u.role === r).length,
    color: roleMeta[r].color,
  }));

  return (
    <>
      <Hello subtitle={t('Toàn cảnh hệ thống: tài khoản, kỳ thực tập và nhật ký kiểm toán.')} />
      <div className="grid grid-4" style={{ marginBottom: 20 }}>
        <StatCard icon={Users} color={colors.primary} label={t('Tổng tài khoản')} value={users.length} sub={t('Trên toàn hệ thống')} onClick={() => nav('/users')} />
        <StatCard icon={UserCheck} color={colors.green} label={t('Đang hoạt động')} value={active} sub={t('{pct}% tổng số', { pct: Math.round((active / Math.max(1, users.length)) * 100) })} delay={0.05} onClick={() => nav('/users')} />
        <StatCard icon={UserX} color={colors.red} label={t('Đã khóa')} value={users.length - active} sub={t('Cần xem xét định kỳ')} delay={0.1} onClick={() => nav('/users')} />
        <StatCard icon={Briefcase} color={colors.cyan} label={t('Vị trí thực tập')} value={oppCount} sub={t('{n} kỳ thực tập', { n: periods.length })} delay={0.15} onClick={() => nav('/opportunities')} />
      </div>
      <div className="grid grid-main">
        <div className="col gap-20">
          <Card className="pad">
            <SectionTitle title={t('Tài khoản theo vai trò')} icon={ShieldCheck} />
            <Donut
              label={t('Số tài khoản theo vai trò')}
              data={roles}
              center={
                <div>
                  <div style={{ fontSize: 30, fontWeight: 800 }}>{users.length}</div>
                  <div className="small muted">{t('tài khoản')}</div>
                </div>
              }
            />
          </Card>
          <Card className="pad">
            <SectionTitle title={t('Kỳ thực tập')} icon={CalendarClock} action={<Link to="/periods" className="small dim">{t('Xem →')}</Link>} />
            <div className="col gap-16">
              {periods.map((p) => (
                <div key={p.id} className="col gap-8">
                  <div className="row between small">
                    <strong>{p.name}</strong>
                    <span className="dim">
                      {fmtDate(p.startDateUtc)} → {fmtDate(p.endDateUtc)}
                    </span>
                  </div>
                  <Bar value={periodProgress(p)} color={p.status === 'Open' ? 'var(--grad-mint)' : undefined} />
                </div>
              ))}
            </div>
          </Card>
        </div>
        <Card className="pad">
          <SectionTitle title={t('Nhật ký kiểm toán')} icon={ScrollText} action={<Link to="/audit" className="small dim">{t('Tất cả →')}</Link>} />
          <AuditFeed items={audit} />
        </Card>
      </div>
    </>
  );
}

/* ================================================================ audit feed */

function AuditFeed({ items }: { items: AuditLogResponse[] }) {
  if (!items.length) return <p className="small dim">{t('Chưa có hoạt động nào.')}</p>;
  return (
    <Timeline
      items={items.map((a) => {
        const m = auditMeta(a.action);
        return {
          title: `${m.label} · ${entityLabel[a.entityType] ?? a.entityType} #${shortId(a.entityId)}`,
          time: relative(a.createdAtUtc),
          text: a.reason ?? undefined,
          color: m.color,
          icon: m.icon,
        };
      })}
    />
  );
}


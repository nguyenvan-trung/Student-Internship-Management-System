import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { AnimatePresence, motion } from 'motion/react';
import { Archive, CalendarClock, CalendarPlus, CalendarRange, Hash, Lock, Pencil, Play, TimerReset, type LucideIcon } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type PeriodInput, type PeriodResponse, type PeriodStatus } from '@/api/types';
import { useAuth } from '@/lib/auth';
import { periodProgress, useAsync } from '@/lib/data';
import { countdown, fmtDate, fmtDateTime, relative } from '@/lib/format';
import { periodStatus, tint } from '@/lib/theme';
import { Bar, Button, Card, Chips, Drawer, EmptyState, ErrorState, Input, Modal, PageHeader, Skeleton, StatusBadge, Textarea, stagger } from '@/components/ui';
import { useAction, useOverlay } from '@/components/overlay';
import { t } from '@/lib/i18n';

type Filter = 'all' | PeriodStatus;

const toInputDate = (iso: string) => iso.slice(0, 10);
const toInputDateTime = (iso: string) => {
  const d = new Date(iso);
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}`;
};
const fromInputDate = (v: string) => new Date(`${v}T00:00:00Z`).toISOString();
const fromInputDateTime = (v: string) => new Date(v).toISOString();

export default function Periods() {
  const { user } = useAuth();
  const canManage = user?.role === 'InternshipCoordinator';
  const [params, setParams] = useSearchParams();
  const [filter, setFilter] = useState<Filter>('all');
  const [editing, setEditing] = useState<PeriodResponse | 'new' | null>(null);
  const [extending, setExtending] = useState<PeriodResponse | null>(null);
  const { confirm, celebrate } = useOverlay();
  const { busy, run } = useAction();
  const q = useAsync(() => api.periods.list(), []);

  useEffect(() => {
    if (params.get('new') && canManage) {
      setEditing('new');
      params.delete('new');
      setParams(params, { replace: true });
    }
  }, [params, setParams, canManage]);

  const list = (q.data ?? []).filter((p) => filter === 'all' || p.status === filter).sort((a, b) => b.startDateUtc.localeCompare(a.startDateUtc));
  const count = (s: PeriodStatus) => (q.data ?? []).filter((p) => p.status === s).length;

  const transition = async (p: PeriodResponse, kind: 'open' | 'close' | 'archive') => {
    const meta = {
      open: { title: t('Mở {name}?', { name: p.name }), text: t('Sinh viên sẽ có thể xem vị trí và nộp hồ sơ cho kỳ này.'), label: t('Mở kỳ'), ok: t('Đã mở kỳ thực tập') },
      close: { title: t('Đóng {name}?', { name: p.name }), text: t('Sinh viên sẽ không thể nộp hồ sơ mới cho kỳ này nữa.'), label: t('Đóng kỳ'), ok: t('Đã đóng kỳ thực tập') },
      archive: { title: t('Lưu trữ {name}?', { name: p.name }), text: t('Kỳ đã lưu trữ chỉ còn để tra cứu, không thể chỉnh sửa.'), label: t('Lưu trữ'), ok: t('Đã lưu trữ kỳ thực tập') },
    }[kind];
    const r = await confirm({ title: meta.title, text: meta.text, confirmLabel: meta.label, danger: kind !== 'open' });
    if (!r.ok) return;
    const res = await run(`${kind}-${p.id}`, () => api.periods[kind](p.id), meta.ok);
    if (res) {
      if (kind === 'open') celebrate();
      q.reload();
    }
  };

  return (
    <>
      <PageHeader
        eyebrow={t('Quản lý')}
        title={t('Kỳ thực tập')}
        subtitle={t('Thời gian, hạn nộp và giới hạn hồ sơ của từng kỳ.')}
        actions={
          canManage && (
            <Button variant="primary" icon={CalendarPlus} onClick={() => setEditing('new')}>
              {t('Tạo kỳ mới')}
            </Button>
          )
        }
      />

      <div style={{ marginBottom: 20 }}>
        <Chips
          label={t('Lọc theo trạng thái')}
          value={filter}
          onChange={setFilter}
          options={[
            { value: 'all', label: t('Tất cả'), count: q.data?.length },
            ...(Object.keys(periodStatus) as PeriodStatus[]).map((s) => ({ value: s, label: periodStatus[s].label, count: count(s), icon: periodStatus[s].icon })),
          ]}
        />
      </div>

      {q.error ? (
        <ErrorState error={q.error} onRetry={q.reload} />
      ) : !q.data ? (
        <div className="grid grid-2">
          {[0, 1, 2, 3].map((i) => (
            <Skeleton key={i} h={260} r={20} />
          ))}
        </div>
      ) : list.length === 0 ? (
        <Card>
          <EmptyState
            icon={CalendarRange}
            title={t('Chưa có kỳ thực tập nào')}
            text={canManage ? t('Tạo kỳ đầu tiên để bắt đầu đăng vị trí và nhận hồ sơ.') : t('Các kỳ thực tập sẽ xuất hiện tại đây.')}
            action={
              canManage && (
                <Button variant="primary" icon={CalendarPlus} onClick={() => setEditing('new')}>
                  {t('Tạo kỳ mới')}
                </Button>
              )
            }
          />
        </Card>
      ) : (
        <motion.div className="grid grid-2" variants={stagger.container} initial="hidden" animate="show">
          <AnimatePresence>
            {list.map((p) => (
              <motion.div key={p.id} variants={stagger.item} layout exit={{ opacity: 0, scale: 0.95 }}>
                <PeriodCard
                  p={p}
                  canManage={canManage}
                  busy={busy}
                  onEdit={() => setEditing(p)}
                  onExtend={() => setExtending(p)}
                  onTransition={(k) => transition(p, k)}
                />
              </motion.div>
            ))}
          </AnimatePresence>
        </motion.div>
      )}

      <PeriodForm
        open={editing !== null}
        period={editing === 'new' ? null : editing}
        onClose={() => setEditing(null)}
        onSaved={() => {
          setEditing(null);
          q.reload();
        }}
      />
      <ExtendModal
        period={extending}
        onClose={() => setExtending(null)}
        onSaved={() => {
          setExtending(null);
          q.reload();
        }}
      />
    </>
  );
}

function PeriodCard({
  p,
  canManage,
  busy,
  onEdit,
  onExtend,
  onTransition,
}: {
  p: PeriodResponse;
  canManage: boolean;
  busy: string | null;
  onEdit: () => void;
  onExtend: () => void;
  onTransition: (k: 'open' | 'close' | 'archive') => void;
}) {
  const meta = periodStatus[p.status];
  const prog = periodProgress(p);
  const deadlineLeft = countdown(p.applicationDeadlineUtc);
  const deadlinePassed = deadlineLeft.done;
  return (
    <Card className="pad-lg" style={{ overflow: 'hidden', height: '100%' }}>
      <div aria-hidden style={{ position: 'absolute', inset: 0, background: `radial-gradient(500px 180px at 100% 0%, ${tint(meta.color, 0.16)}, transparent)` }} />
      <div className="col gap-16" style={{ position: 'relative' }}>
        <div className="row-start between gap-16">
          <div className="col gap-4">
            <StatusBadge meta={meta} />
            <h2 className="h2 mt-8">{p.name}</h2>
            <span className="small muted">{t('Tạo {time}', { time: relative(p.createdAtUtc) })}</span>
          </div>
          <div
            className="col"
            style={{ alignItems: 'center', gap: 0, padding: '10px 14px', borderRadius: 16, background: 'rgba(9, 9, 11, 0.04)', border: '1px solid var(--border)' }}
          >
            <span style={{ fontSize: 24, fontWeight: 800 }}>{p.maxApplicationsPerStudent}</span>
            <span className="small muted nowrap">{t('hồ sơ/SV')}</span>
          </div>
        </div>

        <div className="grid grid-3" style={{ gap: 10 }}>
          <Mini icon={CalendarClock} label={t('Bắt đầu')} value={fmtDate(p.startDateUtc)} />
          <Mini icon={CalendarRange} label={t('Kết thúc')} value={fmtDate(p.endDateUtc)} />
          <Mini icon={TimerReset} label={t('Hạn nộp')} value={fmtDate(p.applicationDeadlineUtc)} accent={!deadlinePassed && p.status === 'Open' ? '#D97706' : undefined} />
        </div>

        <div className="col gap-8">
          <div className="row between small">
            <span className="dim">
              {prog === 0 ? t('Chưa bắt đầu') : prog === 1 ? t('Đã kết thúc') : t('Đang diễn ra')}
              {p.status === 'Open' && !deadlinePassed && t(' · còn {n} ngày để nộp hồ sơ', { n: deadlineLeft.days })}
            </span>
            <strong>{Math.round(prog * 100)}%</strong>
          </div>
          <Bar value={prog} color={p.status === 'Open' ? 'var(--grad-mint)' : undefined} />
        </div>

        {canManage && p.status !== 'Archived' && (
          <div className="row wrap gap-8" style={{ paddingTop: 4 }}>
            {p.status === 'Draft' && (
              <Button size="sm" icon={Pencil} onClick={onEdit}>
                {t('Sửa')}
              </Button>
            )}
            {p.status === 'Draft' && (
              <Button size="sm" variant="success" icon={Play} loading={busy === `open-${p.id}`} onClick={() => onTransition('open')}>
                {t('Mở kỳ')}
              </Button>
            )}
            {p.status === 'Open' && (
              <>
                <Button size="sm" icon={TimerReset} onClick={onExtend}>
                  {t('Gia hạn')}
                </Button>
                <Button size="sm" variant="danger" icon={Lock} loading={busy === `close-${p.id}`} onClick={() => onTransition('close')}>
                  {t('Đóng kỳ')}
                </Button>
              </>
            )}
            {p.status === 'Closed' && (
              <Button size="sm" icon={Archive} loading={busy === `archive-${p.id}`} onClick={() => onTransition('archive')}>
                {t('Lưu trữ')}
              </Button>
            )}
          </div>
        )}
      </div>
    </Card>
  );
}

function Mini({ icon: Icon, label, value, accent }: { icon: LucideIcon; label: string; value: string; accent?: string }) {
  return (
    <div style={{ padding: '10px 12px', borderRadius: 14, background: 'rgba(9, 9, 11, 0.032)', border: `1px solid ${accent ? tint(accent, 0.4) : 'var(--border)'}` }}>
      <div className="row gap-4 small muted">
        <Icon size={13} aria-hidden /> {label}
      </div>
      <strong style={{ color: accent }}>{value}</strong>
    </div>
  );
}

type FormErrors = Partial<Record<keyof PeriodInput | 'form', string>>;

function PeriodForm({ open, period, onClose, onSaved }: { open: boolean; period: PeriodResponse | null; onClose: () => void; onSaved: () => void }) {
  const { toast } = useOverlay();
  const [f, setF] = useState({ name: '', start: '', end: '', deadline: '', max: '3' });
  const [errors, setErrors] = useState<FormErrors>({});
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!open) return;
    setErrors({});
    if (period)
      setF({
        name: period.name,
        start: toInputDate(period.startDateUtc),
        end: toInputDate(period.endDateUtc),
        deadline: toInputDateTime(period.applicationDeadlineUtc),
        max: String(period.maxApplicationsPerStudent),
      });
    else {
      const d = new Date();
      const add = (n: number) => new Date(d.getTime() + n * 86400000).toISOString();
      setF({ name: '', start: toInputDate(add(45)), end: toInputDate(add(150)), deadline: toInputDateTime(add(30)), max: '3' });
    }
  }, [open, period]);

  const save = async () => {
    const e: FormErrors = {};
    if (!f.name.trim()) e.name = t('Nhập tên kỳ thực tập.');
    if (!f.start) e.startDateUtc = t('Chọn ngày bắt đầu.');
    if (!f.end) e.endDateUtc = t('Chọn ngày kết thúc.');
    else if (f.start && f.end <= f.start) e.endDateUtc = t('Ngày kết thúc phải sau ngày bắt đầu.');
    if (!f.deadline) e.applicationDeadlineUtc = t('Chọn hạn nộp hồ sơ.');
    else if (f.end && f.deadline.slice(0, 10) > f.end) e.applicationDeadlineUtc = t('Hạn nộp phải trước ngày kết thúc.');
    const max = Number(f.max);
    if (!Number.isInteger(max) || max < 1) e.maxApplicationsPerStudent = t('Tối thiểu 1 hồ sơ.');
    setErrors(e);
    if (Object.keys(e).length) return;
    const body: PeriodInput = {
      name: f.name.trim(),
      startDateUtc: fromInputDate(f.start),
      endDateUtc: fromInputDate(f.end),
      applicationDeadlineUtc: fromInputDateTime(f.deadline),
      maxApplicationsPerStudent: max,
    };
    setBusy(true);
    try {
      if (period) await api.periods.update(period.id, body);
      else await api.periods.create(body);
      toast('success', period ? t('Đã lưu thay đổi') : t('Đã tạo kỳ thực tập'), period ? undefined : t('Kỳ mới ở trạng thái Nháp — mở kỳ khi sẵn sàng.'));
      onSaved();
    } catch (err) {
      if (err instanceof ApiError) {
        setErrors({
          name: err.fieldError('name'),
          startDateUtc: err.fieldError('startDateUtc'),
          endDateUtc: err.fieldError('endDateUtc'),
          applicationDeadlineUtc: err.fieldError('applicationDeadlineUtc'),
          maxApplicationsPerStudent: err.fieldError('maxApplicationsPerStudent'),
          form: err.message,
        });
      } else setErrors({ form: t('Không lưu được. Vui lòng thử lại.') });
    } finally {
      setBusy(false);
    }
  };

  return (
    <Drawer
      open={open}
      onClose={onClose}
      title={period ? t('Sửa kỳ thực tập') : t('Tạo kỳ thực tập')}
      subtitle={period ? period.name : t('Kỳ mới sẽ ở trạng thái Nháp cho đến khi bạn mở.')}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {t('Hủy')}
          </Button>
          <Button variant="primary" loading={busy} onClick={save}>
            {period ? t('Lưu thay đổi') : t('Tạo kỳ')}
          </Button>
        </>
      }
    >
      <form
        className="col gap-16"
        onSubmit={(e) => {
          e.preventDefault();
          save();
        }}
      >
        <Input label={t('Tên kỳ *')} placeholder={t('Ví dụ: Thực tập Hè 2027')} value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} error={errors.name} />
        <div className="grid grid-2" style={{ gap: 12 }}>
          <Input label={t('Ngày bắt đầu *')} type="date" value={f.start} onChange={(e) => setF({ ...f, start: e.target.value })} error={errors.startDateUtc} />
          <Input label={t('Ngày kết thúc *')} type="date" value={f.end} onChange={(e) => setF({ ...f, end: e.target.value })} error={errors.endDateUtc} />
        </div>
        <Input
          label={t('Hạn nộp hồ sơ *')}
          type="datetime-local"
          value={f.deadline}
          onChange={(e) => setF({ ...f, deadline: e.target.value })}
          error={errors.applicationDeadlineUtc}
          hint={t('Theo giờ máy của bạn.')}
        />
        <Input
          label={t('Số hồ sơ tối đa mỗi sinh viên *')}
          type="number"
          min={1}
          icon={Hash}
          value={f.max}
          onChange={(e) => setF({ ...f, max: e.target.value })}
          error={errors.maxApplicationsPerStudent}
        />
        {errors.form && (
          <div className="banner banner--error" role="alert">
            {errors.form}
          </div>
        )}
        <button type="submit" hidden />
      </form>
    </Drawer>
  );
}

function ExtendModal({ period, onClose, onSaved }: { period: PeriodResponse | null; onClose: () => void; onSaved: () => void }) {
  const { toast } = useOverlay();
  const [deadline, setDeadline] = useState('');
  const [reason, setReason] = useState('');
  const [errors, setErrors] = useState<{ deadline?: string; reason?: string; form?: string }>({});
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!period) return;
    const d = new Date(new Date(period.applicationDeadlineUtc).getTime() + 7 * 86400000).toISOString();
    setDeadline(toInputDateTime(d));
    setReason('');
    setErrors({});
  }, [period]);

  const save = async () => {
    if (!period) return;
    const e: typeof errors = {};
    if (!deadline) e.deadline = t('Chọn hạn mới.');
    else if (new Date(deadline) <= new Date(period.applicationDeadlineUtc)) e.deadline = t('Hạn mới phải sau hạn hiện tại.');
    if (!reason.trim()) e.reason = t('Nhập lý do gia hạn.');
    setErrors(e);
    if (Object.keys(e).length) return;
    setBusy(true);
    try {
      await api.periods.extendDeadline(period.id, fromInputDateTime(deadline), reason.trim());
      toast('success', t('Đã gia hạn nộp hồ sơ'), t('Hạn mới: {time}', { time: fmtDateTime(fromInputDateTime(deadline)) }));
      onSaved();
    } catch (err) {
      setErrors({
        deadline: err instanceof ApiError ? err.fieldError('newDeadlineUtc') : undefined,
        form: err instanceof Error ? err.message : t('Không gia hạn được.'),
      });
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal
      open={!!period}
      onClose={onClose}
      title={t('Gia hạn nộp hồ sơ')}
      subtitle={period ? t('{name} · hạn hiện tại {time}', { name: period.name, time: fmtDateTime(period.applicationDeadlineUtc) }) : undefined}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {t('Hủy')}
          </Button>
          <Button variant="primary" loading={busy} onClick={save} icon={TimerReset}>
            {t('Gia hạn')}
          </Button>
        </>
      }
    >
      <div className="col gap-16">
        <Input label={t('Hạn nộp mới *')} type="datetime-local" value={deadline} onChange={(e) => setDeadline(e.target.value)} error={errors.deadline} />
        <Textarea
          label={t('Lý do *')}
          placeholder={t('Ví dụ: Bổ sung thêm doanh nghiệp đối tác')}
          value={reason}
          maxLength={500}
          onChange={(e) => setReason(e.target.value)}
          error={errors.reason}
          style={{ minHeight: 90 }}
        />
        {errors.form && (
          <div className="banner banner--error" role="alert">
            {errors.form}
          </div>
        )}
      </div>
    </Modal>
  );
}

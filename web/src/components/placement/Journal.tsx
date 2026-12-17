import { useMemo, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { BookOpenText, CalendarDays, Clock, MessageSquareReply, MessageSquareText, Pencil, Plus, Sigma, TrendingUp } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type PlacementResponse, type ProgressEntryResponse } from '@/api/types';
import { useAsync } from '@/lib/data';
import { fmtDate, fmtDateTime, relative, todayDateOnly, weekday } from '@/lib/format';
import { tint } from '@/lib/theme';
import { AreaChart } from '@/components/charts';
import { Button, Card, Drawer, EmptyState, ErrorState, Input, Modal, SectionTitle, SkeletonRows, Textarea, CountUp, IconTile } from '@/components/ui';
import { useOverlay } from '@/components/overlay';
import { t } from '@/lib/i18n';

interface Props {
  placement: PlacementResponse;
  role: 'student' | 'coordinator';
  /** Earliest allowed entry date (period start), yyyy-MM-dd. */
  minDate?: string;
  onChanged?: () => void;
}

export function Journal({ placement, role, minDate, onChanged }: Props) {
  const q = useAsync(() => api.progress.list(placement.id), [placement.id]);
  const [editing, setEditing] = useState<ProgressEntryResponse | 'new' | null>(null);
  const [replying, setReplying] = useState<ProgressEntryResponse | null>(null);

  const entries = q.data ?? [];
  const canWrite = role === 'student' && placement.status === 'InProgress';
  const canReply = role === 'coordinator' && (placement.status === 'InProgress' || placement.status === 'AwaitingEvaluation');

  const stats = useMemo(() => {
    const total = entries.reduce((s, e) => s + e.hoursSpent, 0);
    const days = new Set(entries.map((e) => e.entryDate)).size;
    const pending = entries.filter((e) => !e.feedback).length;
    return { total, days, avg: days ? total / days : 0, pending };
  }, [entries]);

  const chart = useMemo(
    () =>
      entries
        .slice(0, 14)
        .reverse()
        .map((e) => ({ label: `${e.entryDate.slice(8, 10)}/${e.entryDate.slice(5, 7)}`, value: e.hoursSpent })),
    [entries],
  );

  const changed = async () => {
    await q.reload();
    onChanged?.();
  };

  return (
    <Card as="section" className="pad-lg" aria-label={t('Nhật ký tiến độ')}>
      <SectionTitle
        title={t('Nhật ký tiến độ')}
        icon={BookOpenText}
        action={
          canWrite ? (
            <Button variant="primary" size="sm" icon={Plus} onClick={() => setEditing('new')}>
              {t('Thêm nhật ký')}
            </Button>
          ) : undefined
        }
      />

      {q.loading && !q.data ? (
        <SkeletonRows rows={4} />
      ) : q.error ? (
        <ErrorState error={q.error} onRetry={q.reload} />
      ) : (
        <>
          <div className="grid grid-4" style={{ gap: 12, marginBottom: 20 }}>
            <MiniStat icon={Sigma} color="#18181B" label={t('Tổng giờ')} value={stats.total} decimals={1} suffix=" h" />
            <MiniStat icon={CalendarDays} color="#0891B2" label={t('Số ngày')} value={stats.days} />
            <MiniStat icon={TrendingUp} color="#059669" label={t('Trung bình/ngày')} value={stats.avg} decimals={1} suffix=" h" />
            <MiniStat icon={MessageSquareText} color="#3F3F46" label={t('Chờ phản hồi')} value={stats.pending} />
          </div>

          {chart.length > 1 && (
            <div className="glass" style={{ padding: '16px 18px', marginBottom: 20, borderRadius: 16, boxShadow: 'none' }}>
              <div className="small dim" style={{ marginBottom: 8, fontWeight: 600 }}>
                {t('Số giờ làm việc — {n} mục gần nhất', { n: chart.length })}
              </div>
              <AreaChart data={chart} height={170} unit={t(' giờ')} label={t('Biểu đồ số giờ của {n} mục nhật ký gần nhất', { n: chart.length })} />
            </div>
          )}

          {entries.length === 0 ? (
            <EmptyState
              icon={BookOpenText}
              title={t('Chưa có mục nhật ký nào')}
              text={
                canWrite
                  ? t('Ghi lại công việc mỗi ngày để người hướng dẫn theo dõi và phản hồi.')
                  : role === 'student'
                    ? t('Nhật ký được mở khi đợt thực tập ở trạng thái Đang thực tập.')
                    : t('Sinh viên chưa ghi nhật ký cho đợt thực tập này.')
              }
              action={
                canWrite ? (
                  <Button variant="primary" icon={Plus} onClick={() => setEditing('new')}>
                    {t('Viết mục đầu tiên')}
                  </Button>
                ) : undefined
              }
            />
          ) : (
            <ol className="col gap-16" style={{ listStyle: 'none', margin: 0, padding: 0 }}>
              <AnimatePresence initial={false}>
                {entries.map((e, i) => (
                  <motion.li
                    key={e.id}
                    layout
                    initial={{ opacity: 0, y: 12 }}
                    animate={{ opacity: 1, y: 0, transition: { delay: Math.min(i, 8) * 0.04 } }}
                    exit={{ opacity: 0 }}
                    className="row-start"
                    style={{ gap: 16 }}
                  >
                    <div
                      className="col"
                      style={{
                        gap: 0,
                        alignItems: 'center',
                        width: 58,
                        flex: 'none',
                        padding: '8px 0',
                        borderRadius: 14,
                        background: 'rgba(24, 24, 27, .12)',
                        border: '1px solid rgba(24, 24, 27, .3)',
                      }}
                      aria-label={fmtDate(e.entryDate)}
                    >
                      <span className="tiny" style={{ color: '#71717A' }}>
                        {weekday(e.entryDate)}
                      </span>
                      <strong style={{ fontSize: 22, lineHeight: 1.1 }}>{e.entryDate.slice(8, 10)}</strong>
                      <span className="small muted" style={{ fontSize: 11 }}>
                        {t('Th{m}', { m: Number(e.entryDate.slice(5, 7)) })}
                      </span>
                    </div>
                    <div className="col grow" style={{ gap: 10, minWidth: 0 }}>
                      <div className="row between wrap gap-8">
                        <span className="row gap-8">
                          <span className="badge" style={{ color: '#0E7490', background: tint('#0891B2', 0.12), borderColor: tint('#0891B2', 0.3) }}>
                            <Clock size={12} aria-hidden /> {t('{n} giờ', { n: e.hoursSpent })}
                          </span>
                          <span className="small muted">{fmtDate(e.entryDate)}</span>
                        </span>
                        <span className="row gap-4">
                          {canWrite && !e.feedback && (
                            <Button size="sm" variant="ghost" icon={Pencil} onClick={() => setEditing(e)} aria-label={t('Sửa nhật ký ngày {date}', { date: fmtDate(e.entryDate) })}>
                              {t('Sửa')}
                            </Button>
                          )}
                          {canReply && !e.feedback && (
                            <Button size="sm" icon={MessageSquareReply} onClick={() => setReplying(e)}>
                              {t('Phản hồi')}
                            </Button>
                          )}
                        </span>
                      </div>
                      <p className="pre" style={{ lineHeight: 1.65 }}>
                        {e.workSummary}
                      </p>
                      {e.feedback ? (
                        <motion.div
                          initial={{ opacity: 0, scale: 0.97 }}
                          animate={{ opacity: 1, scale: 1 }}
                          style={{
                            position: 'relative',
                            padding: '12px 14px',
                            borderRadius: '4px 14px 14px 14px',
                            background: 'linear-gradient(135deg, rgba(5, 150, 105, .12), rgba(8, 145, 178, .06))',
                            border: '1px solid rgba(5, 150, 105, .3)',
                          }}
                        >
                          <div className="row between small" style={{ marginBottom: 4 }}>
                            <strong className="row gap-8" style={{ color: '#047857' }}>
                              <MessageSquareText size={14} aria-hidden /> {t('Phản hồi của cán bộ')}
                            </strong>
                            <span className="muted" title={fmtDateTime(e.feedbackAtUtc)}>
                              {relative(e.feedbackAtUtc)}
                            </span>
                          </div>
                          <p className="small pre" style={{ color: 'var(--text)' }}>
                            {e.feedback}
                          </p>
                        </motion.div>
                      ) : (
                        <span className="small muted row gap-8">
                          <MessageSquareText size={13} aria-hidden /> {t('Chưa có phản hồi')}
                        </span>
                      )}
                    </div>
                  </motion.li>
                ))}
              </AnimatePresence>
            </ol>
          )}
        </>
      )}

      <EntryDrawer
        open={editing !== null}
        entry={editing === 'new' ? null : editing}
        placementId={placement.id}
        minDate={minDate}
        existingDates={entries.filter((e) => editing === 'new' || e.id !== (editing as ProgressEntryResponse | null)?.id).map((e) => e.entryDate)}
        onClose={() => setEditing(null)}
        onSaved={changed}
      />
      <FeedbackModal entry={replying} placementId={placement.id} onClose={() => setReplying(null)} onSaved={changed} />
    </Card>
  );
}

function MiniStat({
  icon,
  color,
  label,
  value,
  decimals,
  suffix,
}: {
  icon: typeof Sigma;
  color: string;
  label: string;
  value: number;
  decimals?: number;
  suffix?: string;
}) {
  return (
    <div className="row" style={{ padding: 12, borderRadius: 14, background: 'rgba(9, 9, 11, 0.028)', border: '1px solid var(--border)' }}>
      <IconTile icon={icon} color={color} size={34} />
      <div className="col" style={{ gap: 0 }}>
        <span className="small muted">{label}</span>
        <strong style={{ fontSize: 18 }}>
          <CountUp value={value} decimals={decimals} suffix={suffix} />
        </strong>
      </div>
    </div>
  );
}

function EntryDrawer({
  open,
  entry,
  placementId,
  minDate,
  existingDates,
  onClose,
  onSaved,
}: {
  open: boolean;
  entry: ProgressEntryResponse | null;
  placementId: string;
  minDate?: string;
  existingDates: string[];
  onClose: () => void;
  onSaved: () => void;
}) {
  const { toast } = useOverlay();
  const today = todayDateOnly();
  const [date, setDate] = useState(today);
  const [hours, setHours] = useState('8');
  const [summary, setSummary] = useState('');
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});
  const [busy, setBusy] = useState(false);
  const [lastKey, setLastKey] = useState<string | null>(null);

  // Reset form whenever the drawer opens for a different target.
  const key = open ? (entry?.id ?? 'new') : null;
  if (key !== lastKey) {
    setLastKey(key);
    if (open) {
      setDate(entry?.entryDate ?? today);
      setHours(String(entry?.hoursSpent ?? 8));
      setSummary(entry?.workSummary ?? '');
      setErrors({});
    }
  }

  const validate = () => {
    const e: Record<string, string> = {};
    if (!date) e.entryDate = t('Chọn ngày làm việc.');
    else if (date > today) e.entryDate = t('Không ghi nhật ký cho ngày tương lai.');
    else if (minDate && date < minDate) e.entryDate = t('Ngày phải từ {date} trở đi.', { date: fmtDate(minDate) });
    const h = Number(hours);
    if (!(h > 0 && h <= 24)) e.hoursSpent = t('Số giờ phải lớn hơn 0 và tối đa 24.');
    if (!summary.trim()) e.workSummary = t('Mô tả công việc đã làm trong ngày.');
    setErrors(e);
    return Object.keys(e).length === 0;
  };

  const save = async () => {
    if (!validate()) return;
    setBusy(true);
    try {
      const body = { entryDate: date, hoursSpent: Number(hours), workSummary: summary.trim() };
      if (entry) await api.progress.update(placementId, entry.id, body);
      else await api.progress.create(placementId, body);
      toast('success', entry ? t('Đã cập nhật nhật ký') : t('Đã lưu nhật ký'), `${fmtDate(date)} · ${t('{n} giờ', { n: hours })}`);
      onClose();
      onSaved();
    } catch (err) {
      if (err instanceof ApiError && err.errors) {
        setErrors({
          entryDate: err.fieldError('entryDate'),
          hoursSpent: err.fieldError('hoursSpent'),
          workSummary: err.fieldError('workSummary'),
        });
      } else toast('error', t('Không lưu được nhật ký'), err instanceof Error ? err.message : undefined);
    } finally {
      setBusy(false);
    }
  };

  const dup = !entry && existingDates.includes(date);

  return (
    <Drawer
      open={open}
      onClose={onClose}
      title={entry ? t('Sửa mục nhật ký') : t('Thêm nhật ký')}
      subtitle={t('Ghi ngắn gọn công việc, kết quả và khó khăn trong ngày.')}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {t('Hủy')}
          </Button>
          <Button variant="primary" loading={busy} onClick={save}>
            {entry ? t('Lưu thay đổi') : t('Lưu nhật ký')}
          </Button>
        </>
      }
    >
      <div className="col gap-20">
        <div className="grid grid-2" style={{ gap: 14 }}>
          <Input
            label={t('Ngày làm việc')}
            type="date"
            value={date}
            max={today}
            min={minDate}
            onChange={(e) => {
              setDate(e.target.value);
              setErrors((x) => ({ ...x, entryDate: undefined }));
            }}
            error={errors.entryDate}
            hint={dup ? t('Ngày này đã có một mục nhật ký.') : undefined}
          />
          <Input
            label={t('Số giờ')}
            type="number"
            min={0.5}
            max={24}
            step={0.5}
            value={hours}
            onChange={(e) => {
              setHours(e.target.value);
              setErrors((x) => ({ ...x, hoursSpent: undefined }));
            }}
            error={errors.hoursSpent}
            hint={t('Từ 0,5 đến 24 giờ.')}
          />
        </div>
        <div className="row wrap gap-8" aria-label={t('Chọn nhanh số giờ')}>
          {[2, 4, 6, 8].map((h) => (
            <button key={h} type="button" className={`chip${Number(hours) === h ? ' chip--on' : ''}`} onClick={() => setHours(String(h))}>
              {t('{n} giờ', { n: h })}
            </button>
          ))}
        </div>
        <Textarea
          label={t('Nội dung công việc')}
          placeholder={t('Ví dụ: Hoàn thành màn hình đăng nhập, viết unit test cho API xác thực…')}
          value={summary}
          maxLength={2000}
          onChange={(e) => {
            setSummary(e.target.value);
            setErrors((x) => ({ ...x, workSummary: undefined }));
          }}
          error={errors.workSummary}
          style={{ minHeight: 200 }}
        />
      </div>
    </Drawer>
  );
}

function FeedbackModal({
  entry,
  placementId,
  onClose,
  onSaved,
}: {
  entry: ProgressEntryResponse | null;
  placementId: string;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { toast } = useOverlay();
  const [text, setText] = useState('');
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [lastId, setLastId] = useState<string | null>(null);
  if ((entry?.id ?? null) !== lastId) {
    setLastId(entry?.id ?? null);
    setText('');
    setError(undefined);
  }

  const save = async () => {
    if (!entry) return;
    if (!text.trim()) {
      setError(t('Nhập nội dung phản hồi.'));
      return;
    }
    setBusy(true);
    try {
      await api.progress.feedback(placementId, entry.id, text.trim());
      toast('success', t('Đã gửi phản hồi'), t('Nhật ký ngày {date}', { date: fmtDate(entry.entryDate) }));
      onClose();
      onSaved();
    } catch (err) {
      if (err instanceof ApiError && err.fieldError('feedback')) setError(err.fieldError('feedback'));
      else toast('error', t('Không gửi được phản hồi'), err instanceof Error ? err.message : undefined);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal
      open={!!entry}
      onClose={onClose}
      title={t('Phản hồi nhật ký')}
      subtitle={entry ? t('Ngày {date} · {n} giờ', { date: fmtDate(entry.entryDate), n: entry.hoursSpent }) : undefined}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {t('Hủy')}
          </Button>
          <Button variant="primary" icon={MessageSquareReply} loading={busy} onClick={save}>
            {t('Gửi phản hồi')}
          </Button>
        </>
      }
    >
      {entry && (
        <div className="col gap-16">
          <div className="small dim pre" style={{ padding: 12, borderRadius: 12, background: 'rgba(9, 9, 11, 0.032)', border: '1px solid var(--border)', maxHeight: 160, overflowY: 'auto' }}>
            {entry.workSummary}
          </div>
          <Textarea
            label={t('Nội dung phản hồi')}
            placeholder={t('Nhận xét, góp ý hoặc hướng dẫn cho sinh viên…')}
            value={text}
            maxLength={1000}
            onChange={(e) => {
              setText(e.target.value);
              setError(undefined);
            }}
            error={error}
            hint={t('Sau khi có phản hồi, sinh viên không thể sửa mục nhật ký này.')}
          />
        </div>
      )}
    </Modal>
  );
}

import { useEffect, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { Award, BookCheck, ClipboardCheck, Code2, HeartHandshake, Lock, Save, Trophy, XCircle, CheckCircle2, type LucideIcon } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, calcEvaluation, type EvaluationResponse, type PlacementResponse } from '@/api/types';
import { fmtDateTime } from '@/lib/format';
import { tint } from '@/lib/theme';
import { Bar, Button, Card, CountUp, EmptyState, ProgressRing, SectionTitle, Textarea } from '@/components/ui';
import { useOverlay } from '@/components/overlay';
import { t, locale } from '@/lib/i18n';

interface Criterion {
  key: 'attitudeScore' | 'technicalScore' | 'reportingScore';
  label: string;
  weight: number;
  icon: LucideIcon;
  colors: [string, string];
  hint: string;
}

const CRITERIA: Criterion[] = [
  { key: 'attitudeScore', get label() { return t('Thái độ'); }, weight: 0.3, icon: HeartHandshake, colors: ['#3F3F46', '#E11D48'], get hint() { return t('Chuyên cần, tinh thần, hợp tác'); } },
  { key: 'technicalScore', get label() { return t('Chuyên môn'); }, weight: 0.5, icon: Code2, colors: ['#18181B', '#0891B2'], get hint() { return t('Kiến thức, kỹ năng, chất lượng công việc'); } },
  { key: 'reportingScore', get label() { return t('Báo cáo'); }, weight: 0.2, icon: BookCheck, colors: ['#059669', '#0891B2'], get hint() { return t('Nhật ký, báo cáo cuối kỳ'); } },
];

const fmtScore = (n: number) => n.toLocaleString(locale(), { minimumFractionDigits: 2, maximumFractionDigits: 2 });

export function EvaluationPanel({
  placement,
  role,
  evaluation,
  onSaved,
}: {
  placement: PlacementResponse;
  role: 'student' | 'coordinator';
  evaluation: EvaluationResponse | null;
  onSaved: () => void;
}) {
  const editable = role === 'coordinator' && placement.status === 'AwaitingEvaluation';

  return (
    <Card as="section" className="pad-lg" aria-label={t('Phiếu đánh giá')}>
      <SectionTitle title={t('Phiếu đánh giá')} icon={ClipboardCheck} />
      {editable ? (
        <EvaluationForm placementId={placement.id} initial={evaluation} onSaved={onSaved} />
      ) : evaluation && (role === 'coordinator' || placement.status === 'Completed') ? (
        <EvaluationResult e={evaluation} />
      ) : (
        <EmptyState
          icon={Lock}
          title={placement.status === 'Cancelled' ? t('Đợt thực tập đã hủy') : t('Chưa có kết quả đánh giá')}
          text={
            placement.status === 'Cancelled'
              ? t('Đợt thực tập bị hủy nên không có phiếu đánh giá.')
              : role === 'student'
                ? t('Kết quả sẽ hiển thị sau khi cán bộ chốt hoàn tất đợt thực tập.')
                : t('Phiếu đánh giá mở khi đợt thực tập được chuyển sang trạng thái Chờ đánh giá.')
          }
        />
      )}
    </Card>
  );
}

function EvaluationForm({ placementId, initial, onSaved }: { placementId: string; initial: EvaluationResponse | null; onSaved: () => void }) {
  const { toast } = useOverlay();
  const [scores, setScores] = useState({
    attitudeScore: initial?.attitudeScore ?? 7,
    technicalScore: initial?.technicalScore ?? 7,
    reportingScore: initial?.reportingScore ?? 7,
  });
  const [comments, setComments] = useState(initial?.comments ?? '');
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!initial) return;
    setScores({ attitudeScore: initial.attitudeScore, technicalScore: initial.technicalScore, reportingScore: initial.reportingScore });
    setComments(initial.comments);
  }, [initial]);

  const { totalScore, outcome } = calcEvaluation(scores.attitudeScore, scores.technicalScore, scores.reportingScore);
  const pass = outcome === 'Pass';

  const save = async () => {
    const e: Record<string, string> = {};
    if (comments.trim().length < 10) e.comments = t('Nhận xét tối thiểu 10 ký tự.');
    setErrors(e);
    if (Object.keys(e).length) return;
    setBusy(true);
    try {
      await api.evaluations.upsert(placementId, { ...scores, comments: comments.trim() });
      toast('success', initial ? t('Đã cập nhật phiếu đánh giá') : t('Đã lưu phiếu đánh giá'), t('Điểm tổng {score} · {outcome}', { score: fmtScore(totalScore), outcome: pass ? t('Đạt') : t('Không đạt') }));
      onSaved();
    } catch (err) {
      if (err instanceof ApiError && err.errors) {
        setErrors({
          comments: err.fieldError('comments'),
          attitudeScore: err.fieldError('attitudeScore'),
          technicalScore: err.fieldError('technicalScore'),
          reportingScore: err.fieldError('reportingScore'),
        });
      } else toast('error', t('Không lưu được phiếu đánh giá'), err instanceof Error ? err.message : undefined);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="grid" style={{ gridTemplateColumns: 'minmax(0,1fr) auto', gap: 28, alignItems: 'start' }}>
      <div className="col gap-24" style={{ minWidth: 0 }}>
        {CRITERIA.map((c) => {
          const v = scores[c.key];
          const Icon = c.icon;
          return (
            <div key={c.key} className="col gap-8">
              <div className="row between">
                <label htmlFor={`score-${c.key}`} className="row gap-8" style={{ fontWeight: 600 }}>
                  <Icon size={17} color={c.colors[0]} aria-hidden />
                  {c.label}
                  <span className="small muted" style={{ fontWeight: 500 }}>
                    {t('· trọng số {w}%', { w: c.weight * 100 })}
                  </span>
                </label>
                <motion.strong key={v} initial={{ scale: 1.25, color: c.colors[0] }} animate={{ scale: 1, color: '#0A0A0A' }} style={{ fontSize: 20, minWidth: 54, textAlign: 'right' }}>
                  {fmtScore(v)}
                </motion.strong>
              </div>
              <input
                id={`score-${c.key}`}
                type="range"
                className="range"
                min={0}
                max={10}
                step={0.25}
                value={v}
                aria-valuetext={t('{score} điểm', { score: fmtScore(v) })}
                onChange={(e) => setScores((s) => ({ ...s, [c.key]: Number(e.target.value) }))}
                style={{ ['--p' as string]: `${v * 10}%`, ['--c1' as string]: c.colors[0], ['--c2' as string]: c.colors[1] }}
              />
              <div className="row between small muted">
                <span>{c.hint}</span>
                <span className="row gap-4">
                  {[0, 5, 8, 10].map((n) => (
                    <button
                      key={n}
                      type="button"
                      className="chip"
                      style={{ height: 24, padding: '0 8px', fontSize: 11.5 }}
                      onClick={() => setScores((s) => ({ ...s, [c.key]: n }))}
                      aria-label={t('Đặt {label} {n} điểm', { label: c.label, n })}
                    >
                      {n}
                    </button>
                  ))}
                </span>
              </div>
              {errors[c.key] && <span className="field__error">{errors[c.key]}</span>}
            </div>
          );
        })}

        <Textarea
          label={t('Nhận xét')}
          placeholder={t('Điểm mạnh, điểm cần cải thiện và đề xuất cho sinh viên…')}
          value={comments}
          maxLength={4000}
          onChange={(e) => {
            setComments(e.target.value);
            setErrors((x) => ({ ...x, comments: undefined }));
          }}
          error={errors.comments}
          hint={t('Tối thiểu 10 ký tự.')}
        />
        <div className="row between wrap gap-8">
          <span className="small muted">{initial ? t('Lần lưu gần nhất: {time}', { time: fmtDateTime(initial.evaluatedAtUtc) }) : t('Phiếu chưa được lưu.')}</span>
          <Button variant="primary" icon={Save} loading={busy} onClick={save}>
            {initial ? t('Cập nhật phiếu') : t('Lưu phiếu đánh giá')}
          </Button>
        </div>
      </div>

      <div className="col" style={{ alignItems: 'center', gap: 14, position: 'sticky', top: 96, minWidth: 190 }}>
        <ProgressRing value={totalScore / 10} size={180} stroke={14} colors={pass ? ['#059669', '#0891B2'] : ['#E11D48', '#3F3F46']} label={t('Điểm tổng {score}', { score: fmtScore(totalScore) })}>
          <div>
            <div className="tiny">{t('Điểm tổng')}</div>
            <motion.div key={totalScore} initial={{ scale: 0.85, opacity: 0.4 }} animate={{ scale: 1, opacity: 1 }} style={{ fontSize: 38, fontWeight: 800, letterSpacing: '-0.03em' }}>
              {fmtScore(totalScore)}
            </motion.div>
            <div className="small muted">/ 10</div>
          </div>
        </ProgressRing>
        <AnimatePresence mode="wait">
          <motion.span
            key={outcome}
            initial={{ opacity: 0, y: 8, scale: 0.9 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: -8, scale: 0.9 }}
            transition={{ type: 'spring', stiffness: 400, damping: 24 }}
            className="badge"
            style={{
              height: 32,
              fontSize: 14,
              padding: '0 14px',
              color: pass ? '#059669' : '#E11D48',
              background: tint(pass ? '#059669' : '#E11D48', 0.12),
              borderColor: tint(pass ? '#059669' : '#E11D48', 0.35),
            }}
            aria-live="polite"
          >
            {pass ? <CheckCircle2 size={16} aria-hidden /> : <XCircle size={16} aria-hidden />}
            {pass ? t('Đạt') : t('Không đạt')}
          </motion.span>
        </AnimatePresence>
        <p className="small muted" style={{ textAlign: 'center', maxWidth: 200 }}>
          {t('Tổng = 30% Thái độ + 50% Chuyên môn + 20% Báo cáo. Đạt khi ≥ 5,00.')}
        </p>
      </div>
    </div>
  );
}

function EvaluationResult({ e }: { e: EvaluationResponse }) {
  const pass = e.outcome === 'Pass';
  const color = pass ? '#059669' : '#E11D48';
  return (
    <div className="grid" style={{ gridTemplateColumns: 'auto minmax(0,1fr)', gap: 32, alignItems: 'center' }}>
      <div className="col" style={{ alignItems: 'center', gap: 12 }}>
        <motion.div
          initial={{ scale: 0.6, rotate: -20, opacity: 0 }}
          animate={{ scale: 1, rotate: 0, opacity: 1 }}
          transition={{ type: 'spring', stiffness: 220, damping: 16 }}
          style={{
            width: 168,
            height: 168,
            borderRadius: 40,
            display: 'grid',
            placeItems: 'center',
            textAlign: 'center',
            background: `radial-gradient(circle at 30% 20%, ${tint(color, 0.35)}, ${tint(color, 0.06)} 70%)`,
            border: `1px solid ${tint(color, 0.45)}`,
            boxShadow: `0 20px 60px -20px ${tint(color, 0.8)}`,
          }}
        >
          <div>
            {pass ? <Trophy size={26} color="#B45309" aria-hidden /> : <Award size={26} color={color} aria-hidden />}
            <div style={{ fontSize: 46, fontWeight: 800, letterSpacing: '-0.04em', lineHeight: 1.05 }}>
              <CountUp value={e.totalScore} decimals={2} duration={1.4} />
            </div>
            <div className="small dim">{t('điểm tổng / 10')}</div>
          </div>
        </motion.div>
        <span className="badge" style={{ height: 30, fontSize: 13.5, color, background: tint(color, 0.12), borderColor: tint(color, 0.35) }}>
          {pass ? <CheckCircle2 size={15} aria-hidden /> : <XCircle size={15} aria-hidden />}
          {pass ? t('Đạt') : t('Không đạt')}
        </span>
      </div>

      <div className="col gap-16" style={{ minWidth: 0 }}>
        {CRITERIA.map((c, i) => {
          const Icon = c.icon;
          const v = e[c.key];
          return (
            <div key={c.key} className="col gap-8">
              <div className="row between small">
                <span className="row gap-8" style={{ fontWeight: 600 }}>
                  <Icon size={15} color={c.colors[0]} aria-hidden /> {c.label}
                  <span className="muted" style={{ fontWeight: 500 }}>
                    ({c.weight * 100}%)
                  </span>
                </span>
                <strong>{fmtScore(v)}</strong>
              </div>
              <Bar value={v / 10} color={`linear-gradient(90deg, ${c.colors[0]}, ${c.colors[1]})`} delay={0.2 + i * 0.12} />
            </div>
          );
        })}
        <div style={{ padding: 14, borderRadius: 14, background: 'rgba(9, 9, 11, 0.032)', border: '1px solid var(--border)' }}>
          <div className="tiny" style={{ marginBottom: 6 }}>
            {t('Nhận xét')}
          </div>
          <p className="pre" style={{ lineHeight: 1.65 }}>
            {e.comments}
          </p>
        </div>
        <span className="small muted">{t('Đánh giá lúc {time}', { time: fmtDateTime(e.evaluatedAtUtc) })}</span>
      </div>
    </div>
  );
}

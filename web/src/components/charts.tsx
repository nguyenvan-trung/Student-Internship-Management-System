import { useId, useState, type ReactNode } from 'react';
import { motion } from 'motion/react';
import { Check, type LucideIcon } from 'lucide-react';
import { tint } from '@/lib/theme';
import { t } from '@/lib/i18n';

/* ------------------------------------------------------------- Area chart */

export function AreaChart({
  data,
  height = 200,
  color = '#18181B',
  color2 = '#0891B2',
  unit = '',
  label,
}: {
  data: { label: string; value: number }[];
  height?: number;
  color?: string;
  color2?: string;
  unit?: string;
  label: string;
}) {
  const id = useId();
  const [hover, setHover] = useState<number | null>(null);
  const W = 600;
  const H = height;
  const pad = { l: 8, r: 8, t: 16, b: 26 };
  const max = Math.max(1, ...data.map((d) => d.value)) * 1.15;
  const n = data.length;
  const x = (i: number) => pad.l + (n <= 1 ? (W - pad.l - pad.r) / 2 : (i * (W - pad.l - pad.r)) / (n - 1));
  const y = (v: number) => pad.t + (1 - v / max) * (H - pad.t - pad.b);
  const pts = data.map((d, i) => [x(i), y(d.value)] as const);
  const line = pts.reduce((acc, [px, py], i) => {
    if (i === 0) return `M${px},${py}`;
    const [qx, qy] = pts[i - 1];
    const cx = (qx + px) / 2;
    return `${acc} C${cx},${qy} ${cx},${py} ${px},${py}`;
  }, '');
  const area = n ? `${line} L${x(n - 1)},${H - pad.b} L${x(0)},${H - pad.b} Z` : '';

  return (
    <figure style={{ margin: 0 }}>
      <svg
        viewBox={`0 0 ${W} ${H}`}
        width="100%"
        height={H}
        preserveAspectRatio="none"
        role="img"
        aria-label={label}
        onMouseLeave={() => setHover(null)}
        style={{ overflow: 'visible' }}
      >
        <defs>
          <linearGradient id={`${id}-l`} x1="0" x2="1">
            <stop offset="0" stopColor={color} />
            <stop offset="1" stopColor={color2} />
          </linearGradient>
          <linearGradient id={`${id}-a`} x1="0" x2="0" y1="0" y2="1">
            <stop offset="0" stopColor={color} stopOpacity="0.35" />
            <stop offset="1" stopColor={color} stopOpacity="0" />
          </linearGradient>
        </defs>
        {[0.25, 0.5, 0.75].map((g) => (
          <line key={g} x1={pad.l} x2={W - pad.r} y1={pad.t + g * (H - pad.t - pad.b)} y2={pad.t + g * (H - pad.t - pad.b)} stroke="rgba(9, 9, 11, 0.048)" strokeDasharray="4 6" />
        ))}
        <motion.path d={area} fill={`url(#${id}-a)`} initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ duration: 0.8, delay: 0.4 }} />
        <motion.path
          d={line}
          fill="none"
          stroke={`url(#${id}-l)`}
          strokeWidth={3}
          strokeLinecap="round"
          vectorEffect="non-scaling-stroke"
          initial={{ pathLength: 0 }}
          animate={{ pathLength: 1 }}
          transition={{ duration: 1.2, ease: [0.2, 0.8, 0.2, 1] }}
        />
        {pts.map(([px, py], i) => (
          <g key={i}>
            <rect x={px - (W / Math.max(n, 1)) / 2} y={0} width={W / Math.max(n, 1)} height={H} fill="transparent" onMouseEnter={() => setHover(i)} />
            {hover === i && <line x1={px} x2={px} y1={pad.t} y2={H - pad.b} stroke="rgba(9, 9, 11, 0.16)" vectorEffect="non-scaling-stroke" />}
            <motion.circle
              cx={px}
              cy={py}
              r={hover === i ? 6 : 3.5}
              fill="#FFFFFF"
              stroke={hover === i ? '#18181B' : color2}
              strokeWidth={2}
              vectorEffect="non-scaling-stroke"
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              transition={{ delay: 0.6 + i * 0.03 }}
            />
          </g>
        ))}
      </svg>
      <div className="row between small muted" style={{ marginTop: 4 }}>
        {data.map((d, i) => (
          <span key={i} style={{ flex: 1, textAlign: 'center', color: hover === i ? 'var(--text)' : undefined, fontWeight: hover === i ? 700 : 400 }}>
            {d.label}
          </span>
        ))}
      </div>
      <figcaption className="small dim" style={{ marginTop: 8, minHeight: 20 }} aria-live="polite">
        {hover !== null ? (
          <>
            <strong style={{ color: 'var(--text)' }}>{data[hover].label}</strong>: {data[hover].value}
            {unit}
          </>
        ) : (
          <>{t('Rê chuột lên biểu đồ để xem chi tiết từng ngày.')}</>
        )}
      </figcaption>
    </figure>
  );
}

/* ------------------------------------------------------------- Donut */

export function Donut({
  data,
  size = 180,
  stroke = 22,
  center,
  label,
}: {
  data: { label: string; value: number; color: string }[];
  size?: number;
  stroke?: number;
  center?: ReactNode;
  label: string;
}) {
  const [hover, setHover] = useState<number | null>(null);
  const total = data.reduce((s, d) => s + d.value, 0) || 1;
  const r = (size - stroke) / 2;
  const c = 2 * Math.PI * r;
  let acc = 0;
  return (
    <div className="row gap-24 wrap" style={{ alignItems: 'center' }}>
      <div style={{ position: 'relative', width: size, height: size, flex: 'none' }}>
        <svg width={size} height={size} style={{ transform: 'rotate(-90deg)' }} role="img" aria-label={label}>
          <circle cx={size / 2} cy={size / 2} r={r} fill="none" stroke="rgba(9, 9, 11, 0.048)" strokeWidth={stroke} />
          {data.map((d, i) => {
            const len = (d.value / total) * c;
            const off = acc;
            acc += len;
            if (!d.value) return null;
            return (
              <motion.circle
                key={d.label}
                cx={size / 2}
                cy={size / 2}
                r={r}
                fill="none"
                stroke={d.color}
                strokeWidth={hover === i ? stroke + 6 : stroke}
                strokeDasharray={`${Math.max(0, len - 3)} ${c}`}
                initial={{ strokeDashoffset: -off + len }}
                animate={{ strokeDashoffset: -off }}
                transition={{ duration: 0.9, delay: 0.1 + i * 0.08, ease: [0.2, 0.8, 0.2, 1] }}
                onMouseEnter={() => setHover(i)}
                onMouseLeave={() => setHover(null)}
                style={{ transition: 'stroke-width .2s', cursor: 'default', filter: hover === i ? `drop-shadow(0 0 8px ${d.color})` : undefined }}
              />
            );
          })}
        </svg>
        <div style={{ position: 'absolute', inset: 0, display: 'grid', placeItems: 'center', textAlign: 'center' }}>
          {hover !== null ? (
            <div>
              <div style={{ fontSize: 26, fontWeight: 800 }}>{data[hover].value}</div>
              <div className="small dim">{data[hover].label}</div>
            </div>
          ) : (
            center
          )}
        </div>
      </div>
      <ul className="col gap-8" style={{ listStyle: 'none', margin: 0, padding: 0, flex: 1, minWidth: 160 }}>
        {data.map((d, i) => (
          <li
            key={d.label}
            className="row between small"
            onMouseEnter={() => setHover(i)}
            onMouseLeave={() => setHover(null)}
            style={{ opacity: hover === null || hover === i ? 1 : 0.5, transition: 'opacity .2s' }}
          >
            <span className="row gap-8">
              <span style={{ width: 10, height: 10, borderRadius: 3, background: d.color, boxShadow: `0 0 10px ${tint(d.color, 0.6)}` }} />
              <span className="dim">{d.label}</span>
            </span>
            <strong>{d.value}</strong>
          </li>
        ))}
      </ul>
    </div>
  );
}

/* ------------------------------------------------------------- Horizontal bars */

export function BarList({ data, label }: { data: { label: string; value: number; color: string; icon?: LucideIcon }[]; label: string }) {
  const max = Math.max(1, ...data.map((d) => d.value));
  return (
    <ul className="col gap-16" style={{ listStyle: 'none', margin: 0, padding: 0 }} aria-label={label}>
      {data.map((d, i) => {
        const Icon = d.icon;
        return (
          <li key={d.label} className="col gap-8">
            <div className="row between small">
              <span className="row gap-8 dim">
                {Icon && <Icon size={14} color={d.color} aria-hidden />}
                {d.label}
              </span>
              <strong>{d.value}</strong>
            </div>
            <div className="bar" style={{ height: 10 }}>
              <motion.div
                className="bar__fill"
                style={{ background: `linear-gradient(90deg, ${tint(d.color, 0.6)}, ${d.color})`, boxShadow: `0 0 16px ${tint(d.color, 0.5)}` }}
                initial={{ width: 0 }}
                animate={{ width: `${(d.value / max) * 100}%` }}
                transition={{ duration: 0.9, delay: 0.1 + i * 0.08, ease: [0.2, 0.8, 0.2, 1] }}
              />
            </div>
          </li>
        );
      })}
    </ul>
  );
}

/* ------------------------------------------------------------- Stepper */

export function Stepper({
  steps,
  current,
  failed,
}: {
  steps: { label: string; icon: LucideIcon }[];
  current: number;
  /** Mark the flow as stopped (cancelled / rejected) at `current`. */
  failed?: boolean;
}) {
  return (
    <ol className="row" style={{ listStyle: 'none', margin: 0, padding: 0, gap: 0, alignItems: 'flex-start' }} aria-label={t('Tiến trình')}>
      {steps.map((s, i) => {
        const done = i < current;
        const active = i === current;
        const Icon = done ? Check : s.icon;
        const color = failed && active ? '#E11D48' : done || active ? '#52525B' : 'rgba(9, 9, 11, 0.2)';
        return (
          <li key={s.label} className="col" style={{ flex: 1, alignItems: 'center', gap: 8, position: 'relative', minWidth: 0 }} aria-current={active ? 'step' : undefined}>
            {i > 0 && (
              <div style={{ position: 'absolute', top: 19, right: '50%', width: '100%', height: 3, background: 'rgba(9, 9, 11, 0.064)', borderRadius: 3, zIndex: 0 }}>
                <motion.div
                  initial={{ width: 0 }}
                  animate={{ width: i <= current ? '100%' : 0 }}
                  transition={{ duration: 0.6, delay: i * 0.15 }}
                  style={{ height: '100%', background: 'var(--grad)', borderRadius: 3 }}
                />
              </div>
            )}
            <motion.div
              initial={{ scale: 0.5, opacity: 0 }}
              animate={{ scale: 1, opacity: 1 }}
              transition={{ delay: i * 0.12, type: 'spring', stiffness: 300, damping: 20 }}
              style={{
                position: 'relative',
                zIndex: 1,
                width: 40,
                height: 40,
                borderRadius: 14,
                display: 'grid',
                placeItems: 'center',
                color: done ? '#fff' : active ? 'var(--text)' : 'var(--text-muted)',
                background: done ? 'var(--grad)' : active ? (failed ? 'rgba(225, 29, 72, .2)' : 'rgba(24, 24, 27, .25)') : '#F4F4F5',
                border: `1px solid ${color}`,
                boxShadow: active ? `0 0 0 6px ${failed ? 'rgba(225, 29, 72, .12)' : 'rgba(24, 24, 27, .15)'}` : undefined,
              }}
            >
              <Icon size={18} aria-hidden />
              {active && !failed && (
                <motion.span
                  aria-hidden
                  style={{ position: 'absolute', inset: -4, borderRadius: 18, border: '2px solid rgba(82, 82, 91, .6)' }}
                  animate={{ scale: [1, 1.25], opacity: [0.8, 0] }}
                  transition={{ duration: 1.6, repeat: Infinity }}
                />
              )}
            </motion.div>
            <span className="small" style={{ textAlign: 'center', fontWeight: active ? 700 : 500, color: active ? 'var(--text)' : done ? 'var(--text-dim)' : 'var(--text-muted)', padding: '0 4px' }}>
              {s.label}
            </span>
          </li>
        );
      })}
    </ol>
  );
}

/* ------------------------------------------------------------- Timeline */

export function Timeline({ items }: { items: { title: string; time?: string; text?: string; color: string; icon: LucideIcon }[] }) {
  return (
    <ol style={{ listStyle: 'none', margin: 0, padding: 0 }}>
      {items.map((it, i) => {
        const Icon = it.icon;
        return (
          <motion.li
            key={i}
            initial={{ opacity: 0, x: -10 }}
            animate={{ opacity: 1, x: 0 }}
            transition={{ delay: i * 0.08 }}
            className="row-start"
            style={{ gap: 14, position: 'relative', paddingBottom: i === items.length - 1 ? 0 : 20 }}
          >
            {i < items.length - 1 && <span aria-hidden style={{ position: 'absolute', left: 15, top: 34, bottom: 2, width: 2, background: 'linear-gradient(var(--border-2), transparent)' }} />}
            <span
              style={{
                width: 32,
                height: 32,
                flex: 'none',
                borderRadius: 10,
                display: 'grid',
                placeItems: 'center',
                color: it.color,
                background: tint(it.color, 0.14),
                border: `1px solid ${tint(it.color, 0.35)}`,
              }}
            >
              <Icon size={16} aria-hidden />
            </span>
            <div className="col grow" style={{ gap: 2, paddingTop: 4 }}>
              <div className="row between wrap gap-8">
                <strong style={{ fontSize: 14 }}>{it.title}</strong>
                {it.time && <span className="small muted">{it.time}</span>}
              </div>
              {it.text && <p className="small dim pre">{it.text}</p>}
            </div>
          </motion.li>
        );
      })}
    </ol>
  );
}

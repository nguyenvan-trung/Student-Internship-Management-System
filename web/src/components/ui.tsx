import {
  forwardRef,
  useEffect,
  useId,
  useRef,
  useState,
  type ButtonHTMLAttributes,
  type CSSProperties,
  type InputHTMLAttributes,
  type MouseEvent,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react';
import { createPortal } from 'react-dom';
import { animate, motion, useInView, useMotionValue, useTransform, AnimatePresence } from 'motion/react';
import { AlertCircle, ChevronLeft, ChevronRight, Inbox, Lock, RefreshCw, X, type LucideIcon } from 'lucide-react';
import { ApiError } from '@/api/types';
import { errorMessage } from '@/lib/data';
import { gradientCss, hashGradient, tint, type StatusMeta } from '@/lib/theme';
import { initials } from '@/lib/format';
import { t, locale } from '@/lib/i18n';

const cx = (...c: (string | false | null | undefined)[]) => c.filter(Boolean).join(' ');
export { cx };

/* ---------------------------------------------------------------- Button */

type Variant = 'default' | 'primary' | 'ghost' | 'danger' | 'success';
interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  size?: 'sm' | 'md' | 'lg';
  icon?: LucideIcon;
  iconRight?: LucideIcon;
  loading?: boolean;
  block?: boolean;
  iconOnly?: boolean;
}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(function Button(
  { variant = 'default', size = 'md', icon: Icon, iconRight: IconR, loading, block, iconOnly, className, children, disabled, ...rest },
  ref,
) {
  const s = size === 'sm' ? 15 : size === 'lg' ? 19 : 17;
  return (
    <button
      ref={ref}
      className={cx(
        'btn',
        variant !== 'default' && `btn--${variant}`,
        size !== 'md' && `btn--${size}`,
        block && 'btn--block',
        iconOnly && 'btn--icon',
        className,
      )}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      {...rest}
    >
      {loading ? <span className="spinner" aria-hidden /> : Icon ? <Icon size={s} aria-hidden /> : null}
      {children}
      {IconR && !loading ? <IconR size={s} aria-hidden /> : null}
    </button>
  );
});

/* ---------------------------------------------------------------- Card */

export function Card({
  children,
  className,
  hover,
  style,
  onClick,
  as = 'div',
  ...rest
}: {
  children: ReactNode;
  className?: string;
  hover?: boolean;
  style?: CSSProperties;
  onClick?: () => void;
  as?: 'div' | 'section' | 'article';
} & Record<`aria-${string}`, string | undefined>) {
  const onMove = (e: MouseEvent<HTMLElement>) => {
    const r = e.currentTarget.getBoundingClientRect();
    e.currentTarget.style.setProperty('--mx', `${e.clientX - r.left}px`);
    e.currentTarget.style.setProperty('--my', `${e.clientY - r.top}px`);
  };
  const Tag = as;
  return (
    <Tag
      className={cx('glass', 'spot', hover && 'glass--hover', className)}
      style={{ ...style, cursor: onClick ? 'pointer' : undefined }}
      onMouseMove={onMove}
      onClick={onClick}
      {...rest}
    >
      {children}
    </Tag>
  );
}

/* ---------------------------------------------------------------- Badges */

export function StatusBadge({ meta, size = 'md' }: { meta: StatusMeta; size?: 'sm' | 'md' }) {
  const Icon = meta.icon;
  return (
    <span
      className="badge"
      style={{
        color: meta.color,
        background: tint(meta.color, 0.12),
        borderColor: tint(meta.color, 0.3),
        height: size === 'sm' ? 22 : 26,
        fontSize: size === 'sm' ? 11.5 : 12,
      }}
    >
      <Icon size={size === 'sm' ? 12 : 13} aria-hidden />
      {meta.label}
    </span>
  );
}

export function Pill({ children, color = '#52525B', icon: Icon }: { children: ReactNode; color?: string; icon?: LucideIcon }) {
  return (
    <span className="badge" style={{ color, background: tint(color, 0.1), borderColor: tint(color, 0.25) }}>
      {Icon ? <Icon size={13} aria-hidden /> : <span className="badge__dot" />}
      {children}
    </span>
  );
}

export function Tag({ icon: Icon, children }: { icon?: LucideIcon; children: ReactNode }) {
  return (
    <span className="tag">
      {Icon && <Icon size={13} aria-hidden />}
      {children}
    </span>
  );
}

/* ---------------------------------------------------------------- Avatar / marks */

export function Avatar({ name, size = 36, gradient }: { name: string; size?: number; gradient?: [string, string] }) {
  return (
    <span
      className="avatar"
      aria-hidden
      style={{ width: size, height: size, fontSize: size * 0.36, background: gradientCss(gradient ?? hashGradient(name)) }}
    >
      {initials(name)}
    </span>
  );
}

export function CompanyMark({ name, size = 48, icon: Icon }: { name: string; size?: number; icon?: LucideIcon }) {
  const g = hashGradient(name);
  return (
    <span
      className="mark"
      aria-hidden
      style={{ width: size, height: size, borderRadius: size * 0.3, background: gradientCss(g), fontSize: size * 0.38 }}
    >
      {Icon ? <Icon size={size * 0.46} /> : name.replace(/[^A-Za-zÀ-ỹ0-9 ]/g, '').trim()[0]?.toUpperCase()}
    </span>
  );
}

export function IconTile({ icon: Icon, color, size = 40 }: { icon: LucideIcon; color: string; size?: number }) {
  return (
    <span
      className="mark"
      aria-hidden
      style={{
        width: size,
        height: size,
        borderRadius: size * 0.32,
        color,
        background: tint(color, 0.14),
        boxShadow: `inset 0 0 0 1px ${tint(color, 0.3)}`,
      }}
    >
      <Icon size={size * 0.5} />
    </span>
  );
}

/* ---------------------------------------------------------------- Count up / rings / bars */

export function CountUp({ value, decimals = 0, duration = 1.1, suffix = '' }: { value: number; decimals?: number; duration?: number; suffix?: string }) {
  const ref = useRef<HTMLSpanElement>(null);
  const inView = useInView(ref, { once: true });
  const mv = useMotionValue(0);
  const text = useTransform(mv, (v) => v.toLocaleString(locale(), { minimumFractionDigits: decimals, maximumFractionDigits: decimals }) + suffix);
  useEffect(() => {
    if (!inView) return;
    const c = animate(mv, value, { duration, ease: [0.2, 0.8, 0.2, 1] });
    return () => c.stop();
  }, [inView, value, duration, mv]);
  return <motion.span ref={ref}>{text}</motion.span>;
}

export function ProgressRing({
  value,
  size = 120,
  stroke = 10,
  colors = ['#18181B', '#0891B2'],
  children,
  label,
}: {
  value: number;
  size?: number;
  stroke?: number;
  colors?: [string, string];
  children?: ReactNode;
  label?: string;
}) {
  const id = useId();
  const r = (size - stroke) / 2;
  const c = 2 * Math.PI * r;
  const v = Math.max(0, Math.min(1, value));
  return (
    <div style={{ position: 'relative', width: size, height: size, flex: 'none' }} role="img" aria-label={label ?? `${Math.round(v * 100)}%`}>
      <svg width={size} height={size} style={{ transform: 'rotate(-90deg)' }}>
        <defs>
          <linearGradient id={id} x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor={colors[0]} />
            <stop offset="100%" stopColor={colors[1]} />
          </linearGradient>
        </defs>
        <circle cx={size / 2} cy={size / 2} r={r} fill="none" stroke="rgba(9, 9, 11, 0.064)" strokeWidth={stroke} />
        <motion.circle
          cx={size / 2}
          cy={size / 2}
          r={r}
          fill="none"
          stroke={`url(#${id})`}
          strokeWidth={stroke}
          strokeLinecap="round"
          strokeDasharray={c}
          initial={{ strokeDashoffset: c }}
          animate={{ strokeDashoffset: c * (1 - v) }}
          transition={{ duration: 1.2, ease: [0.2, 0.8, 0.2, 1] }}
          style={{ filter: `drop-shadow(0 0 8px ${tint(colors[0], 0.5)})` }}
        />
      </svg>
      <div style={{ position: 'absolute', inset: 0, display: 'grid', placeItems: 'center', textAlign: 'center' }}>{children}</div>
    </div>
  );
}

export function Bar({ value, color, height = 8, delay = 0 }: { value: number; color?: string; height?: number; delay?: number }) {
  return (
    <div className="bar" style={{ height }}>
      <motion.div
        className="bar__fill"
        style={color ? { background: color } : undefined}
        initial={{ width: 0 }}
        animate={{ width: `${Math.max(0, Math.min(1, value)) * 100}%` }}
        transition={{ duration: 1, delay, ease: [0.2, 0.8, 0.2, 1] }}
      />
    </div>
  );
}

/* ---------------------------------------------------------------- Forms */

interface FieldShell {
  label: string;
  hint?: string;
  error?: string;
  icon?: LucideIcon;
}

function useShake(error?: string) {
  const [shake, setShake] = useState(false);
  useEffect(() => {
    if (!error) return;
    setShake(true);
    const t = setTimeout(() => setShake(false), 450);
    return () => clearTimeout(t);
  }, [error]);
  return shake;
}

export function Input({ label, hint, error, icon: Icon, className, id, ...rest }: FieldShell & InputHTMLAttributes<HTMLInputElement>) {
  const auto = useId();
  const fid = id ?? auto;
  const shake = useShake(error);
  return (
    <div className={cx('field', shake && 'shake', className)}>
      <label className="field__label" htmlFor={fid}>
        {label}
      </label>
      <div className="input-wrap">
        {Icon && <Icon size={17} aria-hidden />}
        <input
          id={fid}
          className={cx('input', error && 'input--error')}
          aria-invalid={!!error || undefined}
          aria-describedby={error ? `${fid}-err` : hint ? `${fid}-hint` : undefined}
          {...rest}
        />
      </div>
      <FieldFoot id={fid} hint={hint} error={error} />
    </div>
  );
}

export function Textarea({ label, hint, error, className, id, maxLength, value, ...rest }: FieldShell & TextareaHTMLAttributes<HTMLTextAreaElement>) {
  const auto = useId();
  const fid = id ?? auto;
  const shake = useShake(error);
  const len = typeof value === 'string' ? value.length : 0;
  return (
    <div className={cx('field', shake && 'shake', className)}>
      <div className="row between">
        <label className="field__label" htmlFor={fid}>
          {label}
        </label>
        {maxLength ? (
          <span className="small muted" aria-live="polite">
            {len}/{maxLength}
          </span>
        ) : null}
      </div>
      <textarea
        id={fid}
        className={cx('textarea', error && 'textarea--error')}
        aria-invalid={!!error || undefined}
        aria-describedby={error ? `${fid}-err` : hint ? `${fid}-hint` : undefined}
        maxLength={maxLength}
        value={value}
        {...rest}
      />
      <FieldFoot id={fid} hint={hint} error={error} />
    </div>
  );
}

export function Select({
  label,
  hint,
  error,
  className,
  id,
  children,
  ...rest
}: FieldShell & SelectHTMLAttributes<HTMLSelectElement> & { children: ReactNode }) {
  const auto = useId();
  const fid = id ?? auto;
  return (
    <div className={cx('field', className)}>
      <label className="field__label" htmlFor={fid}>
        {label}
      </label>
      <select id={fid} className="select" aria-invalid={!!error || undefined} {...rest}>
        {children}
      </select>
      <FieldFoot id={fid} hint={hint} error={error} />
    </div>
  );
}

function FieldFoot({ id, hint, error }: { id: string; hint?: string; error?: string }) {
  if (error)
    return (
      <span className="field__error" id={`${id}-err`} role="alert">
        <AlertCircle size={14} aria-hidden /> {error}
      </span>
    );
  if (hint)
    return (
      <span className="field__hint" id={`${id}-hint`}>
        {hint}
      </span>
    );
  return null;
}

export function Switch({ checked, onChange, label }: { checked: boolean; onChange: (v: boolean) => void; label: string }) {
  return (
    <button type="button" role="switch" aria-checked={checked} className="row gap-8" onClick={() => onChange(!checked)}>
      <span className={cx('switch', checked && 'switch--on')} aria-hidden />
      <span className="small dim">{label}</span>
    </button>
  );
}

/* ---------------------------------------------------------------- Chips / tabs */

export function Chips<T extends string>({
  options,
  value,
  onChange,
  label,
}: {
  options: { value: T; label: string; count?: number; icon?: LucideIcon }[];
  value: T;
  onChange: (v: T) => void;
  label: string;
}) {
  return (
    <div className="row wrap gap-8" role="tablist" aria-label={label}>
      {options.map((o) => {
        const on = o.value === value;
        const Icon = o.icon;
        return (
          <button key={o.value} role="tab" aria-selected={on} className={cx('chip', on && 'chip--on')} onClick={() => onChange(o.value)}>
            {Icon && <Icon size={14} aria-hidden />}
            {o.label}
            {o.count !== undefined && <span className="chip__count">{o.count}</span>}
          </button>
        );
      })}
    </div>
  );
}

export function Segmented<T extends string>({
  options,
  value,
  onChange,
  label,
}: {
  options: { value: T; label: string; icon?: LucideIcon }[];
  value: T;
  onChange: (v: T) => void;
  label: string;
}) {
  const id = useId();
  return (
    <div
      role="radiogroup"
      aria-label={label}
      className="row gap-4"
      style={{ padding: 4, borderRadius: 14, background: 'rgba(9, 9, 11, 0.04)', border: '1px solid var(--border)' }}
    >
      {options.map((o) => {
        const on = o.value === value;
        const Icon = o.icon;
        return (
          <button
            key={o.value}
            role="radio"
            aria-checked={on}
            onClick={() => onChange(o.value)}
            className="row gap-8"
            style={{
              position: 'relative',
              flex: 1,
              justifyContent: 'center',
              height: 36,
              padding: '0 14px',
              borderRadius: 10,
              fontWeight: 600,
              fontSize: 13,
              color: on ? '#fff' : 'var(--text-dim)',
              transition: 'color .2s',
            }}
          >
            {on && (
              <motion.span
                layoutId={`seg-${id}`}
                style={{ position: 'absolute', inset: 0, borderRadius: 10, background: 'var(--grad)', zIndex: 0 }}
                transition={{ type: 'spring', stiffness: 420, damping: 34 }}
              />
            )}
            <span className="row gap-8" style={{ position: 'relative', zIndex: 1 }}>
              {Icon && <Icon size={15} aria-hidden />}
              {o.label}
            </span>
          </button>
        );
      })}
    </div>
  );
}

/* ---------------------------------------------------------------- States */

export function Skeleton({ h = 16, w = '100%', r = 12, style }: { h?: number; w?: number | string; r?: number; style?: CSSProperties }) {
  return <div className="skeleton" style={{ height: h, width: w, borderRadius: r, ...style }} aria-hidden />;
}

export function SkeletonCards({ count = 6, h = 180 }: { count?: number; h?: number }) {
  return (
    <div className="grid grid-auto" aria-busy="true" aria-label={t('Đang tải')}>
      {Array.from({ length: count }, (_, i) => (
        <Skeleton key={i} h={h} r={20} />
      ))}
    </div>
  );
}

export function SkeletonRows({ rows = 6 }: { rows?: number }) {
  return (
    <div className="col gap-8" aria-busy="true" aria-label={t('Đang tải')} style={{ padding: 16 }}>
      {Array.from({ length: rows }, (_, i) => (
        <Skeleton key={i} h={44} style={{ opacity: 1 - i * 0.12 }} />
      ))}
    </div>
  );
}

export function EmptyState({
  icon: Icon = Inbox,
  title,
  text,
  action,
}: {
  icon?: LucideIcon;
  title: string;
  text?: string;
  action?: ReactNode;
}) {
  return (
    <div className="col" style={{ alignItems: 'center', textAlign: 'center', padding: '48px 20px', gap: 14 }}>
      <motion.div
        initial={{ scale: 0.6, opacity: 0, rotate: -12 }}
        animate={{ scale: 1, opacity: 1, rotate: 0 }}
        transition={{ type: 'spring', stiffness: 260, damping: 18 }}
        style={{
          width: 72,
          height: 72,
          borderRadius: 24,
          display: 'grid',
          placeItems: 'center',
          background: 'linear-gradient(135deg, rgba(24, 24, 27, .25), rgba(8, 145, 178, .15))',
          border: '1px solid var(--border-2)',
        }}
      >
        <Icon size={32} color="#71717A" aria-hidden />
      </motion.div>
      <div className="h3">{title}</div>
      {text && (
        <p className="dim" style={{ maxWidth: 420 }}>
          {text}
        </p>
      )}
      {action}
    </div>
  );
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const forbidden = error instanceof ApiError && error.status === 403;
  return (
    <EmptyState
      icon={forbidden ? Lock : AlertCircle}
      title={forbidden ? t('Bạn không có quyền xem nội dung này') : t('Không tải được dữ liệu')}
      text={forbidden ? t('Liên hệ quản trị viên nếu bạn cho rằng đây là nhầm lẫn.') : errorMessage(error)}
      action={
        onRetry && !forbidden ? (
          <Button icon={RefreshCw} onClick={onRetry}>
            {t('Thử lại')}
          </Button>
        ) : undefined
      }
    />
  );
}

/* ---------------------------------------------------------------- Page header */

export function PageHeader({
  title,
  subtitle,
  eyebrow,
  actions,
  back,
}: {
  title: ReactNode;
  subtitle?: ReactNode;
  eyebrow?: ReactNode;
  actions?: ReactNode;
  back?: { label: string; onClick: () => void };
}) {
  return (
    <header className="row wrap between gap-16" style={{ marginBottom: 24, alignItems: 'flex-end' }}>
      <div className="col gap-8 grow" style={{ minWidth: 260 }}>
        {back && (
          <button className="row gap-4 small dim" onClick={back.onClick} style={{ width: 'fit-content' }}>
            <ChevronLeft size={16} aria-hidden /> {back.label}
          </button>
        )}
        {eyebrow && <div className="tiny">{eyebrow}</div>}
        <motion.h1 className="h1" initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.4 }}>
          {title}
        </motion.h1>
        {subtitle && <p className="dim">{subtitle}</p>}
      </div>
      {actions && <div className="row wrap gap-8">{actions}</div>}
    </header>
  );
}

export function SectionTitle({ title, action, icon: Icon }: { title: string; action?: ReactNode; icon?: LucideIcon }) {
  return (
    <div className="row between" style={{ marginBottom: 14 }}>
      <h2 className="h3 row gap-8">
        {Icon && <Icon size={18} color="#71717A" aria-hidden />}
        {title}
      </h2>
      {action}
    </div>
  );
}

/* ---------------------------------------------------------------- Stat card */

export function StatCard({
  icon,
  color,
  label,
  value,
  suffix,
  decimals,
  sub,
  delay = 0,
  onClick,
}: {
  icon: LucideIcon;
  color: string;
  label: string;
  value: number;
  suffix?: string;
  decimals?: number;
  sub?: ReactNode;
  delay?: number;
  onClick?: () => void;
}) {
  return (
    <motion.div initial={{ opacity: 0, y: 16 }} animate={{ opacity: 1, y: 0 }} transition={{ delay, duration: 0.45, ease: [0.2, 0.8, 0.2, 1] }}>
      <Card hover={!!onClick} onClick={onClick} className="pad" style={{ overflow: 'hidden', height: '100%' }}>
        <div
          aria-hidden
          style={{
            position: 'absolute',
            right: -30,
            top: -30,
            width: 120,
            height: 120,
            borderRadius: '50%',
            background: tint(color, 0.18),
            filter: 'blur(30px)',
          }}
        />
        <div className="row between">
          <span className="small dim" style={{ fontWeight: 600 }}>
            {label}
          </span>
          <IconTile icon={icon} color={color} size={36} />
        </div>
        <div style={{ fontSize: 32, fontWeight: 800, letterSpacing: '-0.03em', marginTop: 6 }}>
          <CountUp value={value} suffix={suffix} decimals={decimals} />
        </div>
        {sub && <div className="small muted mt-4">{sub}</div>}
      </Card>
    </motion.div>
  );
}

/* ---------------------------------------------------------------- Pagination */

export function Pagination({ page, totalPages, onChange }: { page: number; totalPages: number; onChange: (p: number) => void }) {
  if (totalPages <= 1) return null;
  const pages: (number | '…')[] = [];
  for (let i = 1; i <= totalPages; i++) {
    if (i === 1 || i === totalPages || Math.abs(i - page) <= 1) pages.push(i);
    else if (pages[pages.length - 1] !== '…') pages.push('…');
  }
  return (
    <nav className="row gap-4" aria-label={t('Phân trang')} style={{ justifyContent: 'center', marginTop: 20 }}>
      <Button size="sm" variant="ghost" iconOnly icon={ChevronLeft} aria-label={t('Trang trước')} disabled={page <= 1} onClick={() => onChange(page - 1)} />
      {pages.map((p, i) =>
        p === '…' ? (
          <span key={`e${i}`} className="muted" style={{ padding: '0 6px' }}>
            …
          </span>
        ) : (
          <button
            key={p}
            className={cx('chip', p === page && 'chip--on')}
            style={{ height: 32, minWidth: 32, padding: '0 10px', justifyContent: 'center' }}
            aria-current={p === page ? 'page' : undefined}
            onClick={() => onChange(p)}
          >
            {p}
          </button>
        ),
      )}
      <Button
        size="sm"
        variant="ghost"
        iconOnly
        icon={ChevronRight}
        aria-label="Trang sau"
        disabled={page >= totalPages}
        onClick={() => onChange(page + 1)}
      />
    </nav>
  );
}

/* ---------------------------------------------------------------- Modal / drawer */

function useEscape(open: boolean, onClose: () => void) {
  useEffect(() => {
    if (!open) return;
    const h = (e: KeyboardEvent) => e.key === 'Escape' && onClose();
    window.addEventListener('keydown', h);
    return () => window.removeEventListener('keydown', h);
  }, [open, onClose]);
}

function useFocusTrap(open: boolean) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!open) return;
    const prev = document.activeElement as HTMLElement | null;
    const t = setTimeout(() => {
      const el = ref.current?.querySelector<HTMLElement>('[data-autofocus], input, textarea, select, button:not([data-close])');
      el?.focus();
    }, 60);
    return () => {
      clearTimeout(t);
      prev?.focus?.();
    };
  }, [open]);
  return ref;
}

export function Modal({
  open,
  onClose,
  title,
  subtitle,
  children,
  footer,
  width = 560,
}: {
  open: boolean;
  onClose: () => void;
  title: ReactNode;
  subtitle?: ReactNode;
  children: ReactNode;
  footer?: ReactNode;
  width?: number;
}) {
  useEscape(open, onClose);
  const ref = useFocusTrap(open);
  const tid = useId();
  return createPortal(
    <AnimatePresence>
      {open && (
        <motion.div
          key="modal"
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          style={{
            position: 'fixed',
            inset: 0,
            zIndex: 80,
            display: 'grid',
            placeItems: 'center',
            padding: 20,
            background: 'rgba(9, 9, 11, 0.36)',
            backdropFilter: 'blur(6px)',
          }}
          onMouseDown={(e) => e.target === e.currentTarget && onClose()}
        >
          <motion.div
            ref={ref}
            role="dialog"
            aria-modal="true"
            aria-labelledby={tid}
            className="glass"
            initial={{ opacity: 0, y: 24, scale: 0.96 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: 12, scale: 0.97 }}
            transition={{ type: 'spring', stiffness: 380, damping: 32 }}
            style={{
              width: '100%',
              maxWidth: width,
              maxHeight: 'calc(100vh - 40px)',
              display: 'flex',
              flexDirection: 'column',
              background: 'linear-gradient(180deg, rgba(255, 255, 255, .96), rgba(255, 255, 255, .96))',
            }}
          >
            <div className="row-start between" style={{ padding: '22px 24px 8px' }}>
              <div className="col gap-4">
                <h2 className="h2" id={tid}>
                  {title}
                </h2>
                {subtitle && <p className="small dim">{subtitle}</p>}
              </div>
              <Button variant="ghost" size="sm" iconOnly icon={X} aria-label={t('Đóng')} data-close onClick={onClose} />
            </div>
            <div style={{ padding: '12px 24px 20px', overflowY: 'auto' }}>{children}</div>
            {footer && (
              <div className="row gap-8" style={{ justifyContent: 'flex-end', padding: '16px 24px', borderTop: '1px solid var(--border)' }}>
                {footer}
              </div>
            )}
          </motion.div>
        </motion.div>
      )}
    </AnimatePresence>,
    document.body,
  );
}

export function Drawer({
  open,
  onClose,
  title,
  subtitle,
  children,
  footer,
  width = 520,
}: {
  open: boolean;
  onClose: () => void;
  title: ReactNode;
  subtitle?: ReactNode;
  children: ReactNode;
  footer?: ReactNode;
  width?: number;
}) {
  useEscape(open, onClose);
  const ref = useFocusTrap(open);
  const tid = useId();
  return createPortal(
    <AnimatePresence>
      {open && (
        <motion.div
          key="drawer"
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          style={{ position: 'fixed', inset: 0, zIndex: 80, background: 'rgba(9, 9, 11, 0.33)', backdropFilter: 'blur(4px)' }}
          onMouseDown={(e) => e.target === e.currentTarget && onClose()}
        >
          <motion.aside
            ref={ref}
            role="dialog"
            aria-modal="true"
            aria-labelledby={tid}
            initial={{ x: '100%' }}
            animate={{ x: 0 }}
            exit={{ x: '100%' }}
            transition={{ type: 'spring', stiffness: 320, damping: 36 }}
            style={{
              position: 'absolute',
              right: 0,
              top: 0,
              bottom: 0,
              width: `min(${width}px, 100vw)`,
              display: 'flex',
              flexDirection: 'column',
              background: 'linear-gradient(180deg, rgba(255, 255, 255, .97), rgba(255, 255, 255, .97))',
              borderLeft: '1px solid var(--border-2)',
              boxShadow: '-30px 0 80px rgba(0, 0, 0, 0.15)',
            }}
          >
            <div className="row-start between" style={{ padding: '24px 24px 12px' }}>
              <div className="col gap-4">
                <h2 className="h2" id={tid}>
                  {title}
                </h2>
                {subtitle && <p className="small dim">{subtitle}</p>}
              </div>
              <Button variant="ghost" size="sm" iconOnly icon={X} aria-label={t('Đóng')} data-close onClick={onClose} />
            </div>
            <div style={{ padding: '8px 24px 24px', overflowY: 'auto', flex: 1 }}>{children}</div>
            {footer && (
              <div className="row gap-8" style={{ justifyContent: 'flex-end', padding: '16px 24px', borderTop: '1px solid var(--border)' }}>
                {footer}
              </div>
            )}
          </motion.aside>
        </motion.div>
      )}
    </AnimatePresence>,
    document.body,
  );
}

/* ---------------------------------------------------------------- Info row */

export function InfoRow({ icon: Icon, label, children }: { icon: LucideIcon; label: string; children: ReactNode }) {
  return (
    <div className="row" style={{ padding: '10px 0' }}>
      <IconTile icon={Icon} color="#52525B" size={34} />
      <div className="col gap-4 grow" style={{ gap: 0 }}>
        <span className="small muted">{label}</span>
        <span style={{ fontWeight: 600 }}>{children}</span>
      </div>
    </div>
  );
}

/* ---------------------------------------------------------------- Stagger list */

export const stagger = {
  container: { hidden: {}, show: { transition: { staggerChildren: 0.05 } } },
  item: {
    hidden: { opacity: 0, y: 14 },
    show: { opacity: 1, y: 0, transition: { duration: 0.4, ease: [0.2, 0.8, 0.2, 1] as const } },
  },
};

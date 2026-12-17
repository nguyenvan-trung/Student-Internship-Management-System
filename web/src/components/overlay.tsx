import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { AlertTriangle, CheckCircle2, Info, XCircle, type LucideIcon } from 'lucide-react';
import { Button, Modal, Textarea } from './ui';
import { t } from '@/lib/i18n';

type ToastKind = 'success' | 'error' | 'info';
interface Toast {
  id: number;
  kind: ToastKind;
  title: string;
  text?: string;
}

interface ConfirmOpts {
  title: string;
  text?: string;
  confirmLabel?: string;
  danger?: boolean;
  /** Ask for a reason; resolves with the text. */
  reason?: { label: string; required?: boolean; placeholder?: string };
}

interface OverlayCtx {
  toast: (kind: ToastKind, title: string, text?: string) => void;
  confirm: (o: ConfirmOpts) => Promise<{ ok: boolean; reason: string }>;
  celebrate: () => void;
}

const Ctx = createContext<OverlayCtx | null>(null);

const toastMeta: Record<ToastKind, { icon: LucideIcon; color: string }> = {
  success: { icon: CheckCircle2, color: '#059669' },
  error: { icon: XCircle, color: '#E11D48' },
  info: { icon: Info, color: '#2563EB' },
};

export function OverlayProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);
  const [dialog, setDialog] = useState<(ConfirmOpts & { resolve: (r: { ok: boolean; reason: string }) => void }) | null>(null);
  const [reason, setReason] = useState('');
  const [reasonErr, setReasonErr] = useState<string>();
  const canvas = useRef<HTMLCanvasElement>(null);
  const seq = useRef(0);

  const toast = useCallback((kind: ToastKind, title: string, text?: string) => {
    const id = ++seq.current;
    setToasts((t) => [...t.slice(-3), { id, kind, title, text }]);
    setTimeout(() => setToasts((t) => t.filter((x) => x.id !== id)), kind === 'error' ? 6000 : 4000);
  }, []);

  const confirm = useCallback(
    (o: ConfirmOpts) =>
      new Promise<{ ok: boolean; reason: string }>((resolve) => {
        setReason('');
        setReasonErr(undefined);
        setDialog({ ...o, resolve });
      }),
    [],
  );

  const close = (ok: boolean) => {
    if (!dialog) return;
    if (ok && dialog.reason?.required && !reason.trim()) {
      setReasonErr(t('Vui lòng nhập lý do.'));
      return;
    }
    dialog.resolve({ ok, reason: reason.trim() });
    setDialog(null);
  };

  const celebrate = useCallback(() => {
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    const c = canvas.current;
    if (!c) return;
    runConfetti(c);
  }, []);

  const value = useMemo(() => ({ toast, confirm, celebrate }), [toast, confirm, celebrate]);

  return (
    <Ctx.Provider value={value}>
      {children}

      <canvas ref={canvas} style={{ position: 'fixed', inset: 0, pointerEvents: 'none', zIndex: 120 }} aria-hidden />

      <div
        aria-live="polite"
        style={{ position: 'fixed', right: 20, bottom: 20, zIndex: 110, display: 'flex', flexDirection: 'column', gap: 10, width: 'min(380px, calc(100vw - 40px))' }}
      >
        <AnimatePresence initial={false}>
          {toasts.map((t) => {
            const m = toastMeta[t.kind];
            const Icon = m.icon;
            return (
              <motion.div
                key={t.id}
                layout
                initial={{ opacity: 0, x: 60, scale: 0.9 }}
                animate={{ opacity: 1, x: 0, scale: 1 }}
                exit={{ opacity: 0, x: 60, scale: 0.9 }}
                transition={{ type: 'spring', stiffness: 420, damping: 32 }}
                className="glass"
                role={t.kind === 'error' ? 'alert' : 'status'}
                style={{
                  padding: '14px 16px',
                  display: 'flex',
                  gap: 12,
                  alignItems: 'flex-start',
                  background: 'linear-gradient(180deg, rgba(255, 255, 255, .95), rgba(255, 255, 255, .95))',
                  overflow: 'hidden',
                }}
              >
                <Icon size={20} color={m.color} style={{ flex: 'none', marginTop: 1 }} aria-hidden />
                <div className="col gap-4 grow" style={{ gap: 2 }}>
                  <strong style={{ fontSize: 14 }}>{t.title}</strong>
                  {t.text && <span className="small dim">{t.text}</span>}
                </div>
                <motion.div
                  aria-hidden
                  initial={{ scaleX: 1 }}
                  animate={{ scaleX: 0 }}
                  transition={{ duration: t.kind === 'error' ? 6 : 4, ease: 'linear' }}
                  style={{ position: 'absolute', left: 0, bottom: 0, height: 2, width: '100%', background: m.color, transformOrigin: 'left' }}
                />
              </motion.div>
            );
          })}
        </AnimatePresence>
      </div>

      <Modal
        open={!!dialog}
        onClose={() => close(false)}
        width={460}
        title={
          <span className="row gap-8">
            {dialog?.danger && <AlertTriangle size={20} color="#E11D48" aria-hidden />}
            {dialog?.title}
          </span>
        }
        subtitle={dialog?.text}
        footer={
          <>
            <Button variant="ghost" onClick={() => close(false)}>
              {t('Hủy')}
            </Button>
            <Button variant={dialog?.danger ? 'danger' : 'primary'} onClick={() => close(true)} data-autofocus={!dialog?.reason || undefined}>
              {dialog?.confirmLabel ?? t('Xác nhận')}
            </Button>
          </>
        }
      >
        {dialog?.reason ? (
          <Textarea
            label={dialog.reason.label + (dialog.reason.required ? ' *' : '')}
            placeholder={dialog.reason.placeholder}
            value={reason}
            maxLength={500}
            error={reasonErr}
            onChange={(e) => {
              setReason(e.target.value);
              setReasonErr(undefined);
            }}
            style={{ minHeight: 100 }}
          />
        ) : null}
      </Modal>
    </Ctx.Provider>
  );
}

export function useOverlay() {
  const c = useContext(Ctx);
  if (!c) throw new Error('useOverlay must be used inside OverlayProvider');
  return c;
}

/* --------------------------------------------------------- confetti (canvas) */

const CONFETTI_COLORS = ['#18181B', '#0891B2', '#3F3F46', '#D97706', '#059669', '#A1A1AA'];

function runConfetti(c: HTMLCanvasElement) {
  const dpr = window.devicePixelRatio || 1;
  const W = window.innerWidth;
  const H = window.innerHeight;
  c.width = W * dpr;
  c.height = H * dpr;
  const ctx = c.getContext('2d')!;
  ctx.scale(dpr, dpr);
  const parts = Array.from({ length: 180 }, (_, i) => {
    const fromLeft = i % 2 === 0;
    const angle = (fromLeft ? -60 : -120) + (Math.random() * 40 - 20);
    const speed = 12 + Math.random() * 10;
    return {
      x: fromLeft ? 0 : W,
      y: H * 0.75,
      vx: Math.cos((angle * Math.PI) / 180) * speed,
      vy: Math.sin((angle * Math.PI) / 180) * speed,
      w: 6 + Math.random() * 6,
      h: 8 + Math.random() * 10,
      rot: Math.random() * Math.PI,
      vr: (Math.random() - 0.5) * 0.3,
      color: CONFETTI_COLORS[i % CONFETTI_COLORS.length],
      life: 0,
    };
  });
  let frame = 0;
  const tick = () => {
    frame++;
    ctx.clearRect(0, 0, W, H);
    let alive = 0;
    for (const p of parts) {
      p.vy += 0.32;
      p.vx *= 0.985;
      p.x += p.vx;
      p.y += p.vy;
      p.rot += p.vr;
      p.life++;
      if (p.y < H + 40) alive++;
      ctx.save();
      ctx.translate(p.x, p.y);
      ctx.rotate(p.rot);
      ctx.globalAlpha = Math.max(0, 1 - p.life / 200);
      ctx.fillStyle = p.color;
      ctx.fillRect(-p.w / 2, -p.h / 2, p.w, p.h * Math.abs(Math.cos(p.rot * 2)));
      ctx.restore();
    }
    if (alive && frame < 260) requestAnimationFrame(tick);
    else ctx.clearRect(0, 0, W, H);
  };
  requestAnimationFrame(tick);
}

/** Run an action with toast feedback; returns the result or undefined on error. */
export function useAction() {
  const { toast } = useOverlay();
  const [busy, setBusy] = useState<string | null>(null);
  const mounted = useRef(true);
  useEffect(() => () => void (mounted.current = false), []);
  const run = useCallback(
    async <T,>(key: string, fn: () => Promise<T>, success?: string): Promise<T | undefined> => {
      setBusy(key);
      try {
        const r = await fn();
        if (success) toast('success', success);
        return r;
      } catch (e) {
        toast('error', t('Không thực hiện được'), e instanceof Error ? e.message : undefined);
        return undefined;
      } finally {
        if (mounted.current) setBusy(null);
      }
    },
    [toast],
  );
  return { busy, run };
}

import React, { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { Ionicons } from '@expo/vector-icons';
import Animated, {
  Easing,
  FadeOutUp,
  SlideInUp,
  useAnimatedStyle,
  useSharedValue,
  withDelay,
  withTiming,
} from 'react-native-reanimated';
import { colors, IconName, type } from '@/theme';
import { haptic } from '@/lib/platform';
import { ApiError } from '@/api/types';
import { Sheet } from './Sheet';
import { Field } from './Field';
import { GradientButton, Glass, GradientIcon } from './primitives';

/* ======================= Toast ======================= */
type ToastKind = 'success' | 'error' | 'info';
interface ToastItem {
  id: number;
  kind: ToastKind;
  title: string;
  message?: string;
}

/* ======================= Confirm ======================= */
interface ConfirmOptions {
  title: string;
  message?: string;
  confirmText?: string;
  danger?: boolean;
  icon?: IconName;
  reason?: { label: string; required?: boolean; placeholder?: string };
}
type ConfirmResult = { ok: boolean; reason: string };

interface OverlayCtx {
  toast: (kind: ToastKind, title: string, message?: string) => void;
  toastError: (e: unknown, fallback?: string) => void;
  confirm: (o: ConfirmOptions) => Promise<ConfirmResult>;
  celebrate: () => void;
}
const Ctx = createContext<OverlayCtx | null>(null);

export function OverlayProvider({ children }: { children: React.ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([]);
  const [confirmState, setConfirmState] = useState<(ConfirmOptions & { resolve: (r: ConfirmResult) => void }) | null>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [reason, setReason] = useState('');
  const [reasonErr, setReasonErr] = useState<string>();
  const [burst, setBurst] = useState(0);
  const seq = useRef(0);

  const toast = useCallback((kind: ToastKind, title: string, message?: string) => {
    const id = ++seq.current;
    if (kind === 'success') haptic.success();
    else if (kind === 'error') haptic.error();
    setToasts((t) => [...t.slice(-2), { id, kind, title, message }]);
    setTimeout(() => setToasts((t) => t.filter((x) => x.id !== id)), 3400);
  }, []);

  const toastError = useCallback(
    (e: unknown, fallback = 'Thao tác chưa thành công') => {
      const msg = e instanceof ApiError ? e.message : String((e as Error)?.message ?? e);
      toast('error', fallback, msg);
    },
    [toast],
  );

  const confirm = useCallback((o: ConfirmOptions) => {
    if (o.danger) haptic.warn();
    return new Promise<ConfirmResult>((resolve) => {
      setReason('');
      setReasonErr(undefined);
      setConfirmState({ ...o, resolve });
      setConfirmOpen(true);
    });
  }, []);

  const close = (ok: boolean) => {
    if (!confirmState) return;
    if (ok && confirmState.reason?.required && !reason.trim()) {
      setReasonErr('Vui lòng nhập lý do.');
      return;
    }
    confirmState.resolve({ ok, reason: reason.trim() });
    setConfirmOpen(false);
  };

  const celebrate = useCallback(() => {
    haptic.success();
    setBurst((b) => b + 1);
  }, []);

  const value = useMemo(() => ({ toast, toastError, confirm, celebrate }), [toast, toastError, confirm, celebrate]);

  return (
    <Ctx.Provider value={value}>
      {children}
      <ToastStack toasts={toasts} />
      {burst > 0 && <Confetti key={burst} />}
      <Sheet visible={confirmOpen} onClose={() => close(false)}>
        {confirmState && (
          <View style={{ alignItems: 'center', paddingTop: 4 }}>
            <GradientIcon
              icon={confirmState.icon ?? (confirmState.danger ? 'warning-outline' : 'help-circle-outline')}
              colors={confirmState.danger ? ['#FB7185', '#E11D48'] : ['#8B5CF6', '#22D3EE']}
              size={64}
            />
            <Text style={[type.h2, { marginTop: 16, textAlign: 'center' }]}>{confirmState.title}</Text>
            {confirmState.message && <Text style={[type.small, { marginTop: 8, textAlign: 'center', lineHeight: 20 }]}>{confirmState.message}</Text>}
            {confirmState.reason && (
              <Field
                label={confirmState.reason.label + (confirmState.reason.required ? ' *' : '')}
                value={reason}
                onChangeText={(t) => {
                  setReason(t);
                  setReasonErr(undefined);
                }}
                placeholder={confirmState.reason.placeholder}
                multiline
                error={reasonErr}
                style={{ alignSelf: 'stretch', marginTop: 18 }}
              />
            )}
            <View style={{ flexDirection: 'row', gap: 12, marginTop: 22, alignSelf: 'stretch' }}>
              <GradientButton title="Hủy" variant="ghost" onPress={() => close(false)} style={{ flex: 1 }} />
              <GradientButton
                title={confirmState.confirmText ?? 'Xác nhận'}
                variant={confirmState.danger ? 'danger' : 'solid'}
                onPress={() => close(true)}
                style={{ flex: 1 }}
              />
            </View>
          </View>
        )}
      </Sheet>
    </Ctx.Provider>
  );
}

export function useOverlay() {
  const c = useContext(Ctx);
  if (!c) throw new Error('useOverlay outside OverlayProvider');
  return c;
}

const toastMeta: Record<ToastKind, { icon: IconName; color: string }> = {
  success: { icon: 'checkmark-circle', color: colors.green },
  error: { icon: 'alert-circle', color: colors.red },
  info: { icon: 'information-circle', color: colors.cyan },
};

function ToastStack({ toasts }: { toasts: ToastItem[] }) {
  const insets = useSafeAreaInsets();
  return (
    <View pointerEvents="box-none" style={[StyleSheet.absoluteFill, { paddingTop: insets.top + 8, alignItems: 'center' }]}>
      {toasts.map((t) => (
        <Animated.View key={t.id} entering={SlideInUp.springify().damping(16)} exiting={FadeOutUp.duration(250)} style={{ width: '92%', maxWidth: 520, marginBottom: 8 }}>
          <Glass intensity={50} style={styles.toast} glow={toastMeta[t.kind].color}>
            <View style={[styles.toastIcon, { backgroundColor: toastMeta[t.kind].color + '26' }]}>
              <Ionicons name={toastMeta[t.kind].icon} size={22} color={toastMeta[t.kind].color} />
            </View>
            <View style={{ flex: 1 }}>
              <Text style={type.h3} accessibilityLiveRegion="polite">
                {t.title}
              </Text>
              {t.message && <Text style={[type.small, { marginTop: 2 }]}>{t.message}</Text>}
            </View>
          </Glass>
        </Animated.View>
      ))}
    </View>
  );
}

/* ======================= Confetti ======================= */
const CONFETTI_COLORS = ['#8B5CF6', '#22D3EE', '#F472B6', '#FBBF24', '#34D399', '#60A5FA', '#ffffff'];

function Piece({ i, width, height }: { i: number; width: number; height: number }) {
  const t = useSharedValue(0);
  const seed = useMemo(
    () => ({
      x: Math.random() * width,
      drift: (Math.random() - 0.5) * 160,
      rot: (Math.random() - 0.5) * 1080,
      delay: Math.random() * 300,
      dur: 1800 + Math.random() * 1400,
      w: 6 + Math.random() * 6,
      h: 10 + Math.random() * 8,
      round: i % 4 === 0,
      color: CONFETTI_COLORS[i % CONFETTI_COLORS.length],
    }),
    [i, width],
  );
  useEffect(() => {
    t.value = withDelay(seed.delay, withTiming(1, { duration: seed.dur, easing: Easing.out(Easing.quad) }));
  }, [seed, t]);
  const a = useAnimatedStyle(() => ({
    opacity: t.value < 0.85 ? 1 : (1 - t.value) / 0.15,
    transform: [
      { translateX: seed.x + seed.drift * t.value + Math.sin(t.value * 12 + i) * 18 },
      { translateY: -40 + (height + 80) * t.value },
      { rotate: `${seed.rot * t.value}deg` },
      { rotateY: `${t.value * 720}deg` },
    ],
  }));
  return (
    <Animated.View
      style={[
        { position: 'absolute', width: seed.w, height: seed.round ? seed.w : seed.h, borderRadius: seed.round ? seed.w : 2, backgroundColor: seed.color },
        a,
      ]}
    />
  );
}

function Confetti() {
  const { width, height } = useWindowDimensions();
  return (
    <View pointerEvents="none" style={StyleSheet.absoluteFill}>
      {Array.from({ length: 70 }, (_, i) => (
        <Piece key={i} i={i} width={width} height={height} />
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  toast: { flexDirection: 'row', alignItems: 'center', gap: 12, padding: 14, borderRadius: 20 },
  toastIcon: { width: 40, height: 40, borderRadius: 14, alignItems: 'center', justifyContent: 'center' },
});

import React, { useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Platform,
  Pressable,
  PressableProps,
  StyleProp,
  StyleSheet,
  Text,
  TextStyle,
  View,
  ViewStyle,
} from 'react-native';
import { BlurView } from 'expo-blur';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, {
  Easing,
  interpolate,
  useAnimatedStyle,
  useSharedValue,
  withDelay,
  withRepeat,
  withSequence,
  withSpring,
  withTiming,
} from 'react-native-reanimated';
import { colors, IconName, radius, StatusMeta, type } from '@/theme';
import { haptic } from '@/lib/platform';
import { initials } from '@/lib/format';

const APressable = Animated.createAnimatedComponent(Pressable);

/* ------------------------------------------------------------------ */
/* PressableScale: springy press feedback for anything tappable.       */
/* ------------------------------------------------------------------ */
export function PressableScale({
  children,
  style,
  scaleTo = 0.96,
  onPress,
  disabled,
  hapticStyle = 'tap',
  ...rest
}: PressableProps & { style?: StyleProp<ViewStyle>; scaleTo?: number; hapticStyle?: 'tap' | 'select' | 'none' }) {
  const s = useSharedValue(1);
  const a = useAnimatedStyle(() => ({ transform: [{ scale: s.value }] }));
  return (
    <APressable
      {...rest}
      disabled={disabled}
      onPressIn={(e) => {
        s.value = withSpring(scaleTo, { damping: 15, stiffness: 400 });
        rest.onPressIn?.(e);
      }}
      onPressOut={(e) => {
        s.value = withSpring(1, { damping: 12, stiffness: 300 });
        rest.onPressOut?.(e);
      }}
      onPress={(e) => {
        if (hapticStyle !== 'none') haptic[hapticStyle]();
        onPress?.(e);
      }}
      style={[a, style as object]}
    >
      {children as React.ReactNode}
    </APressable>
  );
}

/* ------------------------------------------------------------------ */
/* Glass card                                                           */
/* ------------------------------------------------------------------ */
export function Glass({
  children,
  style,
  intensity = 24,
  glow,
}: {
  children?: React.ReactNode;
  style?: StyleProp<ViewStyle>;
  intensity?: number;
  glow?: string;
}) {
  return (
    <View
      style={[
        styles.glass,
        glow && Platform.OS !== 'android' ? { shadowColor: glow, shadowOpacity: 0.45, shadowRadius: 24, shadowOffset: { width: 0, height: 8 } } : null,
        style,
      ]}
    >
      {Platform.OS !== 'android' && <BlurView intensity={intensity} tint="dark" style={StyleSheet.absoluteFill} />}
      <LinearGradient
        colors={['rgba(255,255,255,0.09)', 'rgba(255,255,255,0.02)']}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
        style={StyleSheet.absoluteFill}
      />
      {children}
    </View>
  );
}

/* ------------------------------------------------------------------ */
/* Gradient button with shimmer sweep                                  */
/* ------------------------------------------------------------------ */
export function GradientButton({
  title,
  onPress,
  icon,
  loading,
  disabled,
  colors: grad = ['#8B5CF6', '#6366F1', '#22D3EE'],
  variant = 'solid',
  style,
  small,
}: {
  title: string;
  onPress?: () => void;
  icon?: IconName;
  loading?: boolean;
  disabled?: boolean;
  colors?: readonly [string, string, ...string[]];
  variant?: 'solid' | 'ghost' | 'danger';
  style?: StyleProp<ViewStyle>;
  small?: boolean;
}) {
  const shimmer = useSharedValue(0);
  const [w, setW] = useState(0);
  useEffect(() => {
    if (variant !== 'solid') return;
    shimmer.value = withRepeat(
      withSequence(withTiming(1, { duration: 1400, easing: Easing.inOut(Easing.quad) }), withDelay(1800, withTiming(0, { duration: 0 }))),
      -1,
    );
  }, [shimmer, variant]);
  const shimmerStyle = useAnimatedStyle(() => ({
    transform: [{ translateX: interpolate(shimmer.value, [0, 1], [-120, w + 120]) }, { rotate: '20deg' }],
  }));
  const isDisabled = disabled || loading;
  const gradColors = variant === 'danger' ? (['#FB7185', '#E11D48'] as const) : grad;
  const h = small ? 42 : 54;
  return (
    <PressableScale
      onPress={onPress}
      disabled={isDisabled}
      hapticStyle="tap"
      style={[{ opacity: isDisabled && !loading ? 0.5 : 1, borderRadius: radius.lg }, style]}
      accessibilityRole="button"
      accessibilityLabel={title}
      accessibilityState={{ disabled: !!isDisabled, busy: !!loading }}
    >
      <View
        onLayout={(e) => setW(e.nativeEvent.layout.width)}
        style={[
          styles.btn,
          { height: h },
          variant === 'ghost' && { backgroundColor: colors.surfaceStrong, borderWidth: 1, borderColor: colors.borderStrong },
        ]}
      >
        {variant !== 'ghost' && (
          <LinearGradient colors={gradColors} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={StyleSheet.absoluteFill} />
        )}
        {variant === 'solid' && (
          <Animated.View style={[styles.shimmer, shimmerStyle]} pointerEvents="none">
            <LinearGradient
              colors={['transparent', 'rgba(255,255,255,0.35)', 'transparent']}
              start={{ x: 0, y: 0.5 }}
              end={{ x: 1, y: 0.5 }}
              style={StyleSheet.absoluteFill}
            />
          </Animated.View>
        )}
        {loading ? (
          <ActivityIndicator color="#fff" />
        ) : (
          <View style={styles.row}>
            {icon && <Ionicons name={icon} size={small ? 17 : 20} color="#fff" style={{ marginRight: 8 }} />}
            <Text style={[styles.btnText, small && { fontSize: 14 }]}>{title}</Text>
          </View>
        )}
      </View>
    </PressableScale>
  );
}

/* ------------------------------------------------------------------ */
/* Badges, chips, avatar, icon button                                  */
/* ------------------------------------------------------------------ */
export function Badge({ meta, size = 'md' }: { meta: StatusMeta; size?: 'sm' | 'md' }) {
  const pulse = useSharedValue(0);
  const live = meta.icon === 'radio-button-on' || meta.icon === 'rocket-outline' || meta.icon === 'hourglass-outline';
  useEffect(() => {
    if (live) pulse.value = withRepeat(withTiming(1, { duration: 1200 }), -1, true);
  }, [live, pulse]);
  const dot = useAnimatedStyle(() => ({ opacity: live ? 0.4 + pulse.value * 0.6 : 1, transform: [{ scale: live ? 0.8 + pulse.value * 0.4 : 1 }] }));
  return (
    <View
      style={[styles.badge, { backgroundColor: meta.color + '22', borderColor: meta.color + '55' }, size === 'sm' && { paddingVertical: 3, paddingHorizontal: 8 }]}
      accessibilityLabel={`Trạng thái: ${meta.label}`}
    >
      <Animated.View style={dot}>
        <Ionicons name={meta.icon} size={size === 'sm' ? 11 : 13} color={meta.color} />
      </Animated.View>
      <Text style={[styles.badgeText, { color: meta.color }, size === 'sm' && { fontSize: 11 }]}>{meta.label}</Text>
    </View>
  );
}

export function Chip({ label, active, onPress, icon }: { label: string; active?: boolean; onPress?: () => void; icon?: IconName }) {
  const p = useSharedValue(active ? 1 : 0);
  useEffect(() => {
    p.value = withTiming(active ? 1 : 0, { duration: 220 });
  }, [active, p]);
  const a = useAnimatedStyle(() => ({ opacity: p.value }));
  return (
    <PressableScale onPress={onPress} hapticStyle="select" style={styles.chip} accessibilityRole="button" accessibilityState={{ selected: !!active }}>
      <Animated.View style={[StyleSheet.absoluteFill, a]}>
        <LinearGradient colors={['#8B5CF6', '#6366F1']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={StyleSheet.absoluteFill} />
      </Animated.View>
      {icon && <Ionicons name={icon} size={14} color={active ? '#fff' : colors.textDim} style={{ marginRight: 6 }} />}
      <Text style={{ color: active ? '#fff' : colors.textDim, fontWeight: '600', fontSize: 13 }}>{label}</Text>
    </PressableScale>
  );
}

export function Avatar({ name, size = 44, gradient = ['#8B5CF6', '#22D3EE'] }: { name: string; size?: number; gradient?: readonly [string, string] }) {
  return (
    <LinearGradient colors={gradient} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={{ width: size, height: size, borderRadius: size / 2, padding: 2 }}>
      <View style={{ flex: 1, borderRadius: size / 2, backgroundColor: colors.bg2, alignItems: 'center', justifyContent: 'center' }}>
        <Text style={{ color: colors.text, fontWeight: '800', fontSize: size * 0.36 }}>{initials(name)}</Text>
      </View>
    </LinearGradient>
  );
}

export function IconButton({ icon, onPress, label, color = colors.text }: { icon: IconName; onPress?: () => void; label: string; color?: string }) {
  return (
    <PressableScale onPress={onPress} style={styles.iconBtn} accessibilityRole="button" accessibilityLabel={label} scaleTo={0.88}>
      <Ionicons name={icon} size={20} color={color} />
    </PressableScale>
  );
}

export function GradientIcon({ icon, colors: c, size = 44 }: { icon: IconName; colors: readonly [string, string]; size?: number }) {
  return (
    <LinearGradient colors={c} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={{ width: size, height: size, borderRadius: size * 0.32, alignItems: 'center', justifyContent: 'center' }}>
      <Ionicons name={icon} size={size * 0.5} color="#fff" />
    </LinearGradient>
  );
}

export function SectionTitle({ title, action, onAction }: { title: string; action?: string; onAction?: () => void }) {
  return (
    <View style={[styles.row, { justifyContent: 'space-between', marginTop: 26, marginBottom: 12 }]}>
      <Text style={type.h2}>{title}</Text>
      {action && (
        <PressableScale onPress={onAction} accessibilityRole="button">
          <Text style={{ color: colors.cyan, fontWeight: '700' }}>{action} →</Text>
        </PressableScale>
      )}
    </View>
  );
}

export function InfoRow({ icon, label, value, valueStyle }: { icon: IconName; label: string; value: string; valueStyle?: StyleProp<TextStyle> }) {
  return (
    <View style={[styles.row, { paddingVertical: 10 }]}>
      <View style={styles.infoIcon}>
        <Ionicons name={icon} size={16} color={colors.textDim} />
      </View>
      <Text style={[type.small, { flex: 1 }]}>{label}</Text>
      <Text style={[{ color: colors.text, fontWeight: '600', maxWidth: '60%', textAlign: 'right' }, valueStyle]}>{value}</Text>
    </View>
  );
}

/* ------------------------------------------------------------------ */
/* Animated number counter                                              */
/* ------------------------------------------------------------------ */
export function CountUp({ value, decimals = 0, style, duration = 1100, suffix = '' }: { value: number; decimals?: number; style?: StyleProp<TextStyle>; duration?: number; suffix?: string }) {
  const [v, setV] = useState(0);
  useEffect(() => {
    let raf = 0;
    const start = Date.now();
    const from = 0;
    const tick = () => {
      const p = Math.min(1, (Date.now() - start) / duration);
      const eased = 1 - Math.pow(1 - p, 4);
      setV(from + (value - from) * eased);
      if (p < 1) raf = requestAnimationFrame(tick);
    };
    raf = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(raf);
  }, [value, duration]);
  return (
    <Text style={style}>
      {v.toFixed(decimals)}
      {suffix}
    </Text>
  );
}

/* ------------------------------------------------------------------ */
/* Skeleton shimmer                                                    */
/* ------------------------------------------------------------------ */
export function Skeleton({ height = 16, width = '100%', radius: r = 8, style }: { height?: number; width?: number | `${number}%`; radius?: number; style?: StyleProp<ViewStyle> }) {
  const t = useSharedValue(0);
  useEffect(() => {
    t.value = withRepeat(withTiming(1, { duration: 1200, easing: Easing.linear }), -1);
  }, [t]);
  const a = useAnimatedStyle(() => ({ transform: [{ translateX: interpolate(t.value, [0, 1], [-200, 400]) }] }));
  return (
    <View style={[{ height, width, borderRadius: r, backgroundColor: 'rgba(255,255,255,0.06)', overflow: 'hidden' }, style]}>
      <Animated.View style={[{ width: 160, height: '100%' }, a]}>
        <LinearGradient colors={['transparent', 'rgba(255,255,255,0.08)', 'transparent']} start={{ x: 0, y: 0.5 }} end={{ x: 1, y: 0.5 }} style={{ flex: 1 }} />
      </Animated.View>
    </View>
  );
}

export function SkeletonList({ count = 4, height = 110 }: { count?: number; height?: number }) {
  return (
    <View style={{ gap: 14 }}>
      {Array.from({ length: count }, (_, i) => (
        <Glass key={i} style={{ padding: 16, gap: 10, height }}>
          <Skeleton width="60%" height={18} />
          <Skeleton width="40%" height={12} />
          <Skeleton width="80%" height={12} />
        </Glass>
      ))}
    </View>
  );
}

/* ------------------------------------------------------------------ */
/* Empty & error states with a floating icon                           */
/* ------------------------------------------------------------------ */
function Floating({ children }: { children: React.ReactNode }) {
  const y = useSharedValue(0);
  useEffect(() => {
    y.value = withRepeat(withTiming(1, { duration: 1800, easing: Easing.inOut(Easing.sin) }), -1, true);
  }, [y]);
  const a = useAnimatedStyle(() => ({ transform: [{ translateY: -8 * y.value }, { rotate: `${(y.value - 0.5) * 8}deg` }] }));
  return <Animated.View style={a}>{children}</Animated.View>;
}

export function EmptyState({ icon, title, message, action, onAction }: { icon: IconName; title: string; message?: string; action?: string; onAction?: () => void }) {
  return (
    <View style={styles.empty}>
      <Floating>
        <GradientIcon icon={icon} colors={['#8B5CF6', '#22D3EE']} size={76} />
      </Floating>
      <Text style={[type.h2, { marginTop: 20, textAlign: 'center' }]}>{title}</Text>
      {message && <Text style={[type.small, { textAlign: 'center', marginTop: 8, lineHeight: 20 }]}>{message}</Text>}
      {action && <GradientButton title={action} onPress={onAction} small style={{ marginTop: 20, minWidth: 180 }} />}
    </View>
  );
}

export function ErrorState({ message, onRetry, status }: { message: string; onRetry?: () => void; status?: number }) {
  const icon: IconName = status === 403 ? 'lock-closed-outline' : status === 0 ? 'cloud-offline-outline' : 'alert-circle-outline';
  return (
    <View style={styles.empty}>
      <Floating>
        <GradientIcon icon={icon} colors={['#FB7185', '#F472B6']} size={76} />
      </Floating>
      <Text style={[type.h2, { marginTop: 20, textAlign: 'center' }]}>{status === 403 ? 'Không có quyền truy cập' : 'Ôi, có lỗi rồi'}</Text>
      <Text style={[type.small, { textAlign: 'center', marginTop: 8, lineHeight: 20 }]}>{message}</Text>
      {onRetry && <GradientButton title="Thử lại" icon="refresh" onPress={onRetry} small variant="ghost" style={{ marginTop: 20, minWidth: 160 }} />}
    </View>
  );
}

/* ------------------------------------------------------------------ */
/* Animated horizontal bar (quota, hours …)                            */
/* ------------------------------------------------------------------ */
export function Bar({ progress, colors: c = ['#8B5CF6', '#22D3EE'], height = 8, delay = 0 }: { progress: number; colors?: readonly [string, string]; height?: number; delay?: number }) {
  const p = useSharedValue(0);
  useEffect(() => {
    p.value = withDelay(delay, withSpring(Math.max(0, Math.min(1, progress)), { damping: 18, stiffness: 90 }));
  }, [progress, delay, p]);
  const a = useAnimatedStyle(() => ({ width: `${p.value * 100}%` }));
  return (
    <View style={{ height, borderRadius: height, backgroundColor: 'rgba(255,255,255,0.08)', overflow: 'hidden' }}>
      <Animated.View style={[{ height: '100%', borderRadius: height, overflow: 'hidden' }, a]}>
        <LinearGradient colors={c} start={{ x: 0, y: 0 }} end={{ x: 1, y: 0 }} style={StyleSheet.absoluteFill} />
      </Animated.View>
    </View>
  );
}

export const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center' },
  glass: {
    borderRadius: radius.lg,
    borderWidth: 1,
    borderColor: colors.border,
    backgroundColor: Platform.OS === 'android' ? 'rgba(22,24,48,0.88)' : 'rgba(18,20,42,0.45)',
    overflow: 'hidden',
  },
  btn: { borderRadius: radius.lg, overflow: 'hidden', alignItems: 'center', justifyContent: 'center', paddingHorizontal: 20 },
  btnText: { color: '#fff', fontWeight: '800', fontSize: 16, letterSpacing: 0.2 },
  shimmer: { position: 'absolute', top: -20, bottom: -20, width: 60 },
  badge: { flexDirection: 'row', alignItems: 'center', gap: 5, paddingHorizontal: 10, paddingVertical: 5, borderRadius: radius.pill, borderWidth: 1, alignSelf: 'flex-start' },
  badgeText: { fontSize: 12, fontWeight: '700' },
  chip: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 14,
    paddingVertical: 9,
    borderRadius: radius.pill,
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.border,
    overflow: 'hidden',
  },
  iconBtn: {
    width: 42,
    height: 42,
    borderRadius: 21,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.surfaceStrong,
    borderWidth: 1,
    borderColor: colors.border,
  },
  infoIcon: { width: 30, height: 30, borderRadius: 10, backgroundColor: colors.surface, alignItems: 'center', justifyContent: 'center', marginRight: 12 },
  empty: { alignItems: 'center', paddingVertical: 48, paddingHorizontal: 24 },
});

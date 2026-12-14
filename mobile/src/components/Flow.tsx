import React, { useEffect } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import Animated, { FadeInLeft, useAnimatedStyle, useSharedValue, withDelay, withRepeat, withSpring, withTiming } from 'react-native-reanimated';
import { colors, IconName, type } from '@/theme';

/* ------------------------------------------------------------------ */
/* Horizontal lifecycle stepper (Placement)                            */
/* ------------------------------------------------------------------ */
export function Stepper({ steps, current, failed }: { steps: { label: string; icon: IconName }[]; current: number; failed?: boolean }) {
  const p = useSharedValue(0);
  const pulse = useSharedValue(0);
  useEffect(() => {
    p.value = withDelay(200, withSpring(current / Math.max(1, steps.length - 1), { damping: 20, stiffness: 60 }));
    pulse.value = withRepeat(withTiming(1, { duration: 1100 }), -1, true);
  }, [current, steps.length, p, pulse]);
  const line = useAnimatedStyle(() => ({ width: `${p.value * 100}%` }));
  const halo = useAnimatedStyle(() => ({ transform: [{ scale: 1 + pulse.value * 0.5 }], opacity: 0.6 - pulse.value * 0.6 }));

  return (
    <View>
      <View style={{ position: 'absolute', left: 32, right: 32, height: 4, top: 16, borderRadius: 2, backgroundColor: 'rgba(255,255,255,0.08)' }}>
        <Animated.View style={[{ height: 4, borderRadius: 2, overflow: 'hidden' }, line]}>
          <LinearGradient colors={failed ? ['#FB7185', '#E11D48'] : ['#8B5CF6', '#22D3EE']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 0 }} style={StyleSheet.absoluteFill} />
        </Animated.View>
      </View>
      <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
        {steps.map((s, i) => {
          const done = i < current;
          const active = i === current;
          return (
            <View key={s.label} style={{ alignItems: 'center', width: 64 }}>
              <View style={{ width: 36, height: 36, alignItems: 'center', justifyContent: 'center' }}>
                {active && !failed && <Animated.View style={[styles.halo, halo]} />}
                {done || active ? (
                  <LinearGradient
                    colors={failed && active ? ['#FB7185', '#E11D48'] : ['#8B5CF6', '#22D3EE']}
                    style={styles.dot}
                  >
                    <Ionicons name={done ? 'checkmark' : s.icon} size={17} color="#fff" />
                  </LinearGradient>
                ) : (
                  <View style={[styles.dot, { backgroundColor: colors.bg2, borderWidth: 1.5, borderColor: colors.borderStrong }]}>
                    <Ionicons name={s.icon} size={15} color={colors.textMuted} />
                  </View>
                )}
              </View>
              <Text style={[styles.stepLabel, { color: active ? colors.text : done ? colors.textDim : colors.textMuted }]} numberOfLines={2}>
                {s.label}
              </Text>
            </View>
          );
        })}
      </View>
    </View>
  );
}

/* ------------------------------------------------------------------ */
/* Vertical timeline (Application history)                             */
/* ------------------------------------------------------------------ */
export function Timeline({ items }: { items: { title: string; time?: string; note?: string | null; color: string; icon: IconName; pending?: boolean }[] }) {
  return (
    <View>
      {items.map((it, i) => (
        <Animated.View key={i} entering={FadeInLeft.delay(120 + i * 110).springify()} style={{ flexDirection: 'row' }}>
          <View style={{ alignItems: 'center', width: 34 }}>
            <View style={[styles.tlDot, { backgroundColor: it.pending ? 'transparent' : it.color + '33', borderColor: it.color }, it.pending && { borderStyle: 'dashed' }]}>
              <Ionicons name={it.icon} size={14} color={it.color} />
            </View>
            {i < items.length - 1 && <View style={[styles.tlLine, it.pending && { opacity: 0.3 }]} />}
          </View>
          <View style={{ flex: 1, paddingLeft: 12, paddingBottom: i < items.length - 1 ? 20 : 0 }}>
            <Text style={[type.h3, it.pending && { color: colors.textMuted }]}>{it.title}</Text>
            {it.time && <Text style={[type.small, { marginTop: 2 }]}>{it.time}</Text>}
            {it.note && (
              <View style={styles.tlNote}>
                <Text style={{ color: colors.textDim, fontStyle: 'italic', lineHeight: 20 }}>“{it.note}”</Text>
              </View>
            )}
          </View>
        </Animated.View>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  dot: { width: 36, height: 36, borderRadius: 18, alignItems: 'center', justifyContent: 'center' },
  halo: { position: 'absolute', width: 36, height: 36, borderRadius: 18, backgroundColor: '#8B5CF6' },
  stepLabel: { fontSize: 11, fontWeight: '600', textAlign: 'center', marginTop: 8 },
  tlDot: { width: 30, height: 30, borderRadius: 15, borderWidth: 1.5, alignItems: 'center', justifyContent: 'center' },
  tlLine: { width: 2, flex: 1, backgroundColor: colors.borderStrong, marginVertical: 4, borderRadius: 1 },
  tlNote: { marginTop: 8, padding: 12, borderRadius: 12, backgroundColor: colors.surface, borderLeftWidth: 3, borderLeftColor: colors.primary },
});

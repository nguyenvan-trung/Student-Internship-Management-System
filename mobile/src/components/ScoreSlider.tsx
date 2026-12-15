import React, { useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { LinearGradient } from 'expo-linear-gradient';
import { GestureDetector, usePanGesture } from 'react-native-gesture-handler';
import Animated, { useAnimatedStyle, useSharedValue, withSpring } from 'react-native-reanimated';
import { colors, IconName, type } from '@/theme';
import { Ionicons } from '@expo/vector-icons';
import { haptic } from '@/lib/platform';

const scoreColor = (v: number) => (v >= 8 ? colors.green : v >= 5 ? colors.amber : colors.red);

/** 0–10 score slider (step 0.5) with drag, tap-to-jump, haptic ticks and a springy thumb. */
export function ScoreSlider({
  label,
  weight,
  icon,
  value,
  onChange,
  disabled,
}: {
  label: string;
  weight: string;
  icon: IconName;
  value: number;
  onChange: (v: number) => void;
  disabled?: boolean;
}) {
  const [w, setW] = useState(0);
  const x = useSharedValue(0);
  const grow = useSharedValue(1);
  const last = useRef(value);

  useEffect(() => {
    if (w > 0) x.value = withSpring((value / 10) * w, { damping: 18, stiffness: 220 });
  }, [value, w, x]);

  const setFromX = (px: number) => {
    if (w <= 0) return;
    const v = Math.round(Math.max(0, Math.min(1, px / w)) * 20) / 2;
    if (v !== last.current) {
      last.current = v;
      haptic.select();
      onChange(v);
    }
  };

  const pan = usePanGesture({
    enabled: !disabled,
    runOnJS: true,
    minDistance: 0,
    onBegin: (e) => {
      grow.value = withSpring(1.35);
      setFromX(e.x);
    },
    onUpdate: (e) => setFromX(e.x),
    onFinalize: () => {
      grow.value = withSpring(1);
    },
  });

  const fill = useAnimatedStyle(() => ({ width: x.value }));
  const thumb = useAnimatedStyle(() => ({ transform: [{ translateX: x.value - 14 }, { scale: grow.value }] }));
  const c = scoreColor(value);

  return (
    <View style={{ marginBottom: 22, opacity: disabled ? 0.7 : 1 }}>
      <View style={{ flexDirection: 'row', alignItems: 'center', marginBottom: 14 }}>
        <View style={[styles.icon, { backgroundColor: c + '22' }]}>
          <Ionicons name={icon} size={18} color={c} />
        </View>
        <View style={{ flex: 1, marginLeft: 12 }}>
          <Text style={type.h3}>{label}</Text>
          <Text style={type.small}>Trọng số {weight}</Text>
        </View>
        <Text style={[styles.value, { color: c }]} accessibilityLabel={`${label}: ${value} điểm`}>
          {value.toFixed(1)}
        </Text>
      </View>
      <GestureDetector gesture={pan}>
        <View style={styles.hit} onLayout={(e) => setW(e.nativeEvent.layout.width)} accessibilityRole="adjustable">
          <View style={styles.track}>
            <Animated.View style={[styles.fill, fill]}>
              <LinearGradient colors={['#FB7185', '#FBBF24', '#34D399']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 0 }} style={[StyleSheet.absoluteFill, { width: w }]} />
            </Animated.View>
          </View>
          {Array.from({ length: 11 }, (_, i) => (
            <View key={i} style={[styles.tick, { left: (i / 10) * w - 1, backgroundColor: i <= value ? 'rgba(255,255,255,0.5)' : 'rgba(255,255,255,0.15)' }]} />
          ))}
          <Animated.View style={[styles.thumb, { borderColor: c, shadowColor: c }, thumb]} />
        </View>
      </GestureDetector>
    </View>
  );
}

const styles = StyleSheet.create({
  icon: { width: 36, height: 36, borderRadius: 12, alignItems: 'center', justifyContent: 'center' },
  value: { fontSize: 28, fontWeight: '800', fontVariant: ['tabular-nums'] },
  hit: { height: 36, justifyContent: 'center' },
  track: { height: 8, borderRadius: 4, backgroundColor: 'rgba(255,255,255,0.08)', overflow: 'hidden' },
  fill: { height: 8, overflow: 'hidden', borderRadius: 4 },
  tick: { position: 'absolute', top: 26, width: 2, height: 6, borderRadius: 1 },
  thumb: {
    position: 'absolute',
    width: 28,
    height: 28,
    borderRadius: 14,
    backgroundColor: '#fff',
    borderWidth: 4,
    shadowOpacity: 0.8,
    shadowRadius: 10,
    shadowOffset: { width: 0, height: 0 },
    elevation: 6,
  },
});

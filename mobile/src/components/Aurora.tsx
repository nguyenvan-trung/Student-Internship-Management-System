import React, { useEffect } from 'react';
import { StyleSheet, useWindowDimensions, View } from 'react-native';
import { LinearGradient } from 'expo-linear-gradient';
import Animated, {
  Easing,
  ReduceMotion,
  useAnimatedStyle,
  useSharedValue,
  withDelay,
  withRepeat,
  withSequence,
  withTiming,
} from 'react-native-reanimated';
import { colors } from '@/theme';

type BlobProps = { color: [string, string]; size: number; x: number; y: number; dx: number; dy: number; duration: number };

function Blob({ color, size, x, y, dx, dy, duration }: BlobProps) {
  const t = useSharedValue(0);
  useEffect(() => {
    t.value = withRepeat(
      withTiming(1, { duration, easing: Easing.inOut(Easing.sin), reduceMotion: ReduceMotion.System }),
      -1,
      true,
    );
  }, [duration, t]);
  const style = useAnimatedStyle(() => ({
    transform: [
      { translateX: x + dx * t.value },
      { translateY: y + dy * t.value },
      { scale: 1 + 0.18 * t.value },
      { rotate: `${t.value * 40}deg` },
    ],
  }));
  return (
    <Animated.View style={[{ position: 'absolute', width: size, height: size, borderRadius: size / 2, opacity: 0.45 }, style]}>
      <LinearGradient colors={color} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={{ flex: 1, borderRadius: size / 2 }} />
    </Animated.View>
  );
}

function Star({ x, y, delay, size }: { x: number; y: number; delay: number; size: number }) {
  const o = useSharedValue(0.1);
  useEffect(() => {
    o.value = withDelay(
      delay,
      withRepeat(withSequence(withTiming(0.9, { duration: 1400 }), withTiming(0.1, { duration: 1800 })), -1, false),
    );
  }, [delay, o]);
  const s = useAnimatedStyle(() => ({ opacity: o.value }));
  return (
    <Animated.View
      style={[{ position: 'absolute', left: x, top: y, width: size, height: size, borderRadius: size, backgroundColor: '#fff' }, s]}
    />
  );
}

const STARS = Array.from({ length: 28 }, (_, i) => ({
  x: (i * 137.5) % 100,
  y: (i * 61.8) % 100,
  delay: (i * 233) % 3000,
  size: i % 5 === 0 ? 2.5 : 1.5,
}));

/** Living aurora background: drifting gradient blobs + twinkling stars under a dark veil. */
export function Aurora({ intensity = 1 }: { intensity?: number }) {
  const { width, height } = useWindowDimensions();
  return (
    <View style={[StyleSheet.absoluteFill, { backgroundColor: colors.bg, overflow: 'hidden' }]} pointerEvents="none">
      <View style={[StyleSheet.absoluteFill, { opacity: intensity }]}>
        <Blob color={['#7C3AED', '#4F46E5']} size={width * 1.1} x={-width * 0.45} y={-width * 0.55} dx={60} dy={40} duration={9000} />
        <Blob color={['#06B6D4', '#3B82F6']} size={width * 0.9} x={width * 0.45} y={height * 0.18} dx={-70} dy={60} duration={11000} />
        <Blob color={['#EC4899', '#8B5CF6']} size={width * 0.8} x={-width * 0.2} y={height * 0.62} dx={80} dy={-50} duration={13000} />
      </View>
      <LinearGradient
        colors={['rgba(7,8,20,0.35)', 'rgba(7,8,20,0.78)', 'rgba(7,8,20,0.95)']}
        locations={[0, 0.45, 1]}
        style={StyleSheet.absoluteFill}
      />
      {STARS.map((s, i) => (
        <Star key={i} x={(s.x / 100) * width} y={(s.y / 100) * height} delay={s.delay} size={s.size} />
      ))}
    </View>
  );
}

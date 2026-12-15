import React from 'react';
import { Platform, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { BlurView } from 'expo-blur';
import { router } from 'expo-router';
import Animated, { Extrapolation, interpolate, useAnimatedScrollHandler, useAnimatedStyle, useSharedValue } from 'react-native-reanimated';
import { colors, type } from '@/theme';
import { IconButton } from './primitives';

/**
 * Standard screen: large title that shrinks into a frosted top bar as you scroll,
 * optional back button, right accessory and pull-to-refresh.
 */
export function Screen({
  title,
  subtitle,
  back,
  right,
  children,
  refreshing,
  onRefresh,
  footer,
  tabBarSpace = false,
}: {
  title: string;
  subtitle?: string;
  back?: boolean;
  right?: React.ReactNode;
  children: React.ReactNode;
  refreshing?: boolean;
  onRefresh?: () => void;
  footer?: React.ReactNode;
  tabBarSpace?: boolean;
}) {
  const insets = useSafeAreaInsets();
  const y = useSharedValue(0);
  const onScroll = useAnimatedScrollHandler((e) => {
    y.value = e.contentOffset.y;
  });

  const barStyle = useAnimatedStyle(() => ({ opacity: interpolate(y.value, [30, 80], [0, 1], Extrapolation.CLAMP) }));
  const smallTitle = useAnimatedStyle(() => ({
    opacity: interpolate(y.value, [50, 90], [0, 1], Extrapolation.CLAMP),
    transform: [{ translateY: interpolate(y.value, [50, 90], [8, 0], Extrapolation.CLAMP) }],
  }));
  const bigTitle = useAnimatedStyle(() => ({
    opacity: interpolate(y.value, [0, 70], [1, 0], Extrapolation.CLAMP),
    transform: [
      { translateY: interpolate(y.value, [-100, 0, 100], [30, 0, -20], Extrapolation.CLAMP) },
      { scale: interpolate(y.value, [-100, 0], [1.12, 1], Extrapolation.CLAMP) },
    ],
  }));

  const topH = insets.top + 56;

  return (
    <View style={{ flex: 1 }}>
      <Animated.ScrollView
        onScroll={onScroll}
        scrollEventThrottle={16}
        showsVerticalScrollIndicator={false}
        keyboardShouldPersistTaps="handled"
        contentContainerStyle={{ paddingTop: topH + 4, paddingHorizontal: 20, paddingBottom: (tabBarSpace ? 120 : 40) + insets.bottom + (footer ? 140 : 0) }}
        refreshControl={
          onRefresh ? <RefreshControl refreshing={!!refreshing} onRefresh={onRefresh} tintColor="#A78BFA" colors={['#8B5CF6']} progressViewOffset={topH} /> : undefined
        }
      >
        <Animated.View style={[{ marginBottom: 18, transformOrigin: 'left' } as object, bigTitle]}>
          <Text style={type.hero} accessibilityRole="header">
            {title}
          </Text>
          {subtitle && <Text style={[type.small, { marginTop: 6, fontSize: 14 }]}>{subtitle}</Text>}
        </Animated.View>
        {children}
      </Animated.ScrollView>

      <View style={[styles.top, { height: topH, paddingTop: insets.top }]} pointerEvents="box-none">
        <Animated.View style={[StyleSheet.absoluteFill, barStyle]} pointerEvents="none">
          {Platform.OS !== 'android' ? (
            <BlurView intensity={60} tint="dark" style={StyleSheet.absoluteFill} />
          ) : (
            <View style={[StyleSheet.absoluteFill, { backgroundColor: 'rgba(10,11,28,0.96)' }]} />
          )}
          <View style={styles.hairline} />
        </Animated.View>
        <View style={styles.topRow} pointerEvents="box-none">
          <View style={{ width: 42 }}>{back && <IconButton icon="chevron-back" label="Quay lại" onPress={() => (router.canGoBack() ? router.back() : router.replace('/'))} />}</View>
          <Animated.Text numberOfLines={1} style={[type.h3, { flex: 1, textAlign: 'center', marginHorizontal: 8 }, smallTitle]}>
            {title}
          </Animated.Text>
          <View style={{ minWidth: 42, alignItems: 'flex-end' }}>{right}</View>
        </View>
      </View>

      {footer && <View style={[styles.footer, { paddingBottom: insets.bottom + 14 }]}>{footer}</View>}
    </View>
  );
}

const styles = StyleSheet.create({
  top: { position: 'absolute', top: 0, left: 0, right: 0 },
  topRow: { flex: 1, flexDirection: 'row', alignItems: 'center', paddingHorizontal: 16 },
  hairline: { position: 'absolute', left: 0, right: 0, bottom: 0, height: StyleSheet.hairlineWidth, backgroundColor: colors.borderStrong },
  footer: {
    position: 'absolute',
    left: 0,
    right: 0,
    bottom: 0,
    paddingHorizontal: 20,
    paddingTop: 14,
    backgroundColor: 'rgba(7,8,20,0.92)',
    borderTopWidth: StyleSheet.hairlineWidth,
    borderTopColor: colors.borderStrong,
  },
});

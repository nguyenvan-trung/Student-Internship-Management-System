import React, { useEffect, useState } from 'react';
import { Platform, StyleSheet, Text, View } from 'react-native';
import type { Tabs } from 'expo-router';

type BottomTabBarProps = Parameters<NonNullable<React.ComponentProps<typeof Tabs>['tabBar']>>[0];
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { BlurView } from 'expo-blur';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, { useAnimatedStyle, useSharedValue, withSequence, withSpring } from 'react-native-reanimated';
import { colors, IconName } from '@/theme';
import { PressableScale } from './primitives';

export type TabDef = { name: string; label: string; icon: IconName; iconActive: IconName };

function TabItem({ def, focused, onPress }: { def: TabDef; focused: boolean; onPress: () => void }) {
  const bounce = useSharedValue(1);
  useEffect(() => {
    if (focused) bounce.value = withSequence(withSpring(1.25, { damping: 6, stiffness: 400 }), withSpring(1, { damping: 10 }));
  }, [focused, bounce]);
  const a = useAnimatedStyle(() => ({ transform: [{ scale: bounce.value }] }));
  return (
    <PressableScale
      onPress={onPress}
      hapticStyle="select"
      scaleTo={0.9}
      style={styles.item}
      accessibilityRole="tab"
      accessibilityLabel={def.label}
      accessibilityState={{ selected: focused }}
    >
      <Animated.View style={a}>
        <Ionicons name={focused ? def.iconActive : def.icon} size={22} color={focused ? '#fff' : colors.textMuted} />
      </Animated.View>
      <Text style={[styles.label, { color: focused ? '#fff' : colors.textMuted }]} numberOfLines={1}>
        {def.label}
      </Text>
    </PressableScale>
  );
}

/** Floating frosted tab bar with a springy gradient pill that glides between tabs. */
export function GlassTabBar({ state, emitter, navigateToTab, tabs }: BottomTabBarProps & { tabs: TabDef[] }) {
  const insets = useSafeAreaInsets();
  const [w, setW] = useState(0);
  const visible = tabs.filter((t) => state.routes.some((r) => r.name === t.name));
  const activeName = state.routes[state.index]?.name;
  const activeIdx = Math.max(0, visible.findIndex((t) => t.name === activeName));
  const itemW = visible.length ? w / visible.length : 0;
  const x = useSharedValue(0);
  useEffect(() => {
    x.value = withSpring(activeIdx * itemW, { damping: 16, stiffness: 180, mass: 0.8 });
  }, [activeIdx, itemW, x]);
  const pill = useAnimatedStyle(() => ({ transform: [{ translateX: x.value }] }));

  return (
    <View style={[styles.wrap, { bottom: Math.max(insets.bottom, 12) }]} pointerEvents="box-none">
      <View style={styles.bar} onLayout={(e) => setW(e.nativeEvent.layout.width - 12)}>
        {Platform.OS !== 'android' ? (
          <BlurView intensity={70} tint="dark" style={StyleSheet.absoluteFill} />
        ) : (
          <View style={[StyleSheet.absoluteFill, { backgroundColor: 'rgba(16,17,38,0.97)' }]} />
        )}
        {itemW > 0 && (
          <Animated.View style={[styles.pill, { width: itemW }, pill]}>
            <LinearGradient colors={['#8B5CF6', '#6366F1']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.pillInner} />
          </Animated.View>
        )}
        {visible.map((def) => {
          const route = state.routes.find((r) => r.name === def.name)!;
          const focused = route.name === activeName;
          return (
            <TabItem
              key={def.name}
              def={def}
              focused={focused}
              onPress={() => {
                const ev = emitter.emit({ type: 'tabPress', target: route.key, canPreventDefault: true });
                if (!focused && !ev.defaultPrevented) navigateToTab(route.key);
              }}
            />
          );
        })}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { position: 'absolute', left: 0, right: 0, alignItems: 'center' },
  bar: {
    flexDirection: 'row',
    width: '92%',
    maxWidth: 520,
    height: 68,
    padding: 6,
    borderRadius: 26,
    overflow: 'hidden',
    borderWidth: 1,
    borderColor: colors.borderStrong,
    shadowColor: '#000',
    shadowOpacity: 0.5,
    shadowRadius: 20,
    shadowOffset: { width: 0, height: 10 },
    elevation: 12,
  },
  pill: { position: 'absolute', top: 6, bottom: 6, left: 6, padding: 2 },
  pillInner: { flex: 1, borderRadius: 20, opacity: 0.95 },
  item: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: 3 },
  label: { fontSize: 10.5, fontWeight: '700' },
});

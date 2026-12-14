import React from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { router } from 'expo-router';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, { FadeInDown, ZoomIn } from 'react-native-reanimated';
import { useAuth } from '@/store/auth';
import { colors, IconName, roleMeta, type } from '@/theme';
import { Avatar, Glass, GradientButton, PressableScale } from '@/components/primitives';
import { useOverlay } from '@/components/Overlays';
import { shortId } from '@/lib/format';

function MenuItem({ icon, label, onPress, color = colors.text }: { icon: IconName; label: string; onPress: () => void; color?: string }) {
  return (
    <PressableScale onPress={onPress} scaleTo={0.98} accessibilityRole="button">
      <View style={styles.item}>
        <View style={[styles.itemIcon, { backgroundColor: color + '1f' }]}>
          <Ionicons name={icon} size={19} color={color} />
        </View>
        <Text style={[type.h3, { flex: 1, marginLeft: 14, fontWeight: '600' }]}>{label}</Text>
        <Ionicons name="chevron-forward" size={18} color={colors.textMuted} />
      </View>
    </PressableScale>
  );
}

export default function Profile() {
  const { user, logout, mode, baseUrl } = useAuth();
  const { confirm, celebrate } = useOverlay();
  const insets = useSafeAreaInsets();
  if (!user) return null;
  const meta = roleMeta[user.role];

  const doLogout = async () => {
    const r = await confirm({ title: 'Đăng xuất?', message: 'Bạn sẽ cần đăng nhập lại để tiếp tục.', confirmText: 'Đăng xuất', icon: 'log-out-outline', danger: true });
    if (!r.ok) return;
    await logout();
    router.replace('/login');
  };

  return (
    <Animated.ScrollView contentContainerStyle={{ paddingTop: insets.top + 20, paddingHorizontal: 20, paddingBottom: insets.bottom + 130 }} showsVerticalScrollIndicator={false}>
      <Animated.View entering={FadeInDown.springify()}>
        <LinearGradient colors={[meta.gradient[0] + 'AA', meta.gradient[1] + '55', 'transparent']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.card}>
          <Animated.View entering={ZoomIn.delay(150).springify().damping(10)}>
            <PressableScale onPress={celebrate} accessibilityLabel="Ảnh đại diện" scaleTo={0.9}>
              <Avatar name={user.fullName} size={96} gradient={meta.gradient} />
            </PressableScale>
          </Animated.View>
          <Text style={[type.h1, { marginTop: 16, textAlign: 'center' }]}>{user.fullName}</Text>
          <Text style={[type.small, { marginTop: 4 }]}>{user.email}</Text>
          <View style={[styles.rolePill, { borderColor: meta.color + '66', backgroundColor: meta.color + '22' }]}>
            <Ionicons name={meta.icon} size={14} color={meta.color} />
            <Text style={{ color: meta.color, fontWeight: '800', marginLeft: 6 }}>{meta.label}</Text>
          </View>
          <Text style={[type.tiny, { marginTop: 12 }]}>MÃ NGƯỜI DÙNG #{shortId(user.id)}</Text>
        </LinearGradient>
      </Animated.View>

      <Animated.View entering={FadeInDown.delay(120).springify()}>
        <Text style={[type.tiny, { marginTop: 26, marginBottom: 10 }]}>TIỆN ÍCH</Text>
        <Glass style={{ paddingHorizontal: 8 }}>
          {user.role !== 'Student' && <MenuItem icon="calendar-outline" label="Kỳ thực tập" color={colors.green} onPress={() => router.push('/periods')} />}
          {user.role !== 'Student' && <MenuItem icon="receipt-outline" label="Nhật ký hệ thống" color={colors.amber} onPress={() => router.push('/audit')} />}
          {user.role === 'Student' && <MenuItem icon="document-text-outline" label="Hồ sơ của tôi" color={colors.blue} onPress={() => router.push('/applications')} />}
          {user.role === 'Student' && <MenuItem icon="rocket-outline" label="Đợt thực tập & kết quả" color={colors.cyan} onPress={() => router.push('/placements')} />}
          <MenuItem icon="compass-outline" label="Vị trí thực tập" color={colors.primary} onPress={() => router.push('/explore')} />
        </Glass>
      </Animated.View>

      <Animated.View entering={FadeInDown.delay(200).springify()}>
        <Text style={[type.tiny, { marginTop: 26, marginBottom: 10 }]}>KẾT NỐI</Text>
        <Glass style={{ padding: 16, flexDirection: 'row', alignItems: 'center' }}>
          <View style={[styles.itemIcon, { backgroundColor: (mode === 'demo' ? colors.amber : colors.green) + '22' }]}>
            <Ionicons name={mode === 'demo' ? 'sparkles' : 'server'} size={19} color={mode === 'demo' ? colors.amber : colors.green} />
          </View>
          <View style={{ flex: 1, marginLeft: 14 }}>
            <Text style={type.h3}>{mode === 'demo' ? 'Chế độ Demo' : 'Máy chủ thật'}</Text>
            <Text style={type.small} numberOfLines={1}>
              {mode === 'demo' ? 'Dữ liệu mẫu, đặt lại khi mở lại app' : baseUrl}
            </Text>
          </View>
        </Glass>
      </Animated.View>

      <Animated.View entering={FadeInDown.delay(280).springify()}>
        <GradientButton title="Đăng xuất" icon="log-out-outline" variant="ghost" onPress={doLogout} style={{ marginTop: 28 }} />
        <Text style={[type.small, { textAlign: 'center', marginTop: 18, color: colors.textMuted }]}>InternHub · v1.0 · Made with 💜</Text>
      </Animated.View>
    </Animated.ScrollView>
  );
}

const styles = StyleSheet.create({
  card: { alignItems: 'center', padding: 24, borderRadius: 28, borderWidth: 1, borderColor: colors.border },
  rolePill: { flexDirection: 'row', alignItems: 'center', marginTop: 12, paddingHorizontal: 12, paddingVertical: 6, borderRadius: 999, borderWidth: 1 },
  item: { flexDirection: 'row', alignItems: 'center', paddingVertical: 12, paddingHorizontal: 8 },
  itemIcon: { width: 38, height: 38, borderRadius: 12, alignItems: 'center', justifyContent: 'center' },
});

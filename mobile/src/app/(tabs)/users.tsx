import React, { useEffect, useState } from 'react';
import { ScrollView, StyleSheet, Switch, Text, View } from 'react-native';
import { useLocalSearchParams } from 'expo-router';
import Animated, { FadeInDown, LinearTransition } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import { ApiError, UserResponse, UserRole } from '@/api/types';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { fmtDate } from '@/lib/format';
import { colors, roleMeta, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { Avatar, Badge, Chip, EmptyState, ErrorState, Glass, GradientButton, IconButton, SkeletonList } from '@/components/primitives';
import { Sheet } from '@/components/Sheet';
import { Field } from '@/components/Field';
import { useOverlay } from '@/components/Overlays';

const ROLES: UserRole[] = ['Student', 'InternshipCoordinator', 'SystemAdministrator'];

export default function Users() {
  const { user: me } = useAuth();
  const { toast, toastError, confirm } = useOverlay();
  const params = useLocalSearchParams<{ create?: string }>();
  const [role, setRole] = useState<UserRole | undefined>();
  const [creating, setCreating] = useState(false);
  useEffect(() => {
    if (params.create) setCreating(true);
  }, [params.create]);

  const q = useAsync(() => api.users.list({ role, pageSize: 100 }), [role]);

  const toggle = async (u: UserResponse) => {
    const locking = u.isActive;
    const r = await confirm({
      title: locking ? `Khóa tài khoản ${u.fullName}?` : `Mở khóa ${u.fullName}?`,
      message: locking ? 'Người dùng sẽ bị đăng xuất khỏi mọi thiết bị (thu hồi refresh token).' : 'Người dùng có thể đăng nhập lại.',
      danger: locking,
      icon: locking ? 'lock-closed' : 'lock-open',
      confirmText: locking ? 'Khóa tài khoản' : 'Mở khóa',
      reason: locking ? { label: 'Lý do khóa', placeholder: 'Ví dụ: vi phạm quy chế' } : undefined,
    });
    if (!r.ok) return;
    try {
      const updated = await api.users.setStatus(u.id, !u.isActive, r.reason || undefined);
      q.setData((d) => (d ? { ...d, items: d.items.map((x) => (x.id === u.id ? updated : x)) } : d));
      toast('success', locking ? 'Đã khóa tài khoản' : 'Đã mở khóa tài khoản', u.email);
    } catch (e) {
      toastError(e);
    }
  };

  return (
    <Screen
      title="Tài khoản"
      subtitle={q.data ? `${q.data.totalCount} người dùng` : undefined}
      tabBarSpace
      refreshing={q.refreshing}
      onRefresh={q.refresh}
      right={<IconButton icon="person-add" label="Tạo tài khoản" color={colors.amber} onPress={() => setCreating(true)} />}
    >
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ marginHorizontal: -20 }} contentContainerStyle={{ paddingHorizontal: 20, gap: 8 }}>
        <Chip label="Tất cả" active={!role} onPress={() => setRole(undefined)} />
        {ROLES.map((r) => (
          <Chip key={r} label={roleMeta[r].label} icon={roleMeta[r].icon} active={role === r} onPress={() => setRole(role === r ? undefined : r)} />
        ))}
      </ScrollView>

      <View style={{ marginTop: 18 }}>
        {q.loading ? (
          <SkeletonList height={90} />
        ) : q.error ? (
          <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
        ) : !q.data?.items.length ? (
          <EmptyState icon="people-outline" title="Chưa có tài khoản" />
        ) : (
          <View style={{ gap: 12 }}>
            {q.data.items.map((u, i) => (
              <Animated.View key={u.id} entering={FadeInDown.delay(i * 45).springify()} layout={LinearTransition.springify()}>
                <Glass style={[styles.card, !u.isActive && { opacity: 0.6 }]}>
                  <Avatar name={u.fullName} size={46} gradient={roleMeta[u.role].gradient} />
                  <View style={{ flex: 1, marginLeft: 12 }}>
                    <Text style={type.h3} numberOfLines={1}>
                      {u.fullName}
                    </Text>
                    <Text style={type.small} numberOfLines={1}>
                      {u.email}
                    </Text>
                    <View style={{ flexDirection: 'row', gap: 6, marginTop: 8, alignItems: 'center' }}>
                      <Badge meta={roleMeta[u.role]} size="sm" />
                      <Text style={[type.small, { fontSize: 11 }]}>từ {fmtDate(u.createdAtUtc)}</Text>
                    </View>
                  </View>
                  <Switch
                    value={u.isActive}
                    disabled={u.id === me?.id}
                    onValueChange={() => toggle(u)}
                    trackColor={{ false: 'rgba(251,113,133,0.4)', true: 'rgba(52,211,153,0.5)' }}
                    thumbColor={u.isActive ? colors.green : colors.red}
                    accessibilityLabel={u.isActive ? `Khóa ${u.fullName}` : `Mở khóa ${u.fullName}`}
                  />
                </Glass>
              </Animated.View>
            ))}
          </View>
        )}
      </View>

      <CreateUserSheet
        visible={creating}
        onClose={() => setCreating(false)}
        onCreated={(u) => {
          setCreating(false);
          toast('success', 'Đã tạo tài khoản', u.email);
          q.reload();
        }}
      />
    </Screen>
  );
}

function CreateUserSheet({ visible, onClose, onCreated }: { visible: boolean; onClose: () => void; onCreated: (u: UserResponse) => void }) {
  const [form, setForm] = useState({ email: '', fullName: '', password: '', role: 'Student' as UserRole });
  const [err, setErr] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    if (visible) {
      setForm({ email: '', fullName: '', password: '', role: 'Student' });
      setErr(null);
    }
  }, [visible]);
  const submit = async () => {
    setBusy(true);
    try {
      onCreated(await api.users.create(form));
    } catch (e) {
      setErr(e as ApiError);
    } finally {
      setBusy(false);
    }
  };
  return (
    <Sheet visible={visible} onClose={onClose} title="Tạo tài khoản mới" subtitle="Tài khoản được cấp bởi Quản trị hệ thống.">
      <View style={{ gap: 14 }}>
        <Field label="Họ và tên" icon="person-outline" value={form.fullName} onChangeText={(fullName) => setForm({ ...form, fullName })} error={err?.fieldError('fullName')} />
        <Field label="Email" icon="mail-outline" value={form.email} autoCapitalize="none" keyboardType="email-address" onChangeText={(email) => setForm({ ...form, email })} error={err?.fieldError('email')} />
        <Field label="Mật khẩu tạm" icon="key-outline" value={form.password} secureToggle onChangeText={(password) => setForm({ ...form, password })} error={err?.fieldError('password')} hint="Tối thiểu 6 ký tự" />
        <Text style={type.tiny}>VAI TRÒ</Text>
        <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8 }}>
          {ROLES.map((r) => (
            <Chip key={r} label={roleMeta[r].label} icon={roleMeta[r].icon} active={form.role === r} onPress={() => setForm({ ...form, role: r })} />
          ))}
        </View>
        {err && !err.errors && <Text style={{ color: colors.red }}>{err.message}</Text>}
        <GradientButton title="Tạo tài khoản" icon="person-add" loading={busy} onPress={submit} style={{ marginTop: 6 }} />
      </View>
    </Sheet>
  );
}

const styles = StyleSheet.create({
  card: { flexDirection: 'row', alignItems: 'center', padding: 14 },
});

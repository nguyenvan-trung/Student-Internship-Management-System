import React, { useEffect, useState } from 'react';
import { Platform, ScrollView, StyleSheet, TextInput, View } from 'react-native';
import { router } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import Animated, { FadeInDown, interpolateColor, LinearTransition, useAnimatedStyle, useSharedValue, withTiming } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import type { OpportunityResponse, OpportunityStatus } from '@/api/types';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { colors, radius, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { Chip, EmptyState, ErrorState, GradientButton, IconButton, SkeletonList } from '@/components/primitives';
import { OpportunityCard } from '@/components/Cards';
import { Text } from 'react-native';

const FIELDS = ['Software Engineering', 'Mobile', 'AI / ML', 'Data', 'Quality Assurance', 'Design', 'Cloud', 'Security'];

function useDebounced<T>(v: T, ms = 350) {
  const [d, setD] = useState(v);
  useEffect(() => {
    const t = setTimeout(() => setD(v), ms);
    return () => clearTimeout(t);
  }, [v, ms]);
  return d;
}

export default function Explore() {
  const { user } = useAuth();
  const isCoord = user?.role === 'InternshipCoordinator';
  const [keyword, setKeyword] = useState('');
  const [field, setField] = useState<string | undefined>();
  const [onlyAvailable, setOnlyAvailable] = useState(false);
  const [status, setStatus] = useState<OpportunityStatus | undefined>();
  const [periodId, setPeriodId] = useState<string | undefined>();
  const [page, setPage] = useState(1);
  const [items, setItems] = useState<OpportunityResponse[]>([]);
  const k = useDebounced(keyword);

  const periods = useAsync(() => api.periods.list(), []);
  const q = useAsync(
    () => api.opportunities.search({ keyword: k || undefined, field, onlyAvailable, status, periodId, page, pageSize: 10 }),
    [k, field, onlyAvailable, status, periodId, page],
  );

  useEffect(() => setPage(1), [k, field, onlyAvailable, status, periodId]);
  useEffect(() => {
    if (!q.data) return;
    setItems((prev) => (q.data!.page === 1 ? q.data!.items : [...prev.filter((p) => !q.data!.items.some((n) => n.id === p.id)), ...q.data!.items]));
  }, [q.data]);

  const focus = useSharedValue(0);
  const searchStyle = useAnimatedStyle(() => ({
    borderColor: interpolateColor(focus.value, [0, 1], [colors.border, '#8B5CF6']),
    backgroundColor: interpolateColor(focus.value, [0, 1], ['rgba(255,255,255,0.05)', 'rgba(139,92,246,0.10)']),
  }));

  return (
    <Screen
      title="Khám phá"
      subtitle={q.data ? `${q.data.totalCount} vị trí thực tập` : 'Tìm vị trí phù hợp với bạn'}
      tabBarSpace
      refreshing={q.refreshing}
      onRefresh={() => {
        setPage(1);
        q.refresh();
      }}
      right={isCoord ? <IconButton icon="add" label="Tạo vị trí" onPress={() => router.push('/opportunity-form')} color={colors.cyan} /> : undefined}
    >
      <Animated.View style={[styles.search, searchStyle]}>
        <Ionicons name="search" size={20} color={colors.textMuted} />
        <TextInput
          value={keyword}
          onChangeText={setKeyword}
          placeholder="Tên vị trí, công ty, kỹ năng…"
          placeholderTextColor={colors.textMuted}
          style={[styles.input, Platform.OS === 'web' && ({ outlineStyle: 'none' } as object)]}
          onFocus={() => (focus.value = withTiming(1))}
          onBlur={() => (focus.value = withTiming(0))}
          returnKeyType="search"
          accessibilityLabel="Tìm kiếm vị trí"
        />
        {!!keyword && <Ionicons name="close-circle" size={20} color={colors.textMuted} onPress={() => setKeyword('')} accessibilityLabel="Xóa tìm kiếm" />}
      </Animated.View>

      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ marginHorizontal: -20, marginTop: 14 }} contentContainerStyle={{ paddingHorizontal: 20, gap: 8 }}>
        <Chip label="Còn chỗ" icon="flash" active={onlyAvailable} onPress={() => setOnlyAvailable((v) => !v)} />
        {isCoord &&
          (['Draft', 'Published', 'Closed'] as const).map((s) => (
            <Chip key={s} label={{ Draft: 'Nháp', Published: 'Đang tuyển', Closed: 'Đã đóng' }[s]} active={status === s} onPress={() => setStatus(status === s ? undefined : s)} />
          ))}
        {FIELDS.map((f) => (
          <Chip key={f} label={f} active={field === f} onPress={() => setField(field === f ? undefined : f)} />
        ))}
      </ScrollView>

      {(periods.data?.length ?? 0) > 1 && (
        <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ marginHorizontal: -20, marginTop: 8 }} contentContainerStyle={{ paddingHorizontal: 20, gap: 8 }}>
          <Chip label="Mọi kỳ" icon="calendar-outline" active={!periodId} onPress={() => setPeriodId(undefined)} />
          {periods.data!.map((p) => (
            <Chip key={p.id} label={p.name} active={periodId === p.id} onPress={() => setPeriodId(p.id)} />
          ))}
        </ScrollView>
      )}

      <View style={{ marginTop: 18 }}>
        {q.loading && page === 1 ? (
          <SkeletonList count={4} height={150} />
        ) : q.error && items.length === 0 ? (
          <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
        ) : items.length === 0 ? (
          <EmptyState
            icon="telescope-outline"
            title="Không tìm thấy vị trí phù hợp"
            message="Thử bỏ bớt bộ lọc hoặc đổi từ khóa tìm kiếm."
            action="Xóa bộ lọc"
            onAction={() => {
              setKeyword('');
              setField(undefined);
              setOnlyAvailable(false);
              setStatus(undefined);
              setPeriodId(undefined);
            }}
          />
        ) : (
          <View style={{ gap: 14 }}>
            {items.map((o, i) => (
              <Animated.View key={o.id} entering={FadeInDown.delay((i % 10) * 60).springify()} layout={LinearTransition.springify()}>
                <OpportunityCard o={o} showStatus={isCoord} index={i % 10} />
              </Animated.View>
            ))}
            {q.data && q.data.page < q.data.totalPages && (
              <GradientButton title="Tải thêm" variant="ghost" icon="chevron-down" loading={q.refreshing} onPress={() => setPage((p) => p + 1)} small />
            )}
            {q.data && q.data.page >= q.data.totalPages && items.length > 3 && (
              <Text style={[type.small, { textAlign: 'center', marginTop: 8 }]}>— Bạn đã xem hết danh sách —</Text>
            )}
          </View>
        )}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  search: {
    flexDirection: 'row',
    alignItems: 'center',
    height: 54,
    borderRadius: radius.lg,
    borderWidth: 1.5,
    paddingHorizontal: 16,
    gap: 10,
  },
  input: { flex: 1, color: colors.text, fontSize: 16, height: '100%' },
});

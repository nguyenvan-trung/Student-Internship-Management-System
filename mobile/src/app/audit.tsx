import React, { useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import Animated, { FadeInDown } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import { useAsync } from '@/lib/useAsync';
import { fmtDateTime, relative, shortId } from '@/lib/format';
import { colors, IconName, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { Chip, EmptyState, ErrorState, Glass, GradientButton, SkeletonList } from '@/components/primitives';

const ENTITY: Record<string, { label: string; icon: IconName; color: string }> = {
  InternshipPeriod: { label: 'Kỳ thực tập', icon: 'calendar', color: colors.green },
  InternshipOpportunity: { label: 'Vị trí', icon: 'briefcase', color: colors.primary },
  Application: { label: 'Hồ sơ', icon: 'document-text', color: colors.blue },
  Placement: { label: 'Đợt thực tập', icon: 'rocket', color: colors.cyan },
  Evaluation: { label: 'Đánh giá', icon: 'star', color: colors.amber },
  User: { label: 'Tài khoản', icon: 'person', color: colors.pink },
};

export default function Audit() {
  const [entityType, setEntityType] = useState<string | undefined>();
  const [page, setPage] = useState(1);
  const q = useAsync(() => api.audit.search({ entityType, page, pageSize: 20 }), [entityType, page]);

  return (
    <Screen title="Nhật ký hệ thống" subtitle={q.data ? `${q.data.totalCount} thao tác được ghi nhận` : 'Lịch sử thao tác nghiệp vụ'} back refreshing={q.refreshing} onRefresh={q.refresh}>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ marginHorizontal: -20 }} contentContainerStyle={{ paddingHorizontal: 20, gap: 8 }}>
        <Chip label="Tất cả" active={!entityType} onPress={() => { setEntityType(undefined); setPage(1); }} />
        {Object.entries(ENTITY).map(([k, v]) => (
          <Chip key={k} label={v.label} icon={v.icon} active={entityType === k} onPress={() => { setEntityType(entityType === k ? undefined : k); setPage(1); }} />
        ))}
      </ScrollView>

      <View style={{ marginTop: 18 }}>
        {q.loading ? (
          <SkeletonList height={80} />
        ) : q.error ? (
          <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
        ) : !q.data?.items.length ? (
          <EmptyState icon="receipt-outline" title="Chưa có thao tác nào" />
        ) : (
          <>
            <View>
              {q.data.items.map((l, i) => {
                const m = ENTITY[l.entityType] ?? { label: l.entityType, icon: 'ellipse' as IconName, color: colors.textDim };
                return (
                  <Animated.View key={l.id} entering={FadeInDown.delay(i * 40).springify()} style={{ flexDirection: 'row' }}>
                    <View style={{ alignItems: 'center', width: 40 }}>
                      <View style={[styles.dot, { backgroundColor: m.color + '26', borderColor: m.color }]}>
                        <Ionicons name={m.icon} size={14} color={m.color} />
                      </View>
                      {i < q.data!.items.length - 1 && <View style={styles.line} />}
                    </View>
                    <Glass style={{ flex: 1, padding: 12, marginBottom: 12, marginLeft: 8 }}>
                      <View style={{ flexDirection: 'row', alignItems: 'center' }}>
                        <Text style={[type.h3, { flex: 1, fontSize: 15 }]}>
                          {m.label} · <Text style={{ color: m.color }}>{l.action}</Text>
                        </Text>
                        <Text style={[type.small, { fontSize: 11 }]}>{relative(l.createdAtUtc)}</Text>
                      </View>
                      <Text style={[type.small, { marginTop: 4, fontSize: 12 }]}>
                        #{shortId(l.entityId)} · bởi #{shortId(l.actorId)} · {fmtDateTime(l.createdAtUtc)}
                      </Text>
                      {l.reason && <Text style={{ color: colors.textDim, fontStyle: 'italic', marginTop: 6 }}>“{l.reason}”</Text>}
                    </Glass>
                  </Animated.View>
                );
              })}
            </View>
            {q.data.totalPages > 1 && (
              <View style={{ flexDirection: 'row', gap: 10, marginTop: 8, alignItems: 'center' }}>
                <GradientButton title="Trước" variant="ghost" icon="chevron-back" small disabled={page <= 1} onPress={() => setPage(page - 1)} style={{ flex: 1 }} />
                <Text style={type.small}>
                  {page}/{q.data.totalPages}
                </Text>
                <GradientButton title="Sau" variant="ghost" small disabled={page >= q.data.totalPages} onPress={() => setPage(page + 1)} style={{ flex: 1 }} />
              </View>
            )}
          </>
        )}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  dot: { width: 30, height: 30, borderRadius: 15, borderWidth: 1.5, alignItems: 'center', justifyContent: 'center' },
  line: { width: 2, flex: 1, backgroundColor: colors.border, marginBottom: 4 },
});

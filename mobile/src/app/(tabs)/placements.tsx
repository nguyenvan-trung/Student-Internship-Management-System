import React, { useEffect, useState } from 'react';
import { ScrollView, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import Animated, { FadeInDown, LinearTransition } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import type { PlacementStatus } from '@/api/types';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { loadOpportunityMap } from '@/lib/data';
import { placementStatus } from '@/theme';
import { Screen } from '@/components/Screen';
import { Chip, EmptyState, ErrorState, SkeletonList } from '@/components/primitives';
import { PlacementCard } from '@/components/Cards';

const STATUSES: PlacementStatus[] = ['PendingConfirmation', 'InProgress', 'AwaitingEvaluation', 'Completed', 'Cancelled'];

export default function Placements() {
  const { user } = useAuth();
  const isCoord = user?.role === 'InternshipCoordinator';
  const params = useLocalSearchParams<{ status?: PlacementStatus }>();
  const [status, setStatus] = useState<PlacementStatus | undefined>(params.status);
  useEffect(() => {
    if (params.status) setStatus(params.status);
  }, [params.status]);

  const q = useAsync(async () => {
    const page = await api.placements.list({ status, pageSize: 100 });
    const map = await loadOpportunityMap(page.items.map((p) => p.opportunityId));
    return { items: page.items, total: page.totalCount, map };
  }, [status]);

  return (
    <Screen
      title={isCoord ? 'Đợt thực tập' : 'Thực tập của tôi'}
      subtitle={q.data ? `${q.data.total} đợt thực tập` : undefined}
      tabBarSpace
      refreshing={q.refreshing}
      onRefresh={q.refresh}
    >
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ marginHorizontal: -20 }} contentContainerStyle={{ paddingHorizontal: 20, gap: 8 }}>
        <Chip label="Tất cả" active={!status} onPress={() => setStatus(undefined)} />
        {STATUSES.map((s) => (
          <Chip key={s} label={placementStatus[s].label} icon={placementStatus[s].icon} active={status === s} onPress={() => setStatus(status === s ? undefined : s)} />
        ))}
      </ScrollView>
      <View style={{ marginTop: 18 }}>
        {q.loading ? (
          <SkeletonList />
        ) : q.error ? (
          <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
        ) : !q.data?.items.length ? (
          <EmptyState
            icon="rocket-outline"
            title="Chưa có đợt thực tập"
            message={isCoord ? 'Đợt thực tập được tạo tự động khi bạn duyệt nhận một hồ sơ.' : 'Khi hồ sơ được nhận, đợt thực tập của bạn sẽ xuất hiện ở đây.'}
            action={isCoord ? 'Xem hồ sơ chờ duyệt' : 'Xem hồ sơ của tôi'}
            onAction={() => router.push('/applications')}
          />
        ) : (
          <View style={{ gap: 12 }}>
            {q.data.items.map((p, i) => (
              <Animated.View key={p.id} entering={FadeInDown.delay(i * 55).springify()} layout={LinearTransition.springify()}>
                <PlacementCard p={p} opp={q.data!.map[p.opportunityId]} showStudent={isCoord} />
              </Animated.View>
            ))}
          </View>
        )}
      </View>
    </Screen>
  );
}

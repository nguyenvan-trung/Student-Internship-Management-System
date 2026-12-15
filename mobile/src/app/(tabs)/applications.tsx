import React, { useEffect, useState } from 'react';
import { ScrollView, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import Animated, { FadeInDown, LinearTransition } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import type { ApplicationStatus } from '@/api/types';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { loadOpportunityMap } from '@/lib/data';
import { applicationStatus } from '@/theme';
import { Screen } from '@/components/Screen';
import { Chip, EmptyState, ErrorState, SkeletonList } from '@/components/primitives';
import { ApplicationCard } from '@/components/Cards';

const STATUSES: ApplicationStatus[] = ['Draft', 'Submitted', 'UnderReview', 'Accepted', 'Rejected', 'Withdrawn'];

export default function Applications() {
  const { user } = useAuth();
  const isCoord = user?.role === 'InternshipCoordinator';
  const params = useLocalSearchParams<{ status?: ApplicationStatus }>();
  const [status, setStatus] = useState<ApplicationStatus | undefined>(params.status);
  useEffect(() => {
    if (params.status) setStatus(params.status);
  }, [params.status]);

  const q = useAsync(async () => {
    const page = await api.applications.list({ status, pageSize: 100 });
    const map = await loadOpportunityMap(page.items.map((a) => a.opportunityId));
    return { items: page.items, total: page.totalCount, map };
  }, [status]);

  return (
    <Screen
      title={isCoord ? 'Hồ sơ ứng tuyển' : 'Hồ sơ của tôi'}
      subtitle={q.data ? `${q.data.total} hồ sơ${status ? ` · ${applicationStatus[status].label}` : ''}` : undefined}
      tabBarSpace
      refreshing={q.refreshing}
      onRefresh={q.refresh}
    >
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ marginHorizontal: -20 }} contentContainerStyle={{ paddingHorizontal: 20, gap: 8 }}>
        <Chip label="Tất cả" active={!status} onPress={() => setStatus(undefined)} />
        {STATUSES.filter((s) => isCoord ? s !== 'Draft' : true).map((s) => (
          <Chip key={s} label={applicationStatus[s].label} icon={applicationStatus[s].icon} active={status === s} onPress={() => setStatus(status === s ? undefined : s)} />
        ))}
      </ScrollView>

      <View style={{ marginTop: 18 }}>
        {q.loading ? (
          <SkeletonList />
        ) : q.error ? (
          <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
        ) : !q.data?.items.length ? (
          <EmptyState
            icon="document-text-outline"
            title={status ? 'Không có hồ sơ ở trạng thái này' : isCoord ? 'Chưa có hồ sơ nào' : 'Bạn chưa có hồ sơ nào'}
            message={isCoord ? 'Hồ sơ sinh viên nộp sẽ xuất hiện tại đây.' : 'Chọn một vị trí thực tập phù hợp và bắt đầu ứng tuyển.'}
            action={isCoord ? undefined : 'Khám phá vị trí'}
            onAction={() => router.push('/explore')}
          />
        ) : (
          <View style={{ gap: 12 }}>
            {q.data.items.map((a, i) => (
              <Animated.View key={a.id} entering={FadeInDown.delay(i * 55).springify()} layout={LinearTransition.springify()}>
                <ApplicationCard a={a} opp={q.data!.map[a.opportunityId]} showStudent={isCoord} />
              </Animated.View>
            ))}
          </View>
        )}
      </View>
    </Screen>
  );
}

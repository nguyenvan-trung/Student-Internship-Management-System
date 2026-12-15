import React from 'react';
import { RefreshControl, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { router } from 'expo-router';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, {
  FadeInDown,
  FadeInRight,
  interpolate,
  useAnimatedScrollHandler,
  useAnimatedStyle,
  useSharedValue,
  type SharedValue,
} from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import type { OpportunityResponse, PlacementResponse } from '@/api/types';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { loadOpportunityMap, periodProgress } from '@/lib/data';
import { firstName, greeting, relative } from '@/lib/format';
import { applicationStatus, colors, IconName, placementStatus, roleMeta, type } from '@/theme';
import { Avatar, CountUp, ErrorState, Glass, GradientButton, GradientIcon, PressableScale, SectionTitle, Skeleton } from '@/components/primitives';
import { ProgressRing } from '@/components/ProgressRing';
import { Countdown } from '@/components/Countdown';
import { ApplicationCard, CompanyMark } from '@/components/Cards';

export default function Home() {
  const { user, mode } = useAuth();
  const insets = useSafeAreaInsets();
  if (!user) return null;
  const meta = roleMeta[user.role];

  const header = (
    <Animated.View entering={FadeInDown.springify()} style={[styles.row, { marginBottom: 22 }]}>
      <PressableScale onPress={() => router.push('/profile')}>
        <Avatar name={user.fullName} size={52} gradient={meta.gradient} />
      </PressableScale>
      <View style={{ flex: 1, marginLeft: 14 }}>
        <Text style={type.small}>{greeting()} 👋</Text>
        <Text style={[type.h1, { marginTop: 2 }]} numberOfLines={1}>
          {user.role === 'Student' ? firstName(user.fullName) : user.fullName.replace(/\s*\(.*\)\s*/, '')}
        </Text>
      </View>
      {mode === 'demo' && (
        <View style={styles.demoPill}>
          <Ionicons name="sparkles" size={12} color={colors.amber} />
          <Text style={{ color: colors.amber, fontWeight: '800', fontSize: 11, marginLeft: 4 }}>DEMO</Text>
        </View>
      )}
    </Animated.View>
  );

  const pad = { paddingTop: insets.top + 16, paddingHorizontal: 20, paddingBottom: insets.bottom + 130 };
  if (user.role === 'Student') return <StudentHome header={header} pad={pad} />;
  if (user.role === 'InternshipCoordinator') return <CoordinatorHome header={header} pad={pad} />;
  return <AdminHome header={header} pad={pad} />;
}

type HomeProps = { header: React.ReactNode; pad: object };

/* =============================== STUDENT =============================== */
function StudentHome({ header, pad }: HomeProps) {
  const q = useAsync(async () => {
    const [apps, placements, periods] = await Promise.all([
      api.applications.list({ pageSize: 100 }),
      api.placements.list({ pageSize: 50 }),
      api.periods.list('Open'),
    ]);
    const hot = await api.opportunities.search({ onlyAvailable: true, pageSize: 10 });
    const map = await loadOpportunityMap([...apps.items.map((a) => a.opportunityId), ...placements.items.map((p) => p.opportunityId)]);
    hot.items.forEach((o) => (map[o.id] = o));
    const active = placements.items.find((p) => ['PendingConfirmation', 'InProgress', 'AwaitingEvaluation'].includes(p.status)) ?? placements.items[0];
    const entries = active && active.status !== 'PendingConfirmation' ? await api.progress.list(active.id).catch(() => []) : [];
    return { apps: apps.items, active, map, period: periods[0], hot: hot.items, entries, periods };
  });
  const d = q.data;

  return (
    <Animated.ScrollView contentContainerStyle={pad} showsVerticalScrollIndicator={false} refreshControl={<RefreshControl refreshing={q.refreshing} onRefresh={q.refresh} tintColor="#A78BFA" />}>
      {header}
      {q.loading ? (
        <HomeSkeleton />
      ) : q.error ? (
        <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
      ) : d ? (
        <>
          <Animated.View entering={FadeInDown.delay(80).springify()}>
            <PlacementHero p={d.active} opp={d.active ? d.map[d.active.opportunityId] : undefined} hours={d.entries.reduce((s, e) => s + Number(e.hoursSpent), 0)} entries={d.entries.length} progress={periodProgress(d.periods.find((p) => p.id === d.active?.periodId) ?? d.period)} />
          </Animated.View>

          {d.period && (
            <Animated.View entering={FadeInDown.delay(160).springify()}>
              <Glass style={{ padding: 18, marginTop: 16 }}>
                <View style={[styles.row, { marginBottom: 14 }]}>
                  <Ionicons name="time-outline" size={18} color={colors.cyan} />
                  <Text style={[type.h3, { marginLeft: 8, flex: 1 }]} numberOfLines={1}>
                    Hạn nộp · {d.period.name}
                  </Text>
                </View>
                <Countdown to={d.period.applicationDeadlineUtc} />
              </Glass>
            </Animated.View>
          )}

          <Animated.View entering={FadeInDown.delay(240).springify()} style={[styles.row, { gap: 10, marginTop: 16 }]}>
            <Stat label="Đã nộp" value={d.apps.filter((a) => a.status !== 'Draft').length} icon="paper-plane" colors={['#60A5FA', '#6366F1']} onPress={() => router.push('/applications')} />
            <Stat label="Đang xét" value={d.apps.filter((a) => a.status === 'Submitted' || a.status === 'UnderReview').length} icon="hourglass" colors={['#FBBF24', '#F472B6']} onPress={() => router.push('/applications')} />
            <Stat label="Được nhận" value={d.apps.filter((a) => a.status === 'Accepted').length} icon="trophy" colors={['#34D399', '#22D3EE']} onPress={() => router.push('/applications')} />
          </Animated.View>

          {d.hot.length > 0 && (
            <>
              <SectionTitle title="Cơ hội đang mở 🔥" action="Tất cả" onAction={() => router.push('/explore')} />
              <Carousel items={d.hot} />
            </>
          )}

          {d.apps.length > 0 && (
            <>
              <SectionTitle title="Hồ sơ gần đây" action="Xem" onAction={() => router.push('/applications')} />
              <View style={{ gap: 12 }}>
                {d.apps.slice(0, 2).map((a, i) => (
                  <Animated.View key={a.id} entering={FadeInDown.delay(300 + i * 80).springify()}>
                    <ApplicationCard a={a} opp={d.map[a.opportunityId]} />
                  </Animated.View>
                ))}
              </View>
            </>
          )}
        </>
      ) : null}
    </Animated.ScrollView>
  );
}

function PlacementHero({ p, opp, hours, entries, progress }: { p?: PlacementResponse; opp?: OpportunityResponse; hours: number; entries: number; progress: number }) {
  if (!p) {
    return (
      <LinearGradient colors={['#6D28D9', '#4338CA', '#0E7490']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.hero}>
        <Text style={[type.tiny, { color: 'rgba(255,255,255,0.75)' }]}>BẮT ĐẦU HÀNH TRÌNH</Text>
        <Text style={[type.h1, { marginTop: 8 }]}>Tìm nơi thực tập{'\n'}phù hợp với bạn ✨</Text>
        <Text style={{ color: 'rgba(255,255,255,0.8)', marginTop: 8, lineHeight: 20 }}>Khám phá các vị trí đang tuyển, lưu nháp hồ sơ và nộp trước hạn.</Text>
        <GradientButton title="Khám phá ngay" icon="compass" colors={['#ffffff33', '#ffffff22']} onPress={() => router.push('/explore')} style={{ marginTop: 18, alignSelf: 'flex-start' }} small />
        <Ionicons name="rocket" size={120} color="rgba(255,255,255,0.08)" style={styles.heroDeco} />
      </LinearGradient>
    );
  }
  const meta = placementStatus[p.status];
  if (p.status === 'PendingConfirmation') {
    return (
      <PressableScale onPress={() => router.push(`/placement/${p.id}`)}>
        <LinearGradient colors={['#059669', '#0891B2', '#6366F1']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.hero}>
          <Text style={[type.tiny, { color: 'rgba(255,255,255,0.8)' }]}>🎉 CHÚC MỪNG BẠN</Text>
          <Text style={[type.h1, { marginTop: 8 }]}>Bạn đã được nhận tại {opp?.organization ?? 'đơn vị'}!</Text>
          <Text style={{ color: 'rgba(255,255,255,0.85)', marginTop: 8 }}>Xác nhận để bắt đầu đợt thực tập.</Text>
          <GradientButton title="Xem & xác nhận" icon="checkmark-done" colors={['#ffffff33', '#ffffff22']} onPress={() => router.push(`/placement/${p.id}`)} style={{ marginTop: 18, alignSelf: 'flex-start' }} small />
          <Ionicons name="trophy" size={120} color="rgba(255,255,255,0.1)" style={styles.heroDeco} />
        </LinearGradient>
      </PressableScale>
    );
  }
  return (
    <PressableScale onPress={() => router.push(`/placement/${p.id}`)}>
      <Glass style={{ padding: 20 }} glow={colors.primary}>
        <View style={styles.row}>
          <ProgressRing progress={p.status === 'Completed' ? 1 : progress} size={118} stroke={11}>
            <CountUp value={Math.round((p.status === 'Completed' ? 1 : progress) * 100)} suffix="%" style={[type.h1, { fontSize: 26 }]} />
            <Text style={[type.tiny, { marginTop: -2 }]}>THỜI GIAN</Text>
          </ProgressRing>
          <View style={{ flex: 1, marginLeft: 18 }}>
            <Text style={[type.tiny, { color: meta.color }]}>{meta.label.toUpperCase()}</Text>
            <Text style={[type.h2, { marginTop: 4 }]} numberOfLines={2}>
              {opp?.organization ?? 'Đợt thực tập'}
            </Text>
            <Text style={[type.small, { marginTop: 2 }]} numberOfLines={1}>
              {opp?.title}
            </Text>
            <View style={[styles.row, { marginTop: 12, gap: 16 }]}>
              <View>
                <CountUp value={hours} decimals={hours % 1 ? 1 : 0} style={[type.h2, { color: colors.cyan }]} />
                <Text style={type.small}>giờ</Text>
              </View>
              <View>
                <CountUp value={entries} style={[type.h2, { color: colors.pink }]} />
                <Text style={type.small}>nhật ký</Text>
              </View>
            </View>
          </View>
        </View>
        {p.status === 'InProgress' && (
          <GradientButton title="Ghi nhật ký hôm nay" icon="create" small onPress={() => router.push(`/placement/${p.id}?log=1`)} style={{ marginTop: 18 }} />
        )}
      </Glass>
    </PressableScale>
  );
}

function Stat({ label, value, icon, colors: c, onPress }: { label: string; value: number; icon: IconName; colors: readonly [string, string]; onPress?: () => void }) {
  return (
    <PressableScale onPress={onPress} style={{ flex: 1 }}>
      <Glass style={{ padding: 14 }}>
        <GradientIcon icon={icon} colors={c} size={34} />
        <CountUp value={value} style={[type.h1, { marginTop: 10 }]} />
        <Text style={type.small} numberOfLines={1}>
          {label}
        </Text>
      </Glass>
    </PressableScale>
  );
}

/* Parallax carousel: cards scale & tilt with scroll position */
function Carousel({ items }: { items: OpportunityResponse[] }) {
  const { width } = useWindowDimensions();
  const cardW = Math.min(300, width * 0.72);
  const gap = 14;
  const x = useSharedValue(0);
  const onScroll = useAnimatedScrollHandler((e) => {
    x.value = e.contentOffset.x;
  });
  return (
    <Animated.ScrollView
      horizontal
      onScroll={onScroll}
      scrollEventThrottle={16}
      showsHorizontalScrollIndicator={false}
      snapToInterval={cardW + gap}
      decelerationRate="fast"
      style={{ marginHorizontal: -20 }}
      contentContainerStyle={{ paddingHorizontal: 20, gap }}
    >
      {items.map((o, i) => (
        <CarouselCard key={o.id} o={o} i={i} x={x} w={cardW + gap} cardW={cardW} />
      ))}
    </Animated.ScrollView>
  );
}

function CarouselCard({ o, i, x, w, cardW }: { o: OpportunityResponse; i: number; x: SharedValue<number>; w: number; cardW: number }) {
  const a = useAnimatedStyle(() => {
    const pos = x.value / w - i;
    return {
      transform: [{ scale: interpolate(pos, [-1, 0, 1], [0.92, 1, 0.92], 'clamp') }, { rotateZ: `${interpolate(pos, [-1, 0, 1], [3, 0, -3], 'clamp')}deg` }],
      opacity: interpolate(pos, [-1.5, 0, 1.5], [0.6, 1, 0.6], 'clamp'),
    };
  });
  return (
    <Animated.View entering={FadeInRight.delay(i * 90).springify()} style={[{ width: cardW }, a]}>
      <PressableScale onPress={() => router.push(`/opportunity/${o.id}`)}>
        <Glass style={{ padding: 18, height: 190 }}>
          <View style={styles.row}>
            <CompanyMark name={o.organization} field={o.field} size={46} />
            <View style={{ marginLeft: 'auto', alignItems: 'flex-end' }}>
              <Text style={{ color: colors.green, fontWeight: '800' }}>{o.remainingSlots}</Text>
              <Text style={type.small}>chỗ trống</Text>
            </View>
          </View>
          <Text style={[type.h3, { marginTop: 14 }]} numberOfLines={2}>
            {o.title}
          </Text>
          <Text style={[type.small, { marginTop: 4 }]}>{o.organization}</Text>
          <View style={[styles.row, { marginTop: 'auto' }]}>
            <Ionicons name="location-outline" size={13} color={colors.textMuted} />
            <Text style={[type.small, { marginLeft: 4 }]}>{o.location}</Text>
            <Text style={[type.small, { marginLeft: 'auto', color: colors.cyan }]}>{o.field}</Text>
          </View>
        </Glass>
      </PressableScale>
    </Animated.View>
  );
}

/* =============================== COORDINATOR =============================== */
function CoordinatorHome({ header, pad }: HomeProps) {
  const q = useAsync(async () => {
    const [apps, placements, periods] = await Promise.all([
      api.applications.list({ pageSize: 100 }),
      api.placements.list({ pageSize: 100 }),
      api.periods.list(),
    ]);
    const map = await loadOpportunityMap(apps.items.map((a) => a.opportunityId));
    return { apps: apps.items, placements: placements.items, periods, map };
  });
  const d = q.data;
  const open = d?.periods.find((p) => p.status === 'Open');
  const todo = d?.apps.filter((a) => a.status === 'Submitted' || a.status === 'UnderReview') ?? [];

  return (
    <Animated.ScrollView contentContainerStyle={pad} showsVerticalScrollIndicator={false} refreshControl={<RefreshControl refreshing={q.refreshing} onRefresh={q.refresh} tintColor="#A78BFA" />}>
      {header}
      {q.loading ? (
        <HomeSkeleton />
      ) : q.error ? (
        <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
      ) : d ? (
        <>
          <View style={styles.grid}>
            {(
              [
                ['Hồ sơ mới', d.apps.filter((a) => a.status === 'Submitted').length, applicationStatus.Submitted.icon, ['#60A5FA', '#6366F1'], '/applications?status=Submitted'],
                ['Đang xét', d.apps.filter((a) => a.status === 'UnderReview').length, 'hourglass', ['#FBBF24', '#F472B6'], '/applications?status=UnderReview'],
                ['Đang thực tập', d.placements.filter((p) => p.status === 'InProgress').length, 'rocket', ['#22D3EE', '#6366F1'], '/placements?status=InProgress'],
                ['Chờ đánh giá', d.placements.filter((p) => p.status === 'AwaitingEvaluation').length, 'clipboard', ['#F472B6', '#8B5CF6'], '/placements?status=AwaitingEvaluation'],
              ] as [string, number, IconName, readonly [string, string], string][]
            ).map(([label, value, icon, c, href], i) => (
              <Animated.View key={label} entering={FadeInDown.delay(i * 70).springify()} style={{ width: '48%' }}>
                <PressableScale onPress={() => router.push(href as never)}>
                  <Glass style={{ padding: 16 }}>
                    <View style={styles.row}>
                      <GradientIcon icon={icon} colors={c} size={36} />
                      <Ionicons name="arrow-forward" size={16} color={colors.textMuted} style={{ marginLeft: 'auto' }} />
                    </View>
                    <CountUp value={value} style={[type.hero, { marginTop: 12 }]} />
                    <Text style={type.small}>{label}</Text>
                  </Glass>
                </PressableScale>
              </Animated.View>
            ))}
          </View>

          {open && (
            <Animated.View entering={FadeInDown.delay(300).springify()}>
              <Glass style={{ padding: 18, marginTop: 16 }} glow={colors.green}>
                <View style={[styles.row, { marginBottom: 14 }]}>
                  <View style={styles.liveDot} />
                  <Text style={[type.h3, { flex: 1, marginLeft: 8 }]} numberOfLines={1}>
                    {open.name}
                  </Text>
                </View>
                <Countdown to={open.applicationDeadlineUtc} />
                <GradientButton title="Quản lý kỳ thực tập" icon="calendar" variant="ghost" small onPress={() => router.push('/periods')} style={{ marginTop: 16 }} />
              </Glass>
            </Animated.View>
          )}

          <SectionTitle title="Thao tác nhanh" />
          <View style={[styles.row, { gap: 10 }]}>
            <QuickAction icon="add-circle" label="Tạo vị trí" colors={['#8B5CF6', '#22D3EE']} onPress={() => router.push('/opportunity-form')} />
            <QuickAction icon="calendar" label="Kỳ thực tập" colors={['#34D399', '#22D3EE']} onPress={() => router.push('/periods')} />
            <QuickAction icon="receipt" label="Nhật ký" colors={['#FBBF24', '#FB7185']} onPress={() => router.push('/audit')} />
          </View>

          <SectionTitle title={`Cần xử lý (${todo.length})`} action={todo.length ? 'Tất cả' : undefined} onAction={() => router.push('/applications')} />
          {todo.length === 0 ? (
            <Glass style={{ padding: 20, alignItems: 'center' }}>
              <Text style={{ fontSize: 34 }}>🎉</Text>
              <Text style={[type.h3, { marginTop: 8 }]}>Không còn hồ sơ tồn đọng</Text>
            </Glass>
          ) : (
            <View style={{ gap: 12 }}>
              {todo.slice(0, 4).map((a, i) => (
                <Animated.View key={a.id} entering={FadeInDown.delay(350 + i * 70).springify()}>
                  <ApplicationCard a={a} opp={d.map[a.opportunityId]} showStudent />
                </Animated.View>
              ))}
            </View>
          )}
        </>
      ) : null}
    </Animated.ScrollView>
  );
}

function QuickAction({ icon, label, colors: c, onPress }: { icon: IconName; label: string; colors: readonly [string, string]; onPress: () => void }) {
  return (
    <PressableScale onPress={onPress} style={{ flex: 1 }}>
      <Glass style={{ alignItems: 'center', paddingVertical: 16 }}>
        <GradientIcon icon={icon} colors={c} size={42} />
        <Text style={[type.small, { marginTop: 8, color: colors.text, fontWeight: '600' }]}>{label}</Text>
      </Glass>
    </PressableScale>
  );
}

/* =============================== ADMIN =============================== */
function AdminHome({ header, pad }: HomeProps) {
  const q = useAsync(async () => {
    const [users, audit] = await Promise.all([api.users.list({ pageSize: 200 }), api.audit.search({ pageSize: 6 })]);
    return { users: users.items, total: users.totalCount, audit: audit.items };
  });
  const d = q.data;
  const roles = (['Student', 'InternshipCoordinator', 'SystemAdministrator'] as const).map((r) => ({ r, n: d?.users.filter((u) => u.role === r).length ?? 0 }));
  const locked = d?.users.filter((u) => !u.isActive).length ?? 0;

  return (
    <Animated.ScrollView contentContainerStyle={pad} showsVerticalScrollIndicator={false} refreshControl={<RefreshControl refreshing={q.refreshing} onRefresh={q.refresh} tintColor="#A78BFA" />}>
      {header}
      {q.loading ? (
        <HomeSkeleton />
      ) : q.error ? (
        <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
      ) : d ? (
        <>
          <Animated.View entering={FadeInDown.springify()}>
            <LinearGradient colors={['#B45309', '#BE185D', '#6D28D9']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.hero}>
              <Text style={[type.tiny, { color: 'rgba(255,255,255,0.8)' }]}>TỔNG SỐ TÀI KHOẢN</Text>
              <CountUp value={d.total} style={[type.hero, { fontSize: 52, marginTop: 4 }]} />
              <View style={[styles.row, { marginTop: 14, gap: 8, flexWrap: 'wrap' }]}>
                {roles.map(({ r, n }) => (
                  <View key={r} style={styles.heroChip}>
                    <Ionicons name={roleMeta[r].icon} size={13} color="#fff" />
                    <Text style={{ color: '#fff', fontWeight: '700', marginLeft: 5, fontSize: 12 }}>
                      {n} {roleMeta[r].label}
                    </Text>
                  </View>
                ))}
                <View style={[styles.heroChip, { backgroundColor: 'rgba(0,0,0,0.25)' }]}>
                  <Ionicons name="lock-closed" size={13} color="#fff" />
                  <Text style={{ color: '#fff', fontWeight: '700', marginLeft: 5, fontSize: 12 }}>{locked} bị khóa</Text>
                </View>
              </View>
              <Ionicons name="shield-checkmark" size={130} color="rgba(255,255,255,0.08)" style={styles.heroDeco} />
            </LinearGradient>
          </Animated.View>

          <SectionTitle title="Thao tác nhanh" />
          <View style={[styles.row, { gap: 10 }]}>
            <QuickAction icon="person-add" label="Tạo tài khoản" colors={['#FBBF24', '#FB7185']} onPress={() => router.push('/users?create=1')} />
            <QuickAction icon="receipt" label="Nhật ký" colors={['#8B5CF6', '#22D3EE']} onPress={() => router.push('/audit')} />
            <QuickAction icon="calendar" label="Kỳ thực tập" colors={['#34D399', '#22D3EE']} onPress={() => router.push('/periods')} />
          </View>

          <SectionTitle title="Hoạt động gần đây" action="Tất cả" onAction={() => router.push('/audit')} />
          <Glass style={{ paddingHorizontal: 16, paddingVertical: 6 }}>
            {d.audit.map((l, i) => (
              <Animated.View key={l.id} entering={FadeInDown.delay(i * 60).springify()} style={[styles.row, { paddingVertical: 12, borderTopWidth: i ? StyleSheet.hairlineWidth : 0, borderColor: colors.border }]}>
                <View style={styles.auditDot} />
                <View style={{ flex: 1, marginLeft: 12 }}>
                  <Text style={{ color: colors.text, fontWeight: '600' }}>
                    {l.entityType} · {l.action}
                  </Text>
                  {l.reason && (
                    <Text style={type.small} numberOfLines={1}>
                      {l.reason}
                    </Text>
                  )}
                </View>
                <Text style={type.small}>{relative(l.createdAtUtc)}</Text>
              </Animated.View>
            ))}
          </Glass>
        </>
      ) : null}
    </Animated.ScrollView>
  );
}

function HomeSkeleton() {
  return (
    <View style={{ gap: 16 }}>
      <Skeleton height={170} radius={22} />
      <Skeleton height={110} radius={22} />
      <View style={[styles.row, { gap: 10 }]}>
        <Skeleton height={110} radius={22} style={{ flex: 1 }} />
        <Skeleton height={110} radius={22} style={{ flex: 1 }} />
        <Skeleton height={110} radius={22} style={{ flex: 1 }} />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center' },
  demoPill: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 10,
    paddingVertical: 6,
    borderRadius: 999,
    backgroundColor: 'rgba(251,191,36,0.12)',
    borderWidth: 1,
    borderColor: 'rgba(251,191,36,0.35)',
  },
  hero: { borderRadius: 26, padding: 22, overflow: 'hidden' },
  heroDeco: { position: 'absolute', right: -20, bottom: -24, transform: [{ rotate: '-15deg' }] },
  heroChip: { flexDirection: 'row', alignItems: 'center', paddingHorizontal: 10, paddingVertical: 6, borderRadius: 999, backgroundColor: 'rgba(255,255,255,0.18)' },
  grid: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', rowGap: 12 },
  liveDot: { width: 10, height: 10, borderRadius: 5, backgroundColor: colors.green, shadowColor: colors.green, shadowOpacity: 1, shadowRadius: 6 },
  auditDot: { width: 8, height: 8, borderRadius: 4, backgroundColor: colors.primary },
});

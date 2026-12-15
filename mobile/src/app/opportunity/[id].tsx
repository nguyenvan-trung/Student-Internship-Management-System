import React, { useState } from 'react';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, {
  Extrapolation,
  FadeInDown,
  FadeInUp,
  interpolate,
  useAnimatedScrollHandler,
  useAnimatedStyle,
  useSharedValue,
} from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { fmtDate, relative } from '@/lib/format';
import { applicationStatus, colors, fieldIcon, hashGradient, opportunityStatus, periodStatus, type } from '@/theme';
import { Badge, ErrorState, Glass, GradientButton, IconButton, InfoRow, Skeleton } from '@/components/primitives';
import { ProgressRing } from '@/components/ProgressRing';
import { useOverlay } from '@/components/Overlays';

const HERO = 300;

export default function OpportunityDetail() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const { user } = useAuth();
  const isStudent = user?.role === 'Student';
  const isCoord = user?.role === 'InternshipCoordinator';
  const insets = useSafeAreaInsets();
  const { width } = useWindowDimensions();
  const { toast, toastError, confirm } = useOverlay();
  const [busy, setBusy] = useState(false);

  const q = useAsync(async () => {
    const o = await api.opportunities.get(id);
    const [period, apps] = await Promise.all([
      api.periods.get(o.periodId).catch(() => undefined),
      isStudent || isCoord ? api.applications.list({ opportunityId: id, pageSize: 100 }).catch(() => undefined) : Promise.resolve(undefined),
    ]);
    return { o, period, apps: apps?.items ?? [] };
  }, [id]);

  const y = useSharedValue(0);
  const onScroll = useAnimatedScrollHandler((e) => {
    y.value = e.contentOffset.y;
  });
  const heroStyle = useAnimatedStyle(() => ({
    transform: [
      { translateY: interpolate(y.value, [-HERO, 0, HERO], [-HERO / 2, 0, HERO * 0.6]) },
      { scale: interpolate(y.value, [-HERO, 0], [2, 1], Extrapolation.CLAMP) },
    ],
  }));
  const markStyle = useAnimatedStyle(() => ({
    transform: [{ rotate: `${interpolate(y.value, [0, HERO], [0, 25], Extrapolation.CLAMP)}deg` }, { scale: interpolate(y.value, [0, HERO], [1, 0.6], Extrapolation.CLAMP) }],
    opacity: interpolate(y.value, [0, HERO * 0.7], [1, 0], Extrapolation.CLAMP),
  }));
  const barStyle = useAnimatedStyle(() => ({ opacity: interpolate(y.value, [HERO - 120, HERO - 60], [0, 1], Extrapolation.CLAMP) }));

  const d = q.data;
  const g = d ? hashGradient(d.o.organization) : (['#8B5CF6', '#22D3EE'] as [string, string]);
  const mine = d?.apps.find((a) => !['Withdrawn', 'Rejected'].includes(a.status)) ?? d?.apps[0];

  const act = async (kind: 'publish' | 'close') => {
    if (!d) return;
    const r = await confirm(
      kind === 'publish'
        ? { title: 'Công bố vị trí này?', message: 'Sinh viên sẽ thấy và có thể ứng tuyển ngay.', icon: 'megaphone', confirmText: 'Công bố' }
        : { title: 'Đóng nhận hồ sơ?', message: 'Sinh viên không thể ứng tuyển thêm vào vị trí này.', danger: true, icon: 'lock-closed', confirmText: 'Đóng vị trí' },
    );
    if (!r.ok) return;
    setBusy(true);
    try {
      const o = kind === 'publish' ? await api.opportunities.publish(d.o.id) : await api.opportunities.close(d.o.id);
      q.setData({ ...d, o });
      toast('success', kind === 'publish' ? 'Đã công bố vị trí 🎉' : 'Đã đóng vị trí');
    } catch (e) {
      toastError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <View style={{ flex: 1 }}>
      <Animated.View style={[styles.hero, { height: HERO + insets.top }, heroStyle]}>
        <LinearGradient colors={[g[0], g[1], colors.bg]} locations={[0, 0.6, 1]} start={{ x: 0, y: 0 }} end={{ x: 0.6, y: 1 }} style={StyleSheet.absoluteFill} />
        {d && (
          <Animated.View style={[{ position: 'absolute', right: -30, top: insets.top + 30 }, markStyle]}>
            <Ionicons name={fieldIcon(d.o.field)} size={width * 0.5} color="rgba(255,255,255,0.13)" />
          </Animated.View>
        )}
      </Animated.View>

      <Animated.ScrollView onScroll={onScroll} scrollEventThrottle={16} showsVerticalScrollIndicator={false} contentContainerStyle={{ paddingTop: insets.top + 90, paddingBottom: insets.bottom + 130, paddingHorizontal: 20 }}>
        {q.loading ? (
          <View style={{ gap: 14 }}>
            <Skeleton height={34} width="80%" />
            <Skeleton height={18} width="50%" />
            <Skeleton height={180} radius={22} style={{ marginTop: 40 }} />
          </View>
        ) : q.error || !d ? (
          <ErrorState message={q.error?.message ?? ''} status={q.error?.status} onRetry={q.refresh} />
        ) : (
          <>
            <Animated.View entering={FadeInDown.springify()}>
              <Badge meta={opportunityStatus[d.o.status]} />
              <Text style={[type.hero, { marginTop: 12, fontSize: 30, lineHeight: 36 }]}>{d.o.title}</Text>
              <View style={[styles.row, { marginTop: 10 }]}>
                <Ionicons name="business" size={16} color="rgba(255,255,255,0.85)" />
                <Text style={{ color: 'rgba(255,255,255,0.9)', fontWeight: '700', fontSize: 16, marginLeft: 6 }}>{d.o.organization}</Text>
              </View>
            </Animated.View>

            <Animated.View entering={FadeInDown.delay(100).springify()}>
              <Glass style={[styles.row, { padding: 18, marginTop: 36 }]} glow={g[0]}>
                <ProgressRing progress={d.o.quota ? d.o.acceptedCount / d.o.quota : 0} size={96} stroke={10} colors={g}>
                  <Text style={[type.h1, { fontSize: 24 }]}>{d.o.remainingSlots}</Text>
                  <Text style={[type.tiny, { marginTop: -2 }]}>CÒN LẠI</Text>
                </ProgressRing>
                <View style={{ flex: 1, marginLeft: 18, gap: 8 }}>
                  <Mini icon="people" text={`Chỉ tiêu ${d.o.quota} · đã nhận ${d.o.acceptedCount}`} />
                  <Mini icon="location" text={d.o.location} />
                  <Mini icon="pricetag" text={d.o.field} />
                </View>
              </Glass>
            </Animated.View>

            {mine && (
              <Animated.View entering={FadeInDown.delay(160).springify()}>
                <Glass style={[styles.row, { padding: 14, marginTop: 14, borderColor: applicationStatus[mine.status].color + '55' }]}>
                  <Ionicons name={applicationStatus[mine.status].icon} size={22} color={applicationStatus[mine.status].color} />
                  <Text style={[type.body, { flex: 1, marginLeft: 10 }]}>
                    {isStudent ? 'Hồ sơ của bạn: ' : `${d.apps.length} hồ sơ · mới nhất: `}
                    <Text style={{ fontWeight: '800', color: applicationStatus[mine.status].color }}>{applicationStatus[mine.status].label}</Text>
                  </Text>
                </Glass>
              </Animated.View>
            )}

            <Animated.View entering={FadeInDown.delay(220).springify()}>
              <Text style={[type.h2, { marginTop: 26, marginBottom: 10 }]}>Mô tả công việc</Text>
              <Text style={[type.body, { color: colors.textDim, lineHeight: 24 }]}>{d.o.description}</Text>
              <Text style={[type.h2, { marginTop: 24, marginBottom: 10 }]}>Yêu cầu</Text>
              <Glass style={{ padding: 16 }}>
                {d.o.requirements
                  .split(/[.\n]/)
                  .map((s) => s.trim())
                  .filter(Boolean)
                  .map((s, i) => (
                    <View key={i} style={[styles.row, { alignItems: 'flex-start', marginBottom: 8 }]}>
                      <Ionicons name="checkmark-circle" size={18} color={colors.green} style={{ marginTop: 2 }} />
                      <Text style={[type.body, { flex: 1, marginLeft: 10, color: colors.textDim }]}>{s}</Text>
                    </View>
                  ))}
              </Glass>
            </Animated.View>

            {d.period && (
              <Animated.View entering={FadeInDown.delay(280).springify()}>
                <Text style={[type.h2, { marginTop: 24, marginBottom: 10 }]}>Kỳ thực tập</Text>
                <Glass style={{ paddingHorizontal: 16, paddingVertical: 6 }}>
                  <View style={[styles.row, { justifyContent: 'space-between', paddingVertical: 10 }]}>
                    <Text style={[type.h3, { flex: 1 }]}>{d.period.name}</Text>
                    <Badge meta={periodStatus[d.period.status]} size="sm" />
                  </View>
                  <InfoRow icon="play-outline" label="Bắt đầu" value={fmtDate(d.period.startDateUtc)} />
                  <InfoRow icon="flag-outline" label="Kết thúc" value={fmtDate(d.period.endDateUtc)} />
                  <InfoRow
                    icon="alarm-outline"
                    label="Hạn nộp hồ sơ"
                    value={`${fmtDate(d.period.applicationDeadlineUtc)} · ${relative(d.period.applicationDeadlineUtc)}`}
                    valueStyle={{ color: new Date(d.period.applicationDeadlineUtc) > new Date() ? colors.amber : colors.red }}
                  />
                  <InfoRow icon="layers-outline" label="Tối đa hồ sơ / SV" value={String(d.period.maxApplicationsPerStudent)} />
                </Glass>
              </Animated.View>
            )}
          </>
        )}
      </Animated.ScrollView>

      {/* top bar */}
      <View style={[styles.top, { paddingTop: insets.top + 6 }]} pointerEvents="box-none">
        <Animated.View style={[StyleSheet.absoluteFill, { backgroundColor: 'rgba(10,11,28,0.94)', borderBottomWidth: StyleSheet.hairlineWidth, borderColor: colors.borderStrong }, barStyle]} />
        <IconButton icon="chevron-back" label="Quay lại" onPress={() => router.back()} />
        <Animated.Text numberOfLines={1} style={[type.h3, { flex: 1, textAlign: 'center', marginHorizontal: 10 }, barStyle]}>
          {d?.o.title}
        </Animated.Text>
        {isCoord && d ? <IconButton icon="create-outline" label="Sửa vị trí" onPress={() => router.push(`/opportunity-form?id=${d.o.id}`)} /> : <View style={{ width: 42 }} />}
      </View>

      {/* CTA */}
      {d && (
        <Animated.View entering={FadeInUp.delay(350).springify()} style={[styles.footer, { paddingBottom: insets.bottom + 14 }]}>
          {isStudent &&
            (mine && !['Withdrawn', 'Rejected'].includes(mine.status) ? (
              <GradientButton title={mine.status === 'Draft' ? 'Tiếp tục hồ sơ nháp' : 'Xem hồ sơ của tôi'} icon="document-text" onPress={() => router.push(`/application/${mine.id}`)} />
            ) : d.o.status === 'Published' && d.o.remainingSlots > 0 ? (
              <GradientButton title="Ứng tuyển ngay" icon="paper-plane" onPress={() => router.push(`/apply/${d.o.id}`)} />
            ) : (
              <GradientButton title="Vị trí không còn nhận hồ sơ" disabled onPress={() => {}} />
            ))}
          {isCoord && (
            <View style={[styles.row, { gap: 10 }]}>
              {d.apps.length > 0 && <GradientButton title={`Hồ sơ (${d.apps.length})`} variant="ghost" icon="documents" onPress={() => router.push('/applications')} style={{ flex: 1 }} />}
              {d.o.status === 'Published' ? (
                <GradientButton title="Đóng vị trí" variant="danger" icon="lock-closed" loading={busy} onPress={() => act('close')} style={{ flex: 1 }} />
              ) : (
                <GradientButton title="Công bố" icon="megaphone" loading={busy} onPress={() => act('publish')} style={{ flex: 1 }} />
              )}
            </View>
          )}
        </Animated.View>
      )}
    </View>
  );
}

function Mini({ icon, text }: { icon: React.ComponentProps<typeof Ionicons>['name']; text: string }) {
  return (
    <View style={styles.row}>
      <Ionicons name={icon} size={15} color={colors.textDim} />
      <Text style={[type.small, { marginLeft: 8, color: colors.text }]} numberOfLines={1}>
        {text}
      </Text>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center' },
  hero: { position: 'absolute', top: 0, left: 0, right: 0, overflow: 'hidden' },
  top: { position: 'absolute', top: 0, left: 0, right: 0, flexDirection: 'row', alignItems: 'center', paddingHorizontal: 16, paddingBottom: 8 },
  footer: {
    position: 'absolute',
    left: 0,
    right: 0,
    bottom: 0,
    paddingHorizontal: 20,
    paddingTop: 14,
    backgroundColor: 'rgba(7,8,20,0.94)',
    borderTopWidth: StyleSheet.hairlineWidth,
    borderTopColor: colors.borderStrong,
  },
});

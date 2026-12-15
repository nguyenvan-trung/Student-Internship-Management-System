import React, { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, { FadeInDown, ZoomIn } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import type { ApplicationResponse } from '@/api/types';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { fmtDateTime, shortId } from '@/lib/format';
import { applicationStatus, colors, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { ErrorState, Glass, GradientButton, PressableScale, Skeleton } from '@/components/primitives';
import { Timeline } from '@/components/Flow';
import { CompanyMark } from '@/components/Cards';
import { useOverlay } from '@/components/Overlays';

export default function ApplicationDetail() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const { user } = useAuth();
  const isStudent = user?.role === 'Student';
  const isCoord = user?.role === 'InternshipCoordinator';
  const { toast, toastError, confirm, celebrate } = useOverlay();
  const [busy, setBusy] = useState<string | null>(null);

  const q = useAsync(async () => {
    const a = await api.applications.get(id);
    const o = await api.opportunities.get(a.opportunityId).catch(() => undefined);
    return { a, o };
  }, [id]);

  const run = async (key: string, fn: () => Promise<ApplicationResponse>, success: string, party = false) => {
    setBusy(key);
    try {
      const a = await fn();
      q.setData((d) => (d ? { ...d, a } : d));
      if (party) celebrate();
      toast('success', success);
    } catch (e) {
      toastError(e);
    } finally {
      setBusy(null);
    }
  };

  const d = q.data;
  const a = d?.a;
  const meta = a ? applicationStatus[a.status] : undefined;

  const timeline = a
    ? [
        { title: 'Tạo hồ sơ nháp', time: fmtDateTime(a.createdAtUtc), color: colors.textDim, icon: 'create-outline' as const },
        a.submittedAtUtc
          ? { title: 'Đã nộp hồ sơ', time: fmtDateTime(a.submittedAtUtc), color: colors.blue, icon: 'paper-plane' as const }
          : { title: 'Chờ nộp hồ sơ', color: colors.textMuted, icon: 'paper-plane-outline' as const, pending: true },
        ...(a.status === 'UnderReview' ? [{ title: 'Cán bộ đang xét duyệt', color: colors.amber, icon: 'hourglass' as const }] : []),
        a.status === 'Accepted'
          ? { title: 'Được nhận 🎉', time: fmtDateTime(a.reviewedAtUtc), note: a.reviewReason, color: colors.green, icon: 'checkmark-circle' as const }
          : a.status === 'Rejected'
            ? { title: 'Không được nhận', time: fmtDateTime(a.reviewedAtUtc), note: a.reviewReason, color: colors.red, icon: 'close-circle' as const }
            : a.status === 'Withdrawn'
              ? { title: 'Đã rút hồ sơ', note: a.reviewReason, color: colors.textMuted, icon: 'return-up-back' as const }
              : { title: 'Kết quả xét duyệt', color: colors.textMuted, icon: 'ribbon-outline' as const, pending: true },
      ]
    : [];

  const footer = a && (
    <View style={{ gap: 10 }}>
      {isStudent && a.status === 'Draft' && (
        <View style={styles.row2}>
          <GradientButton title="Chỉnh sửa" variant="ghost" icon="create-outline" onPress={() => router.push(`/apply/${a.opportunityId}?applicationId=${a.id}`)} style={{ flex: 1 }} />
          <GradientButton
            title="Nộp hồ sơ"
            icon="paper-plane"
            loading={busy === 'submit'}
            onPress={async () => {
              const r = await confirm({ title: 'Nộp hồ sơ?', message: 'Sau khi nộp sẽ không chỉnh sửa được thư giới thiệu.', icon: 'paper-plane', confirmText: 'Nộp ngay' });
              if (r.ok) run('submit', () => api.applications.submit(a.id), 'Nộp hồ sơ thành công 🚀', true);
            }}
            style={{ flex: 1.3 }}
          />
        </View>
      )}
      {isStudent && ['Draft', 'Submitted', 'UnderReview'].includes(a.status) && (
        <GradientButton
          title="Rút hồ sơ"
          variant={a.status === 'Draft' ? 'ghost' : 'danger'}
          icon="return-up-back"
          loading={busy === 'withdraw'}
          small={a.status === 'Draft'}
          onPress={async () => {
            const r = await confirm({ title: 'Rút hồ sơ này?', message: 'Thao tác không thể hoàn tác. Bạn có thể ứng tuyển lại nếu vị trí còn nhận.', danger: true, confirmText: 'Rút hồ sơ', reason: { label: 'Lý do (không bắt buộc)' } });
            if (r.ok) run('withdraw', () => api.applications.withdraw(a.id, r.reason || undefined), 'Đã rút hồ sơ');
          }}
        />
      )}
      {isCoord && a.status === 'Submitted' && (
        <GradientButton title="Bắt đầu xét duyệt" variant="ghost" icon="hourglass-outline" loading={busy === 'start'} onPress={() => run('start', () => api.applications.startReview(a.id), 'Đã chuyển sang Đang xét')} small />
      )}
      {isCoord && ['Submitted', 'UnderReview'].includes(a.status) && (
        <View style={styles.row2}>
          <GradientButton
            title="Từ chối"
            variant="danger"
            icon="close"
            loading={busy === 'reject'}
            onPress={async () => {
              const r = await confirm({ title: 'Từ chối hồ sơ?', message: 'Sinh viên sẽ thấy lý do bạn nhập.', danger: true, confirmText: 'Từ chối', reason: { label: 'Lý do từ chối', required: true } });
              if (r.ok) run('reject', () => api.applications.review(a.id, 'Reject', r.reason), 'Đã từ chối hồ sơ');
            }}
            style={{ flex: 1 }}
          />
          <GradientButton
            title="Duyệt nhận"
            icon="checkmark-done"
            colors={['#34D399', '#22D3EE']}
            loading={busy === 'accept'}
            onPress={async () => {
              const r = await confirm({ title: 'Nhận sinh viên này?', message: 'Hệ thống tạo đợt thực tập chờ sinh viên xác nhận và trừ 1 chỉ tiêu.', icon: 'ribbon', confirmText: 'Duyệt nhận', reason: { label: 'Nhận xét (không bắt buộc)' } });
              if (r.ok) run('accept', () => api.applications.review(a.id, 'Accept', r.reason || undefined), 'Đã nhận sinh viên 🎉', true);
            }}
            style={{ flex: 1.2 }}
          />
        </View>
      )}
      {a.status === 'Accepted' && a.createdPlacementId && (
        <GradientButton title="Xem đợt thực tập" icon="rocket" onPress={() => router.push(`/placement/${a.createdPlacementId}`)} />
      )}
    </View>
  );

  const hasFooter = !!a && (['Draft', 'Submitted', 'UnderReview'].includes(a.status) || (a.status === 'Accepted' && !!a.createdPlacementId));

  return (
    <Screen title="Chi tiết hồ sơ" subtitle={a ? `Mã hồ sơ #${shortId(a.id)}` : undefined} back refreshing={q.refreshing} onRefresh={q.refresh} footer={hasFooter ? footer : undefined}>
      {q.loading ? (
        <View style={{ gap: 14 }}>
          <Skeleton height={150} radius={22} />
          <Skeleton height={220} radius={22} />
        </View>
      ) : q.error || !d || !a || !meta ? (
        <ErrorState message={q.error?.message ?? ''} status={q.error?.status} onRetry={q.refresh} />
      ) : (
        <>
          <Animated.View entering={FadeInDown.springify()}>
            <LinearGradient colors={[meta.color + '55', meta.color + '10']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.statusCard}>
              <Animated.View key={a.status} entering={ZoomIn.springify().damping(9)} style={[styles.statusIcon, { backgroundColor: meta.color + '33' }]}>
                <Ionicons name={meta.icon} size={34} color={meta.color} />
              </Animated.View>
              <View style={{ flex: 1, marginLeft: 16 }}>
                <Text style={type.tiny}>TRẠNG THÁI</Text>
                <Text style={[type.h1, { color: meta.color, marginTop: 2 }]}>{meta.label}</Text>
                {isCoord && <Text style={[type.small, { marginTop: 4 }]}>Sinh viên #{shortId(a.studentId)}</Text>}
              </View>
            </LinearGradient>
          </Animated.View>

          {d.o && (
            <Animated.View entering={FadeInDown.delay(80).springify()}>
              <PressableScale onPress={() => router.push(`/opportunity/${d.o!.id}`)}>
                <Glass style={[styles.row, { padding: 16, marginTop: 14 }]}>
                  <CompanyMark name={d.o.organization} field={d.o.field} size={44} />
                  <View style={{ flex: 1, marginLeft: 12 }}>
                    <Text style={type.h3} numberOfLines={1}>
                      {d.o.title}
                    </Text>
                    <Text style={type.small}>{d.o.organization}</Text>
                  </View>
                  <Ionicons name="open-outline" size={18} color={colors.textMuted} />
                </Glass>
              </PressableScale>
            </Animated.View>
          )}

          <Text style={[type.h2, { marginTop: 26, marginBottom: 14 }]}>Tiến trình</Text>
          <Glass style={{ padding: 18 }}>
            <Timeline items={timeline} />
          </Glass>

          <Animated.View entering={FadeInDown.delay(200).springify()}>
            <Text style={[type.h2, { marginTop: 26, marginBottom: 12 }]}>Thư giới thiệu</Text>
            <Glass style={{ padding: 18 }}>
              <Ionicons name="chatbubble-ellipses-outline" size={22} color={colors.primary} />
              <Text style={[type.body, { color: colors.textDim, marginTop: 10, lineHeight: 24 }]}>{a.coverLetter || 'Chưa có nội dung.'}</Text>
            </Glass>
          </Animated.View>
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center' },
  row2: { flexDirection: 'row', gap: 10 },
  statusCard: { flexDirection: 'row', alignItems: 'center', padding: 20, borderRadius: 24, borderWidth: 1, borderColor: colors.border },
  statusIcon: { width: 68, height: 68, borderRadius: 22, alignItems: 'center', justifyContent: 'center' },
});

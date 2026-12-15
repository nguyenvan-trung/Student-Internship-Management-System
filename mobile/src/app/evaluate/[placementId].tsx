import React, { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, { FadeInDown, ZoomIn } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import { ApiError, calcEvaluation } from '@/api/types';
import { useAsync } from '@/lib/useAsync';
import { colors, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { ScoreSlider } from '@/components/ScoreSlider';
import { ProgressRing } from '@/components/ProgressRing';
import { Field } from '@/components/Field';
import { ErrorState, Glass, GradientButton, Skeleton } from '@/components/primitives';
import { useOverlay } from '@/components/Overlays';

export default function Evaluate() {
  const { placementId } = useLocalSearchParams<{ placementId: string }>();
  const { toast, toastError, celebrate } = useOverlay();
  const [s, setS] = useState({ attitudeScore: 7, technicalScore: 7, reportingScore: 7 });
  const [comments, setComments] = useState('');
  const [err, setErr] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  const q = useAsync(async () => {
    const p = await api.placements.get(placementId);
    const existing = await api.evaluations.get(placementId).catch(() => undefined);
    return { p, existing };
  }, [placementId]);

  useEffect(() => {
    const e = q.data?.existing;
    if (e) {
      setS({ attitudeScore: e.attitudeScore, technicalScore: e.technicalScore, reportingScore: e.reportingScore });
      setComments(e.comments);
    }
  }, [q.data]);

  const { totalScore, outcome } = calcEvaluation(s.attitudeScore, s.technicalScore, s.reportingScore);
  const pass = outcome === 'Pass';
  const ring: readonly [string, string] = pass ? ['#34D399', '#22D3EE'] : ['#FB7185', '#E11D48'];

  const save = async () => {
    setBusy(true);
    setErr(null);
    try {
      const e = await api.evaluations.upsert(placementId, { ...s, comments });
      if (e.outcome === 'Pass') celebrate();
      toast('success', 'Đã lưu phiếu đánh giá', `Tổng điểm ${e.totalScore.toFixed(2)} · ${e.outcome === 'Pass' ? 'Đạt' : 'Không đạt'}`);
      router.back();
    } catch (e) {
      setErr(e as ApiError);
      toastError(e, 'Chưa lưu được phiếu');
    } finally {
      setBusy(false);
    }
  };

  const editable = q.data?.p.status === 'AwaitingEvaluation';

  return (
    <Screen
      title="Phiếu đánh giá"
      subtitle="Điểm tổng & kết quả do hệ thống tự tính"
      back
      footer={q.data && editable ? <GradientButton title="Lưu phiếu đánh giá" icon="save" loading={busy} onPress={save} /> : undefined}
    >
      {q.loading ? (
        <Skeleton height={200} radius={22} />
      ) : q.error || !q.data ? (
        <ErrorState message={q.error?.message ?? ''} status={q.error?.status} onRetry={q.refresh} />
      ) : (
        <>
          {!editable && (
            <Glass style={[styles.row, { padding: 14, marginBottom: 14, borderColor: colors.amber + '66' }]}>
              <Ionicons name="information-circle" size={20} color={colors.amber} />
              <Text style={[type.small, { flex: 1, marginLeft: 10 }]}>Chỉ chấm điểm khi đợt thực tập ở trạng thái “Chờ đánh giá”.</Text>
            </Glass>
          )}
          <Animated.View entering={FadeInDown.springify()}>
            <Glass style={[styles.row, { padding: 20 }]} glow={ring[0]}>
              <ProgressRing progress={totalScore / 10} size={130} stroke={13} colors={ring} delay={0}>
                <Text style={[type.hero, { fontSize: 32 }]}>{totalScore.toFixed(2)}</Text>
                <Text style={type.tiny}>TỔNG ĐIỂM</Text>
              </ProgressRing>
              <View style={{ flex: 1, marginLeft: 18 }}>
                <Animated.View key={outcome} entering={ZoomIn.springify().damping(9)}>
                  <LinearGradient colors={ring} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.outcome}>
                    <Ionicons name={pass ? 'ribbon' : 'alert-circle'} size={18} color="#fff" />
                    <Text style={{ color: '#fff', fontWeight: '800', marginLeft: 6, fontSize: 15 }}>{pass ? 'ĐẠT' : 'KHÔNG ĐẠT'}</Text>
                  </LinearGradient>
                </Animated.View>
                <Text style={[type.small, { marginTop: 12, lineHeight: 19 }]}>0.3 × Thái độ + 0.5 × Chuyên môn + 0.2 × Báo cáo. Đạt khi ≥ 5.0</Text>
              </View>
            </Glass>
          </Animated.View>

          <Animated.View entering={FadeInDown.delay(100).springify()}>
            <Glass style={{ padding: 18, paddingBottom: 0, marginTop: 16 }}>
              <ScoreSlider label="Thái độ" weight="30%" icon="heart" value={s.attitudeScore} onChange={(v) => setS({ ...s, attitudeScore: v })} disabled={!editable} />
              <ScoreSlider label="Chuyên môn" weight="50%" icon="code-slash" value={s.technicalScore} onChange={(v) => setS({ ...s, technicalScore: v })} disabled={!editable} />
              <ScoreSlider label="Báo cáo" weight="20%" icon="document-text" value={s.reportingScore} onChange={(v) => setS({ ...s, reportingScore: v })} disabled={!editable} />
            </Glass>
          </Animated.View>

          <Animated.View entering={FadeInDown.delay(180).springify()} style={{ marginTop: 16 }}>
            <Field
              label="Nhận xét"
              icon="chatbox-ellipses-outline"
              value={comments}
              onChangeText={setComments}
              multiline
              editable={editable}
              hint="Tối thiểu 10 ký tự"
              error={err?.fieldError('comments')}
            />
          </Animated.View>
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center' },
  outcome: { flexDirection: 'row', alignItems: 'center', alignSelf: 'flex-start', paddingHorizontal: 14, paddingVertical: 8, borderRadius: 999 },
});

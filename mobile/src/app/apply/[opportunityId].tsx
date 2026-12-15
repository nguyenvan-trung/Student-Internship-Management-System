import React, { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import Animated, { FadeInDown, useAnimatedStyle, withTiming } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import { ApiError, ApplicationResponse } from '@/api/types';
import { useAsync } from '@/lib/useAsync';
import { colors, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { Field } from '@/components/Field';
import { ErrorState, Glass, GradientButton, Skeleton } from '@/components/primitives';
import { CompanyMark } from '@/components/Cards';
import { useOverlay } from '@/components/Overlays';

const MAX = 4000;
const TIPS = ['Vì sao bạn chọn vị trí này?', 'Kỹ năng / dự án nổi bật liên quan', 'Bạn muốn học được gì sau kỳ thực tập'];

export default function Apply() {
  const { opportunityId, applicationId } = useLocalSearchParams<{ opportunityId: string; applicationId?: string }>();
  const { toast, toastError, confirm, celebrate } = useOverlay();
  const [letter, setLetter] = useState('');
  const [draft, setDraft] = useState<ApplicationResponse | null>(null);
  const [busy, setBusy] = useState<'save' | 'submit' | null>(null);
  const [err, setErr] = useState<ApiError | null>(null);

  const q = useAsync(async () => {
    const o = await api.opportunities.get(opportunityId);
    const existing = applicationId ? await api.applications.get(applicationId) : null;
    return { o, existing };
  }, [opportunityId, applicationId]);

  useEffect(() => {
    if (q.data?.existing) {
      setDraft(q.data.existing);
      setLetter(q.data.existing.coverLetter);
    }
  }, [q.data]);

  const counter = useAnimatedStyle(() => ({ color: withTiming(letter.length > MAX * 0.9 ? colors.red : letter.length > 50 ? colors.green : colors.textMuted) }), [letter]);

  const saveDraft = async (): Promise<ApplicationResponse> => {
    if (draft) return api.applications.update(draft.id, letter);
    const a = await api.applications.create(opportunityId, letter);
    setDraft(a);
    return a;
  };

  const onSave = async () => {
    setBusy('save');
    setErr(null);
    try {
      await saveDraft();
      toast('success', 'Đã lưu nháp', 'Bạn có thể quay lại chỉnh sửa trước khi nộp.');
    } catch (e) {
      setErr(e as ApiError);
      toastError(e, 'Chưa lưu được nháp');
    } finally {
      setBusy(null);
    }
  };

  const onSubmit = async () => {
    const r = await confirm({
      title: 'Nộp hồ sơ?',
      message: 'Sau khi nộp bạn không thể chỉnh sửa thư giới thiệu. Bạn vẫn có thể rút hồ sơ khi chưa có kết quả.',
      icon: 'paper-plane',
      confirmText: 'Nộp ngay',
    });
    if (!r.ok) return;
    setBusy('submit');
    setErr(null);
    try {
      const a = await saveDraft();
      const submitted = await api.applications.submit(a.id);
      celebrate();
      toast('success', 'Nộp hồ sơ thành công 🚀', 'Chúc bạn may mắn! Theo dõi trạng thái trong mục Hồ sơ.');
      router.replace(`/application/${submitted.id}`);
    } catch (e) {
      setErr(e as ApiError);
      toastError(e, 'Hồ sơ chưa được nộp');
    } finally {
      setBusy(null);
    }
  };

  return (
    <Screen
      title={draft ? 'Chỉnh sửa hồ sơ' : 'Ứng tuyển'}
      subtitle="Bước 1: lưu nháp · Bước 2: nộp hồ sơ"
      back
      footer={
        q.data && (
          <View style={{ flexDirection: 'row', gap: 10 }}>
            <GradientButton title="Lưu nháp" variant="ghost" icon="save-outline" loading={busy === 'save'} disabled={!!busy} onPress={onSave} style={{ flex: 1 }} />
            <GradientButton title="Nộp hồ sơ" icon="paper-plane" loading={busy === 'submit'} disabled={!!busy} onPress={onSubmit} style={{ flex: 1.3 }} />
          </View>
        )
      }
    >
      {q.loading ? (
        <Skeleton height={90} radius={22} />
      ) : q.error || !q.data ? (
        <ErrorState message={q.error?.message ?? ''} status={q.error?.status} onRetry={q.refresh} />
      ) : (
        <>
          <Animated.View entering={FadeInDown.springify()}>
            <Glass style={[styles.row, { padding: 16 }]}>
              <CompanyMark name={q.data.o.organization} field={q.data.o.field} />
              <View style={{ flex: 1, marginLeft: 14 }}>
                <Text style={type.h3} numberOfLines={2}>
                  {q.data.o.title}
                </Text>
                <Text style={type.small}>
                  {q.data.o.organization} · {q.data.o.location}
                </Text>
              </View>
            </Glass>
          </Animated.View>

          <Animated.View entering={FadeInDown.delay(100).springify()}>
            <Text style={[type.tiny, { marginTop: 24, marginBottom: 10 }]}>GỢI Ý NỘI DUNG</Text>
            <View style={{ gap: 8 }}>
              {TIPS.map((t, i) => (
                <View key={t} style={styles.row}>
                  <View style={styles.tipNum}>
                    <Text style={{ color: colors.primary, fontWeight: '800', fontSize: 12 }}>{i + 1}</Text>
                  </View>
                  <Text style={[type.small, { marginLeft: 10, color: colors.textDim }]}>{t}</Text>
                </View>
              ))}
            </View>
          </Animated.View>

          <Animated.View entering={FadeInDown.delay(180).springify()} style={{ marginTop: 20 }}>
            <Field
              label="Thư giới thiệu"
              icon="create-outline"
              value={letter}
              onChangeText={(t) => setLetter(t.slice(0, MAX))}
              multiline
              error={err?.fieldError('coverLetter') ?? err?.fieldError('opportunityId')}
              style={{ minHeight: 220 }}
            />
            <View style={[styles.row, { justifyContent: 'space-between', marginTop: 8 }]}>
              <View style={styles.row}>
                <Ionicons name="shield-checkmark-outline" size={14} color={colors.textMuted} />
                <Text style={[type.small, { marginLeft: 6, fontSize: 12 }]}>Tự động gắn với tài khoản của bạn</Text>
              </View>
              <Animated.Text style={[{ fontWeight: '700', fontSize: 12 }, counter]}>
                {letter.length}/{MAX}
              </Animated.Text>
            </View>
          </Animated.View>

          {draft && (
            <Animated.View entering={FadeInDown.springify()}>
              <Glass style={[styles.row, { padding: 14, marginTop: 18 }]}>
                <Ionicons name="cloud-done-outline" size={20} color={colors.green} />
                <Text style={[type.small, { marginLeft: 10, flex: 1 }]}>Đã có bản nháp. Nhấn “Nộp hồ sơ” khi bạn sẵn sàng.</Text>
              </Glass>
            </Animated.View>
          )}
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center' },
  tipNum: { width: 24, height: 24, borderRadius: 8, backgroundColor: 'rgba(139,92,246,0.18)', alignItems: 'center', justifyContent: 'center' },
});

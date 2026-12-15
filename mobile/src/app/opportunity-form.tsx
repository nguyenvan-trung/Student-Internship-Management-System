import React, { useEffect, useState } from 'react';
import { ScrollView, Text, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import Animated, { FadeInDown } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import { ApiError, OpportunityInput } from '@/api/types';
import { useAsync } from '@/lib/useAsync';
import { colors, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { Field } from '@/components/Field';
import { Chip, ErrorState, Glass, GradientButton, IconButton, Skeleton } from '@/components/primitives';
import { CompanyMark } from '@/components/Cards';
import { useOverlay } from '@/components/Overlays';

const FIELDS = ['Software Engineering', 'Mobile', 'AI / ML', 'Data', 'Quality Assurance', 'Design', 'Cloud', 'Security'];
const empty: OpportunityInput = { title: '', organization: '', location: '', field: 'Software Engineering', description: '', requirements: '', quota: 2 };

export default function OpportunityForm() {
  const { id } = useLocalSearchParams<{ id?: string }>();
  const { toast, toastError } = useOverlay();
  const [f, setF] = useState<OpportunityInput>(empty);
  const [periodId, setPeriodId] = useState<string>();
  const [err, setErr] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  const q = useAsync(async () => {
    const periods = (await api.periods.list()).filter((p) => p.status === 'Open' || p.status === 'Draft');
    const existing = id ? await api.opportunities.get(id) : undefined;
    return { periods, existing };
  }, [id]);

  useEffect(() => {
    const e = q.data?.existing;
    if (e) {
      setF({ title: e.title, organization: e.organization, location: e.location, field: e.field, description: e.description, requirements: e.requirements, quota: e.quota });
      setPeriodId(e.periodId);
    } else if (q.data?.periods[0]) setPeriodId(q.data.periods.find((p) => p.status === 'Open')?.id ?? q.data.periods[0].id);
  }, [q.data]);

  const set = <K extends keyof OpportunityInput>(k: K) => (v: OpportunityInput[K]) => setF((x) => ({ ...x, [k]: v }));
  const fe = (k: string) => err?.fieldError(k);

  const save = async () => {
    setBusy(true);
    setErr(null);
    try {
      const o = id ? await api.opportunities.update(id, f) : await api.opportunities.create({ ...f, periodId: periodId! });
      toast('success', id ? 'Đã cập nhật vị trí' : 'Đã tạo vị trí (Nháp)', id ? undefined : 'Nhấn “Công bố” để sinh viên thấy vị trí này.');
      router.replace(`/opportunity/${o.id}`);
    } catch (e) {
      setErr(e as ApiError);
      toastError(e, 'Chưa lưu được');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen title={id ? 'Sửa vị trí' : 'Vị trí mới'} subtitle="Thông tin hiển thị cho sinh viên" back footer={<GradientButton title={id ? 'Lưu thay đổi' : 'Tạo vị trí'} icon="checkmark" loading={busy} disabled={!id && !periodId} onPress={save} />}>
      {q.loading ? (
        <Skeleton height={300} radius={22} />
      ) : q.error || !q.data ? (
        <ErrorState message={q.error?.message ?? ''} status={q.error?.status} onRetry={q.refresh} />
      ) : (
        <View style={{ gap: 14 }}>
          {/* live preview */}
          <Animated.View entering={FadeInDown.springify()}>
            <Glass style={{ flexDirection: 'row', alignItems: 'center', padding: 14 }}>
              <CompanyMark name={f.organization || 'X'} field={f.field} />
              <View style={{ flex: 1, marginLeft: 12 }}>
                <Text style={type.h3} numberOfLines={1}>
                  {f.title || 'Tên vị trí'}
                </Text>
                <Text style={type.small}>{f.organization || 'Đơn vị'} · {f.location || 'Địa điểm'}</Text>
              </View>
            </Glass>
          </Animated.View>

          {!id && (
            <>
              <Text style={type.tiny}>KỲ THỰC TẬP</Text>
              {q.data.periods.length === 0 ? (
                <Text style={{ color: colors.amber }}>Chưa có kỳ nào ở trạng thái Nháp/Đang mở. Hãy tạo kỳ trước.</Text>
              ) : (
                <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }}>
                  {q.data.periods.map((p) => (
                    <Chip key={p.id} label={p.name} icon="calendar-outline" active={periodId === p.id} onPress={() => setPeriodId(p.id)} />
                  ))}
                </ScrollView>
              )}
            </>
          )}

          <Field label="Tên vị trí" icon="briefcase-outline" value={f.title} onChangeText={set('title')} error={fe('title')} />
          <Field label="Đơn vị / Doanh nghiệp" icon="business-outline" value={f.organization} onChangeText={set('organization')} error={fe('organization')} />
          <Field label="Địa điểm" icon="location-outline" value={f.location} onChangeText={set('location')} error={fe('location')} />

          <Text style={type.tiny}>LĨNH VỰC</Text>
          <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8 }}>
            {FIELDS.map((x) => (
              <Chip key={x} label={x} active={f.field === x} onPress={() => set('field')(x)} />
            ))}
          </View>

          <Text style={type.tiny}>CHỈ TIÊU</Text>
          <Glass style={{ flexDirection: 'row', alignItems: 'center', padding: 8 }}>
            <IconButton icon="remove" label="Giảm chỉ tiêu" onPress={() => set('quota')(Math.max(1, f.quota - 1))} />
            <Animated.Text key={f.quota} entering={FadeInDown.springify()} style={[type.hero, { flex: 1, textAlign: 'center' }]}>
              {f.quota}
            </Animated.Text>
            <IconButton icon="add" label="Tăng chỉ tiêu" onPress={() => set('quota')(f.quota + 1)} />
          </Glass>
          {fe('quota') && <Text style={{ color: colors.red }}>{fe('quota')}</Text>}

          <Field label="Mô tả công việc" icon="reader-outline" value={f.description} onChangeText={set('description')} multiline error={fe('description')} />
          <Field label="Yêu cầu" icon="checkmark-done-outline" value={f.requirements} onChangeText={set('requirements')} multiline error={fe('requirements')} hint="Mỗi ý kết thúc bằng dấu chấm để hiển thị dạng danh sách." />
        </View>
      )}
    </Screen>
  );
}

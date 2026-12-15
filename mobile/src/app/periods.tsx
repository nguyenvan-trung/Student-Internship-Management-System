import React, { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import Animated, { FadeInDown, LinearTransition } from 'react-native-reanimated';
import { Ionicons } from '@expo/vector-icons';
import { api } from '@/api/endpoints';
import { ApiError, PeriodInput, PeriodResponse } from '@/api/types';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { fmtDate, relative } from '@/lib/format';
import { periodProgress } from '@/lib/data';
import { colors, periodStatus, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { Badge, Bar, EmptyState, ErrorState, Glass, GradientButton, IconButton, SkeletonList } from '@/components/primitives';
import { Sheet } from '@/components/Sheet';
import { Field } from '@/components/Field';
import { useOverlay } from '@/components/Overlays';

const addDays = (iso: string, n: number) => new Date(new Date(iso).getTime() + n * 86400000).toISOString();

export default function Periods() {
  const { user } = useAuth();
  const isCoord = user?.role === 'InternshipCoordinator';
  const { toast, toastError, confirm } = useOverlay();
  const [form, setForm] = useState<{ period?: PeriodResponse } | null>(null);
  const [extendFor, setExtendFor] = useState<PeriodResponse | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const q = useAsync(() => api.periods.list(), []);

  const transition = async (p: PeriodResponse, kind: 'open' | 'close' | 'archive') => {
    const copy = {
      open: { title: `Mở kỳ “${p.name}”?`, message: 'Sinh viên có thể bắt đầu nộp hồ sơ.', confirmText: 'Mở kỳ', icon: 'radio-button-on' as const },
      close: { title: 'Đóng nhận hồ sơ?', message: 'Sinh viên không thể nộp thêm hồ sơ vào kỳ này.', confirmText: 'Đóng kỳ', danger: true, icon: 'lock-closed' as const },
      archive: { title: 'Lưu trữ kỳ?', message: 'Kỳ sẽ chuyển sang chỉ đọc.', confirmText: 'Lưu trữ', icon: 'archive' as const },
    }[kind];
    const r = await confirm(copy);
    if (!r.ok) return;
    setBusy(p.id + kind);
    try {
      await api.periods[kind](p.id);
      toast('success', { open: 'Đã mở kỳ thực tập 🎉', close: 'Đã đóng kỳ', archive: 'Đã lưu trữ kỳ' }[kind]);
      q.reload();
    } catch (e) {
      toastError(e);
    } finally {
      setBusy(null);
    }
  };

  return (
    <Screen
      title="Kỳ thực tập"
      subtitle={q.data ? `${q.data.length} kỳ` : undefined}
      back
      refreshing={q.refreshing}
      onRefresh={q.refresh}
      right={isCoord ? <IconButton icon="add" label="Tạo kỳ mới" color={colors.cyan} onPress={() => setForm({})} /> : undefined}
    >
      {q.loading ? (
        <SkeletonList height={170} />
      ) : q.error ? (
        <ErrorState message={q.error.message} status={q.error.status} onRetry={q.refresh} />
      ) : !q.data?.length ? (
        <EmptyState icon="calendar-outline" title="Chưa có kỳ thực tập" action={isCoord ? 'Tạo kỳ đầu tiên' : undefined} onAction={() => setForm({})} />
      ) : (
        <View style={{ gap: 14 }}>
          {q.data.map((p, i) => {
            const meta = periodStatus[p.status];
            const prog = periodProgress(p);
            return (
              <Animated.View key={p.id} entering={FadeInDown.delay(i * 70).springify()} layout={LinearTransition.springify()}>
                <Glass style={{ padding: 16 }} glow={p.status === 'Open' ? colors.green : undefined}>
                  <View style={styles.row}>
                    <Text style={[type.h3, { flex: 1 }]}>{p.name}</Text>
                    <Badge meta={meta} size="sm" />
                  </View>
                  <View style={[styles.row, { marginTop: 14, gap: 10 }]}>
                    <DateBox icon="play" label="Bắt đầu" v={fmtDate(p.startDateUtc)} />
                    <DateBox icon="alarm" label="Hạn nộp" v={fmtDate(p.applicationDeadlineUtc)} highlight={p.status === 'Open'} />
                    <DateBox icon="flag" label="Kết thúc" v={fmtDate(p.endDateUtc)} />
                  </View>
                  <View style={{ marginTop: 14 }}>
                    <View style={[styles.row, { justifyContent: 'space-between', marginBottom: 6 }]}>
                      <Text style={type.small}>Tiến độ kỳ · {Math.round(prog * 100)}%</Text>
                      <Text style={type.small}>
                        Hạn nộp {relative(p.applicationDeadlineUtc)} · tối đa {p.maxApplicationsPerStudent} hồ sơ
                      </Text>
                    </View>
                    <Bar progress={prog} delay={i * 80} colors={p.status === 'Open' ? ['#34D399', '#22D3EE'] : ['#8B5CF6', '#6366F1']} />
                  </View>
                  {isCoord && p.status !== 'Archived' && (
                    <View style={[styles.row, { gap: 8, marginTop: 16 }]}>
                      {p.status === 'Draft' && (
                        <>
                          <GradientButton title="Sửa" variant="ghost" icon="create-outline" small onPress={() => setForm({ period: p })} style={{ flex: 1 }} />
                          <GradientButton title="Mở kỳ" icon="radio-button-on" small loading={busy === p.id + 'open'} onPress={() => transition(p, 'open')} style={{ flex: 1 }} />
                        </>
                      )}
                      {p.status === 'Open' && (
                        <>
                          <GradientButton title="Gia hạn" variant="ghost" icon="time-outline" small onPress={() => setExtendFor(p)} style={{ flex: 1 }} />
                          <GradientButton title="Đóng" variant="danger" icon="lock-closed" small loading={busy === p.id + 'close'} onPress={() => transition(p, 'close')} style={{ flex: 1 }} />
                        </>
                      )}
                      {p.status === 'Closed' && (
                        <GradientButton title="Lưu trữ" variant="ghost" icon="archive-outline" small loading={busy === p.id + 'archive'} onPress={() => transition(p, 'archive')} style={{ flex: 1 }} />
                      )}
                    </View>
                  )}
                </Glass>
              </Animated.View>
            );
          })}
        </View>
      )}

      <PeriodSheet
        state={form}
        onClose={() => setForm(null)}
        onSaved={(isNew) => {
          setForm(null);
          toast('success', isNew ? 'Đã tạo kỳ (Nháp)' : 'Đã cập nhật kỳ');
          q.reload();
        }}
      />
      <ExtendSheet
        period={extendFor}
        onClose={() => setExtendFor(null)}
        onSaved={() => {
          setExtendFor(null);
          toast('success', 'Đã gia hạn nộp hồ sơ ⏰');
          q.reload();
        }}
      />
    </Screen>
  );
}

function DateBox({ icon, label, v, highlight }: { icon: React.ComponentProps<typeof Ionicons>['name']; label: string; v: string; highlight?: boolean }) {
  return (
    <View style={[styles.dateBox, highlight && { borderColor: colors.amber + '88', backgroundColor: colors.amber + '14' }]}>
      <View style={styles.row}>
        <Ionicons name={icon} size={11} color={highlight ? colors.amber : colors.textMuted} />
        <Text style={[type.tiny, { marginLeft: 4, fontSize: 10, color: highlight ? colors.amber : colors.textMuted }]}>{label.toUpperCase()}</Text>
      </View>
      <Text style={{ color: colors.text, fontWeight: '700', marginTop: 4, fontSize: 13 }}>{v}</Text>
    </View>
  );
}

function DateStepper({ label, value, onChange, error }: { label: string; value: string; onChange: (v: string) => void; error?: string }) {
  return (
    <View>
      <Text style={[type.tiny, { marginBottom: 8 }]}>{label}</Text>
      <View style={[styles.stepper, error && { borderColor: colors.red }]}>
        <IconButton icon="play-back" label={`${label} lùi 7 ngày`} onPress={() => onChange(addDays(value, -7))} />
        <IconButton icon="chevron-back" label={`${label} lùi 1 ngày`} onPress={() => onChange(addDays(value, -1))} />
        <Text style={[type.h3, { flex: 1, textAlign: 'center' }]}>{fmtDate(value)}</Text>
        <IconButton icon="chevron-forward" label={`${label} tiến 1 ngày`} onPress={() => onChange(addDays(value, 1))} />
        <IconButton icon="play-forward" label={`${label} tiến 7 ngày`} onPress={() => onChange(addDays(value, 7))} />
      </View>
      {error && <Text style={{ color: colors.red, marginTop: 6, fontSize: 12.5 }}>{error}</Text>}
    </View>
  );
}

function PeriodSheet({ state, onClose, onSaved }: { state: { period?: PeriodResponse } | null; onClose: () => void; onSaved: (isNew: boolean) => void }) {
  const now = new Date().toISOString();
  const [f, setF] = useState<PeriodInput>({ name: '', startDateUtc: addDays(now, 14), endDateUtc: addDays(now, 104), applicationDeadlineUtc: addDays(now, 10), maxApplicationsPerStudent: 3 });
  const [err, setErr] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    if (!state) return;
    const p = state.period;
    setF(
      p
        ? { name: p.name, startDateUtc: p.startDateUtc, endDateUtc: p.endDateUtc, applicationDeadlineUtc: p.applicationDeadlineUtc, maxApplicationsPerStudent: p.maxApplicationsPerStudent }
        : { name: '', startDateUtc: addDays(now, 14), endDateUtc: addDays(now, 104), applicationDeadlineUtc: addDays(now, 10), maxApplicationsPerStudent: 3 },
    );
    setErr(null);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [state]);
  const fe = (k: string) => err?.fieldError(k);
  return (
    <Sheet visible={!!state} onClose={onClose} title={state?.period ? 'Sửa kỳ thực tập' : 'Kỳ thực tập mới'} subtitle="Kỳ được tạo ở trạng thái Nháp, mở khi sẵn sàng.">
      <View style={{ gap: 16 }}>
        <Field label="Tên kỳ" icon="calendar-outline" value={f.name} onChangeText={(name) => setF({ ...f, name })} error={fe('name')} />
        <DateStepper label="Hạn nộp hồ sơ" value={f.applicationDeadlineUtc} onChange={(v) => setF({ ...f, applicationDeadlineUtc: v })} error={fe('applicationDeadlineUtc')} />
        <DateStepper label="Ngày bắt đầu" value={f.startDateUtc} onChange={(v) => setF({ ...f, startDateUtc: v })} error={fe('startDateUtc')} />
        <DateStepper label="Ngày kết thúc" value={f.endDateUtc} onChange={(v) => setF({ ...f, endDateUtc: v })} error={fe('endDateUtc')} />
        <View>
          <Text style={[type.tiny, { marginBottom: 8 }]}>SỐ HỒ SƠ TỐI ĐA / SINH VIÊN</Text>
          <View style={styles.stepper}>
            <IconButton icon="remove" label="Giảm" onPress={() => setF({ ...f, maxApplicationsPerStudent: Math.max(1, f.maxApplicationsPerStudent - 1) })} />
            <Text style={[type.h2, { flex: 1, textAlign: 'center' }]}>{f.maxApplicationsPerStudent}</Text>
            <IconButton icon="add" label="Tăng" onPress={() => setF({ ...f, maxApplicationsPerStudent: f.maxApplicationsPerStudent + 1 })} />
          </View>
        </View>
        {err && !err.errors && <Text style={{ color: colors.red }}>{err.message}</Text>}
        <GradientButton
          title={state?.period ? 'Lưu thay đổi' : 'Tạo kỳ'}
          icon="checkmark"
          loading={busy}
          onPress={async () => {
            setBusy(true);
            setErr(null);
            try {
              if (state?.period) await api.periods.update(state.period.id, f);
              else await api.periods.create(f);
              onSaved(!state?.period);
            } catch (e) {
              setErr(e as ApiError);
            } finally {
              setBusy(false);
            }
          }}
        />
      </View>
    </Sheet>
  );
}

function ExtendSheet({ period, onClose, onSaved }: { period: PeriodResponse | null; onClose: () => void; onSaved: () => void }) {
  const [deadline, setDeadline] = useState(new Date().toISOString());
  const [reason, setReason] = useState('');
  const [err, setErr] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    if (period) {
      setDeadline(addDays(period.applicationDeadlineUtc, 7));
      setReason('');
      setErr(null);
    }
  }, [period]);
  return (
    <Sheet visible={!!period} onClose={onClose} title="Gia hạn nộp hồ sơ" subtitle={period ? `Hạn hiện tại: ${fmtDate(period.applicationDeadlineUtc)}` : undefined}>
      <View style={{ gap: 16 }}>
        <DateStepper label="Hạn mới" value={deadline} onChange={setDeadline} error={err?.fieldError('newDeadlineUtc')} />
        <Field label="Lý do gia hạn" icon="chatbox-outline" value={reason} onChangeText={setReason} multiline error={err?.fieldError('reason')} />
        {err && !err.errors && <Text style={{ color: colors.red }}>{err.message}</Text>}
        <GradientButton
          title="Gia hạn"
          icon="time"
          loading={busy}
          onPress={async () => {
            if (!period) return;
            setBusy(true);
            setErr(null);
            try {
              await api.periods.extendDeadline(period.id, deadline, reason);
              onSaved();
            } catch (e) {
              setErr(e as ApiError);
            } finally {
              setBusy(false);
            }
          }}
        />
      </View>
    </Sheet>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center' },
  dateBox: { flex: 1, padding: 10, borderRadius: 14, backgroundColor: colors.surface, borderWidth: 1, borderColor: colors.border },
  stepper: { flexDirection: 'row', alignItems: 'center', gap: 4, padding: 6, borderRadius: 16, backgroundColor: colors.surface, borderWidth: 1, borderColor: colors.border },
});

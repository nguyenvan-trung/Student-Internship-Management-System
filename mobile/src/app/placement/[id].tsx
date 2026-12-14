import React, { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, { FadeInDown, LinearTransition, useAnimatedStyle, useSharedValue, withDelay, withSpring } from 'react-native-reanimated';
import { api } from '@/api/endpoints';
import { ApiError, EvaluationResponse, PlacementResponse, ProgressEntryResponse } from '@/api/types';
import { useAuth } from '@/store/auth';
import { useAsync } from '@/lib/useAsync';
import { fmtDate, relative, shiftDateOnly, shortId, todayDateOnly, weekday } from '@/lib/format';
import { colors, placementStatus, type } from '@/theme';
import { Screen } from '@/components/Screen';
import { Bar, Badge, CountUp, EmptyState, ErrorState, Glass, GradientButton, IconButton, InfoRow, PressableScale, SectionTitle, Skeleton } from '@/components/primitives';
import { Stepper } from '@/components/Flow';
import { CompanyMark } from '@/components/Cards';
import { ProgressRing } from '@/components/ProgressRing';
import { Sheet } from '@/components/Sheet';
import { Field } from '@/components/Field';
import { useOverlay } from '@/components/Overlays';

const STEPS = [
  { label: 'Chờ xác nhận', icon: 'mail-unread-outline' as const },
  { label: 'Đang thực tập', icon: 'rocket-outline' as const },
  { label: 'Chờ đánh giá', icon: 'clipboard-outline' as const },
  { label: 'Hoàn tất', icon: 'trophy-outline' as const },
];
const stepIndex: Record<PlacementResponse['status'], number> = { PendingConfirmation: 0, InProgress: 1, AwaitingEvaluation: 2, Completed: 3, Cancelled: 0 };

export default function PlacementDetail() {
  const { id, log } = useLocalSearchParams<{ id: string; log?: string }>();
  const { user } = useAuth();
  const isStudent = user?.role === 'Student';
  const isCoord = user?.role === 'InternshipCoordinator';
  const { toast, toastError, confirm, celebrate } = useOverlay();
  const [busy, setBusy] = useState<string | null>(null);
  const [entrySheet, setEntrySheet] = useState<{ entry?: ProgressEntryResponse } | null>(null);
  const [feedbackFor, setFeedbackFor] = useState<ProgressEntryResponse | null>(null);
  const [supSheet, setSupSheet] = useState(false);

  const q = useAsync(async () => {
    const p = await api.placements.get(id);
    const [o, entries, evaluation] = await Promise.all([
      api.opportunities.get(p.opportunityId).catch(() => undefined),
      p.status === 'PendingConfirmation' ? Promise.resolve([] as ProgressEntryResponse[]) : api.progress.list(id).catch(() => [] as ProgressEntryResponse[]),
      (isCoord && ['AwaitingEvaluation', 'Completed'].includes(p.status)) || (isStudent && p.status === 'Completed')
        ? api.evaluations.get(id).catch(() => undefined)
        : Promise.resolve(undefined),
    ]);
    return { p, o, entries, evaluation };
  }, [id]);

  useEffect(() => {
    if (log && q.data?.p.status === 'InProgress' && isStudent) setEntrySheet({});
  }, [log, q.data?.p.status, isStudent]);

  const run = async (key: string, fn: () => Promise<PlacementResponse>, msg: string, party = false) => {
    setBusy(key);
    try {
      await fn();
      if (party) celebrate();
      toast('success', msg);
      q.reload();
    } catch (e) {
      toastError(e);
    } finally {
      setBusy(null);
    }
  };

  const d = q.data;
  const p = d?.p;
  const totalHours = d?.entries.reduce((s, e) => s + Number(e.hoursSpent), 0) ?? 0;

  const footer = p && (
    <View style={{ gap: 10 }}>
      {isStudent && p.status === 'PendingConfirmation' && (
        <View style={styles.row2}>
          <GradientButton
            title="Từ chối"
            variant="ghost"
            icon="close"
            loading={busy === 'cancel'}
            onPress={async () => {
              const r = await confirm({ title: 'Từ chối vị trí này?', message: 'Chỉ tiêu sẽ được trả lại cho đơn vị.', danger: true, confirmText: 'Từ chối', reason: { label: 'Lý do', required: true } });
              if (r.ok) run('cancel', () => api.placements.cancel(p.id, r.reason), 'Đã từ chối đợt thực tập');
            }}
            style={{ flex: 1 }}
          />
          <GradientButton
            title="Xác nhận tham gia"
            icon="checkmark-done"
            colors={['#34D399', '#22D3EE']}
            loading={busy === 'confirm'}
            onPress={async () => {
              const r = await confirm({ title: 'Xác nhận thực tập?', message: 'Các hồ sơ khác đang chờ trong kỳ sẽ được tự động rút.', icon: 'rocket', confirmText: 'Xác nhận' });
              if (r.ok) run('confirm', () => api.placements.confirm(p.id), 'Chào mừng bạn đến kỳ thực tập! 🚀', true);
            }}
            style={{ flex: 1.4 }}
          />
        </View>
      )}
      {isStudent && p.status === 'InProgress' && <GradientButton title="Ghi nhật ký hôm nay" icon="add-circle" onPress={() => setEntrySheet({})} />}
      {isCoord && p.status === 'InProgress' && (
        <GradientButton
          title="Chuyển sang đánh giá"
          icon="clipboard"
          loading={busy === 'eval'}
          onPress={async () => {
            const r = await confirm({ title: 'Kết thúc giai đoạn thực tập?', message: 'Sinh viên sẽ không thể ghi thêm nhật ký.', icon: 'clipboard', confirmText: 'Chuyển đánh giá' });
            if (r.ok) run('eval', () => api.placements.startEvaluation(p.id), 'Đã chuyển sang chờ đánh giá');
          }}
        />
      )}
      {isCoord && p.status === 'AwaitingEvaluation' && (
        <View style={styles.row2}>
          <GradientButton title={d?.evaluation ? 'Sửa phiếu' : 'Chấm điểm'} variant={d?.evaluation ? 'ghost' : 'solid'} icon="star" onPress={() => router.push(`/evaluate/${p.id}`)} style={{ flex: 1 }} />
          <GradientButton
            title="Chốt hoàn tất"
            icon="trophy"
            colors={['#34D399', '#22D3EE']}
            disabled={!d?.evaluation}
            loading={busy === 'complete'}
            onPress={async () => {
              const r = await confirm({ title: 'Chốt kết quả thực tập?', message: 'Sau khi chốt, sinh viên xem được phiếu đánh giá và không thể sửa đổi.', icon: 'trophy', confirmText: 'Chốt hoàn tất' });
              if (r.ok) run('complete', () => api.placements.complete(p.id), 'Đã hoàn tất đợt thực tập 🏆', true);
            }}
            style={{ flex: 1 }}
          />
        </View>
      )}
    </View>
  );
  const hasFooter = !!p && ((isStudent && ['PendingConfirmation', 'InProgress'].includes(p.status)) || (isCoord && ['InProgress', 'AwaitingEvaluation'].includes(p.status)));

  return (
    <Screen
      title="Đợt thực tập"
      subtitle={p ? `Mã #${shortId(p.id)}` : undefined}
      back
      refreshing={q.refreshing}
      onRefresh={q.refresh}
      footer={hasFooter ? footer : undefined}
      right={
        isCoord && p && !['Completed', 'Cancelled'].includes(p.status) ? (
          <IconButton
            icon="ban-outline"
            label="Hủy đợt thực tập"
            color={colors.red}
            onPress={async () => {
              const r = await confirm({ title: 'Hủy đợt thực tập?', message: 'Thao tác không thể hoàn tác, chỉ tiêu sẽ được hoàn lại.', danger: true, confirmText: 'Hủy đợt', reason: { label: 'Lý do hủy', required: true } });
              if (r.ok) run('cancel', () => api.placements.cancel(p.id, r.reason), 'Đã hủy đợt thực tập');
            }}
          />
        ) : undefined
      }
    >
      {q.loading ? (
        <View style={{ gap: 14 }}>
          <Skeleton height={110} radius={22} />
          <Skeleton height={180} radius={22} />
        </View>
      ) : q.error || !d || !p ? (
        <ErrorState message={q.error?.message ?? ''} status={q.error?.status} onRetry={q.refresh} />
      ) : (
        <>
          <Animated.View entering={FadeInDown.springify()}>
            <Glass style={{ padding: 18, paddingBottom: 14 }}>
              <Stepper steps={STEPS} current={stepIndex[p.status]} failed={p.status === 'Cancelled'} />
            </Glass>
          </Animated.View>

          {p.status === 'Cancelled' && (
            <Animated.View entering={FadeInDown.springify()}>
              <Glass style={[styles.row, { padding: 14, marginTop: 12, borderColor: colors.red + '66' }]}>
                <Ionicons name="ban" size={22} color={colors.red} />
                <View style={{ marginLeft: 12, flex: 1 }}>
                  <Text style={[type.h3, { color: colors.red }]}>Đợt thực tập đã bị hủy</Text>
                  {p.cancelReason && <Text style={type.small}>Lý do: {p.cancelReason}</Text>}
                </View>
              </Glass>
            </Animated.View>
          )}

          <Animated.View entering={FadeInDown.delay(80).springify()}>
            <Glass style={{ padding: 16, marginTop: 14 }}>
              <View style={styles.row}>
                {d.o && <CompanyMark name={d.o.organization} field={d.o.field} size={52} />}
                <View style={{ flex: 1, marginLeft: 14 }}>
                  <Text style={type.h2} numberOfLines={1}>
                    {d.o?.organization ?? 'Đơn vị thực tập'}
                  </Text>
                  <Text style={type.small} numberOfLines={2}>
                    {d.o?.title}
                  </Text>
                </View>
              </View>
              <View style={{ marginTop: 10 }}>
                <View style={[styles.row, { paddingVertical: 10 }]}>
                  <Text style={[type.small, { flex: 1 }]}>Trạng thái</Text>
                  <Badge meta={placementStatus[p.status]} size="sm" />
                </View>
                {isCoord && <InfoRow icon="school-outline" label="Sinh viên" value={`#${shortId(p.studentId)}`} />}
                <InfoRow icon="person-outline" label="Người hướng dẫn" value={p.supervisorName ?? 'Chưa phân công'} valueStyle={!p.supervisorName && { color: colors.amber }} />
                {p.supervisorContact ? <InfoRow icon="mail-outline" label="Liên hệ" value={p.supervisorContact} /> : null}
                <InfoRow icon="calendar-outline" label="Xác nhận" value={fmtDate(p.confirmedAtUtc)} />
                {p.completedAtUtc && <InfoRow icon="trophy-outline" label="Hoàn tất" value={fmtDate(p.completedAtUtc)} />}
              </View>
              {isCoord && !['Completed', 'Cancelled'].includes(p.status) && (
                <GradientButton title={p.supervisorName ? 'Đổi người hướng dẫn' : 'Phân công người hướng dẫn'} variant="ghost" icon="person-add-outline" small onPress={() => setSupSheet(true)} style={{ marginTop: 8 }} />
              )}
            </Glass>
          </Animated.View>

          {/* Evaluation */}
          {(d.evaluation || (isStudent && p.status !== 'Cancelled')) && (
            <>
              <SectionTitle title="Kết quả đánh giá" />
              {d.evaluation ? (
                <EvaluationCard e={d.evaluation} />
              ) : (
                <Glass style={[styles.row, { padding: 16 }]}>
                  <Ionicons name="lock-closed-outline" size={22} color={colors.textMuted} />
                  <Text style={[type.small, { flex: 1, marginLeft: 12, lineHeight: 19 }]}>Phiếu đánh giá sẽ hiển thị sau khi cán bộ chốt hoàn tất đợt thực tập.</Text>
                </Glass>
              )}
            </>
          )}

          {/* Progress journal */}
          {p.status !== 'PendingConfirmation' && (
            <>
              <SectionTitle title="Nhật ký tiến độ" action={isStudent && p.status === 'InProgress' ? '+ Thêm' : undefined} onAction={() => setEntrySheet({})} />
              {d.entries.length > 0 && <HoursChart entries={d.entries} total={totalHours} />}
              {d.entries.length === 0 ? (
                <EmptyState icon="journal-outline" title="Chưa có nhật ký" message={isStudent ? 'Ghi lại công việc mỗi ngày để cán bộ theo dõi và phản hồi.' : 'Sinh viên chưa ghi nhật ký nào.'} />
              ) : (
                <View style={{ gap: 12, marginTop: 14 }}>
                  {d.entries.map((e, i) => (
                    <Animated.View key={e.id} entering={FadeInDown.delay(i * 50).springify()} layout={LinearTransition.springify()}>
                      <EntryCard
                        e={e}
                        canEdit={isStudent && p.status === 'InProgress' && !e.feedback}
                        canFeedback={isCoord && !e.feedback}
                        onEdit={() => setEntrySheet({ entry: e })}
                        onFeedback={() => setFeedbackFor(e)}
                      />
                    </Animated.View>
                  ))}
                </View>
              )}
            </>
          )}
        </>
      )}

      {p && (
        <>
          <EntrySheet
            placementId={p.id}
            state={entrySheet}
            onClose={() => setEntrySheet(null)}
            onSaved={(isNew) => {
              setEntrySheet(null);
              toast('success', isNew ? 'Đã ghi nhật ký ✍️' : 'Đã cập nhật nhật ký');
              q.reload();
            }}
          />
          <FeedbackSheet
            placementId={p.id}
            entry={feedbackFor}
            onClose={() => setFeedbackFor(null)}
            onSaved={() => {
              setFeedbackFor(null);
              toast('success', 'Đã gửi phản hồi');
              q.reload();
            }}
          />
          <SupervisorSheet
            p={p}
            visible={supSheet}
            onClose={() => setSupSheet(false)}
            onSaved={() => {
              setSupSheet(false);
              toast('success', 'Đã phân công người hướng dẫn');
              q.reload();
            }}
          />
        </>
      )}
    </Screen>
  );
}

/* ---------------- Evaluation result ---------------- */
function EvaluationCard({ e }: { e: EvaluationResponse }) {
  const pass = e.outcome === 'Pass';
  const c: readonly [string, string] = pass ? ['#34D399', '#22D3EE'] : ['#FB7185', '#E11D48'];
  return (
    <Animated.View entering={FadeInDown.springify()}>
      <Glass style={{ padding: 18 }} glow={c[0]}>
        <View style={styles.row}>
          <ProgressRing progress={e.totalScore / 10} size={110} stroke={11} colors={c}>
            <CountUp value={e.totalScore} decimals={2} style={[type.h1, { fontSize: 24 }]} />
            <Text style={[type.tiny, { marginTop: -2 }]}>/ 10</Text>
          </ProgressRing>
          <View style={{ flex: 1, marginLeft: 18 }}>
            <LinearGradient colors={c} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.outcome}>
              <Ionicons name={pass ? 'ribbon' : 'close-circle'} size={16} color="#fff" />
              <Text style={{ color: '#fff', fontWeight: '800', marginLeft: 6 }}>{pass ? 'ĐẠT' : 'KHÔNG ĐẠT'}</Text>
            </LinearGradient>
            <ScoreLine label="Thái độ · 30%" v={e.attitudeScore} delay={100} />
            <ScoreLine label="Chuyên môn · 50%" v={e.technicalScore} delay={200} />
            <ScoreLine label="Báo cáo · 20%" v={e.reportingScore} delay={300} />
          </View>
        </View>
        <View style={styles.quote}>
          <Text style={{ color: colors.textDim, fontStyle: 'italic', lineHeight: 21 }}>“{e.comments}”</Text>
          <Text style={[type.small, { marginTop: 8, fontSize: 12 }]}>Đánh giá {relative(e.evaluatedAtUtc)}</Text>
        </View>
      </Glass>
    </Animated.View>
  );
}

function ScoreLine({ label, v, delay }: { label: string; v: number; delay: number }) {
  return (
    <View style={{ marginTop: 10 }}>
      <View style={[styles.row, { justifyContent: 'space-between', marginBottom: 4 }]}>
        <Text style={[type.small, { fontSize: 12 }]}>{label}</Text>
        <Text style={{ color: colors.text, fontWeight: '700', fontSize: 12 }}>{v.toFixed(1)}</Text>
      </View>
      <Bar progress={v / 10} height={6} delay={delay} />
    </View>
  );
}

/* ---------------- Hours chart (last 7 entries, animated bars) ---------------- */
function ChartBar({ h, max, label, i }: { h: number; max: number; label: string; i: number }) {
  const v = useSharedValue(0);
  useEffect(() => {
    v.value = withDelay(i * 70, withSpring(h / max, { damping: 14, stiffness: 120 }));
  }, [h, max, i, v]);
  const a = useAnimatedStyle(() => ({ height: `${Math.max(4, v.value * 100)}%` }));
  return (
    <View style={{ flex: 1, alignItems: 'center' }}>
      <Text style={{ color: colors.textDim, fontSize: 10, fontWeight: '700', marginBottom: 4 }}>{h}</Text>
      <View style={{ height: 90, width: '62%', justifyContent: 'flex-end' }}>
        <Animated.View style={[{ borderRadius: 8, overflow: 'hidden' }, a]}>
          <LinearGradient colors={['#22D3EE', '#8B5CF6']} style={{ flex: 1 }} />
        </Animated.View>
      </View>
      <Text style={{ color: colors.textMuted, fontSize: 10, marginTop: 6, fontWeight: '600' }}>{label}</Text>
    </View>
  );
}

function HoursChart({ entries, total }: { entries: ProgressEntryResponse[]; total: number }) {
  const last = [...entries].sort((a, b) => a.entryDate.localeCompare(b.entryDate)).slice(-7);
  const max = Math.max(8, ...last.map((e) => Number(e.hoursSpent)));
  const avg = total / entries.length;
  return (
    <Glass style={{ padding: 16 }}>
      <View style={[styles.row, { marginBottom: 14 }]}>
        <View style={{ flex: 1 }}>
          <Text style={type.small}>Tổng thời gian</Text>
          <CountUp value={total} decimals={total % 1 ? 1 : 0} suffix=" giờ" style={[type.h1, { color: colors.cyan }]} />
        </View>
        <View style={{ alignItems: 'flex-end' }}>
          <Text style={type.small}>Trung bình</Text>
          <Text style={[type.h2, { color: colors.pink }]}>{avg.toFixed(1)}h/ngày</Text>
        </View>
      </View>
      <View style={{ flexDirection: 'row', alignItems: 'flex-end' }}>
        {last.map((e, i) => (
          <ChartBar key={e.id} h={Number(e.hoursSpent)} max={max} label={weekday(e.entryDate)} i={i} />
        ))}
      </View>
    </Glass>
  );
}

function EntryCard({ e, canEdit, canFeedback, onEdit, onFeedback }: { e: ProgressEntryResponse; canEdit: boolean; canFeedback: boolean; onEdit: () => void; onFeedback: () => void }) {
  const day = new Date(`${e.entryDate}T00:00:00`);
  return (
    <Glass style={{ padding: 14 }}>
      <View style={[styles.row, { alignItems: 'flex-start' }]}>
        <LinearGradient colors={['rgba(139,92,246,0.35)', 'rgba(34,211,238,0.2)']} style={styles.date}>
          <Text style={{ color: colors.textDim, fontSize: 10, fontWeight: '700' }}>{weekday(e.entryDate)}</Text>
          <Text style={{ color: colors.text, fontSize: 20, fontWeight: '800' }}>{day.getDate()}</Text>
          <Text style={{ color: colors.textDim, fontSize: 10 }}>Th{day.getMonth() + 1}</Text>
        </LinearGradient>
        <View style={{ flex: 1, marginLeft: 12 }}>
          <View style={styles.row}>
            <Ionicons name="time-outline" size={13} color={colors.cyan} />
            <Text style={{ color: colors.cyan, fontWeight: '700', fontSize: 12, marginLeft: 4 }}>{e.hoursSpent} giờ</Text>
            {canEdit && (
              <PressableScale onPress={onEdit} style={{ marginLeft: 'auto' }} accessibilityLabel="Sửa nhật ký">
                <Ionicons name="pencil" size={16} color={colors.textMuted} />
              </PressableScale>
            )}
          </View>
          <Text style={[type.body, { marginTop: 4, color: colors.text, fontSize: 14, lineHeight: 21 }]}>{e.workSummary}</Text>
        </View>
      </View>
      {e.feedback ? (
        <View style={styles.feedback}>
          <Ionicons name="chatbubble" size={13} color={colors.primary} />
          <Text style={{ color: '#DDD6FE', flex: 1, marginLeft: 8, fontSize: 13, lineHeight: 19 }}>{e.feedback}</Text>
        </View>
      ) : canFeedback ? (
        <GradientButton title="Phản hồi" icon="chatbubble-ellipses-outline" variant="ghost" small onPress={onFeedback} style={{ marginTop: 12 }} />
      ) : null}
    </Glass>
  );
}

/* ---------------- Sheets ---------------- */
function Stepper2({ label, value, onMinus, onPlus }: { label: string; value: string; onMinus: () => void; onPlus: () => void }) {
  return (
    <View style={{ flex: 1 }}>
      <Text style={[type.tiny, { marginBottom: 8 }]}>{label}</Text>
      <View style={styles.stepper}>
        <IconButton icon="remove" label={`Giảm ${label}`} onPress={onMinus} />
        <Text style={[type.h3, { flex: 1, textAlign: 'center', fontSize: 14 }]} numberOfLines={1}>
          {value}
        </Text>
        <IconButton icon="add" label={`Tăng ${label}`} onPress={onPlus} />
      </View>
    </View>
  );
}

function EntrySheet({ placementId, state, onClose, onSaved }: { placementId: string; state: { entry?: ProgressEntryResponse } | null; onClose: () => void; onSaved: (isNew: boolean) => void }) {
  const [date, setDate] = useState(todayDateOnly());
  const [hours, setHours] = useState(8);
  const [summary, setSummary] = useState('');
  const [err, setErr] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    if (!state) return;
    setDate(state.entry?.entryDate ?? todayDateOnly());
    setHours(state.entry ? Number(state.entry.hoursSpent) : 8);
    setSummary(state.entry?.workSummary ?? '');
    setErr(null);
  }, [state]);
  const today = todayDateOnly();
  const save = async () => {
    setBusy(true);
    try {
      const body = { entryDate: date, hoursSpent: hours, workSummary: summary };
      if (state?.entry) await api.progress.update(placementId, state.entry.id, body);
      else await api.progress.create(placementId, body);
      onSaved(!state?.entry);
    } catch (e) {
      setErr(e as ApiError);
    } finally {
      setBusy(false);
    }
  };
  return (
    <Sheet visible={!!state} onClose={onClose} title={state?.entry ? 'Sửa nhật ký' : 'Ghi nhật ký'} subtitle="Hôm nay bạn đã làm gì? Ghi ngắn gọn, cụ thể.">
      <View style={{ gap: 16 }}>
        <View style={{ flexDirection: 'row', gap: 12 }}>
          <Stepper2 label="NGÀY" value={date === today ? 'Hôm nay' : fmtDate(date)} onMinus={() => setDate(shiftDateOnly(date, -1))} onPlus={() => date < today && setDate(shiftDateOnly(date, 1))} />
          <Stepper2 label="SỐ GIỜ" value={`${hours}h`} onMinus={() => setHours(Math.max(0.5, hours - 0.5))} onPlus={() => setHours(Math.min(24, hours + 0.5))} />
        </View>
        {(err?.fieldError('entryDate') || err?.fieldError('hoursSpent')) && <Text style={{ color: colors.red }}>{err?.fieldError('entryDate') ?? err?.fieldError('hoursSpent')}</Text>}
        <Field label="Công việc đã làm" icon="list-outline" value={summary} onChangeText={setSummary} multiline error={err?.fieldError('workSummary')} />
        {err && !err.errors && <Text style={{ color: colors.red }}>{err.message}</Text>}
        <GradientButton title="Lưu nhật ký" icon="checkmark" loading={busy} onPress={save} />
      </View>
    </Sheet>
  );
}

function FeedbackSheet({ placementId, entry, onClose, onSaved }: { placementId: string; entry: ProgressEntryResponse | null; onClose: () => void; onSaved: () => void }) {
  const [text, setText] = useState('');
  const [err, setErr] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    setText('');
    setErr(null);
  }, [entry]);
  return (
    <Sheet visible={!!entry} onClose={onClose} title="Phản hồi nhật ký" subtitle={entry ? `${fmtDate(entry.entryDate)} · ${entry.workSummary}` : undefined}>
      <View style={{ gap: 14 }}>
        <Field label="Nội dung phản hồi" icon="chatbubble-outline" value={text} onChangeText={setText} multiline error={err?.fieldError('feedback') ?? (err && !err.errors ? err.message : undefined)} />
        <GradientButton
          title="Gửi phản hồi"
          icon="send"
          loading={busy}
          onPress={async () => {
            if (!entry) return;
            setBusy(true);
            try {
              await api.progress.feedback(placementId, entry.id, text);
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

function SupervisorSheet({ p, visible, onClose, onSaved }: { p: PlacementResponse; visible: boolean; onClose: () => void; onSaved: () => void }) {
  const [name, setName] = useState('');
  const [contact, setContact] = useState('');
  const [err, setErr] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    if (visible) {
      setName(p.supervisorName ?? '');
      setContact(p.supervisorContact ?? '');
      setErr(null);
    }
  }, [visible, p]);
  return (
    <Sheet visible={visible} onClose={onClose} title="Người hướng dẫn" subtitle="Thông tin người hướng dẫn tại doanh nghiệp.">
      <View style={{ gap: 14 }}>
        <Field label="Họ tên" icon="person-outline" value={name} onChangeText={setName} error={err?.fieldError('supervisorName')} />
        <Field label="Email / điện thoại" icon="call-outline" value={contact} onChangeText={setContact} autoCapitalize="none" error={err?.fieldError('supervisorContact')} />
        {err && !err.errors && <Text style={{ color: colors.red }}>{err.message}</Text>}
        <GradientButton
          title="Lưu"
          icon="checkmark"
          loading={busy}
          onPress={async () => {
            setBusy(true);
            try {
              await api.placements.assignSupervisor(p.id, name, contact);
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
  row2: { flexDirection: 'row', gap: 10 },
  outcome: { flexDirection: 'row', alignItems: 'center', alignSelf: 'flex-start', paddingHorizontal: 12, paddingVertical: 6, borderRadius: 999 },
  quote: { marginTop: 16, padding: 14, borderRadius: 14, backgroundColor: colors.surface, borderLeftWidth: 3, borderLeftColor: colors.green },
  date: { width: 54, paddingVertical: 8, borderRadius: 14, alignItems: 'center' },
  feedback: { flexDirection: 'row', marginTop: 12, padding: 12, borderRadius: 12, backgroundColor: 'rgba(139,92,246,0.12)' },
  stepper: { flexDirection: 'row', alignItems: 'center', padding: 6, borderRadius: 16, backgroundColor: colors.surface, borderWidth: 1, borderColor: colors.border },
});

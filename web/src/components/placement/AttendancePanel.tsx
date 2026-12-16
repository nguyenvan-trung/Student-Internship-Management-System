import { useState, type FormEvent } from 'react';
import { CalendarCheck2, CheckCircle2, Plus } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type AttendanceStatus, type PlacementResponse } from '@/api/types';
import { useAsync } from '@/lib/data';
import { fmtDate, todayDateOnly } from '@/lib/format';
import { Button, Card, EmptyState, ErrorState, Input, Pill, SectionTitle, Select, SkeletonRows } from '@/components/ui';
import { useOverlay } from '@/components/overlay';

const STATUS_LABEL: Record<AttendanceStatus, { label: string; color: string }> = {
  Present: { label: 'Có mặt', color: '#059669' },
  Absent: { label: 'Vắng', color: '#E11D48' },
  Excused: { label: 'Có phép', color: '#D97706' },
};

export function AttendancePanel({
  placement,
  canManage,
}: {
  placement: PlacementResponse;
  canManage: boolean;
}) {
  const { toast } = useOverlay();
  const q = useAsync(() => api.attendance.get(placement.id), [placement.id]);
  const [date, setDate] = useState(todayDateOnly());
  const [status, setStatus] = useState<AttendanceStatus>('Present');
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);

  const canWrite = canManage && placement.status === 'InProgress';

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    try {
      await api.attendance.upsert(placement.id, { date, status, note: note.trim() || null });
      toast('success', 'Đã lưu điểm danh', `${fmtDate(date)} · ${STATUS_LABEL[status].label}`);
      setNote('');
      q.reload();
    } catch (ex) {
      toast('error', ex instanceof ApiError ? ex.message : 'Không thể lưu điểm danh.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card as="section" className="pad-lg" aria-label="Điểm danh thực tập">
      <SectionTitle title="Điểm danh thực tập (S25)" icon={CalendarCheck2} />

      {q.error ? (
        <ErrorState error={q.error} onRetry={q.reload} />
      ) : !q.data ? (
        <SkeletonRows rows={3} />
      ) : (
        <>
          <div className="row wrap gap-10" style={{ marginBottom: 16 }}>
            <Pill color="#18181B">Tổng: {q.data.totalDays} ngày</Pill>
            <Pill color="#059669">Có mặt: {q.data.presentCount}</Pill>
            <Pill color="#E11D48">Vắng: {q.data.absentCount}</Pill>
            <Pill color="#D97706">Có phép: {q.data.excusedCount}</Pill>
          </div>

          {canWrite && (
            <form className="grid grid-4" style={{ gap: 10, marginBottom: 16, alignItems: 'end' }} onSubmit={submit}>
              <Input label="Ngày" type="date" value={date} onChange={(e) => setDate(e.target.value)} required />
              <Select label="Trạng thái" value={status} onChange={(e) => setStatus(e.target.value as AttendanceStatus)}>
                <option value="Present">Có mặt (Present)</option>
                <option value="Absent">Vắng (Absent)</option>
                <option value="Excused">Có phép (Excused)</option>
              </Select>
              <Input label="Ghi chú" value={note} onChange={(e) => setNote(e.target.value)} placeholder="Đúng giờ / xin phép…" />
              <Button type="submit" variant="primary" icon={Plus} loading={busy}>
                Lưu điểm danh
              </Button>
            </form>
          )}

          {q.data.records.length === 0 ? (
            <EmptyState
              icon={CheckCircle2}
              title="Chưa có dữ liệu điểm danh"
              text={canWrite ? 'Chọn ngày và trạng thái ở trên để ghi điểm danh.' : 'Người hướng dẫn hoặc cán bộ sẽ cập nhật điểm danh theo ngày.'}
            />
          ) : (
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>Ngày</th>
                    <th>Trạng thái</th>
                    <th>Ghi chú</th>
                  </tr>
                </thead>
                <tbody>
                  {q.data.records.map((r) => (
                    <tr key={r.id}>
                      <td style={{ fontWeight: 600 }}>{fmtDate(r.date)}</td>
                      <td>
                        <Pill color={STATUS_LABEL[r.status].color}>{STATUS_LABEL[r.status].label}</Pill>
                      </td>
                      <td className="dim">{r.note || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}
    </Card>
  );
}

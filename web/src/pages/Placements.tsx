import { useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { motion } from 'motion/react';
import { ArrowRight, CalendarRange, FileCode2, LayoutGrid, Rocket, Upload, UserRound } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type OpportunityResponse, type PeriodResponse, type PlacementResponse, type PlacementStatus } from '@/api/types';
import { useAuth } from '@/lib/auth';
import { loadOpportunityMap, loadPeriodMap, periodProgress, useAsync } from '@/lib/data';
import { fmtDate, relative, shortId } from '@/lib/format';
import { fieldIcon, placementStatus } from '@/lib/theme';
import {
  Bar,
  Button,
  Card,
  Chips,
  CompanyMark,
  EmptyState,
  ErrorState,
  PageHeader,
  SkeletonCards,
  SkeletonRows,
  StatusBadge,
  stagger,
} from '@/components/ui';
import { useOverlay } from '@/components/overlay';
import { t } from '@/lib/i18n';

type Filter = 'all' | PlacementStatus;

export const PLACEMENT_FLOW: PlacementStatus[] = ['PendingConfirmation', 'InProgress', 'AwaitingEvaluation', 'Completed'];

interface Data {
  items: PlacementResponse[];
  opps: Record<string, OpportunityResponse>;
  periods: Record<string, PeriodResponse>;
}

export default function Placements() {
  const { user } = useAuth();
  const { toast } = useOverlay();
  const nav = useNavigate();
  const isStudent = user?.role === 'Student';
  const canImportXml = user?.role === 'InternshipCoordinator' || user?.role === 'SystemAdministrator';
  const [filter, setFilter] = useState<Filter>('all');
  const [xmlBusy, setXmlBusy] = useState(false);
  const [xmlError, setXmlError] = useState<string | null>(null);
  const fileRef = useRef<HTMLInputElement>(null);

  const q = useAsync<Data>(async () => {
    const page = await api.placements.list({ pageSize: 200 });
    const [opps, periods] = await Promise.all([loadOpportunityMap(page.items.map((p) => p.opportunityId)), loadPeriodMap()]);
    return { items: page.items, opps, periods };
  }, []);

  const counts = useMemo(() => {
    const c: Record<string, number> = { all: q.data?.items.length ?? 0 };
    q.data?.items.forEach((p) => (c[p.status] = (c[p.status] ?? 0) + 1));
    return c;
  }, [q.data]);

  const list = (q.data?.items ?? []).filter((p) => filter === 'all' || p.status === filter);

  const options: { value: Filter; label: string; count?: number }[] = [
    { value: 'all', label: t('Tất cả'), count: counts.all },
    ...(['PendingConfirmation', 'InProgress', 'AwaitingEvaluation', 'Completed', 'Cancelled'] as PlacementStatus[]).map((s) => ({
      value: s as Filter,
      label: placementStatus[s].label,
      count: counts[s] ?? 0,
    })),
  ];

  return (
    <div>
      <PageHeader
        eyebrow={t('Thực tập')}
        title={t('Đợt thực tập')}
        subtitle={
          isStudent
            ? t('Theo dõi nơi thực tập, ghi nhật ký tiến độ và xem kết quả đánh giá của bạn.')
            : t('Phân công người hướng dẫn, theo dõi nhật ký, nhập/xuất XML và chốt kết quả cho từng sinh viên.')
        }
        actions={
          canImportXml ? (
            <div className="row gap-8 wrap">
              <input
                ref={fileRef}
                type="file"
                accept=".xml,application/xml,text/xml"
                style={{ display: 'none' }}
                onChange={async (e) => {
                  const file = e.target.files?.[0];
                  e.target.value = '';
                  if (!file) return;
                  setXmlError(null);
                  setXmlBusy(true);
                  try {
                    const res = await api.xml.importFile(file);
                    toast('success', t('Đã nhập hồ sơ từ XML thành công'), t('SV: {s} · DN: {c}', { s: res.studentCode, c: res.companyCode }));
                    q.reload();
                  } catch (ex) {
                    const msg = ex instanceof ApiError ? ex.message : t('Không thể nhập tệp XML.');
                    setXmlError(msg);
                    toast('error', t('Lỗi kiểm tra XML / XSD'), msg);
                  } finally {
                    setXmlBusy(false);
                  }
                }}
              />
              <Button
                size="sm"
                variant="ghost"
                icon={FileCode2}
                onClick={async () => {
                  try {
                    const { blob } = await api.xml.downloadSchema();
                    const url = URL.createObjectURL(blob);
                    const a = document.createElement('a');
                    a.href = url;
                    a.download = 'internship-record.xsd';
                    a.click();
                    URL.revokeObjectURL(url);
                  } catch (ex) {
                    toast('error', ex instanceof ApiError ? ex.message : t('Không tải được XSD.'));
                  }
                }}
              >
                {t('Tải XSD')}
              </Button>
              <Button size="sm" variant="primary" icon={Upload} loading={xmlBusy} onClick={() => fileRef.current?.click()}>
                {t('Nhập XML')}
              </Button>
            </div>
          ) : undefined
        }
      />

      {xmlError && (
        <div className="banner banner--error" role="alert" style={{ marginBottom: 16 }}>
          <strong>{t('Lỗi nhập XML (S03 — đã chặn trước khi ghi):')}</strong> {xmlError}
        </div>
      )}

      <div style={{ marginBottom: 20 }}>
        <Chips label={t('Lọc theo trạng thái')} options={options} value={filter} onChange={setFilter} />
      </div>

      {q.loading && !q.data ? (
        isStudent ? (
          <SkeletonCards count={2} h={220} />
        ) : (
          <Card>
            <SkeletonRows rows={6} />
          </Card>
        )
      ) : q.error ? (
        <Card>
          <ErrorState error={q.error} onRetry={q.reload} />
        </Card>
      ) : list.length === 0 ? (
        <Card>
          <EmptyState
            icon={Rocket}
            title={filter === 'all' ? t('Chưa có đợt thực tập nào') : t('Không có đợt thực tập ở trạng thái này')}
            text={
              isStudent
                ? t('Khi hồ sơ ứng tuyển được nhận, đợt thực tập sẽ xuất hiện ở đây để bạn xác nhận.')
                : t('Đợt thực tập được tạo tự động khi một hồ sơ ứng tuyển được duyệt nhận.')
            }
            action={
              isStudent ? (
                <button className="btn btn--primary" onClick={() => nav('/opportunities')}>
                  {t('Tìm vị trí thực tập')}
                </button>
              ) : undefined
            }
          />
        </Card>
      ) : isStudent ? (
        <motion.div className="grid grid-2" variants={stagger.container} initial="hidden" animate="show">
          {list.map((p) => (
            <motion.div key={p.id} variants={stagger.item}>
              <StudentPlacementCard p={p} opp={q.data!.opps[p.opportunityId]} period={q.data!.periods[p.periodId]} onOpen={() => nav(`/placements/${p.id}`)} />
            </motion.div>
          ))}
        </motion.div>
      ) : (
        <Card>
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>{t('Mã')}</th>
                  <th>{t('Sinh viên')}</th>
                  <th>{t('Vị trí / Doanh nghiệp')}</th>
                  <th>{t('Người hướng dẫn')}</th>
                  <th>{t('Trạng thái')}</th>
                  <th>{t('Cập nhật')}</th>
                </tr>
              </thead>
              <motion.tbody variants={stagger.container} initial="hidden" animate="show">
                {list.map((p) => {
                  const o = q.data!.opps[p.opportunityId];
                  const updated = p.completedAtUtc ?? p.confirmedAtUtc ?? p.createdAtUtc;
                  return (
                    <motion.tr
                      key={p.id}
                      variants={stagger.item}
                      className="clickable"
                      tabIndex={0}
                      onClick={() => nav(`/placements/${p.id}`)}
                      onKeyDown={(e) => e.key === 'Enter' && nav(`/placements/${p.id}`)}
                      aria-label={t('Mở đợt thực tập {id}', { id: shortId(p.id) })}
                    >
                      <td className="mono dim">#{shortId(p.id)}</td>
                      <td>
                        <span className="row gap-8">
                          <UserRound size={15} color="var(--text-muted)" aria-hidden />
                          <span className="mono">SV-{shortId(p.studentId)}</span>
                        </span>
                      </td>
                      <td>
                        <div className="row">
                          <CompanyMark name={o?.organization ?? '?'} size={36} icon={o ? fieldIcon(o.field) : undefined} />
                          <div className="col" style={{ gap: 0, minWidth: 0 }}>
                            <strong style={{ fontSize: 14 }}>{o?.title ?? t('Vị trí không xác định')}</strong>
                            <span className="small muted">{o?.organization ?? '—'}</span>
                          </div>
                        </div>
                      </td>
                      <td>{p.supervisorName ? <span>{p.supervisorName}</span> : <span className="small muted">{t('Chưa phân công')}</span>}</td>
                      <td>
                        <StatusBadge meta={placementStatus[p.status]} size="sm" />
                      </td>
                      <td className="small dim nowrap" title={fmtDate(updated)}>
                        {relative(updated)}
                      </td>
                    </motion.tr>
                  );
                })}
              </motion.tbody>
            </table>
          </div>
        </Card>
      )}
    </div>
  );
}

function StudentPlacementCard({
  p,
  opp,
  period,
  onOpen,
}: {
  p: PlacementResponse;
  opp?: OpportunityResponse;
  period?: PeriodResponse;
  onOpen: () => void;
}) {
  const idx = PLACEMENT_FLOW.indexOf(p.status);
  const prog = periodProgress(period);
  const cancelled = p.status === 'Cancelled';
  return (
    <Card hover onClick={onOpen} className="pad-lg" style={{ height: '100%', overflow: 'hidden' }}>
      <div className="row-start between gap-16">
        <div className="row" style={{ minWidth: 0 }}>
          <CompanyMark name={opp?.organization ?? '?'} size={56} icon={opp ? fieldIcon(opp.field) : undefined} />
          <div className="col" style={{ gap: 2, minWidth: 0 }}>
            <strong style={{ fontSize: 17 }}>{opp?.title ?? t('Vị trí thực tập')}</strong>
            <span className="dim small">
              {opp?.organization ?? '—'} · {opp?.location ?? ''}
            </span>
          </div>
        </div>
        <StatusBadge meta={placementStatus[p.status]} />
      </div>

      <div className="row gap-4 mt-24" aria-label={t('Tiến trình đợt thực tập')}>
        {PLACEMENT_FLOW.map((s, i) => {
          const on = !cancelled && i <= idx;
          return (
            <div key={s} className="col grow" style={{ gap: 6 }}>
              <div style={{ height: 6, borderRadius: 6, background: 'rgba(9, 9, 11, 0.064)', overflow: 'hidden' }}>
                <motion.div
                  initial={{ width: 0 }}
                  animate={{ width: on ? '100%' : 0 }}
                  transition={{ duration: 0.6, delay: 0.2 + i * 0.12 }}
                  style={{ height: '100%', background: 'var(--grad)' }}
                />
              </div>
              <span className="small" style={{ fontSize: 11.5, color: i === idx && !cancelled ? 'var(--text)' : 'var(--text-muted)', fontWeight: i === idx ? 700 : 500 }}>
                {placementStatus[s].label}
              </span>
            </div>
          );
        })}
      </div>

      {cancelled && p.cancelReason && (
        <div className="banner banner--error mt-16" style={{ fontSize: 13 }}>
          {t('Lý do hủy:')} {p.cancelReason}
        </div>
      )}

      {period && !cancelled && (
        <div className="col gap-8 mt-24">
          <div className="row between small">
            <span className="row gap-8 dim">
              <CalendarRange size={14} aria-hidden /> {period.name}
            </span>
            <span className="dim">{Math.round(prog * 100)}%</span>
          </div>
          <Bar value={prog} />
          <div className="row between small muted">
            <span>{fmtDate(period.startDateUtc)}</span>
            <span>{fmtDate(period.endDateUtc)}</span>
          </div>
        </div>
      )}

      <div className="row between mt-24">
        <span className="small dim row gap-8">
          <LayoutGrid size={14} aria-hidden />
          {p.supervisorName ? t('Hướng dẫn: {name}', { name: p.supervisorName }) : t('Chưa có người hướng dẫn')}
        </span>
        <span className="row gap-4 small" style={{ color: '#71717A', fontWeight: 600 }}>
          {p.status === 'PendingConfirmation' ? t('Xác nhận ngay') : t('Xem chi tiết')} <ArrowRight size={15} aria-hidden />
        </span>
      </div>
    </Card>
  );
}

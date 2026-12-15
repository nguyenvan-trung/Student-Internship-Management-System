import { useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { motion } from 'motion/react';
import { ChevronRight, CheckCircle2, Compass, FileText, Hourglass, Inbox, Send } from 'lucide-react';
import { api } from '@/api/endpoints';
import type { ApplicationStatus } from '@/api/types';
import { useAuth, isCoordinator } from '@/lib/auth';
import { loadOpportunityMap, useAsync } from '@/lib/data';
import { applicationStatus } from '@/lib/theme';
import { fmtDate, relative, shortId } from '@/lib/format';
import { Avatar, Button, Card, Chips, CompanyMark, EmptyState, ErrorState, PageHeader, Pagination, SkeletonRows, StatCard, StatusBadge } from '@/components/ui';

type Filter = ApplicationStatus | 'All';
const ORDER: Filter[] = ['All', 'Draft', 'Submitted', 'UnderReview', 'Accepted', 'Rejected', 'Withdrawn'];
const isFilter = (s: string | null): s is Filter => !!s && (ORDER as string[]).includes(s);

export default function Applications() {
  const { user } = useAuth();
  const coord = isCoordinator(user);
  const nav = useNavigate();
  const [params, setParams] = useSearchParams();
  const initial = params.get('status');
  const [status, setStatus] = useState<Filter>(isFilter(initial) ? initial : 'All');
  const [page, setPage] = useState(1);

  useEffect(() => {
    const s = params.get('status');
    if (isFilter(s) && s !== status) setStatus(s);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [params]);

  const changeStatus = (s: Filter) => {
    setStatus(s);
    setPage(1);
    if (s === 'All') params.delete('status');
    else params.set('status', s);
    setParams(params, { replace: true });
  };

  // All applications (for counts + opportunity lookup)
  const all = useAsync(async () => {
    const p = await api.applications.list({ pageSize: 500 });
    const opps = await loadOpportunityMap(p.items.map((a) => a.opportunityId));
    return { items: p.items, opps };
  }, []);

  const q = useAsync(
    () => api.applications.list({ status: status === 'All' ? undefined : status, page, pageSize: 10 }),
    [status, page],
  );

  const counts = useMemo(() => {
    const c = Object.fromEntries(ORDER.map((s) => [s, 0])) as Record<Filter, number>;
    (all.data?.items ?? []).forEach((a) => {
      c.All++;
      c[a.status]++;
    });
    return c;
  }, [all.data]);

  const opps = all.data?.opps ?? {};

  return (
    <>
      <PageHeader
        eyebrow={coord ? 'Xét duyệt' : 'Của tôi'}
        title={coord ? 'Hồ sơ ứng tuyển' : 'Hồ sơ của tôi'}
        subtitle={
          coord
            ? `${counts.Submitted + counts.UnderReview} hồ sơ đang chờ bạn xử lý.`
            : 'Theo dõi trạng thái từng hồ sơ, từ lúc nộp đến khi có kết quả.'
        }
        actions={
          !coord ? (
            <Button variant="primary" icon={Compass} onClick={() => nav('/opportunities')}>
              Tìm vị trí
            </Button>
          ) : undefined
        }
      />

      {all.data && (
        <div className="grid grid-4" style={{ marginBottom: 24 }}>
          {coord ? (
            <>
              <StatCard icon={Send} color="#2563EB" label="Mới nộp" value={counts.Submitted} sub="Cần chuyển sang xét duyệt" onClick={() => changeStatus('Submitted')} />
              <StatCard icon={Hourglass} color="#D97706" label="Đang xét" value={counts.UnderReview} sub="Chờ ra quyết định" delay={0.05} onClick={() => changeStatus('UnderReview')} />
              <StatCard icon={CheckCircle2} color="#059669" label="Được nhận" value={counts.Accepted} delay={0.1} onClick={() => changeStatus('Accepted')} />
              <StatCard icon={FileText} color="#52525B" label="Tổng hồ sơ" value={counts.All} delay={0.15} onClick={() => changeStatus('All')} />
            </>
          ) : (
            <>
              <StatCard icon={FileText} color="#52525B" label="Tổng hồ sơ" value={counts.All} onClick={() => changeStatus('All')} />
              <StatCard icon={Send} color="#2563EB" label="Đang chờ" value={counts.Submitted + counts.UnderReview} sub="Đã nộp hoặc đang xét" delay={0.05} onClick={() => changeStatus('Submitted')} />
              <StatCard icon={CheckCircle2} color="#059669" label="Được nhận" value={counts.Accepted} delay={0.1} onClick={() => changeStatus('Accepted')} />
              <StatCard icon={Inbox} color="#A1A1AA" label="Bản nháp" value={counts.Draft} sub="Chưa nộp" delay={0.15} onClick={() => changeStatus('Draft')} />
            </>
          )}
        </div>
      )}

      <div style={{ marginBottom: 16 }}>
        <Chips
          label="Lọc theo trạng thái"
          value={status}
          onChange={changeStatus}
          options={ORDER.map((s) => ({
            value: s,
            label: s === 'All' ? 'Tất cả' : applicationStatus[s].label,
            count: all.data ? counts[s] : undefined,
            icon: s === 'All' ? undefined : applicationStatus[s].icon,
          }))}
        />
      </div>

      <Card style={{ overflow: 'hidden' }}>
        {q.error ? (
          <ErrorState error={q.error} onRetry={q.reload} />
        ) : !q.data ? (
          <SkeletonRows rows={6} />
        ) : q.data.items.length === 0 ? (
          <EmptyState
            title={status === 'All' ? (coord ? 'Chưa có hồ sơ nào' : 'Bạn chưa có hồ sơ nào') : `Không có hồ sơ “${applicationStatus[status].label}”`}
            text={coord ? 'Hồ sơ sinh viên nộp sẽ hiện ở đây để bạn xét duyệt.' : 'Khám phá các vị trí đang tuyển và nộp hồ sơ đầu tiên của bạn.'}
            action={
              !coord ? (
                <Button variant="primary" icon={Compass} onClick={() => nav('/opportunities')}>
                  Khám phá vị trí
                </Button>
              ) : status !== 'All' ? (
                <Button onClick={() => changeStatus('All')}>Xem tất cả</Button>
              ) : undefined
            }
          />
        ) : (
          <div className="table-wrap">
            <table className="table" aria-busy={q.loading}>
              <thead>
                <tr>
                  <th scope="col">Mã</th>
                  <th scope="col">Vị trí / Doanh nghiệp</th>
                  {coord && <th scope="col">Sinh viên</th>}
                  <th scope="col">Trạng thái</th>
                  <th scope="col">Ngày nộp</th>
                  <th scope="col">Cập nhật</th>
                  <th scope="col">
                    <span className="sr-only">Mở</span>
                  </th>
                </tr>
              </thead>
              <motion.tbody key={`${status}-${page}`} initial="hidden" animate="show" variants={{ hidden: {}, show: { transition: { staggerChildren: 0.04 } } }}>
                {q.data.items.map((a) => {
                  const o = opps[a.opportunityId];
                  const updated = a.reviewedAtUtc ?? a.submittedAtUtc ?? a.createdAtUtc;
                  return (
                    <motion.tr
                      key={a.id}
                      variants={{ hidden: { opacity: 0, y: 8 }, show: { opacity: 1, y: 0 } }}
                      className="clickable"
                      onClick={() => nav(`/applications/${a.id}`)}
                      onKeyDown={(e) => e.key === 'Enter' && nav(`/applications/${a.id}`)}
                      tabIndex={0}
                      aria-label={`Hồ sơ ${shortId(a.id)}${o ? ` — ${o.title}` : ''}`}
                    >
                      <td className="mono dim">#{shortId(a.id)}</td>
                      <td>
                        <div className="row">
                          <CompanyMark name={o?.organization ?? '?'} size={36} />
                          <div className="col" style={{ gap: 0, minWidth: 0 }}>
                            <strong style={{ fontSize: 14 }}>{o?.title ?? 'Vị trí không còn hiển thị'}</strong>
                            <span className="small muted">{o ? `${o.organization} · ${o.location}` : shortId(a.opportunityId)}</span>
                          </div>
                        </div>
                      </td>
                      {coord && (
                        <td>
                          <div className="row gap-8">
                            <Avatar name={`SV ${a.studentId.slice(0, 2)}`} size={28} />
                            <span className="mono dim">{shortId(a.studentId)}</span>
                          </div>
                        </td>
                      )}
                      <td>
                        <StatusBadge meta={applicationStatus[a.status]} size="sm" />
                      </td>
                      <td className="dim nowrap">{fmtDate(a.submittedAtUtc)}</td>
                      <td className="muted nowrap small">{relative(updated)}</td>
                      <td>
                        <ChevronRight size={16} color="var(--text-muted)" aria-hidden />
                      </td>
                    </motion.tr>
                  );
                })}
              </motion.tbody>
            </table>
          </div>
        )}
      </Card>
      {q.data && <Pagination page={q.data.page} totalPages={q.data.totalPages} onChange={setPage} />}
    </>
  );
}

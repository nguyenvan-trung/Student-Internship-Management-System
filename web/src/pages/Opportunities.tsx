import { t } from '@/lib/i18n';
import { useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { motion } from 'motion/react';
import { Briefcase, LayoutGrid, List, MapPin, Plus, Search, SearchX, Shapes } from 'lucide-react';
import { api } from '@/api/endpoints';
import type { OpportunityStatus, PeriodResponse } from '@/api/types';
import { useAuth, isCoordinator } from '@/lib/auth';
import { useAsync } from '@/lib/data';
import { Button, Chips, EmptyState, ErrorState, Input, PageHeader, Pagination, Segmented, Select, SkeletonCards, Switch, stagger } from '@/components/ui';
import { OpportunityCard, OpportunityFormDrawer } from '@/components/opp';

type StatusFilter = OpportunityStatus | 'All';

export default function Opportunities() {
  const { user } = useAuth();
  const coord = isCoordinator(user);
  const nav = useNavigate();
  const [params, setParams] = useSearchParams();
  const [keyword, setKeyword] = useState('');
  const [debounced, setDebounced] = useState('');
  const [periodId, setPeriodId] = useState('');
  const [location, setLocation] = useState('');
  const [debLocation, setDebLocation] = useState('');
  const [field, setField] = useState('');
  const [onlyAvailable, setOnlyAvailable] = useState(false);
  const [status, setStatus] = useState<StatusFilter>(coord ? 'All' : 'Published');
  const [view, setView] = useState<'grid' | 'list'>(() => (localStorage.getItem('internhub.oppView') as 'grid' | 'list') || 'grid');
  const [page, setPage] = useState(1);
  const [formOpen, setFormOpen] = useState(false);

  useEffect(() => localStorage.setItem('internhub.oppView', view), [view]);
  useEffect(() => {
    const t = setTimeout(() => setDebounced(keyword.trim()), 300);
    return () => clearTimeout(t);
  }, [keyword]);
  useEffect(() => {
    const t = setTimeout(() => setDebLocation(location.trim()), 300);
    return () => clearTimeout(t);
  }, [location]);
  useEffect(() => setPage(1), [debounced, periodId, debLocation, field, onlyAvailable, status]);

  useEffect(() => {
    if (coord && params.get('new') === '1') {
      setFormOpen(true);
      params.delete('new');
      setParams(params, { replace: true });
    }
  }, [coord, params, setParams]);

  const periods = useAsync(() => api.periods.list(), []);
  const periodMap = useMemo(() => Object.fromEntries((periods.data ?? []).map((p) => [p.id, p])) as Record<string, PeriodResponse>, [periods.data]);
  const fieldsQ = useAsync(() => api.opportunities.search({ pageSize: 100 }), []);
  const fields = useMemo(() => [...new Set((fieldsQ.data?.items ?? []).map((o) => o.field))].sort(), [fieldsQ.data]);
  const statusCounts = useMemo(() => {
    const c: Record<string, number> = { All: 0, Published: 0, Draft: 0, Closed: 0 };
    (fieldsQ.data?.items ?? []).forEach((o) => {
      c.All++;
      c[o.status]++;
    });
    return c;
  }, [fieldsQ.data]);

  const q = useAsync(
    () =>
      api.opportunities.search({
        keyword: debounced || undefined,
        periodId: periodId || undefined,
        location: debLocation || undefined,
        field: field || undefined,
        status: status === 'All' ? undefined : status,
        onlyAvailable: onlyAvailable || undefined,
        page,
        pageSize: 12,
      }),
    [debounced, periodId, debLocation, field, onlyAvailable, status, page],
  );

  const hasFilters = !!(debounced || periodId || debLocation || field || onlyAvailable || (coord && status !== 'All'));
  const reset = () => {
    setKeyword('');
    setPeriodId('');
    setLocation('');
    setField('');
    setOnlyAvailable(false);
    setStatus(coord ? 'All' : 'Published');
  };

  return (
    <>
      <PageHeader
        eyebrow={t('Khám phá')}
        title={
          <>
            {t('Vị trí')} <span className="grad-text">{t('thực tập')}</span>
          </>
        }
        subtitle={
          q.data ? (
            <>
              {t('Tìm thấy')} <strong style={{ color: 'var(--text)' }}>{q.data.totalCount}</strong> {t('vị trí phù hợp')}
              {coord ? '' : t(' đang mở tuyển')}.
            </>
          ) : (
            t('Đang tải danh sách vị trí…')
          )
        }
        actions={
          <>
            <Segmented
              label={t('Kiểu hiển thị')}
              value={view}
              onChange={setView}
              options={[
                { value: 'grid', label: t('Lưới'), icon: LayoutGrid },
                { value: 'list', label: t('Danh sách'), icon: List },
              ]}
            />
            {coord && (
              <Button variant="primary" icon={Plus} onClick={() => setFormOpen(true)}>
                {t('Đăng vị trí')}
              </Button>
            )}
          </>
        }
      />

      <motion.div
        initial={{ opacity: 0, y: 10 }}
        animate={{ opacity: 1, y: 0 }}
        className="glass pad"
        style={{ marginBottom: 20, display: 'grid', gap: 16, gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', alignItems: 'end' }}
        role="search"
      >
        <Input
          label={t('Từ khóa')}
          icon={Search}
          placeholder={t('Tên vị trí, doanh nghiệp, mô tả…')}
          value={keyword}
          onChange={(e) => setKeyword(e.target.value)}
          style={{ minWidth: 0 }}
        />
        <Select label={t('Kỳ thực tập')} value={periodId} onChange={(e) => setPeriodId(e.target.value)}>
          <option value="">{t('Tất cả kỳ')}</option>
          {(periods.data ?? []).map((p) => (
            <option key={p.id} value={p.id}>
              {p.name}
            </option>
          ))}
        </Select>
        <Input label={t('Địa điểm')} icon={MapPin} placeholder={t('VD: Hà Nội')} value={location} onChange={(e) => setLocation(e.target.value)} />
        <Select label={t('Lĩnh vực')} value={field} onChange={(e) => setField(e.target.value)}>
          <option value="">{t('Tất cả lĩnh vực')}</option>
          {fields.map((f) => (
            <option key={f} value={f}>
              {f}
            </option>
          ))}
        </Select>
        <div className="row between" style={{ height: 44 }}>
          <Switch checked={onlyAvailable} onChange={setOnlyAvailable} label={t('Chỉ còn chỗ')} />
          {hasFilters && (
            <Button size="sm" variant="ghost" onClick={reset}>
              {t('Xóa lọc')}
            </Button>
          )}
        </div>
      </motion.div>

      {coord && (
        <div style={{ marginBottom: 20 }}>
          <Chips
            label={t('Lọc theo trạng thái')}
            value={status}
            onChange={setStatus}
            options={[
              { value: 'All', label: t('Tất cả'), count: statusCounts.All, icon: Shapes },
              { value: 'Published', label: t('Đang tuyển'), count: statusCounts.Published },
              { value: 'Draft', label: t('Nháp'), count: statusCounts.Draft },
              { value: 'Closed', label: t('Đã đóng'), count: statusCounts.Closed },
            ]}
          />
        </div>
      )}

      {q.error ? (
        <div className="glass">
          <ErrorState error={q.error} onRetry={q.reload} />
        </div>
      ) : !q.data ? (
        <SkeletonCards count={6} h={view === 'grid' ? 260 : 90} />
      ) : q.data.items.length === 0 ? (
        <div className="glass">
          <EmptyState
            icon={hasFilters ? SearchX : Briefcase}
            title={hasFilters ? t('Không có vị trí khớp bộ lọc') : t('Chưa có vị trí thực tập nào')}
            text={hasFilters ? t('Thử bỏ bớt điều kiện lọc hoặc đổi từ khóa tìm kiếm.') : coord ? t('Đăng vị trí đầu tiên để sinh viên bắt đầu ứng tuyển.') : t('Quay lại sau khi nhà trường công bố vị trí mới.')}
            action={
              hasFilters ? (
                <Button onClick={reset}>{t('Xóa bộ lọc')}</Button>
              ) : coord ? (
                <Button variant="primary" icon={Plus} onClick={() => setFormOpen(true)}>
                  {t('Đăng vị trí')}
                </Button>
              ) : undefined
            }
          />
        </div>
      ) : (
        <>
          <motion.div
            key={`${view}-${page}`}
            variants={stagger.container}
            initial="hidden"
            animate="show"
            className={view === 'grid' ? 'grid grid-auto' : 'col'}
            style={{ opacity: q.loading ? 0.6 : 1, transition: 'opacity .2s' }}
            aria-busy={q.loading}
          >
            {q.data.items.map((o) => (
              <OpportunityCard key={o.id} o={o} period={periodMap[o.periodId]} layout={view} onClick={() => nav(`/opportunities/${o.id}`)} />
            ))}
          </motion.div>
          <Pagination page={q.data.page} totalPages={q.data.totalPages} onChange={setPage} />
        </>
      )}

      {coord && (
        <OpportunityFormDrawer
          open={formOpen}
          onClose={() => setFormOpen(false)}
          periods={periods.data ?? []}
          onSaved={(o) => {
            q.reload();
            fieldsQ.reload();
            nav(`/opportunities/${o.id}`);
          }}
        />
      )}
    </>
  );
}

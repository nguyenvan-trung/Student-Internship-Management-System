import { useEffect, useState } from 'react';
import { motion } from 'motion/react';
import { Copy, Filter, ScrollText, X } from 'lucide-react';
import { api } from '@/api/endpoints';
import { useAsync } from '@/lib/data';
import { fmtDateTime, relative, shortId } from '@/lib/format';
import { auditMeta, entityLabel } from '@/lib/audit';
import { Button, Card, EmptyState, ErrorState, Input, PageHeader, Pagination, Pill, Select, SkeletonRows } from '@/components/ui';
import { useOverlay } from '@/components/overlay';
import { t } from '@/lib/i18n';

const ENTITY_TYPES = ['InternshipPeriod', 'InternshipOpportunity', 'Application', 'Placement', 'Evaluation', 'User'];

export default function Audit() {
  const { toast } = useOverlay();
  const [entityType, setEntityType] = useState('');
  const [entityId, setEntityId] = useState('');
  const [actorId, setActorId] = useState('');
  const [applied, setApplied] = useState({ entityType: '', entityId: '', actorId: '' });
  const [page, setPage] = useState(1);

  useEffect(() => setPage(1), [applied]);
  const q = useAsync(
    () =>
      api.audit.search({
        entityType: applied.entityType || undefined,
        entityId: applied.entityId || undefined,
        actorId: applied.actorId || undefined,
        page,
        pageSize: 15,
      }),
    [applied, page],
  );

  const apply = () => setApplied({ entityType, entityId: entityId.trim(), actorId: actorId.trim() });
  const clear = () => {
    setEntityType('');
    setEntityId('');
    setActorId('');
    setApplied({ entityType: '', entityId: '', actorId: '' });
  };
  const hasFilter = applied.entityType || applied.entityId || applied.actorId;

  const copy = async (v: string) => {
    try {
      await navigator.clipboard.writeText(v);
      toast('info', t('Đã sao chép mã'), v);
    } catch {
      toast('error', t('Không sao chép được'));
    }
  };

  return (
    <>
      <PageHeader eyebrow={t('Kiểm toán')} title={t('Nhật ký hệ thống')} subtitle={t('Mọi thay đổi trạng thái quan trọng đều được ghi lại kèm người thực hiện và lý do.')} />

      <Card className="pad" style={{ marginBottom: 20 }}>
        <form
          className="grid"
          style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 14, alignItems: 'end' }}
          onSubmit={(e) => {
            e.preventDefault();
            apply();
          }}
        >
          <Select label={t('Loại đối tượng')} value={entityType} onChange={(e) => setEntityType(e.target.value)}>
            <option value="">{t('Tất cả')}</option>
            {ENTITY_TYPES.map((et) => (
              <option key={et} value={et}>
                {entityLabel[et] ?? et}
              </option>
            ))}
          </Select>
          <Input label={t('Mã đối tượng')} placeholder={t('GUID đầy đủ')} value={entityId} onChange={(e) => setEntityId(e.target.value)} />
          <Input label={t('Mã người thực hiện')} placeholder={t('GUID đầy đủ')} value={actorId} onChange={(e) => setActorId(e.target.value)} />
          <div className="row gap-8">
            <Button type="submit" variant="primary" icon={Filter}>
              {t('Lọc')}
            </Button>
            {hasFilter && (
              <Button type="button" variant="ghost" icon={X} onClick={clear}>
                {t('Xóa lọc')}
              </Button>
            )}
          </div>
        </form>
      </Card>

      <Card>
        {q.error ? (
          <ErrorState error={q.error} onRetry={q.reload} />
        ) : !q.data ? (
          <SkeletonRows rows={8} />
        ) : q.data.items.length === 0 ? (
          <EmptyState icon={ScrollText} title={t('Không có bản ghi nào')} text={hasFilter ? t('Không có bản ghi khớp bộ lọc. Thử xóa bớt điều kiện.') : t('Chưa có hoạt động nào được ghi lại.')} />
        ) : (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t('Thời gian')}</th>
                  <th scope="col">{t('Hành động')}</th>
                  <th scope="col">{t('Đối tượng')}</th>
                  <th scope="col">{t('Người thực hiện')}</th>
                  <th scope="col">{t('Lý do')}</th>
                </tr>
              </thead>
              <tbody>
                {q.data.items.map((a, i) => {
                  const m = auditMeta(a.action);
                  return (
                    <motion.tr key={a.id} initial={{ opacity: 0, x: -8 }} animate={{ opacity: 1, x: 0 }} transition={{ delay: i * 0.025 }}>
                      <td className="nowrap">
                        <div>{fmtDateTime(a.createdAtUtc)}</div>
                        <div className="small muted">{relative(a.createdAtUtc)}</div>
                      </td>
                      <td>
                        <Pill color={m.color} icon={m.icon}>
                          {m.label}
                        </Pill>
                      </td>
                      <td>
                        <div className="col" style={{ gap: 2 }}>
                          <span>{entityLabel[a.entityType] ?? a.entityType}</span>
                          <button className="row gap-4 mono muted" onClick={() => copy(a.entityId)} title={t('Sao chép mã đầy đủ')} aria-label={t('Sao chép mã {id}', { id: a.entityId })}>
                            #{shortId(a.entityId)} <Copy size={12} aria-hidden />
                          </button>
                        </div>
                      </td>
                      <td>
                        <button className="row gap-4 mono dim" onClick={() => copy(a.actorId)} title={t('Sao chép mã đầy đủ')} aria-label={t('Sao chép mã {id}', { id: a.actorId })}>
                          #{shortId(a.actorId)} <Copy size={12} aria-hidden />
                        </button>
                      </td>
                      <td className="small dim" style={{ maxWidth: 320 }}>
                        {a.reason ?? <span className="muted">—</span>}
                      </td>
                    </motion.tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </Card>
      {q.data && <Pagination page={page} totalPages={q.data.totalPages} onChange={setPage} />}
    </>
  );
}

import { useEffect, useState } from 'react';
import { motion } from 'motion/react';
import { Copy, Filter, ScrollText, X } from 'lucide-react';
import { api } from '@/api/endpoints';
import { useAsync } from '@/lib/data';
import { fmtDateTime, relative, shortId } from '@/lib/format';
import { auditMeta, entityLabel } from '@/lib/audit';
import { Button, Card, EmptyState, ErrorState, Input, PageHeader, Pagination, Pill, Select, SkeletonRows } from '@/components/ui';
import { useOverlay } from '@/components/overlay';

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
      toast('info', 'Đã sao chép mã', v);
    } catch {
      toast('error', 'Không sao chép được');
    }
  };

  return (
    <>
      <PageHeader eyebrow="Kiểm toán" title="Nhật ký hệ thống" subtitle="Mọi thay đổi trạng thái quan trọng đều được ghi lại kèm người thực hiện và lý do." />

      <Card className="pad" style={{ marginBottom: 20 }}>
        <form
          className="grid"
          style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 14, alignItems: 'end' }}
          onSubmit={(e) => {
            e.preventDefault();
            apply();
          }}
        >
          <Select label="Loại đối tượng" value={entityType} onChange={(e) => setEntityType(e.target.value)}>
            <option value="">Tất cả</option>
            {ENTITY_TYPES.map((t) => (
              <option key={t} value={t}>
                {entityLabel[t] ?? t}
              </option>
            ))}
          </Select>
          <Input label="Mã đối tượng" placeholder="GUID đầy đủ" value={entityId} onChange={(e) => setEntityId(e.target.value)} />
          <Input label="Mã người thực hiện" placeholder="GUID đầy đủ" value={actorId} onChange={(e) => setActorId(e.target.value)} />
          <div className="row gap-8">
            <Button type="submit" variant="primary" icon={Filter}>
              Lọc
            </Button>
            {hasFilter && (
              <Button type="button" variant="ghost" icon={X} onClick={clear}>
                Xóa lọc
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
          <EmptyState icon={ScrollText} title="Không có bản ghi nào" text={hasFilter ? 'Không có bản ghi khớp bộ lọc. Thử xóa bớt điều kiện.' : 'Chưa có hoạt động nào được ghi lại.'} />
        ) : (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">Thời gian</th>
                  <th scope="col">Hành động</th>
                  <th scope="col">Đối tượng</th>
                  <th scope="col">Người thực hiện</th>
                  <th scope="col">Lý do</th>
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
                          <button className="row gap-4 mono muted" onClick={() => copy(a.entityId)} title="Sao chép mã đầy đủ" aria-label={`Sao chép mã ${a.entityId}`}>
                            #{shortId(a.entityId)} <Copy size={12} aria-hidden />
                          </button>
                        </div>
                      </td>
                      <td>
                        <button className="row gap-4 mono dim" onClick={() => copy(a.actorId)} title="Sao chép mã đầy đủ" aria-label={`Sao chép mã ${a.actorId}`}>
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

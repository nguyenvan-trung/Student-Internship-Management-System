import { useEffect, useState } from 'react';
import { motion } from 'motion/react';
import { Building2, CalendarClock, MapPin, Save, Users } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type OpportunityInput, type OpportunityResponse, type PeriodResponse } from '@/api/types';
import { fieldIcon, opportunityStatus, tint } from '@/lib/theme';
import { fmtDate, relative } from '@/lib/format';
import { Bar, Button, Card, CompanyMark, Drawer, Input, Select, StatusBadge, Tag, Textarea, stagger } from './ui';
import { useOverlay } from './overlay';
import { t } from '@/lib/i18n';

export function slotColor(o: OpportunityResponse) {
  const r = o.quota ? o.remainingSlots / o.quota : 0;
  return r <= 0 ? '#E11D48' : r < 0.34 ? '#D97706' : '#059669';
}

export function OpportunityCard({
  o,
  period,
  onClick,
  layout = 'grid',
}: {
  o: OpportunityResponse;
  period?: PeriodResponse;
  onClick: () => void;
  layout?: 'grid' | 'list';
}) {
  const FieldIcon = fieldIcon(o.field);
  const sc = slotColor(o);
  const fill = o.quota ? o.acceptedCount / o.quota : 0;
  const deadline = period ? period.applicationDeadlineUtc : null;
  const deadlinePassed = deadline ? new Date(deadline).getTime() < Date.now() : false;

  if (layout === 'list') {
    return (
      <motion.div variants={stagger.item} layout>
        <Card hover onClick={onClick} className="pad" aria-label={`${o.title} — ${o.organization}`}>
          <div className="row wrap gap-16">
            <CompanyMark name={o.organization} size={48} />
            <div className="col grow" style={{ gap: 2, minWidth: 220 }}>
              <strong style={{ fontSize: 15.5 }}>{o.title}</strong>
              <span className="small dim row gap-8">
                <Building2 size={13} aria-hidden /> {o.organization}
              </span>
            </div>
            <div className="row gap-8 wrap">
              <Tag icon={MapPin}>{o.location}</Tag>
              <Tag icon={FieldIcon}>{o.field}</Tag>
            </div>
            <div className="col" style={{ width: 150, gap: 6 }}>
              <span className="small" style={{ color: sc, fontWeight: 600 }}>
                {t('Còn {n}/{q} chỗ', { n: o.remainingSlots, q: o.quota })}
              </span>
              <Bar value={fill} color={`linear-gradient(90deg, ${tint(sc, 0.6)}, ${sc})`} height={6} />
            </div>
            <StatusBadge meta={opportunityStatus[o.status]} size="sm" />
          </div>
        </Card>
      </motion.div>
    );
  }

  return (
    <motion.div variants={stagger.item} layout whileHover={{ y: -4 }} transition={{ type: 'spring', stiffness: 300, damping: 22 }}>
      <Card hover onClick={onClick} className="pad" style={{ height: '100%', overflow: 'hidden' }} aria-label={`${o.title} — ${o.organization}`}>
        <div
          aria-hidden
          style={{
            position: 'absolute',
            right: -40,
            top: -40,
            width: 140,
            height: 140,
            borderRadius: '50%',
            background: tint(sc, 0.12),
            filter: 'blur(30px)',
          }}
        />
        <div className="col" style={{ height: '100%', gap: 14 }}>
          <div className="row between" style={{ alignItems: 'flex-start' }}>
            <CompanyMark name={o.organization} size={52} />
            <StatusBadge meta={opportunityStatus[o.status]} size="sm" />
          </div>
          <div className="col" style={{ gap: 4 }}>
            <strong className="clamp-2" style={{ fontSize: 16.5, lineHeight: 1.3 }}>
              {o.title}
            </strong>
            <span className="small dim row gap-8">
              <Building2 size={13} aria-hidden /> {o.organization}
            </span>
          </div>
          <div className="row gap-8 wrap">
            <Tag icon={MapPin}>{o.location}</Tag>
            <Tag icon={FieldIcon}>{o.field}</Tag>
          </div>
          <p className="small muted clamp-2">{o.description}</p>
          <div className="col gap-8" style={{ marginTop: 'auto' }}>
            <div className="row between small">
              <span className="row gap-8 dim">
                <Users size={13} aria-hidden /> {t('Đã nhận {n}/{q}', { n: o.acceptedCount, q: o.quota })}
              </span>
              <strong style={{ color: sc }}>{o.remainingSlots > 0 ? t('Còn {n} chỗ', { n: o.remainingSlots }) : t('Hết chỗ')}</strong>
            </div>
            <Bar value={fill} color={`linear-gradient(90deg, ${tint(sc, 0.6)}, ${sc})`} height={6} />
            {deadline && (
              <span className="small row gap-8" style={{ color: deadlinePassed ? 'var(--text-muted)' : '#B45309' }}>
                <CalendarClock size={13} aria-hidden />
                {deadlinePassed ? t('Hết hạn {d}', { d: fmtDate(deadline) }) : t('Hạn nộp {d} · {r}', { d: fmtDate(deadline), r: relative(deadline) })}
              </span>
            )}
          </div>
        </div>
      </Card>
    </motion.div>
  );
}

/* ------------------------------------------------------------------ Form drawer */

type FormState = OpportunityInput & { periodId: string };
const empty: FormState = { periodId: '', title: '', organization: '', location: '', field: '', description: '', requirements: '', quota: 1 };

export function OpportunityFormDrawer({
  open,
  onClose,
  editing,
  periods,
  onSaved,
}: {
  open: boolean;
  onClose: () => void;
  editing?: OpportunityResponse | null;
  periods: PeriodResponse[];
  onSaved: (o: OpportunityResponse) => void;
}) {
  const { toast } = useOverlay();
  const [f, setF] = useState<FormState>(empty);
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});
  const [busy, setBusy] = useState(false);
  const usable = periods.filter((p) => p.status === 'Draft' || p.status === 'Open');

  useEffect(() => {
    if (!open) return;
    setErrors({});
    if (editing) {
      const { periodId, title, organization, location, field, description, requirements, quota } = editing;
      setF({ periodId, title, organization, location, field, description, requirements, quota });
    } else {
      setF({ ...empty, periodId: usable.find((p) => p.status === 'Open')?.id ?? usable[0]?.id ?? '' });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, editing]);

  const set = <K extends keyof FormState>(k: K, v: FormState[K]) => {
    setF((x) => ({ ...x, [k]: v }));
    setErrors((e) => ({ ...e, [k]: undefined }));
  };

  const save = async () => {
    const errs: Record<string, string> = {};
    if (!editing && !f.periodId) errs.periodId = t('Chọn kỳ thực tập.');
    if (!f.title.trim()) errs.title = t('Vui lòng nhập tên vị trí.');
    if (!f.organization.trim()) errs.organization = t('Vui lòng nhập đơn vị.');
    if (!f.location.trim()) errs.location = t('Vui lòng nhập địa điểm.');
    if (!f.field.trim()) errs.field = t('Vui lòng nhập lĩnh vực.');
    if (!(Number(f.quota) >= 1)) errs.quota = t('Chỉ tiêu tối thiểu là 1.');
    setErrors(errs);
    if (Object.keys(errs).length) return;
    setBusy(true);
    try {
      const { periodId, ...input } = f;
      const body = { ...input, quota: Number(f.quota) };
      const o = editing ? await api.opportunities.update(editing.id, body) : await api.opportunities.create({ ...body, periodId });
      toast('success', editing ? t('Đã cập nhật vị trí') : t('Đã tạo vị trí ở trạng thái nháp'), editing ? undefined : t('Công bố để sinh viên có thể ứng tuyển.'));
      onSaved(o);
      onClose();
    } catch (e) {
      if (e instanceof ApiError && e.errors) {
        const m: Record<string, string> = {};
        for (const k of Object.keys(f)) {
          const fe = e.fieldError(k);
          if (fe) m[k] = fe;
        }
        setErrors(m);
      }
      toast('error', t('Chưa lưu được vị trí'), e instanceof Error ? e.message : undefined);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Drawer
      open={open}
      onClose={onClose}
      width={560}
      title={editing ? t('Chỉnh sửa vị trí') : t('Đăng vị trí thực tập')}
      subtitle={editing ? editing.organization : t('Vị trí mới được lưu ở trạng thái nháp cho tới khi bạn công bố.')}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {t('Hủy')}
          </Button>
          <Button variant="primary" icon={Save} loading={busy} onClick={save}>
            {editing ? t('Lưu thay đổi') : t('Tạo vị trí')}
          </Button>
        </>
      }
    >
      <div className="col gap-16">
        {!editing && (
          <Select label={t('Kỳ thực tập *')} value={f.periodId} onChange={(e) => set('periodId', e.target.value)} error={errors.periodId} hint={t('Chỉ hiển thị kỳ ở trạng thái Nháp hoặc Đang mở.')}>
            {usable.length === 0 && <option value="">{t('Chưa có kỳ phù hợp')}</option>}
            {usable.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name} ({p.status === 'Open' ? t('Đang mở') : t('Nháp')})
              </option>
            ))}
          </Select>
        )}
        <Input label={t('Tên vị trí *')} placeholder={t('VD: Frontend Engineer Intern')} value={f.title} onChange={(e) => set('title', e.target.value)} error={errors.title} maxLength={200} />
        <Input label={t('Đơn vị / doanh nghiệp *')} placeholder={t('VD: NovaTech')} value={f.organization} onChange={(e) => set('organization', e.target.value)} error={errors.organization} maxLength={200} />
        <div className="grid grid-2" style={{ gap: 16 }}>
          <Input label={t('Địa điểm *')} placeholder={t('Hà Nội')} value={f.location} onChange={(e) => set('location', e.target.value)} error={errors.location} />
          <Input label={t('Lĩnh vực *')} placeholder={t('Web, Mobile, Data…')} value={f.field} onChange={(e) => set('field', e.target.value)} error={errors.field} />
        </div>
        <Input
          label={t('Chỉ tiêu *')}
          type="number"
          min={1}
          value={String(f.quota)}
          onChange={(e) => set('quota', Number(e.target.value))}
          error={errors.quota}
          hint={editing ? t('Không nhỏ hơn số đã nhận ({n}).', { n: editing.acceptedCount }) : undefined}
        />
        <Textarea label={t('Mô tả công việc')} value={f.description} onChange={(e) => set('description', e.target.value)} maxLength={4000} error={errors.description} />
        <Textarea label={t('Yêu cầu')} value={f.requirements} onChange={(e) => set('requirements', e.target.value)} maxLength={4000} error={errors.requirements} />
      </div>
    </Drawer>
  );
}

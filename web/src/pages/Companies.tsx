import { t } from '@/lib/i18n';
import { useState, type FormEvent } from 'react';
import { Building2, Mail, MapPin, Pencil, Plus, Search, Users } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type CompanyResponse } from '@/api/types';
import { useAsync } from '@/lib/data';
import { Button, Card, Drawer, EmptyState, ErrorState, Input, PageHeader, Pill, SkeletonRows } from '@/components/ui';
import { useOverlay } from '@/components/overlay';

export default function Companies() {
  const [keyword, setKeyword] = useState('');
  const [editing, setEditing] = useState<CompanyResponse | 'new' | null>(null);
  const q = useAsync(() => api.companies.list(keyword || undefined), [keyword]);

  const items = q.data ?? [];

  return (
    <>
      <PageHeader
        eyebrow={t('Danh mục S21 · S22')}
        title={t('Doanh nghiệp tiếp nhận')}
        subtitle={t('Quản lý doanh nghiệp theo mã riêng, sức chứa tiếp nhận và số suất đã duyệt trên mọi vị trí.')}
        actions={
          <Button variant="primary" icon={Plus} onClick={() => setEditing('new')}>
            {t('Thêm doanh nghiệp')}
          </Button>
        }
      />

      <Card className="pad" style={{ marginBottom: 20 }}>
        <div className="input-wrap" style={{ maxWidth: 420 }}>
          <Search size={17} aria-hidden />
          <input
            className="input"
            placeholder={t('Tìm theo mã hoặc tên doanh nghiệp…')}
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
          />
        </div>
      </Card>

      <Card>
        {q.error ? (
          <ErrorState error={q.error} onRetry={q.reload} />
        ) : !q.data ? (
          <SkeletonRows rows={5} />
        ) : items.length === 0 ? (
          <EmptyState
            icon={Building2}
            title={t('Chưa có doanh nghiệp nào')}
            text={t('Thêm doanh nghiệp kèm mã riêng và giới hạn sức chứa để gắn vào các vị trí thực tập.')}
          />
        ) : (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>{t('Mã DN')}</th>
                  <th>{t('Tên doanh nghiệp')}</th>
                  <th>{t('Địa chỉ / Liên hệ')}</th>
                  <th>{t('Sức chứa (Đã duyệt / Tối đa)')}</th>
                  <th style={{ textAlign: 'right' }}>{t('Thao tác')}</th>
                </tr>
              </thead>
              <tbody>
                {items.map((c) => {
                  const full = c.remainingCapacity <= 0;
                  return (
                    <tr key={c.id}>
                      <td>
                        <Pill color="#18181B">{c.code}</Pill>
                      </td>
                      <td>
                        <div style={{ fontWeight: 700 }}>{c.name}</div>
                      </td>
                      <td>
                        <div className="small dim row gap-6">
                          <MapPin size={13} /> {c.address || '—'}
                        </div>
                        <div className="small dim row gap-6">
                          <Mail size={13} /> {c.contactEmail || '—'}
                        </div>
                      </td>
                      <td>
                        <Pill color={full ? '#E11D48' : '#059669'} icon={Users}>
                          {c.currentAcceptedCount} / {c.capacity} ({full ? t('Đã đầy') : t('Còn {n}', { n: c.remainingCapacity })})
                        </Pill>
                      </td>
                      <td style={{ textAlign: 'right' }}>
                        <Button size="sm" variant="ghost" icon={Pencil} onClick={() => setEditing(c)}>
                          {t('Sửa')}
                        </Button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </Card>

      <CompanyDrawer item={editing} onClose={() => setEditing(null)} onSaved={q.reload} />
    </>
  );
}

function CompanyDrawer({
  item,
  onClose,
  onSaved,
}: {
  item: CompanyResponse | 'new' | null;
  onClose: () => void;
  onSaved: () => void;
}) {
  const isNew = item === 'new';
  const existing = item && item !== 'new' ? item : null;
  const { toast } = useOverlay();

  const [code, setCode] = useState(existing?.code ?? '');
  const [name, setName] = useState(existing?.name ?? '');
  const [address, setAddress] = useState(existing?.address ?? '');
  const [contactEmail, setContactEmail] = useState(existing?.contactEmail ?? '');
  const [capacity, setCapacity] = useState(String(existing?.capacity ?? 5));
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);

  const resetForItem = () => {
    setCode(existing?.code ?? '');
    setName(existing?.name ?? '');
    setAddress(existing?.address ?? '');
    setContactEmail(existing?.contactEmail ?? '');
    setCapacity(String(existing?.capacity ?? 5));
    setErr(null);
  };

  if (item && existing && name === '' && existing.name !== '') {
    resetForItem();
  }

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setErr(null);
    const cap = Number(capacity);
    if (!Number.isInteger(cap) || cap <= 0) {
      setErr(t('Sức chứa phải là số nguyên lớn hơn 0.'));
      return;
    }
    setBusy(true);
    try {
      if (isNew) {
        await api.companies.create({ code: code.trim(), name: name.trim(), address: address.trim(), contactEmail: contactEmail.trim(), capacity: cap });
        toast('success', t('Đã thêm doanh nghiệp mới'));
      } else if (existing) {
        await api.companies.update(existing.id, { name: name.trim(), address: address.trim(), contactEmail: contactEmail.trim(), capacity: cap });
        toast('success', t('Đã cập nhật doanh nghiệp'));
      }
      onSaved();
      onClose();
    } catch (ex) {
      setErr(ex instanceof ApiError ? ex.message : t('Không thể lưu doanh nghiệp.'));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Drawer open={Boolean(item)} onClose={onClose} title={isNew ? t('Thêm doanh nghiệp') : t('Sửa {name}', { name: existing?.name ?? '' })}>
      <form className="col gap-16" onSubmit={submit}>
        {err && <div className="banner banner--err">{err}</div>}
        {isNew && (
          <Input label={t('Mã doanh nghiệp')} value={code} onChange={(e) => setCode(e.target.value)} placeholder={t('VD: FPT, VNG, VTD')} required />
        )}
        <Input label={t('Tên doanh nghiệp')} value={name} onChange={(e) => setName(e.target.value)} required />
        <Input label={t('Địa chỉ')} value={address} onChange={(e) => setAddress(e.target.value)} />
        <Input label={t('Email liên hệ')} type="email" value={contactEmail} onChange={(e) => setContactEmail(e.target.value)} />
        <Input
          label={t('Sức chứa tối đa (tổng suất trên mọi vị trí)')}
          type="number"
          min={1}
          value={capacity}
          onChange={(e) => setCapacity(e.target.value)}
          required
        />
        <div className="row end gap-12 mt-8">
          <Button type="button" variant="ghost" onClick={onClose}>
            {t('Hủy')}
          </Button>
          <Button type="submit" variant="primary" loading={busy}>
            {t('Lưu')}
          </Button>
        </div>
      </form>
    </Drawer>
  );
}

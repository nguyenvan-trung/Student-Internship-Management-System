import { useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router';
import { motion } from 'motion/react';
import { KeyRound, Lock, Mail, Search, Unlock, User as UserIcon, UserPlus, Users as UsersIcon } from 'lucide-react';
import { api } from '@/api/endpoints';
import { t } from '@/lib/i18n';
import { ApiError, type UserResponse, type UserRole } from '@/api/types';
import { useAuth } from '@/lib/auth';
import { useAsync } from '@/lib/data';
import { fmtDate, relative } from '@/lib/format';
import { roleMeta } from '@/lib/theme';
import { Avatar, Button, Card, Chips, Drawer, EmptyState, ErrorState, Input, PageHeader, Pagination, Pill, Select, SkeletonRows } from '@/components/ui';
import { useAction, useOverlay } from '@/components/overlay';

type RoleFilter = 'all' | UserRole;
type ActiveFilter = 'all' | 'true' | 'false';
const ROLES: UserRole[] = [
  'Student',
  'InternshipCoordinator',
  'SystemAdministrator',
  'CompanySupervisor',
  'LecturerSupervisor',
];
const PAGE_SIZE = 10;

export default function Users() {
  const { user: me } = useAuth();
  const [params, setParams] = useSearchParams();
  const [role, setRole] = useState<RoleFilter>('all');
  const [active, setActive] = useState<ActiveFilter>('all');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [creating, setCreating] = useState(false);
  const { confirm } = useOverlay();
  const { busy, run } = useAction();

  // The API pages server-side; the list is small enough to filter by text on the client.
  const q = useAsync(() => api.users.list({ pageSize: 200, role: role === 'all' ? undefined : role, isActive: active === 'all' ? undefined : active === 'true' }), [role, active]);

  useEffect(() => {
    if (params.get('new')) {
      setCreating(true);
      params.delete('new');
      setParams(params, { replace: true });
    }
  }, [params, setParams]);
  useEffect(() => setPage(1), [role, active, search]);

  const filtered = useMemo(() => {
    const s = search.trim().toLowerCase();
    return (q.data?.items ?? []).filter((u) => !s || u.fullName.toLowerCase().includes(s) || u.email.toLowerCase().includes(s));
  }, [q.data, search]);
  const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
  const rows = filtered.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);

  const toggle = async (u: UserResponse) => {
    const locking = u.isActive;
    const r = await confirm({
      title: locking ? t('Khóa tài khoản {name}?', { name: u.fullName }) : t('Mở khóa {name}?', { name: u.fullName }),
      text: locking ? t('Người dùng sẽ bị đăng xuất và không thể đăng nhập cho đến khi được mở khóa.') : t('Người dùng có thể đăng nhập lại ngay.'),
      confirmLabel: locking ? t('Khóa tài khoản') : t('Mở khóa'),
      danger: locking,
      reason: { label: t('Lý do'), required: locking, placeholder: locking ? t('Ví dụ: Sinh viên đã tốt nghiệp') : t('Không bắt buộc') },
    });
    if (!r.ok) return;
    const res = await run(u.id, () => api.users.setStatus(u.id, !locking, r.reason || undefined), locking ? t('Đã khóa tài khoản') : t('Đã mở khóa tài khoản'));
    if (res) q.setData((d) => d && { ...d, items: d.items.map((x) => (x.id === res.id ? res : x)) });
  };

  return (
    <>
      <PageHeader
        eyebrow={t('Quản trị')}
        title={t('Tài khoản')}
        subtitle={t('Tạo tài khoản, phân vai trò và khóa/mở khóa truy cập.')}
        actions={
          <Button variant="primary" icon={UserPlus} onClick={() => setCreating(true)}>
            {t('Tạo tài khoản')}
          </Button>
        }
      />

      <Card className="pad" style={{ marginBottom: 20 }}>
        <div className="row wrap gap-16">
          <div className="input-wrap grow" style={{ minWidth: 240 }}>
            <Search size={17} aria-hidden />
            <input className="input" placeholder={t('Tìm theo tên hoặc email…')} aria-label={t('Tìm tài khoản')} value={search} onChange={(e) => setSearch(e.target.value)} />
          </div>
          <Chips
            label={t('Vai trò')}
            value={role}
            onChange={setRole}
            options={[{ value: 'all', label: t('Mọi vai trò') }, ...ROLES.map((r) => ({ value: r, label: roleMeta[r].short, icon: roleMeta[r].icon }))]}
          />
          <Chips
            label={t('Trạng thái')}
            value={active}
            onChange={setActive}
            options={[
              { value: 'all', label: t('Tất cả') },
              { value: 'true', label: t('Hoạt động') },
              { value: 'false', label: t('Đã khóa') },
            ]}
          />
        </div>
      </Card>

      <Card>
        {q.error ? (
          <ErrorState error={q.error} onRetry={q.reload} />
        ) : !q.data ? (
          <SkeletonRows rows={7} />
        ) : rows.length === 0 ? (
          <EmptyState icon={UsersIcon} title={t('Không có tài khoản phù hợp')} text={t('Thử bỏ bớt bộ lọc hoặc đổi từ khóa tìm kiếm.')} />
        ) : (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t('Người dùng')}</th>
                  <th scope="col">{t('Vai trò')}</th>
                  <th scope="col">{t('Trạng thái')}</th>
                  <th scope="col">{t('Ngày tạo')}</th>
                  <th scope="col" style={{ textAlign: 'right' }}>
                    {t('Thao tác')}
                  </th>
                </tr>
              </thead>
              <tbody>
                {rows.map((u, i) => {
                  const rm = roleMeta[u.role];
                  const self = u.id === me?.id;
                  return (
                    <motion.tr key={u.id} initial={{ opacity: 0, y: 8 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: i * 0.03 }}>
                      <td>
                        <div className="row">
                          <Avatar name={u.fullName} size={38} gradient={u.isActive ? undefined : ['#D4D4D8', '#A1A1AA']} />
                          <div className="col" style={{ gap: 0 }}>
                            <strong>
                              {u.fullName} {self && <span className="small muted">{t('(bạn)')}</span>}
                            </strong>
                            <span className="small muted">{u.email}</span>
                          </div>
                        </div>
                      </td>
                      <td>
                        <Pill color={rm.color} icon={rm.icon}>
                          {rm.label}
                        </Pill>
                      </td>
                      <td>{u.isActive ? <Pill color="#059669">{t('Hoạt động')}</Pill> : <Pill color="#E11D48" icon={Lock}>{t('Đã khóa')}</Pill>}</td>
                      <td className="nowrap">
                        <div>{fmtDate(u.createdAtUtc)}</div>
                        <div className="small muted">{relative(u.createdAtUtc)}</div>
                      </td>
                      <td style={{ textAlign: 'right' }}>
                        <Button
                          size="sm"
                          variant={u.isActive ? 'danger' : 'success'}
                          icon={u.isActive ? Lock : Unlock}
                          disabled={self}
                          title={self ? t('Không thể tự khóa tài khoản của chính mình') : undefined}
                          loading={busy === u.id}
                          onClick={() => toggle(u)}
                        >
                          {u.isActive ? t('Khóa') : t('Mở khóa')}
                        </Button>
                      </td>
                    </motion.tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </Card>
      <Pagination page={page} totalPages={totalPages} onChange={setPage} />

      <CreateUser
        open={creating}
        onClose={() => setCreating(false)}
        onCreated={() => {
          setCreating(false);
          q.reload();
        }}
      />
    </>
  );
}

function CreateUser({ open, onClose, onCreated }: { open: boolean; onClose: () => void; onCreated: () => void }) {
  const { toast } = useOverlay();
  const [f, setF] = useState({ fullName: '', email: '', password: '', role: 'Student' as UserRole });
  const [errors, setErrors] = useState<Partial<Record<'fullName' | 'email' | 'password' | 'role' | 'form', string>>>({});
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (open) {
      setF({ fullName: '', email: '', password: '', role: 'Student' });
      setErrors({});
    }
  }, [open]);

  const save = async () => {
    const e: typeof errors = {};
    if (!f.fullName.trim()) e.fullName = t('Nhập họ tên.');
    if (!/^\S+@\S+\.\S+$/.test(f.email.trim())) e.email = t('Email chưa đúng định dạng.');
    if (f.password.length < 6) e.password = t('Mật khẩu tối thiểu 6 ký tự.');
    setErrors(e);
    if (Object.keys(e).length) return;
    setBusy(true);
    try {
      await api.users.create({ ...f, fullName: f.fullName.trim(), email: f.email.trim() });
      toast('success', t('Đã tạo tài khoản'), `${f.fullName.trim()} · ${roleMeta[f.role].label}`);
      onCreated();
    } catch (err) {
      if (err instanceof ApiError)
        setErrors({
          fullName: err.fieldError('fullName'),
          email: err.fieldError('email') ?? (err.status === 409 ? err.message : undefined),
          password: err.fieldError('password'),
          form: err.status === 409 ? undefined : err.message,
        });
      else setErrors({ form: t('Không tạo được tài khoản.') });
    } finally {
      setBusy(false);
    }
  };

  const genPassword = () => {
    const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789';
    const rnd = crypto.getRandomValues(new Uint32Array(10));
    setF((x) => ({ ...x, password: Array.from(rnd, (n) => chars[n % chars.length]).join('') + '@1' }));
  };

  return (
    <Drawer
      open={open}
      onClose={onClose}
      title={t('Tạo tài khoản')}
      subtitle={t('Người dùng sẽ đăng nhập bằng email và mật khẩu này.')}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {t('Hủy')}
          </Button>
          <Button variant="primary" icon={UserPlus} loading={busy} onClick={save}>
            {t('Tạo tài khoản')}
          </Button>
        </>
      }
    >
      <form
        className="col gap-16"
        onSubmit={(e) => {
          e.preventDefault();
          save();
        }}
      >
        <div className="row gap-16" style={{ padding: 16, borderRadius: 16, background: 'rgba(9, 9, 11, 0.032)', border: '1px solid var(--border)' }}>
          <Avatar name={f.fullName || '?'} size={52} gradient={roleMeta[f.role].gradient} />
          <div className="col" style={{ gap: 0 }}>
            <strong>{f.fullName || t('Họ và tên')}</strong>
            <span className="small" style={{ color: roleMeta[f.role].color }}>
              {roleMeta[f.role].label}
            </span>
          </div>
        </div>
        <Input label={t('Họ và tên *')} icon={UserIcon} value={f.fullName} onChange={(e) => setF({ ...f, fullName: e.target.value })} error={errors.fullName} />
        <Input label="Email *" type="email" icon={Mail} placeholder="ten@university.edu.vn" value={f.email} onChange={(e) => setF({ ...f, email: e.target.value })} error={errors.email} />
        <div className="col gap-8">
          <Input
            label={t('Mật khẩu tạm thời *')}
            icon={KeyRound}
            value={f.password}
            onChange={(e) => setF({ ...f, password: e.target.value })}
            error={errors.password}
            hint={t('Gửi mật khẩu này cho người dùng qua kênh an toàn.')}
            autoComplete="new-password"
          />
          <Button type="button" size="sm" variant="ghost" icon={KeyRound} onClick={genPassword} style={{ alignSelf: 'flex-start' }}>
            {t('Tạo mật khẩu ngẫu nhiên')}
          </Button>
        </div>
        <Select label={t('Vai trò *')} value={f.role} onChange={(e) => setF({ ...f, role: e.target.value as UserRole })}>
          {ROLES.map((r) => (
            <option key={r} value={r}>
              {roleMeta[r].label}
            </option>
          ))}
        </Select>
        {errors.form && (
          <div className="banner banner--error" role="alert">
            {errors.form}
          </div>
        )}
        <button type="submit" hidden />
      </form>
    </Drawer>
  );
}

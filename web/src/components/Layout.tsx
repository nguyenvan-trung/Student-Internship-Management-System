import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import { AnimatePresence, motion } from 'motion/react';
import {
  BarChart3,
  Bell,
  Briefcase,
  Building2,
  CalendarRange,
  ChevronsLeft,
  Command,
  CornerDownLeft,
  FileText,
  GraduationCap,
  LayoutDashboard,
  LogOut,
  Menu,
  Rocket,
  ScrollText,
  Search,
  UserCircle2,
  Users,
  Zap,
  type LucideIcon,
} from 'lucide-react';
import type { OpportunityResponse, UserRole } from '@/api/types';
import { api } from '@/api/endpoints';
import { useAuth } from '@/lib/auth';
import { roleMeta, fieldIcon } from '@/lib/theme';
import { Avatar, Button, cx } from './ui';
import { useOverlay } from './overlay';
import { t, LangSwitch } from '@/lib/i18n';

export interface NavItem {
  to: string;
  label: string;
  icon: LucideIcon;
  roles: UserRole[];
}

const S: UserRole = 'Student';
const C: UserRole = 'InternshipCoordinator';
const A: UserRole = 'SystemAdministrator';
const CS: UserRole = 'CompanySupervisor';
const LS: UserRole = 'LecturerSupervisor';

export const NAV: NavItem[] = [
  { to: '/', get label() { return t('Tổng quan'); }, icon: LayoutDashboard, roles: [S, C, A, CS, LS] },
  { to: '/reports', get label() { return t('Báo cáo & Thống kê'); }, icon: BarChart3, roles: [C, A] },
  { to: '/opportunities', get label() { return t('Vị trí thực tập'); }, icon: Briefcase, roles: [S, C, A] },
  { to: '/applications', get label() { return t('Hồ sơ ứng tuyển'); }, icon: FileText, roles: [S, C] },
  { to: '/placements', get label() { return t('Đợt thực tập'); }, icon: Rocket, roles: [S, C, CS, LS] },
  { to: '/periods', get label() { return t('Kỳ thực tập'); }, icon: CalendarRange, roles: [C, A] },
  { to: '/companies', get label() { return t('Doanh nghiệp'); }, icon: Building2, roles: [C, A] },
  { to: '/students', get label() { return t('Sinh viên & CTĐT'); }, icon: GraduationCap, roles: [C, A] },
  { to: '/users', get label() { return t('Tài khoản'); }, icon: Users, roles: [A] },
  { to: '/audit', get label() { return t('Nhật ký hệ thống'); }, icon: ScrollText, roles: [C, A] },
  { to: '/profile', get label() { return t('Cá nhân'); }, icon: UserCircle2, roles: [S, C, A, CS, LS] },
];

/* ------------------------------------------------------------------ Aurora */

export function Aurora() {
  const spot = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const h = (e: PointerEvent) => {
      if (spot.current) spot.current.style.transform = `translate3d(${e.clientX}px, ${e.clientY}px, 0)`;
    };
    window.addEventListener('pointermove', h, { passive: true });
    return () => window.removeEventListener('pointermove', h);
  }, []);
  return (
    <div className="aurora" aria-hidden>
      <div className="aurora__blob" />
      <div className="aurora__blob" />
      <div className="aurora__blob" />
      <div className="aurora__grid" />
      <div className="aurora__spot" ref={spot} style={{ left: 0, top: 0 }} />
    </div>
  );
}

/* ------------------------------------------------------------------ Logo */

export function Logo({ size = 36, text = true }: { size?: number; text?: boolean }) {
  return (
    <div className="row gap-8">
      <motion.div
        whileHover={{ rotate: 8, scale: 1.06 }}
        style={{
          width: size,
          height: size,
          borderRadius: size * 0.32,
          display: 'grid',
          placeItems: 'center',
          background: 'var(--grad)',
          boxShadow: '0 8px 24px -6px rgba(24, 24, 27, .8), inset 0 1px 0 rgba(9, 9, 11, 0.32)',
          flex: 'none',
        }}
      >
        <svg width={size * 0.56} height={size * 0.56} viewBox="0 0 24 24" fill="none" aria-hidden>
          <path d="M12 3 2 8l10 5 10-5-10-5Z" fill="#fff" />
          <path d="M6 10.5v4.2c0 1.6 2.7 3.3 6 3.3s6-1.7 6-3.3v-4.2l-6 3-6-3Z" fill="#fff" fillOpacity=".75" />
          <path d="M21 8v6" stroke="#fff" strokeWidth="1.8" strokeLinecap="round" />
        </svg>
      </motion.div>
      {text && (
        <span style={{ fontWeight: 800, fontSize: size * 0.5, letterSpacing: '-0.03em' }}>
          Intern<span className="grad-text">Hub</span>
        </span>
      )}
    </div>
  );
}

/* ------------------------------------------------------------------ Shell */

export function AppShell() {
  const { user, logout, mode } = useAuth();
  const { confirm } = useOverlay();
  const nav = useNavigate();
  const loc = useLocation();
  const [collapsed, setCollapsed] = useState(() => localStorage.getItem('internhub.sidebar') === '1');
  const [mobileOpen, setMobileOpen] = useState(false);
  const [palette, setPalette] = useState(false);

  useEffect(() => localStorage.setItem('internhub.sidebar', collapsed ? '1' : '0'), [collapsed]);
  useEffect(() => setMobileOpen(false), [loc.pathname]);
  useEffect(() => {
    const h = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        setPalette((p) => !p);
      }
    };
    window.addEventListener('keydown', h);
    return () => window.removeEventListener('keydown', h);
  }, []);

  if (!user) return null;
  const items = NAV.filter((n) => n.roles.includes(user.role));
  const rm = roleMeta[user.role];

  const doLogout = async () => {
    const r = await confirm({ title: t('Đăng xuất?'), text: t('Bạn sẽ cần đăng nhập lại để tiếp tục.'), confirmLabel: t('Đăng xuất') });
    if (!r.ok) return;
    await logout();
    nav('/login', { replace: true });
  };

  const sidebar = (
    <nav aria-label={t('Điều hướng chính')} className="col" style={{ height: '100%', gap: 0 }}>
      <div className="row between" style={{ padding: '22px 18px 18px', minHeight: 76 }}>
        <Logo text={!collapsed} />
        {!collapsed && (
          <Button variant="ghost" size="sm" iconOnly icon={ChevronsLeft} aria-label={t('Thu gọn thanh bên')} onClick={() => setCollapsed(true)} className="hide-mobile" />
        )}
      </div>

      <div style={{ padding: '0 12px', flex: 1, overflowY: 'auto' }}>
        {!collapsed && (
          <div className="tiny" style={{ padding: '8px 12px' }}>
            {t('Không gian làm việc')}
          </div>
        )}
        <ul style={{ listStyle: 'none', margin: 0, padding: 0 }} className="col gap-4">
          {items.map((it) => (
            <li key={it.to}>
              <NavLink to={it.to} end={it.to === '/'} title={collapsed ? it.label : undefined} className="navlink">
                {({ isActive }) => (
                  <>
                    {isActive && (
                      <motion.span
                        layoutId="nav-pill"
                        className="navlink__pill"
                        transition={{ type: 'spring', stiffness: 420, damping: 36 }}
                      />
                    )}
                    <it.icon size={19} aria-hidden style={{ position: 'relative', flex: 'none' }} />
                    {!collapsed && <span style={{ position: 'relative' }}>{it.label}</span>}
                  </>
                )}
              </NavLink>
            </li>
          ))}
        </ul>
      </div>

      <div style={{ padding: 12 }}>
        {collapsed ? (
          <div className="col" style={{ alignItems: 'center' }}>
            <Button variant="ghost" iconOnly icon={ChevronsLeft} aria-label={t('Mở rộng thanh bên')} onClick={() => setCollapsed(false)} style={{ transform: 'rotate(180deg)' }} />
            <button onClick={doLogout} aria-label={t('Đăng xuất')} title={t('Đăng xuất')}>
              <Avatar name={user.fullName} gradient={rm.gradient} size={38} />
            </button>
          </div>
        ) : (
          <div className="glass" style={{ padding: 12, borderRadius: 16 }}>
            <div className="row">
              <Avatar name={user.fullName} gradient={rm.gradient} size={40} />
              <div className="col grow" style={{ gap: 0 }}>
                <strong style={{ fontSize: 13.5, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{user.fullName}</strong>
                <span className="small" style={{ color: rm.color }}>
                  {rm.label}
                </span>
              </div>
              <Button variant="ghost" size="sm" iconOnly icon={LogOut} aria-label={t('Đăng xuất')} onClick={doLogout} />
            </div>
            {mode === 'demo' && (
              <div className="row gap-8 small" style={{ marginTop: 10, color: '#B45309' }}>
                <Zap size={14} aria-hidden /> {t('Chế độ Demo')}
              </div>
            )}
          </div>
        )}
      </div>
    </nav>
  );

  return (
    <div className={cx('shell', collapsed && 'shell--collapsed')}>
      <aside className="sidebar">{sidebar}</aside>

      <AnimatePresence>
        {mobileOpen && (
          <>
            <motion.div
              className="scrim"
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              exit={{ opacity: 0 }}
              onClick={() => setMobileOpen(false)}
            />
            <motion.aside
              className="sidebar sidebar--mobile"
              initial={{ x: -300 }}
              animate={{ x: 0 }}
              exit={{ x: -300 }}
              transition={{ type: 'spring', stiffness: 340, damping: 34 }}
            >
              {sidebar}
            </motion.aside>
          </>
        )}
      </AnimatePresence>

      <div className="main">
        <header className="topbar">
          <Button variant="ghost" iconOnly icon={Menu} aria-label={t('Mở menu')} className="show-mobile" onClick={() => setMobileOpen(true)} />
          <button className="searchbox" onClick={() => setPalette(true)} aria-label={t('Tìm kiếm nhanh (Ctrl K)')}>
            <Search size={17} aria-hidden />
            <span className="grow" style={{ textAlign: 'left' }}>
              {t('Tìm vị trí, trang, thao tác…')}
            </span>
            <span className="row gap-4 hide-mobile">
              <span className="kbd">Ctrl</span>
              <span className="kbd">K</span>
            </span>
          </button>
          <div className="row gap-8" style={{ marginLeft: 'auto' }}>
            <LangSwitch />
            <Button variant="ghost" iconOnly icon={Bell} aria-label={t('Thông báo')} onClick={() => nav('/')} />
            <button onClick={() => nav('/profile')} className="row gap-8 topbar__me" aria-label={t('Trang cá nhân')}>
              <Avatar name={user.fullName} gradient={rm.gradient} size={34} />
            </button>
          </div>
        </header>

        <main className="content" id="main">
          <AnimatePresence mode="wait">
            <motion.div
              key={loc.pathname}
              initial={{ opacity: 0, y: 14, filter: 'blur(4px)' }}
              animate={{ opacity: 1, y: 0, filter: 'blur(0px)' }}
              exit={{ opacity: 0, y: -8, filter: 'blur(4px)' }}
              transition={{ duration: 0.28, ease: [0.2, 0.8, 0.2, 1] }}
            >
              <Outlet />
            </motion.div>
          </AnimatePresence>
        </main>
      </div>

      <CommandPalette open={palette} onClose={() => setPalette(false)} items={items} />
    </div>
  );
}

/* ------------------------------------------------------------------ Command palette */

interface Cmd {
  id: string;
  label: string;
  hint?: string;
  icon: LucideIcon;
  group: string;
  run: () => void;
}

function CommandPalette({ open, onClose, items }: { open: boolean; onClose: () => void; items: NavItem[] }) {
  const nav = useNavigate();
  const { user } = useAuth();
  const [q, setQ] = useState('');
  const [sel, setSel] = useState(0);
  const [opps, setOpps] = useState<OpportunityResponse[]>([]);
  const inputRef = useRef<HTMLInputElement>(null);
  const listRef = useRef<HTMLUListElement>(null);

  useEffect(() => {
    if (!open) return;
    setQ('');
    setSel(0);
    setTimeout(() => inputRef.current?.focus(), 30);
    api.opportunities
      .search({ pageSize: 100 })
      .then((p) => setOpps(p.items))
      .catch(() => setOpps([]));
  }, [open]);

  const cmds = useMemo<Cmd[]>(() => {
    const go = (to: string) => () => {
      nav(to);
      onClose();
    };
    const base: Cmd[] = items.map((i) => ({ id: i.to, label: i.label, icon: i.icon, group: t('Trang'), run: go(i.to) }));
    const actions: Cmd[] = [];
    if (user?.role === 'InternshipCoordinator') {
      actions.push({ id: 'new-opp', label: t('Đăng vị trí thực tập mới'), icon: Briefcase, group: t('Thao tác'), run: go('/opportunities?new=1') });
      actions.push({ id: 'new-period', label: t('Tạo kỳ thực tập mới'), icon: CalendarRange, group: t('Thao tác'), run: go('/periods?new=1') });
      actions.push({ id: 'review', label: t('Xét duyệt hồ sơ đang chờ'), icon: FileText, group: t('Thao tác'), run: go('/applications?status=Submitted') });
    }
    if (user?.role === 'SystemAdministrator') {
      actions.push({ id: 'new-user', label: t('Tạo tài khoản mới'), icon: Users, group: t('Thao tác'), run: go('/users?new=1') });
    }
    const oppCmds: Cmd[] = opps.map((o) => ({
      id: o.id,
      label: o.title,
      hint: `${o.organization} · ${o.location}`,
      icon: fieldIcon(o.field),
      group: t('Vị trí thực tập'),
      run: go(`/opportunities/${o.id}`),
    }));
    const all = [...base, ...actions, ...oppCmds];
    const qt = q.trim().toLowerCase();
    if (!qt) return [...base, ...actions, ...oppCmds.slice(0, 5)];
    // Vietnamese-friendly: "dot thuc" matches "Đợt thực" (đ has no NFD decomposition).
    const norm = (s: string) => s.normalize('NFD').replace(/\p{Diacritic}/gu, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
    const nt = norm(qt);
    return all.filter((c) => norm(`${c.label} ${c.hint ?? ''}`).includes(nt)).slice(0, 30);
  }, [items, opps, q, user, nav, onClose]);

  useEffect(() => setSel(0), [q]);
  useEffect(() => {
    listRef.current?.querySelector(`[data-idx="${sel}"]`)?.scrollIntoView({ block: 'nearest' });
  }, [sel]);

  const onKey = (e: React.KeyboardEvent) => {
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      setSel((s) => Math.min(cmds.length - 1, s + 1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setSel((s) => Math.max(0, s - 1));
    } else if (e.key === 'Enter') {
      cmds[sel]?.run();
    } else if (e.key === 'Escape') {
      onClose();
    }
  };

  let lastGroup = '';
  return (
    <AnimatePresence>
      {open && (
        <motion.div
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          style={{ position: 'fixed', inset: 0, zIndex: 90, background: 'rgba(9, 9, 11, 0.36)', backdropFilter: 'blur(6px)', display: 'flex', justifyContent: 'center', paddingTop: '12vh' }}
          onMouseDown={(e) => e.target === e.currentTarget && onClose()}
        >
          <motion.div
            role="dialog"
            aria-modal="true"
            aria-label={t('Bảng lệnh')}
            initial={{ opacity: 0, y: -20, scale: 0.96 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: -10, scale: 0.98 }}
            transition={{ type: 'spring', stiffness: 420, damping: 34 }}
            className="glass"
            style={{ width: 'min(640px, calc(100vw - 32px))', height: 'fit-content', maxHeight: '70vh', display: 'flex', flexDirection: 'column', background: 'linear-gradient(180deg, rgba(255, 255, 255, .97), rgba(255, 255, 255, .97))', overflow: 'hidden' }}
          >
            <div className="row" style={{ padding: '6px 18px', borderBottom: '1px solid var(--border)' }}>
              <Command size={18} color="#52525B" aria-hidden />
              <input
                ref={inputRef}
                value={q}
                onChange={(e) => setQ(e.target.value)}
                onKeyDown={onKey}
                placeholder={t('Gõ để tìm trang, vị trí thực tập hoặc thao tác…')}
                aria-label={t('Tìm kiếm')}
                role="combobox"
                aria-expanded="true"
                aria-controls="cmd-list"
                aria-activedescendant={cmds[sel] ? `cmd-${cmds[sel].id}` : undefined}
                style={{ flex: 1, height: 52, background: 'transparent', border: 0, outline: 'none', fontSize: 16 }}
              />
              <span className="kbd">Esc</span>
            </div>
            <ul id="cmd-list" role="listbox" ref={listRef} style={{ listStyle: 'none', margin: 0, padding: 8, overflowY: 'auto' }}>
              {cmds.length === 0 && (
                <li className="dim" style={{ padding: 24, textAlign: 'center' }}>
                  {t('Không tìm thấy kết quả cho “{q}”.', { q })}
                </li>
              )}
              {cmds.map((c, i) => {
                const header = c.group !== lastGroup ? c.group : null;
                lastGroup = c.group;
                const Icon = c.icon;
                return (
                  <li key={c.id} role="presentation">
                    {header && (
                      <div className="tiny" style={{ padding: '10px 12px 6px' }}>
                        {header}
                      </div>
                    )}
                    <div
                      id={`cmd-${c.id}`}
                      role="option"
                      aria-selected={i === sel}
                      data-idx={i}
                      onMouseMove={() => setSel(i)}
                      onClick={c.run}
                      className="row"
                      style={{
                        padding: '10px 12px',
                        borderRadius: 12,
                        cursor: 'pointer',
                        background: i === sel ? 'rgba(24, 24, 27, .18)' : 'transparent',
                        boxShadow: i === sel ? 'inset 0 0 0 1px rgba(24, 24, 27, .45)' : undefined,
                      }}
                    >
                      <Icon size={18} color={i === sel ? '#71717A' : 'var(--text-muted)'} aria-hidden />
                      <div className="col grow" style={{ gap: 0 }}>
                        <span style={{ fontWeight: 600 }}>{c.label}</span>
                        {c.hint && <span className="small muted">{c.hint}</span>}
                      </div>
                      {i === sel && <CornerDownLeft size={15} color="var(--text-muted)" aria-hidden />}
                    </div>
                  </li>
                );
              })}
            </ul>
            <div className="row gap-16 small muted" style={{ padding: '10px 18px', borderTop: '1px solid var(--border)' }}>
              <span className="row gap-4">
                <span className="kbd">↑</span>
                <span className="kbd">↓</span> {t('di chuyển')}
              </span>
              <span className="row gap-4">
                <span className="kbd">Enter</span> {t('mở')}
              </span>
            </div>
          </motion.div>
        </motion.div>
      )}
    </AnimatePresence>
  );
}

export function Protected({ children }: { children: ReactNode }) {
  const { user } = useAuth();
  const nav = useNavigate();
  const loc = useLocation();
  useEffect(() => {
    if (!user) nav(`/login?next=${encodeURIComponent(loc.pathname + loc.search)}`, { replace: true });
  }, [user, nav, loc]);
  return user ? <>{children}</> : null;
}

export function RoleGate({ roles, children }: { roles: UserRole[]; children: ReactNode }) {
  const { user } = useAuth();
  if (!user || !roles.includes(user.role)) {
    return (
      <div className="glass pad-lg" style={{ maxWidth: 520, margin: '60px auto', textAlign: 'center' }}>
        <h1 className="h2">{t('Bạn không có quyền truy cập trang này')}</h1>
        <p className="dim mt-8">{t('Trang này dành cho vai trò khác. Hãy quay lại trang tổng quan.')}</p>
        <NavLink to="/" className="btn btn--primary mt-16">
          {t('Về tổng quan')}
        </NavLink>
      </div>
    );
  }
  return <>{children}</>;
}

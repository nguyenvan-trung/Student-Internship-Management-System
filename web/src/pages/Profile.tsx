import { useState } from 'react';
import { useNavigate } from 'react-router';
import { motion } from 'motion/react';
import { CalendarDays, Fingerprint, Globe, LogOut, Mail, RotateCcw, Server, ShieldCheck, Zap } from 'lucide-react';
import { resetDemoData } from '@/api/mock';
import { api } from '@/api/endpoints';
import { useAuth } from '@/lib/auth';
import { useAsync } from '@/lib/data';
import { roleMeta, gradientCss } from '@/lib/theme';
import { Avatar, Button, Card, InfoRow, Input, PageHeader, Pill, SectionTitle, Segmented, Skeleton } from '@/components/ui';
import { useOverlay } from '@/components/overlay';

export default function Profile() {
  const { user, mode, baseUrl, setConnection, logout } = useAuth();
  const { confirm, toast } = useOverlay();
  const nav = useNavigate();
  const me = useAsync(() => api.users.me(), []);
  const [url, setUrl] = useState(baseUrl);
  if (!user) return null;
  const rm = roleMeta[user.role];
  const u = me.data ?? user;

  const switchMode = async (m: typeof mode) => {
    if (m === mode) return;
    const r = await confirm({
      title: m === 'live' ? 'Chuyển sang máy chủ thật?' : 'Chuyển sang chế độ Demo?',
      text: 'Bạn sẽ được đăng xuất và cần đăng nhập lại với nguồn dữ liệu mới.',
      confirmLabel: 'Chuyển',
    });
    if (!r.ok) return;
    await logout();
    setConnection(m, url);
    nav('/login', { replace: true });
  };

  return (
    <>
      <PageHeader eyebrow="Tài khoản" title="Thông tin cá nhân" />
      <div className="grid grid-main">
        <Card className="pad-lg" style={{ overflow: 'hidden' }}>
          <div aria-hidden style={{ position: 'absolute', left: 0, right: 0, top: 0, height: 140, background: gradientCss(rm.gradient), opacity: 0.35, maskImage: 'linear-gradient(black, transparent)' }} />
          <div className="row wrap gap-24" style={{ position: 'relative', paddingTop: 30 }}>
            <motion.div initial={{ scale: 0.6, rotate: -10, opacity: 0 }} animate={{ scale: 1, rotate: 0, opacity: 1 }} transition={{ type: 'spring', stiffness: 220, damping: 16 }}>
              <Avatar name={u.fullName} size={104} gradient={rm.gradient} />
            </motion.div>
            <div className="col gap-8">
              <h2 className="h1">{u.fullName}</h2>
              <div className="row gap-8 wrap">
                <Pill color={rm.color} icon={rm.icon}>
                  {rm.label}
                </Pill>
                {u.isActive && <Pill color="#34D399">Đang hoạt động</Pill>}
              </div>
            </div>
          </div>
          <div className="divider mt-24" />
          <div className="grid grid-2 mt-8" style={{ gap: 0, columnGap: 24 }}>
            <InfoRow icon={Mail} label="Email">
              {u.email}
            </InfoRow>
            <InfoRow icon={ShieldCheck} label="Vai trò">
              {rm.label}
            </InfoRow>
            <InfoRow icon={Fingerprint} label="Mã người dùng">
              <span className="mono">{u.id}</span>
            </InfoRow>
            <InfoRow icon={CalendarDays} label="Phiên đăng nhập">
              {mode === 'demo' ? 'Demo · giữ trong tab này' : 'Máy chủ thật · tự gia hạn'}
            </InfoRow>
          </div>
          {me.loading && !me.data && <Skeleton h={10} w={120} style={{ marginTop: 12 }} />}
        </Card>

        <div className="col gap-20">
          <Card className="pad">
            <SectionTitle title="Nguồn dữ liệu" icon={Server} />
            <Segmented
              label="Nguồn dữ liệu"
              value={mode}
              onChange={switchMode}
              options={[
                { value: 'demo', label: 'Demo', icon: Zap },
                { value: 'live', label: 'Máy chủ thật', icon: Server },
              ]}
            />
            <Input
              className="mt-16"
              label="Địa chỉ API"
              icon={Globe}
              value={url}
              onChange={(e) => setUrl(e.target.value)}
              hint="Dùng khi chuyển sang máy chủ thật."
              disabled={mode === 'live'}
            />
            {mode === 'live' && <p className="small muted mt-8">Đang kết nối {baseUrl}</p>}
            {mode === 'demo' && (
              <Button
                className="mt-16"
                icon={RotateCcw}
                block
                onClick={async () => {
                  const r = await confirm({
                    title: 'Khôi phục dữ liệu demo?',
                    text: 'Mọi thay đổi bạn đã làm trong chế độ Demo sẽ mất và bạn sẽ được đăng xuất.',
                    confirmLabel: 'Khôi phục',
                    danger: true,
                  });
                  if (!r.ok) return;
                  resetDemoData();
                  await logout();
                  toast('success', 'Đã khôi phục dữ liệu demo');
                  nav('/login', { replace: true });
                }}
              >
                Khôi phục dữ liệu demo
              </Button>
            )}
          </Card>
          <Card className="pad">
            <SectionTitle title="Phiên làm việc" icon={LogOut} />
            <p className="small dim">Đăng xuất khỏi thiết bị này. Mã làm mới phiên sẽ bị thu hồi trên máy chủ.</p>
            <Button
              className="mt-16"
              variant="danger"
              icon={LogOut}
              block
              onClick={async () => {
                const r = await confirm({ title: 'Đăng xuất?', confirmLabel: 'Đăng xuất' });
                if (!r.ok) return;
                await logout();
                toast('info', 'Đã đăng xuất');
                nav('/login', { replace: true });
              }}
            >
              Đăng xuất
            </Button>
          </Card>
        </div>
      </div>
    </>
  );
}

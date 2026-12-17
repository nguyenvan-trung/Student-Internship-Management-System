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
import { t } from '@/lib/i18n';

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
      title: m === 'live' ? t('Chuyển sang máy chủ thật?') : t('Chuyển sang chế độ Demo?'),
      text: t('Bạn sẽ được đăng xuất và cần đăng nhập lại với nguồn dữ liệu mới.'),
      confirmLabel: t('Chuyển'),
    });
    if (!r.ok) return;
    await logout();
    setConnection(m, url);
    nav('/login', { replace: true });
  };

  return (
    <>
      <PageHeader eyebrow={t('Tài khoản')} title={t('Thông tin cá nhân')} />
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
                {u.isActive && <Pill color="#059669">{t('Đang hoạt động')}</Pill>}
              </div>
            </div>
          </div>
          <div className="divider mt-24" />
          <div className="grid grid-2 mt-8" style={{ gap: 0, columnGap: 24 }}>
            <InfoRow icon={Mail} label="Email">
              {u.email}
            </InfoRow>
            <InfoRow icon={ShieldCheck} label={t('Vai trò')}>
              {rm.label}
            </InfoRow>
            <InfoRow icon={Fingerprint} label={t('Mã người dùng')}>
              <span className="mono">{u.id}</span>
            </InfoRow>
            <InfoRow icon={CalendarDays} label={t('Phiên đăng nhập')}>
              {mode === 'demo' ? t('Demo · giữ trong tab này') : t('Máy chủ thật · tự gia hạn')}
            </InfoRow>
          </div>
          {me.loading && !me.data && <Skeleton h={10} w={120} style={{ marginTop: 12 }} />}
        </Card>

        <div className="col gap-20">
          <Card className="pad">
            <SectionTitle title={t('Nguồn dữ liệu')} icon={Server} />
            <Segmented
              label={t('Nguồn dữ liệu')}
              value={mode}
              onChange={switchMode}
              options={[
                { value: 'demo', label: t('Demo'), icon: Zap },
                { value: 'live', label: t('Máy chủ thật'), icon: Server },
              ]}
            />
            <Input
              className="mt-16"
              label={t('Địa chỉ API')}
              icon={Globe}
              value={url}
              onChange={(e) => setUrl(e.target.value)}
              hint={t('Dùng khi chuyển sang máy chủ thật.')}
              disabled={mode === 'live'}
            />
            {mode === 'live' && <p className="small muted mt-8">{t('Đang kết nối {url}', { url: baseUrl })}</p>}
            {mode === 'demo' && (
              <Button
                className="mt-16"
                icon={RotateCcw}
                block
                onClick={async () => {
                  const r = await confirm({
                    title: t('Khôi phục dữ liệu demo?'),
                    text: t('Mọi thay đổi bạn đã làm trong chế độ Demo sẽ mất và bạn sẽ được đăng xuất.'),
                    confirmLabel: t('Khôi phục'),
                    danger: true,
                  });
                  if (!r.ok) return;
                  resetDemoData();
                  await logout();
                  toast('success', t('Đã khôi phục dữ liệu demo'));
                  nav('/login', { replace: true });
                }}
              >
                {t('Khôi phục dữ liệu demo')}
              </Button>
            )}
          </Card>
          <Card className="pad">
            <SectionTitle title={t('Phiên làm việc')} icon={LogOut} />
            <p className="small dim">{t('Đăng xuất khỏi thiết bị này. Mã làm mới phiên sẽ bị thu hồi trên máy chủ.')}</p>
            <Button
              className="mt-16"
              variant="danger"
              icon={LogOut}
              block
              onClick={async () => {
                const r = await confirm({ title: t('Đăng xuất?'), confirmLabel: t('Đăng xuất') });
                if (!r.ok) return;
                await logout();
                toast('info', t('Đã đăng xuất'));
                nav('/login', { replace: true });
              }}
            >
              {t('Đăng xuất')}
            </Button>
          </Card>
        </div>
      </div>
    </>
  );
}

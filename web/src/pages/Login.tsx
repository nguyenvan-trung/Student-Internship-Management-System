import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { motion, useMotionValue, useSpring, useTransform } from 'motion/react';
import { ArrowRight, Eye, EyeOff, Globe, Lock, Mail, Server, ShieldCheck, Sparkles, Trophy, Zap, CheckCircle2, Rocket } from 'lucide-react';
import { demoAccounts } from '@/api/mock';
import { ApiError } from '@/api/types';
import { useAuth } from '@/lib/auth';
import { gradientCss, roleMeta } from '@/lib/theme';
import { Button, Input, Segmented, cx } from '@/components/ui';
import { Logo } from '@/components/Layout';
import { useOverlay } from '@/components/overlay';
import { LangSwitch, t } from '@/lib/i18n';

export default function Login() {
  const { user, login, mode, baseUrl, setConnection, expired } = useAuth();
  const { toast } = useOverlay();
  const nav = useNavigate();
  const [params] = useSearchParams();
  const next = params.get('next') || '/';
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [show, setShow] = useState(false);
  const [busy, setBusy] = useState<string | null>(null);
  const [errors, setErrors] = useState<{ email?: string; password?: string; form?: string }>({});
  const [url, setUrl] = useState(baseUrl);

  useEffect(() => {
    if (user) nav(next, { replace: true });
  }, [user, nav, next]);

  const doLogin = async (e: string, p: string, key: string) => {
    const errs: typeof errors = {};
    if (!e.trim()) errs.email = t('Nhập email trường cấp.');
    else if (!/^\S+@\S+\.\S+$/.test(e.trim())) errs.email = t('Email chưa đúng định dạng.');
    if (!p) errs.password = t('Nhập mật khẩu.');
    setErrors(errs);
    if (Object.keys(errs).length) return;
    setBusy(key);
    try {
      const u = await login(e, p);
      toast('success', t('Xin chào, {name}!', { name: u.fullName.replace(/\s*\(.*\)/, '') }), roleMeta[u.role].label);
    } catch (err) {
      const msg = err instanceof ApiError ? err.message : t('Đăng nhập không thành công.');
      setErrors({ form: msg, email: err instanceof ApiError ? err.fieldError('email') : undefined });
    } finally {
      setBusy(null);
    }
  };

  const submit = (ev: FormEvent) => {
    ev.preventDefault();
    doLogin(email, password, 'form');
  };

  return (
    <div className="login">
      <Hero />

      <section className="login__panel">
        <motion.div
          initial={{ opacity: 0, y: 20 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.5, ease: [0.2, 0.8, 0.2, 1] }}
          className="glass login__card"
        >
          <div className="col gap-8" style={{ marginBottom: 24 }}>
            <div className="row between" style={{ marginBottom: 12 }}>
              <div className="show-mobile">
                <Logo />
              </div>
              <div style={{ marginLeft: 'auto' }}>
                <LangSwitch />
              </div>
            </div>
            <h1 className="h1">{t('Đăng nhập')}</h1>
            <p className="dim">{t('Dùng tài khoản do nhà trường cấp để tiếp tục.')}</p>
          </div>

          {expired && (
            <div className="banner banner--warn" role="alert">
              {t('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.')}
            </div>
          )}

          <Segmented
            label={t('Nguồn dữ liệu')}
            value={mode}
            onChange={(m) => setConnection(m, url)}
            options={[
              { value: 'demo', label: t('Chế độ Demo'), icon: Zap },
              { value: 'live', label: t('Máy chủ thật'), icon: Server },
            ]}
          />

          {mode === 'live' ? (
            <motion.div initial={{ opacity: 0, height: 0 }} animate={{ opacity: 1, height: 'auto' }} style={{ overflow: 'hidden' }}>
              <Input
                className="mt-16"
                label={t('Địa chỉ API')}
                icon={Globe}
                value={url}
                onChange={(e) => setUrl(e.target.value)}
                onBlur={() => setConnection('live', url)}
                hint={t('Ví dụ: http://localhost:5033 — máy chủ cần cho phép CORS từ trang này.')}
              />
            </motion.div>
          ) : (
            <>
              <div className="tiny" style={{ margin: '20px 0 10px' }}>
                {t('Đăng nhập nhanh · tài khoản demo')}
              </div>
              <div className="grid grid-3" style={{ gap: 10 }}>
                {demoAccounts.map((a, i) => {
                  const rm = roleMeta[a.role];
                  const Icon = rm.icon;
                  return (
                    <motion.button
                      key={a.email}
                      type="button"
                      initial={{ opacity: 0, y: 10 }}
                      animate={{ opacity: 1, y: 0 }}
                      transition={{ delay: 0.15 + i * 0.07 }}
                      whileHover={{ y: -4 }}
                      whileTap={{ scale: 0.96 }}
                      className={cx('role-card', busy === a.email && 'role-card--busy')}
                      onClick={() => {
                        setEmail(a.email);
                        setPassword(a.password);
                        doLogin(a.email, a.password, a.email);
                      }}
                      disabled={!!busy}
                      aria-label={t('Đăng nhập với vai trò {role}', { role: roleMeta[a.role].short })}
                    >
                      <span className="role-card__icon" style={{ background: gradientCss(rm.gradient) }}>
                        {busy === a.email ? <span className="spinner" /> : <Icon size={20} />}
                      </span>
                      <strong>{roleMeta[a.role].short}</strong>
                      <span className="small muted">{a.email.split('@')[0]}</span>
                    </motion.button>
                  );
                })}
              </div>
              <div className="row gap-8 muted small" style={{ margin: '20px 0 4px' }}>
                <span className="grow divider" />
                {t('hoặc nhập thủ công')}
                <span className="grow divider" />
              </div>
            </>
          )}

          <form onSubmit={submit} className="col gap-16" style={{ marginTop: 16 }} noValidate>
            <Input
              label={t('Email trường cấp')}
              type="email"
              icon={Mail}
              autoComplete="username"
              placeholder="ten.sv@university.edu.vn"
              value={email}
              onChange={(e) => {
                setEmail(e.target.value);
                setErrors((x) => ({ ...x, email: undefined, form: undefined }));
              }}
              error={errors.email}
            />
            <div style={{ position: 'relative' }}>
              <Input
                label={t('Mật khẩu')}
                type={show ? 'text' : 'password'}
                icon={Lock}
                autoComplete="current-password"
                placeholder="••••••••"
                value={password}
                onChange={(e) => {
                  setPassword(e.target.value);
                  setErrors((x) => ({ ...x, password: undefined, form: undefined }));
                }}
                error={errors.password}
              />
              <button
                type="button"
                onClick={() => setShow((s) => !s)}
                aria-label={show ? t('Ẩn mật khẩu') : t('Hiện mật khẩu')}
                style={{ position: 'absolute', right: 12, top: 36, color: 'var(--text-muted)', padding: 4 }}
              >
                {show ? <EyeOff size={18} /> : <Eye size={18} />}
              </button>
            </div>
            {errors.form && (
              <motion.div initial={{ opacity: 0, y: -6 }} animate={{ opacity: 1, y: 0 }} className="banner banner--error" role="alert">
                {errors.form}
              </motion.div>
            )}
            <Button type="submit" variant="primary" size="lg" block loading={busy === 'form'} iconRight={ArrowRight}>
              {t('Đăng nhập')}
            </Button>
          </form>

          <p className="small muted" style={{ marginTop: 18, textAlign: 'center' }}>
            {mode === 'demo'
              ? t('Chế độ Demo chạy dữ liệu mẫu ngay trên trình duyệt. Dữ liệu được giữ trong tab này và đặt lại khi đóng tab.')
              : t('Quên mật khẩu? Liên hệ phòng Đào tạo để được cấp lại.')}
          </p>
        </motion.div>
      </section>
    </div>
  );
}

/* ---------------------------------------------------------------- Hero with parallax cards */

function Hero() {
  const mx = useMotionValue(0);
  const my = useMotionValue(0);
  const sx = useSpring(mx, { stiffness: 80, damping: 18 });
  const sy = useSpring(my, { stiffness: 80, damping: 18 });
  const rotX = useTransform(sy, [-0.5, 0.5], [8, -8]);
  const rotY = useTransform(sx, [-0.5, 0.5], [-10, 10]);
  const layer = (depth: number) => ({
    x: useTransform(sx, [-0.5, 0.5], [-depth, depth]),
    y: useTransform(sy, [-0.5, 0.5], [-depth, depth]),
  });
  const l1 = layer(18);
  const l2 = layer(34);
  const l3 = layer(50);

  return (
    <section
      className="login__hero"
      onPointerMove={(e) => {
        const r = e.currentTarget.getBoundingClientRect();
        mx.set((e.clientX - r.left) / r.width - 0.5);
        my.set((e.clientY - r.top) / r.height - 0.5);
      }}
      onPointerLeave={() => {
        mx.set(0);
        my.set(0);
      }}
    >
      <Logo size={42} />
      <div className="col gap-16" style={{ maxWidth: 560, marginTop: 'auto' }}>
        <motion.div initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} className="row gap-8 tag" style={{ width: 'fit-content' }}>
          <Sparkles size={14} color="#B45309" /> {t('Học kỳ thực tập 2026 đã mở')}
        </motion.div>
        <motion.h2
          initial={{ opacity: 0, y: 20 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ delay: 0.1, duration: 0.6 }}
          style={{ fontSize: 'clamp(36px, 4vw, 58px)', fontWeight: 800, lineHeight: 1.05, letterSpacing: '-0.04em' }}
        >
          {t('Mọi bước thực tập,')}
          <br />
          <span className="grad-text">{t('trên một màn hình.')}</span>
        </motion.h2>
        <motion.p initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ delay: 0.3 }} className="dim" style={{ fontSize: 16 }}>
          {t('Tìm vị trí, nộp hồ sơ, ghi nhật ký và nhận kết quả đánh giá — sinh viên, cán bộ điều phối và quản trị viên cùng làm việc trên InternHub.')}
        </motion.p>
      </div>

      <motion.div className="hero-stage" style={{ rotateX: rotX, rotateY: rotY }} aria-hidden>
        <motion.div className="hero-card glass" style={{ ...l1, left: '4%', top: '8%', width: 300 }} initial={{ opacity: 0, y: 30 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.3 }}>
          <div className="row">
            <span className="mark" style={{ width: 40, height: 40, background: gradientCss(['#18181B', '#0891B2']) }}>
              <Rocket size={20} />
            </span>
            <div className="col" style={{ gap: 0 }}>
              <strong>Frontend Engineer Intern</strong>
              <span className="small muted">{t('NovaTech · Hà Nội')}</span>
            </div>
          </div>
          <div className="row gap-8 mt-16">
            <span className="badge" style={{ color: '#059669', borderColor: 'rgba(5, 150, 105, .3)', background: 'rgba(5, 150, 105, .1)' }}>
              <CheckCircle2 size={13} /> {t('Được nhận')}
            </span>
            <span className="small muted">{t('2 phút trước')}</span>
          </div>
        </motion.div>

        <motion.div className="hero-card glass" style={{ ...l3, right: '2%', top: '30%', width: 230 }} initial={{ opacity: 0, y: 30 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.45 }}>
          <span className="small dim">{t('Điểm tổng kết')}</span>
          <div className="row between">
            <span style={{ fontSize: 40, fontWeight: 800 }} className="grad-text">
              8.75
            </span>
            <Trophy size={30} color="#B45309" />
          </div>
          <div className="bar">
            <motion.div className="bar__fill" initial={{ width: 0 }} animate={{ width: '87.5%' }} transition={{ delay: 0.9, duration: 1.2 }} />
          </div>
        </motion.div>

        <motion.div className="hero-card glass" style={{ ...l2, left: '18%', bottom: '4%', width: 270 }} initial={{ opacity: 0, y: 30 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.6 }}>
          <div className="row between">
            <span className="small dim">{t('Nhật ký tuần này')}</span>
            <ShieldCheck size={16} color="#059669" />
          </div>
          <div className="row" style={{ alignItems: 'flex-end', gap: 8, height: 70, marginTop: 10 }}>
            {[40, 65, 50, 85, 70, 95, 60].map((h, i) => (
              <motion.span
                key={i}
                initial={{ height: 0 }}
                animate={{ height: `${h}%` }}
                transition={{ delay: 0.9 + i * 0.06, type: 'spring', stiffness: 180, damping: 16 }}
                style={{ flex: 1, borderRadius: 6, background: i === 5 ? 'var(--grad)' : 'rgba(9, 9, 11, 0.096)' }}
              />
            ))}
          </div>
        </motion.div>
      </motion.div>

      <div className="row gap-24 small dim" style={{ marginTop: 'auto' }}>
        <span className="row gap-8">
          <CheckCircle2 size={16} color="#059669" /> {t('Bảo mật JWT')}
        </span>
        <span className="row gap-8">
          <CheckCircle2 size={16} color="#059669" /> {t('Theo dõi theo thời gian thực')}
        </span>
        <span className="row gap-8 hide-mobile">
          <CheckCircle2 size={16} color="#059669" /> {t('Nhật ký kiểm toán')}
        </span>
      </div>
    </section>
  );
}

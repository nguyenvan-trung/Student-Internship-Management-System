import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { apiSession, type ApiMode } from '@/api/client';
import { api } from '@/api/endpoints';
import type { AuthUser } from '@/api/types';

const KEY = 'internhub.web.session.v1';
/** Demo sessions live only as long as the tab, like the demo database (see api/mock.ts). */
const DEMO_KEY = 'internhub.web.demo-session.v1';
const defaultBaseUrl = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? 'http://localhost:5033';

interface Persisted {
  mode: ApiMode;
  baseUrl: string;
  accessToken: string | null;
  refreshToken: string | null;
  user: AuthUser | null;
}

interface AuthCtx {
  user: AuthUser | null;
  mode: ApiMode;
  baseUrl: string;
  /** True when the session ended because the server rejected the refresh token. */
  expired: boolean;
  setConnection: (mode: ApiMode, baseUrl: string) => void;
  login: (email: string, password: string) => Promise<AuthUser>;
  logout: () => Promise<void>;
}

const Ctx = createContext<AuthCtx | null>(null);

function load(): Persisted {
  const base: Persisted = { mode: 'demo', baseUrl: defaultBaseUrl, accessToken: null, refreshToken: null, user: null };
  try {
    const raw = localStorage.getItem(KEY);
    const saved: Persisted = raw ? { ...base, ...(JSON.parse(raw) as Partial<Persisted>) } : base;
    if (saved.mode === 'demo') {
      const demo = sessionStorage.getItem(DEMO_KEY);
      if (demo) return { ...saved, ...(JSON.parse(demo) as Pick<Persisted, 'accessToken' | 'refreshToken' | 'user'>) };
    }
    return saved;
  } catch {
    return base;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<Persisted>(() => {
    const s = load();
    apiSession.configure({ mode: s.mode, baseUrl: s.baseUrl, accessToken: s.accessToken, refreshToken: s.refreshToken });
    return s;
  });
  const [expired, setExpired] = useState(false);
  const ref = useRef(state);
  ref.current = state;

  const persist = useCallback((next: Persisted) => {
    ref.current = next;
    setState(next);
    apiSession.configure({ mode: next.mode, baseUrl: next.baseUrl, accessToken: next.accessToken, refreshToken: next.refreshToken });
    if (next.mode === 'demo') {
      localStorage.setItem(KEY, JSON.stringify({ ...next, accessToken: null, refreshToken: null, user: null }));
      sessionStorage.setItem(DEMO_KEY, JSON.stringify({ accessToken: next.accessToken, refreshToken: next.refreshToken, user: next.user }));
    } else {
      localStorage.setItem(KEY, JSON.stringify(next));
      sessionStorage.removeItem(DEMO_KEY);
    }
  }, []);

  useEffect(() => {
    apiSession.onRefreshed((t) => persist({ ...ref.current, accessToken: t.accessToken, refreshToken: t.refreshToken, user: t.user }));
    apiSession.onExpired(() => {
      setExpired(true);
      persist({ ...ref.current, accessToken: null, refreshToken: null, user: null });
    });
  }, [persist]);

  const value = useMemo<AuthCtx>(
    () => ({
      user: state.user,
      mode: state.mode,
      baseUrl: state.baseUrl,
      expired,
      setConnection: (mode, baseUrl) => persist({ ...ref.current, mode, baseUrl: baseUrl.trim() || defaultBaseUrl }),
      login: async (email, password) => {
        const t = await api.auth.login(email.trim(), password);
        setExpired(false);
        persist({ ...ref.current, accessToken: t.accessToken, refreshToken: t.refreshToken, user: t.user });
        return t.user;
      },
      logout: async () => {
        const rt = ref.current.refreshToken;
        if (rt) await api.auth.logout(rt).catch(() => undefined);
        persist({ ...ref.current, accessToken: null, refreshToken: null, user: null });
      },
    }),
    [state, expired, persist],
  );

  return <Ctx.Provider value={value}>{children}</Ctx.Provider>;
}

export function useAuth() {
  const c = useContext(Ctx);
  if (!c) throw new Error('useAuth must be used inside AuthProvider');
  return c;
}

export const isStudent = (u: AuthUser | null) => u?.role === 'Student';
export const isCoordinator = (u: AuthUser | null) => u?.role === 'InternshipCoordinator';
export const isAdmin = (u: AuthUser | null) => u?.role === 'SystemAdministrator';

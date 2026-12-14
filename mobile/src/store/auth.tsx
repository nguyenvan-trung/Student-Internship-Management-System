import React, { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { Platform } from 'react-native';
import { apiSession, ApiMode } from '@/api/client';
import { api } from '@/api/endpoints';
import type { AuthTokenResponse, AuthUser } from '@/api/types';
import { storage } from '@/lib/platform';

const KEY = 'internhub.session.v1';

const defaultBaseUrl = Platform.OS === 'android' ? 'http://10.0.2.2:5033' : 'http://localhost:5033';

interface Persisted {
  mode: ApiMode;
  baseUrl: string;
  accessToken: string | null;
  refreshToken: string | null;
  user: AuthUser | null;
}

interface AuthCtx {
  ready: boolean;
  user: AuthUser | null;
  mode: ApiMode;
  baseUrl: string;
  setConnection: (mode: ApiMode, baseUrl: string) => void;
  login: (email: string, password: string) => Promise<AuthUser>;
  logout: () => Promise<void>;
}

const Ctx = createContext<AuthCtx | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [ready, setReady] = useState(false);
  const [state, setState] = useState<Persisted>({
    mode: 'demo',
    baseUrl: defaultBaseUrl,
    accessToken: null,
    refreshToken: null,
    user: null,
  });

  const ref = useRef(state);
  const persist = useCallback((next: Persisted) => {
    ref.current = next;
    setState(next);
    apiSession.configure({
      mode: next.mode,
      baseUrl: next.baseUrl,
      accessToken: next.accessToken,
      refreshToken: next.refreshToken,
    });
    // Demo sessions live in memory only: the mock DB resets on reload anyway.
    storage.set(KEY, JSON.stringify(next.mode === 'demo' ? { ...next, accessToken: null, refreshToken: null, user: null } : next));
  }, []);

  useEffect(() => {
    (async () => {
      const raw = await storage.get(KEY);
      if (raw) {
        try {
          const saved = JSON.parse(raw) as Persisted;
          persist(saved);
        } catch {
          /* corrupted */
        }
      } else {
        persist(ref.current);
      }
      setReady(true);
    })();
  }, [persist]);

  useEffect(() => {
    apiSession.onRefreshed((t: AuthTokenResponse) =>
      persist({ ...ref.current, accessToken: t.accessToken, refreshToken: t.refreshToken, user: t.user }),
    );
    apiSession.onExpired(() => persist({ ...ref.current, accessToken: null, refreshToken: null, user: null }));
  }, [persist]);

  const value = useMemo<AuthCtx>(
    () => ({
      ready,
      user: state.user,
      mode: state.mode,
      baseUrl: state.baseUrl,
      setConnection: (mode, baseUrl) => persist({ ...ref.current, mode, baseUrl: baseUrl.trim() }),
      login: async (email, password) => {
        const t = await api.auth.login(email.trim(), password);
        persist({ ...ref.current, accessToken: t.accessToken, refreshToken: t.refreshToken, user: t.user });
        return t.user;
      },
      logout: async () => {
        const rt = ref.current.refreshToken;
        if (rt) api.auth.logout(rt).catch(() => {});
        persist({ ...ref.current, accessToken: null, refreshToken: null, user: null });
      },
    }),
    [ready, state, persist],
  );

  return <Ctx.Provider value={value}>{children}</Ctx.Provider>;
}

export function useAuth() {
  const c = useContext(Ctx);
  if (!c) throw new Error('useAuth outside AuthProvider');
  return c;
}

export const isStudent = (u: AuthUser | null) => u?.role === 'Student';
export const isCoordinator = (u: AuthUser | null) => u?.role === 'InternshipCoordinator';
export const isAdmin = (u: AuthUser | null) => u?.role === 'SystemAdministrator';

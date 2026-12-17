import { ApiError, ApiErrorBody, AuthTokenResponse } from './types';
import { mockRequest } from './mock';
import { t } from '@/lib/i18n';

export type ApiMode = 'live' | 'demo';

type Query = Record<string, string | number | boolean | null | undefined>;

interface Session {
  mode: ApiMode;
  baseUrl: string;
  accessToken: string | null;
  refreshToken: string | null;
}

const session: Session = {
  mode: 'demo',
  baseUrl: 'http://localhost:5033',
  accessToken: null,
  refreshToken: null,
};

let onTokensRefreshed: ((t: AuthTokenResponse) => void) | null = null;
let onSessionExpired: (() => void) | null = null;

export const apiSession = {
  get: () => ({ ...session }),
  configure(patch: Partial<Session>) {
    Object.assign(session, patch);
  },
  onRefreshed(cb: typeof onTokensRefreshed) {
    onTokensRefreshed = cb;
  },
  onExpired(cb: typeof onSessionExpired) {
    onSessionExpired = cb;
  },
};

function buildQuery(q?: Query) {
  if (!q) return '';
  const parts = Object.entries(q)
    .filter(([, v]) => v !== undefined && v !== null && v !== '')
    .map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(String(v))}`);
  return parts.length ? `?${parts.join('&')}` : '';
}

async function rawFetch<T>(method: string, path: string, body?: unknown, query?: Query, auth = true): Promise<T> {
  const url = `${session.baseUrl.replace(/\/+$/, '')}/api/v1${path}${buildQuery(query)}`;
  const headers: Record<string, string> = { Accept: 'application/json' };
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  if (auth && session.accessToken) headers.Authorization = `Bearer ${session.accessToken}`;

  let res: Response;
  try {
    res = await fetch(url, { method, headers, body: body !== undefined ? JSON.stringify(body) : undefined });
  } catch {
    throw new ApiError(0, {
      code: 'network_error',
      message: t('Không kết nối được máy chủ. Kiểm tra địa chỉ API hoặc mạng rồi thử lại.'),
    });
  }
  if (res.status === 204) return undefined as T;
  const text = await res.text();
  const data = text ? safeJson(text) : undefined;
  if (!res.ok) {
    const b = (data ?? {}) as Partial<ApiErrorBody>;
    throw new ApiError(res.status, {
      code: b.code ?? `http_${res.status}`,
      message: b.message ?? defaultMessage(res.status),
      traceId: b.traceId,
      errors: b.errors,
    });
  }
  return data as T;
}

function safeJson(t: string) {
  try {
    return JSON.parse(t);
  } catch {
    return undefined;
  }
}

function defaultMessage(status: number) {
  switch (status) {
    case 401:
      return t('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.');
    case 403:
      return t('Bạn không có quyền thực hiện thao tác này.');
    case 404:
      return t('Không tìm thấy dữ liệu.');
    case 409:
      return t('Trạng thái đã thay đổi. Hãy tải lại rồi thử lại.');
    default:
      return t('Đã có lỗi xảy ra. Vui lòng thử lại.');
  }
}

let refreshing: Promise<boolean> | null = null;

async function tryRefresh(): Promise<boolean> {
  if (!session.refreshToken) return false;
  refreshing ??= (async () => {
    try {
      const t = await rawFetch<AuthTokenResponse>('POST', '/auth/refresh', { refreshToken: session.refreshToken }, undefined, false);
      session.accessToken = t.accessToken;
      session.refreshToken = t.refreshToken;
      onTokensRefreshed?.(t);
      return true;
    } catch {
      return false;
    } finally {
      setTimeout(() => (refreshing = null), 0);
    }
  })();
  return refreshing;
}

export async function request<T>(method: string, path: string, opts: { body?: unknown; query?: Query; auth?: boolean } = {}): Promise<T> {
  if (session.mode === 'demo') {
    return mockRequest<T>(method, path, opts.body, opts.query ?? {}, session.accessToken);
  }
  try {
    return await rawFetch<T>(method, path, opts.body, opts.query, opts.auth ?? true);
  } catch (e) {
    if (e instanceof ApiError && e.status === 401 && (opts.auth ?? true) && path !== '/auth/refresh') {
      if (await tryRefresh()) return rawFetch<T>(method, path, opts.body, opts.query, true);
      onSessionExpired?.();
    }
    throw e;
  }
}

export async function downloadBlob(path: string, query?: Query): Promise<{ blob: Blob; filename: string }> {
  if (session.mode === 'demo') {
    throw new ApiError(400, {
      code: 'demo_not_supported',
      message: t('Tính năng tải tệp / XML yêu cầu chuyển sang chế độ Máy chủ thật.'),
    });
  }
  const url = `${session.baseUrl.replace(/\/+$/, '')}/api/v1${path}${buildQuery(query)}`;
  const headers: Record<string, string> = {};
  if (session.accessToken) headers.Authorization = `Bearer ${session.accessToken}`;

  const res = await fetch(url, { method: 'GET', headers });
  if (!res.ok) {
    const text = await res.text();
    const data = text ? safeJson(text) : undefined;
    const b = (data ?? {}) as Partial<ApiErrorBody>;
    throw new ApiError(res.status, {
      code: b.code ?? `http_${res.status}`,
      message: b.message ?? defaultMessage(res.status),
    });
  }
  const disp = res.headers.get('content-disposition') ?? '';
  const match = /filename="?([^";]+)"?/i.exec(disp);
  return { blob: await res.blob(), filename: match?.[1] ?? 'download' };
}

export async function uploadFormFile<T>(path: string, file: File): Promise<T> {
  if (session.mode === 'demo') {
    throw new ApiError(400, {
      code: 'demo_not_supported',
      message: t('Tính năng nhập XML yêu cầu chuyển sang chế độ Máy chủ thật.'),
    });
  }
  const url = `${session.baseUrl.replace(/\/+$/, '')}/api/v1${path}`;
  const form = new FormData();
  form.append('file', file);
  const headers: Record<string, string> = {};
  if (session.accessToken) headers.Authorization = `Bearer ${session.accessToken}`;

  const res = await fetch(url, { method: 'POST', headers, body: form });
  const text = await res.text();
  const data = text ? safeJson(text) : undefined;
  if (!res.ok) {
    const b = (data ?? {}) as Partial<ApiErrorBody>;
    throw new ApiError(res.status, {
      code: b.code ?? `http_${res.status}`,
      message: b.message ?? defaultMessage(res.status),
      errors: b.errors,
    });
  }
  return data as T;
}

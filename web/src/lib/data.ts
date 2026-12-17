import { useCallback, useEffect, useRef, useState } from 'react';
import { api } from '@/api/endpoints';
import type { OpportunityResponse, PeriodResponse } from '@/api/types';
import { t } from '@/lib/i18n';

/** Resolve opportunity ids to full records (lists only carry ids). */
export async function loadOpportunityMap(ids: string[] = []): Promise<Record<string, OpportunityResponse>> {
  const map: Record<string, OpportunityResponse> = {};
  const page = await api.opportunities.search({ pageSize: 100 }).catch(() => null);
  page?.items.forEach((o) => (map[o.id] = o));
  const missing = [...new Set(ids)].filter((id) => !map[id]);
  await Promise.all(
    missing.map((id) =>
      api.opportunities
        .get(id)
        .then((o) => (map[o.id] = o))
        .catch(() => undefined),
    ),
  );
  return map;
}

export async function loadPeriodMap(): Promise<Record<string, PeriodResponse>> {
  const list = await api.periods.list().catch(() => [] as PeriodResponse[]);
  return Object.fromEntries(list.map((p) => [p.id, p]));
}

export function periodProgress(p?: PeriodResponse) {
  if (!p) return 0;
  const s = new Date(p.startDateUtc).getTime();
  const e = new Date(p.endDateUtc).getTime();
  return Math.max(0, Math.min(1, (Date.now() - s) / (e - s)));
}

export interface AsyncState<T> {
  data: T | undefined;
  error: unknown;
  loading: boolean;
  /** Re-run the loader; keeps the current data while loading. */
  reload: () => Promise<void>;
  setData: (fn: (prev: T | undefined) => T | undefined) => void;
}

/** Small data hook: loading / error / reload, ignores stale responses. */
export function useAsync<T>(fn: () => Promise<T>, deps: unknown[] = []): AsyncState<T> {
  const [data, setDataState] = useState<T>();
  const [error, setError] = useState<unknown>();
  const [loading, setLoading] = useState(true);
  const seq = useRef(0);
  const fnRef = useRef(fn);
  fnRef.current = fn;

  const run = useCallback(async () => {
    const id = ++seq.current;
    setLoading(true);
    setError(undefined);
    try {
      const d = await fnRef.current();
      if (id === seq.current) setDataState(d);
    } catch (e) {
      if (id === seq.current) setError(e);
    } finally {
      if (id === seq.current) setLoading(false);
    }
  }, []);

  useEffect(() => {
    run();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, deps);

  const setData = useCallback((f: (prev: T | undefined) => T | undefined) => setDataState(f), []);
  return { data, error, loading, reload: run, setData };
}

export function errorMessage(e: unknown) {
  if (e instanceof Error) return e.message;
  return t('Đã có lỗi xảy ra. Vui lòng thử lại.');
}

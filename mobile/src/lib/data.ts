import { api } from '@/api/endpoints';
import type { OpportunityResponse, PeriodResponse } from '@/api/types';

/** Resolve opportunity ids to full records (lists only carry ids). */
export async function loadOpportunityMap(ids: string[]): Promise<Record<string, OpportunityResponse>> {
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

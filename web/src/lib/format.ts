import { t } from '@/lib/i18n';

const pad = (n: number) => String(n).padStart(2, '0');

export function fmtDate(iso?: string | null) {
  if (!iso) return '—';
  const d = new Date(iso.length === 10 ? `${iso}T00:00:00` : iso);
  return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()}`;
}

export function fmtDateTime(iso?: string | null) {
  if (!iso) return '—';
  const d = new Date(iso);
  return `${pad(d.getHours())}:${pad(d.getMinutes())} · ${fmtDate(iso)}`;
}

const weekdays = () => [t('CN'), t('T2'), t('T3'), t('T4'), t('T5'), t('T6'), t('T7')];
export function weekday(iso: string) {
  return weekdays()[new Date(iso.length === 10 ? `${iso}T00:00:00` : iso).getDay()];
}

/** "{n} days" → "1 day" when n is 1 (English plural only; Vietnamese has none). */
function unit(key: string, n: number) {
  const s = t(key, { n });
  return n === 1 ? s.replace(/^1 (\w+)s$/, '1 $1') : s;
}

export function relative(iso?: string | null) {
  if (!iso) return '';
  const diff = new Date(iso).getTime() - Date.now();
  const abs = Math.abs(diff);
  const m = Math.round(abs / 60000);
  const h = Math.round(abs / 3600000);
  const d = Math.round(abs / 86400000);
  const v =
    m < 60
      ? unit('{n} phút', m)
      : h < 24
        ? unit('{n} giờ', h)
        : d < 30
          ? unit('{n} ngày', d)
          : unit('{n} tháng', Math.round(d / 30));
  if (m < 1) return t('vừa xong');
  return diff > 0 ? t('còn {v}', { v }) : t('{v} trước', { v });
}

export function countdown(iso: string) {
  const ms = Math.max(0, new Date(iso).getTime() - Date.now());
  return {
    days: Math.floor(ms / 86400000),
    hours: Math.floor((ms / 3600000) % 24),
    minutes: Math.floor((ms / 60000) % 60),
    seconds: Math.floor((ms / 1000) % 60),
    done: ms === 0,
  };
}

export function todayDateOnly() {
  const d = new Date();
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

export function shiftDateOnly(dateOnly: string, delta: number) {
  const d = new Date(`${dateOnly}T00:00:00`);
  d.setDate(d.getDate() + delta);
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

export function greeting() {
  const h = new Date().getHours();
  if (h < 11) return t('Chào buổi sáng');
  if (h < 14) return t('Chào buổi trưa');
  if (h < 18) return t('Chào buổi chiều');
  return t('Chào buổi tối');
}

export function initials(name: string) {
  const parts = name.replace(/\(.*\)/, '').trim().split(/\s+/);
  return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase();
}

export function firstName(name: string) {
  const parts = name.replace(/\(.*\)/, '').trim().split(/\s+/);
  return parts[parts.length - 1] ?? name;
}

export const shortId = (id: string) => id.slice(0, 6).toUpperCase();

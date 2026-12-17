import { useSyncExternalStore } from 'react';
import { en } from '@/i18n/en';

export type Lang = 'vi' | 'en';
const KEY = 'internhub.lang';

let current: Lang = (typeof localStorage !== 'undefined' && (localStorage.getItem(KEY) as Lang)) || 'vi';
if (current !== 'vi' && current !== 'en') current = 'vi';
if (typeof document !== 'undefined') document.documentElement.lang = current;
const listeners = new Set<() => void>();

export function getLang(): Lang {
  return current;
}

export function setLang(l: Lang) {
  if (l === current) return;
  current = l;
  localStorage.setItem(KEY, l);
  document.documentElement.lang = l;
  listeners.forEach((fn) => fn());
}

export function useLang(): Lang {
  return useSyncExternalStore(
    (cb) => {
      listeners.add(cb);
      return () => listeners.delete(cb);
    },
    () => current,
  );
}

type Vars = Record<string, string | number | null | undefined>;

/**
 * Translate a Vietnamese UI string. The Vietnamese text is the key; the English
 * version lives in src/i18n/en/*.ts. Placeholders use {name}: t('Còn {n} ngày', { n: 3 }).
 * Missing keys fall back to Vietnamese.
 */
export function t(vi: string, vars?: Vars): string {
  let s = current === 'en' ? (en[vi] ?? vi) : vi;
  if (vars) s = s.replace(/\{(\w+)\}/g, (m, k) => (k in vars ? String(vars[k] ?? '') : m));
  return s;
}

/** Locale tag for Intl / toLocaleString. */
export const locale = () => (current === 'en' ? 'en-US' : 'vi-VN');

/** Segmented VI / EN switch. */
export function LangSwitch({ compact }: { compact?: boolean }) {
  const lang = useLang();
  return (
    <div className="lang-switch" role="radiogroup" aria-label={t('Ngôn ngữ')} data-compact={compact ? '' : undefined}>
      {(['vi', 'en'] as const).map((l) => (
        <button
          key={l}
          type="button"
          role="radio"
          aria-checked={lang === l}
          className={lang === l ? 'lang-switch__opt lang-switch__opt--on' : 'lang-switch__opt'}
          onClick={() => setLang(l)}
          title={l === 'vi' ? 'Tiếng Việt' : 'English'}
        >
          {l.toUpperCase()}
        </button>
      ))}
    </div>
  );
}

import { core } from './core';
import { shell } from './shell';
import { pagesA } from './pagesA';
import { pagesB } from './pagesB';
import { pagesC } from './pagesC';

/** Vietnamese source string → English. Later groups win on duplicate keys. */
export const en: Record<string, string> = { ...core, ...shell, ...pagesA, ...pagesB, ...pagesC };

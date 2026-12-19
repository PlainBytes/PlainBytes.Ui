// Reads components/parity.json, which says for every component whether the web and Avalonia have to match.
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

export const STATUSES = ['matched', 'pending', 'web only', 'avalonia only', 'skipped'] as const;
export type Status = (typeof STATUSES)[number];

/** A variant or state that one or both sides have, but don't show in the preview or a sample. */
export type NotShown = { web?: string; avalonia?: string; reason: string };

/** One difference that is allowed, with the values it has. Without an item, a theme or a state it is allowed in all of them. */
export type Accepted = { property: string; web: string; avalonia: string; item?: string; theme?: string; state?: string; reason: string };

export type Entry = {
  status: Status;
  /** Why the entry isn't matched. */
  reason?: string;
  /** The issue that will match a pending component. */
  issue?: number;
  /** The files in the package's Components/ folder, without .axaml, when they aren't named after the component. */
  theme?: string | string[];
  /** A CSS selector for the parts of the preview to compare, in the order of the sample's named controls. */
  items?: string;
  notShown?: NotShown[];
  accepted?: Accepted[];
};

export type ParityList = Record<string, Entry>;

const FIELDS: Record<string, (value: unknown) => boolean> = {
  status: (v) => STATUSES.includes(v as Status),
  reason: filled,
  issue: (v) => Number.isInteger(v),
  theme: (v) => filled(v) || (Array.isArray(v) && v.length > 0 && v.every(filled)),
  items: filled,
  notShown: (v) => Array.isArray(v) && v.every((x) => (filled(x.web) || filled(x.avalonia)) && only(x, ['web', 'avalonia', 'reason'])),
  accepted: (v) => Array.isArray(v) && v.every((x) => ['property', 'web', 'avalonia'].every((k) => filled(x[k])) && only(x, ['item', 'property', 'web', 'avalonia', 'theme', 'state', 'reason'])),
};

function filled(value: unknown): value is string {
  return typeof value === 'string' && value.trim() !== '';
}

const only = (value: object, keys: string[]) => Object.entries(value).every(([k, v]) => keys.includes(k) && filled(v));

export function readList(root: string): ParityList {
  const file = join(root, 'components/parity.json');
  return existsSync(file) ? JSON.parse(readFileSync(file, 'utf8')) : {};
}

export function themesOf(name: string, entry: Entry): string[] {
  return entry.theme === undefined ? [name] : [entry.theme].flat();
}

/** What is wrong with the entries themselves, whatever the folders hold. */
export function checkEntries(list: ParityList): string[] {
  return Object.entries(list).flatMap(([name, entry]) => {
    const problems: string[] = [];
    for (const [field, value] of Object.entries(entry)) {
      if (!FIELDS[field]?.(value)) problems.push(`${name}: the list entry has a wrong ${field}`);
    }
    if (!entry.status) problems.push(`${name}: the list entry has no status`);
    if (entry.status !== 'matched' && !filled(entry.reason)) problems.push(`${name}: a ${entry.status} entry needs a reason`);
    if (entry.status === 'pending' && !entry.issue) problems.push(`${name}: a pending entry needs an issue number`);
    if (entry.status === 'matched' && !entry.items) problems.push(`${name}: a matched entry needs items, the selector of the parts to compare`);
    for (const x of [...(entry.notShown ?? []), ...(entry.accepted ?? [])]) {
      if (!filled(x.reason)) problems.push(`${name}: an exception needs a reason`);
    }
    return problems;
  });
}

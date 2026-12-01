// Every component with a preview, its card marker and its group, read from the repo's components/ folder.
import { parseCard, type Card } from './cards.ts';

const previews = import.meta.glob('../../../components/*/preview.html', { query: '?raw', import: 'default', eager: true }) as Record<string, string>;

export type Entry = Card & { name: string; group: string; html: string };

export const EXAMPLES = 'Examples';
const GROUP_ORDER = ['Navigation', 'Actions', 'Showcase', 'Release data', 'App layout', 'App actions', 'App forms', 'App feedback', 'App content', EXAMPLES];

export const entries: Entry[] = Object.entries(previews)
  .map(([path, html]) => {
    const name = path.split('/').at(-2)!;
    const card = parseCard(html);
    return { ...card, name, group: card.group ?? EXAMPLES, html };
  })
  .sort((a, b) => a.name.localeCompare(b.name));

/** Groups in a fixed order (unknown groups last), components alphabetical inside each. */
export function groups(): [string, Entry[]][] {
  const names = [...new Set(entries.map((e) => e.group))];
  const rank = (g: string) => (GROUP_ORDER.includes(g) ? GROUP_ORDER.indexOf(g) : GROUP_ORDER.length);
  return names.sort((a, b) => rank(a) - rank(b) || a.localeCompare(b)).map((g) => [g, entries.filter((e) => e.group === g)]);
}

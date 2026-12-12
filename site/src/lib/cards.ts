// Reads the first-line card marker of a component preview: <!-- @dsCard group="…" height=N width=N subtitle="…" summary="…" -->
export type Card = { group?: string; height: number; width?: number; subtitle?: string; summary?: string };

export function parseCard(html: string): Card {
  const marker = /^<!--\s*@dsCard\b([^>]*)-->/.exec(html.trimStart())?.[1] ?? '';
  const attr = (name: string) => new RegExp(`\\b${name}=(?:"([^"]*)"|(\\S+))`).exec(marker);
  const text = (name: string) => {
    const m = attr(name);
    return m ? (m[1] ?? m[2]) : undefined;
  };
  const group = text('group');
  const width = text('width');
  const subtitle = text('subtitle');
  const summary = text('summary');
  return {
    ...(group !== undefined ? { group } : {}),
    height: Number(text('height') ?? 120),
    ...(width !== undefined ? { width: Number(width) } : {}),
    ...(subtitle !== undefined ? { subtitle } : {}),
    ...(summary !== undefined ? { summary } : {}),
  };
}

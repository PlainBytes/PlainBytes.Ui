// Page navigation for a component page: heading anchors, the outline, related components and the neighbours in sidebar order.

export type Heading = { depth: number; slug: string; text: string };

const escape = (s: string) => s.replaceAll('&', '&amp;').replaceAll('"', '&quot;').replaceAll('<', '&lt;');

/** The h2 and h3 headings, for the "On this page" outline. */
export function outline(headings: Heading[]): Heading[] {
  return headings.filter((h) => h.depth === 2 || h.depth === 3);
}

/** Adds a `#` link after the text of each h2 and h3 that has an id. The label uses the heading's text from `headings`. */
export function anchorHeadings(html: string, headings: Heading[]): string {
  const text = new Map(headings.map((h) => [h.slug, h.text]));
  return html.replace(/<h([23]) id="([^"]+)">([\s\S]*?)<\/h\1>/g, (_m, depth: string, id: string, inner: string) => {
    const label = escape(`Link to ${text.get(id) ?? inner.replace(/<[^>]*>/g, '')}`);
    return `<h${depth} id="${id}">${inner} <a class="cat-anchor" href="#${id}" aria-label="${label}" data-pagefind-ignore>#</a></h${depth}>`;
  });
}

/** The other components `text` mentions as whole words, in the order of `names`. */
export function related(name: string, text: string, names: string[]): string[] {
  return [...new Set(names)].filter((n) => n !== name && new RegExp(`(?<![\\w-])${n.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}(?![\\w-])`).test(text));
}

/** The components before and after `name` in `order`. */
export function neighbours(name: string, order: string[]): { previous?: string; next?: string } {
  const i = order.indexOf(name);
  if (i < 0) return {};
  return { previous: order[i - 1], next: order[i + 1] };
}

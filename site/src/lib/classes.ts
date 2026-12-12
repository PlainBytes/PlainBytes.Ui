// Every pb-* class, is-* state class and data-pb-* attribute the stylesheets select on, with the components that define it.

/** The label for rules from the shared styles/ folder, which have no component page. */
export const BASE = 'Base';

export type Use = { name: string; components: string[] };
export type ClassIndex = { classes: Use[]; states: Use[]; attributes: Use[] };

/** Removes comments, strings and url() values, so only selectors and plain values are left. */
function strip(css: string): string {
  return css
    .replace(/\/\*[\s\S]*?\*\//g, ' ')
    .replace(/url\(\s*(?:"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|[^)]*)\s*\)/gi, 'url()')
    .replace(/"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])*'/g, '""');
}

/** The selector of every rule: the text before each `{` that is not an at-rule. */
function selectors(css: string): string[] {
  return [...strip(css).matchAll(/([^{};]*)\{/g)].map((m) => m[1].trim()).filter((s) => s && !s.startsWith('@'));
}

/** The block of a BEM name: the part before `__` or `--`. */
export function block(name: string): string {
  return name.split(/__|--/)[0];
}

function sorted(map: Map<string, Set<string>>, byBlock: boolean): Use[] {
  const cmp = (a: string, b: string) => (a < b ? -1 : a > b ? 1 : 0);
  return [...map]
    .map(([name, set]) => ({ name, components: [...set].sort(cmp) }))
    .sort((a, b) => (byBlock ? cmp(block(a.name), block(b.name)) : 0) || cmp(a.name, b.name));
}

/**
 * Indexes the class and attribute selectors of each component's stylesheet.
 * `base` holds the shared stylesheets; their rules are listed under {@link BASE}.
 */
export function indexClasses(components: Record<string, string>, base: string[] = []): ClassIndex {
  const classes = new Map<string, Set<string>>();
  const states = new Map<string, Set<string>>();
  const attributes = new Map<string, Set<string>>();
  const add = (map: Map<string, Set<string>>, name: string, owner: string) => map.set(name, (map.get(name) ?? new Set()).add(owner));
  const sources: [string, string][] = [...Object.entries(components), ...base.map((css): [string, string] => [BASE, css])];
  for (const [owner, css] of sources) {
    for (const selector of selectors(css)) {
      for (const m of selector.matchAll(/\.(-?[_a-zA-Z][\w-]*)/g)) {
        if (m[1].startsWith('pb-')) add(classes, m[1], owner);
        else if (m[1].startsWith('is-')) add(states, m[1], owner);
      }
      for (const m of selector.matchAll(/\[\s*(data-pb-[\w-]*)/g)) add(attributes, m[1], owner);
    }
  }
  return { classes: sorted(classes, true), states: sorted(states, false), attributes: sorted(attributes, false) };
}

// Measures web previews in headless Chromium: every box, text and icon that is painted, with the item it belongs to.
import { join } from 'node:path';
import type { Browser, CDPSession, Page as BrowserPage } from '@playwright/test';
import { previewDocument } from '../../site/src/lib/preview.ts';
import type { Edge, Item, Measurement, Page, Rect, Rgba, Shadow, Shot, Theme, Thing } from './measurement.ts';

const STYLES = [
  'appearance', 'background-color', 'background-image', 'border-top-width', 'border-right-width', 'border-bottom-width', 'border-left-width',
  'border-top-color', 'border-right-color', 'border-bottom-color', 'border-left-color', 'border-top-left-radius', 'border-top-right-radius',
  'border-bottom-right-radius', 'border-bottom-left-radius', 'box-shadow', 'box-sizing', 'clip-path', 'color', 'display', 'fill', 'filter', 'font-family',
  'font-size', 'font-style', 'font-weight', 'height', 'letter-spacing', 'mask-image', 'opacity', 'outline-color', 'outline-offset', 'outline-style', 'outline-width',
  'overflow-x', 'overflow-y', 'stroke', 'text-decoration-line', 'text-transform', 'transform', 'visibility', 'width',
] as const;
type Styles = Record<(typeof STYLES)[number], string>;

const SIDES = ['top', 'right', 'bottom', 'left'] as const;
const CORNERS = ['top-left', 'top-right', 'bottom-right', 'bottom-left'] as const;
/** Drawn by the browser itself unless the CSS sets appearance to none. */
const NATIVE = /^(checkbox|radio|range|color|file)$/;

/** Room under the page for the pointer to rest on nothing. */
export const PARK = 40;

export async function measureWeb(browser: Browser, root: string, page: Page, theme: Theme, image?: string): Promise<Measurement> {
  const tab = await browser.newPage({ viewport: { width: page.width, height: page.height + PARK }, reducedMotion: 'reduce', deviceScaleFactor: 1 });
  try {
    await tab.route('http://ui.test/**', (route) => {
      const path = new URL(route.request().url()).pathname;
      if (path === '/') return route.fulfill({ contentType: 'text/html', body: previewDocument(page.html, theme, ['fonts', 'tokens', 'components'].map((f) => `/dist/${f}.css`), '/assets/') });
      return route.fulfill({ path: join(root, 'packages/ui', path) });
    });
    await tab.goto('http://ui.test/');
    await tab.evaluate(() => document.fonts.ready);
    const content = await tab.evaluate(() => document.documentElement.scrollHeight);
    if (content > page.height + PARK) await tab.setViewportSize({ width: page.width, height: content + PARK });

    if (image) await tab.screenshot({ path: image });

    const { items, labels } = await markItems(tab, page.items);
    const reader = new Reader(tab, await tab.context().newCDPSession(tab));
    const shots = [await reader.shot(null, 'at rest')];
    for (const [i, item] of items.entries()) {
      if (!item.enabled) shots.push(await reader.hover(i, `[data-parity-item="${i}"]`, 'hover'));
      for (let stop = 0; stop < item.stops; stop++) shots.push(...(await reader.use(i, stop)));
    }
    return { items, shots, labels, problems: [...reader.problems] };
  } finally {
    await tab.close();
  }
}

/** Numbers the items and what the keyboard stops at in them, so a snapshot can tell them apart. Leaves out items that aren't shown. */
function markItems(tab: BrowserPage, selector: string): Promise<{ items: Item[]; labels: string[] }> {
  return tab.evaluate((selector) => {
    const all = [...document.querySelectorAll<HTMLElement>(selector)].filter((e) => e.checkVisibility({ visibilityProperty: true }));
    all.forEach((e, i) => e.setAttribute('data-parity-item', String(i)));
    const shown = [...document.querySelectorAll<HTMLElement>('body *')].filter((e) => e.checkVisibility({ visibilityProperty: true }));
    const isOff = (e: Element) => e.matches(':disabled, [aria-disabled="true"]');
    const inItem = (item: HTMLElement | null) => shown.filter((e) => e.closest('[data-parity-item]') === item);
    const labelsIn = (item: HTMLElement | null) => inItem(item).flatMap((e) => e.getAttribute('aria-label') || []);
    const items = all.map((e, i) => {
      const stops = inItem(e).filter((s) => s.tabIndex >= 0 && !isOff(s));
      stops.forEach((s, k) => s.setAttribute('data-parity-stop', `${i} ${k}`));
      const enabled = !isOff(e) && (stops.length > 0 || !inItem(e).some(isOff));
      const parent = e.parentElement?.closest('[data-parity-item]');
      const words = (e.getAttribute('aria-label') ?? e.innerText ?? '').replace(/\s+/g, ' ').trim();
      return { name: `${e.classList[0] ?? e.localName}${words ? ` "${words.slice(0, 40)}"` : ''}`, parent: parent ? Number(parent.getAttribute('data-parity-item')) : null, enabled, stops: stops.length, labels: labelsIn(e) };
    });
    return { items, labels: labelsIn(null) };
  }, selector);
}

type Field = { lines: (Rect & { text: string; baseline: number })[]; colour: string; wraps: boolean };

/**
 * The text in inputs, text areas and selects, which a snapshot leaves out. Runs in the page. The browser centres the
 * lines in the content box, and only a text area starts at its top.
 */
function readFields(): Field[] {
  const context = document.createElement('canvas').getContext('2d')!;
  const all = [...document.querySelectorAll<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>('input, textarea, select')];
  return all.map((e, i) => {
    e.setAttribute('data-parity-field', String(i));
    const style = getComputedStyle(e);
    const typed = e instanceof HTMLSelectElement ? (e.selectedOptions[0]?.text ?? '') : /^(checkbox|radio|range|color|file|image|hidden)$/.test(e.type) ? '' : e.value;
    const hint = typed === '' && !(e instanceof HTMLSelectElement) ? e.placeholder : '';
    const colour = hint ? getComputedStyle(e, '::placeholder').color : style.color;
    if (!typed && !hint) return { lines: [], colour, wraps: false };
    context.font = `${style.fontStyle} ${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
    context.letterSpacing = style.letterSpacing === 'normal' ? '0px' : style.letterSpacing;
    const box = e.getBoundingClientRect();
    const px = (name: string) => Number.parseFloat(style.getPropertyValue(name)) || 0;
    const left = box.x + px('border-left-width') + px('padding-left');
    const width = box.right - px('border-right-width') - px('padding-right') - left;
    const top = box.y + px('border-top-width') + px('padding-top');
    const height = box.bottom - px('border-bottom-width') - px('padding-bottom') - top;
    const texts = (typed || hint).split('\n');
    const metrics = texts.map((t) => context.measureText(t));
    const { fontBoundingBoxAscent: ascent, fontBoundingBoxDescent: descent } = metrics[0];
    const step = px('line-height') || ascent + descent;
    const start = e instanceof HTMLTextAreaElement ? top : top + (height - step) / 2;
    const lines = texts.map((text, k) => {
      const free = width - metrics[k].width;
      const x = left + (style.textAlign === 'center' ? free / 2 : /^(right|end)$/.test(style.textAlign) ? free : 0);
      const y = start + k * step + (step - ascent - descent) / 2;
      return { text: text.trim().replace(/\s+/g, ' '), x, y, w: metrics[k].width, h: ascent + descent, baseline: y + ascent };
    });
    return { lines: lines.filter((l) => l.text), colour, wraps: e instanceof HTMLTextAreaElement && metrics.some((m) => m.width > width) };
  });
}

type Snapshot = {
  documents: {
    nodes: { parentIndex: number[]; nodeType: number[]; nodeName: number[]; backendNodeId: number[]; attributes: number[][]; pseudoType: { index: number[]; value: number[] } };
    layout: { nodeIndex: number[]; styles: number[][]; bounds: number[][]; text: number[] };
    textBoxes: { layoutIndex: number[]; bounds: number[][]; start: number[]; length: number[] };
  }[];
  strings: string[];
};

class Reader {
  readonly problems = new Set<string>();
  private readonly colours = new Map<string, Rgba>();
  private readonly fonts = new Map<string, { ascent: number; space: number }>();
  private readonly tab: BrowserPage;
  private readonly cdp: CDPSession;

  constructor(tab: BrowserPage, cdp: CDPSession) {
    this.tab = tab;
    this.cdp = cdp;
  }

  async hover(item: number, selector: string, state: string): Promise<Shot> {
    const box = (await this.tab.locator(selector).boundingBox())!;
    await this.tab.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
    if (!(await this.tab.locator(selector).evaluate((e) => e.matches(':hover')))) this.problems.add(`the pointer can't reach ${selector}`);
    return this.shot(item, state);
  }

  /** The states of one thing the keyboard stops at, with real pointer and focus input. */
  async use(item: number, stop: number): Promise<Shot[]> {
    const selector = `[data-parity-stop="${item} ${stop}"]`;
    const number = stop ? ` ${stop + 1}` : '';
    const hover = await this.hover(item, selector, `hover${number}`);
    await this.rest();
    // The same as arriving with the Tab key, which would stop at everything before it.
    await this.tab.locator(selector).evaluate((e: HTMLElement) => e.focus({ focusVisible: true } as FocusOptions));
    const focused = await this.shot(item, `focused${number}`);
    await this.tab.evaluate(() => (document.activeElement as HTMLElement | null)?.blur());

    await this.hover(item, selector, `hover${number}`);
    // Pressing a select opens a list that the browser draws, so it is pressed without the pointer's own action.
    await this.tab.locator(selector).evaluate((e) => e instanceof HTMLSelectElement && e.addEventListener('mousedown', (event) => event.preventDefault(), { once: true }));
    await this.tab.mouse.down();
    const pressed = await this.shot(item, `pressed${number}`);
    await this.rest();
    await this.tab.mouse.up();
    await this.tab.evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
    return [hover, focused, pressed];
  }

  private async rest(): Promise<void> {
    const { width, height } = this.tab.viewportSize()!;
    await this.tab.mouse.move(width - 1, height - 1);
  }

  async shot(item: number | null, state: string): Promise<Shot> {
    const frames = await this.tab.evaluate(() => [...document.querySelectorAll('[data-parity-item]')]
      .sort((a, b) => Number(a.getAttribute('data-parity-item')) - Number(b.getAttribute('data-parity-item')))
      .map((e) => e.getBoundingClientRect()).map((r) => ({ x: r.x, y: r.y, w: r.width, h: r.height })));
    const fields = await this.tab.evaluate(readFields);
    const snapshot = (await this.cdp.send('DOMSnapshot.captureSnapshot', { computedStyles: [...STYLES] })) as unknown as Snapshot;
    await this.learn(snapshot, fields);
    return { item, state, frames, things: this.things(snapshot, fields) };
  }

  /** Looks up every colour and font of a snapshot in one go, because only the page can resolve them. */
  private async learn(snapshot: Snapshot, fields: Field[]): Promise<void> {
    const colours = new Set<string>(fields.map((f) => f.colour));
    const fonts = new Set<string>();
    for (const styles of snapshot.documents[0].layout.styles) {
      if (!styles.length) continue;
      const style = stylesOf(snapshot, styles);
      for (const k of STYLES) if (k === 'color' || k === 'fill' || k === 'stroke' || k.endsWith('-color')) colours.add(style[k]);
      for (const [, c] of style['box-shadow'].matchAll(COLOUR)) colours.add(c);
      fonts.add(fontOf(style));
    }
    const newColours = [...colours].filter((c) => !this.colours.has(c));
    const newFonts = [...fonts].filter((f) => !this.fonts.has(f));
    if (!newColours.length && !newFonts.length) return;
    const found = await this.tab.evaluate(({ colours, fonts }) => {
      const context = Object.assign(document.createElement('canvas'), { width: 1, height: 1 }).getContext('2d', { willReadFrequently: true })!;
      return {
        colours: colours.map((c) => {
          if (!CSS.supports('color', c)) return null;
          context.clearRect(0, 0, 1, 1);
          context.fillStyle = c;
          context.fillRect(0, 0, 1, 1);
          return [...context.getImageData(0, 0, 1, 1).data];
        }),
        fonts: fonts.map((f) => {
          context.font = f;
          const metrics = context.measureText(' ');
          return { ascent: metrics.fontBoundingBoxAscent, space: metrics.width };
        }),
      };
    }, { colours: newColours, fonts: newFonts });
    newColours.forEach((c, i) => {
      const exact = /^rgba?\(([^)]*)\)$/.exec(c)?.[1].split(',').map(Number);
      const [r, g, b, a] = found.colours[i] ?? [0, 0, 0, 0];
      this.colours.set(c, exact ? [exact[0], exact[1], exact[2], exact[3] ?? 1] : [r, g, b, a / 255]);
    });
    newFonts.forEach((f, i) => this.fonts.set(f, found.fonts[i]));
  }

  private colour(css: string, opacity: number): Rgba {
    const [r, g, b, a] = this.colours.get(css) ?? [0, 0, 0, 0];
    return [r, g, b, a * opacity];
  }

  private things(snapshot: Snapshot, fields: Field[]): Thing[] {
    const { nodes, layout, textBoxes } = snapshot.documents[0];
    const string = (i: number) => (i < 0 ? '' : snapshot.strings[i]);
    const tag = (n: number) => string(nodes.nodeName[n]).toLowerCase();
    const attribute = (n: number, name: string) => {
      const list = nodes.attributes[n] ?? [];
      for (let i = 0; i < list.length; i += 2) if (string(list[i]) === name) return string(list[i + 1]);
      return undefined;
    };
    const pseudo = new Map(nodes.pseudoType.index.map((n, i) => [n, string(nodes.pseudoType.value[i])]));
    const styles = new Map<number, Styles>();
    const bounds = new Map<number, Rect>();
    layout.nodeIndex.forEach((n, i) => {
      const [x, y, w, h] = layout.bounds[i];
      // A text node repeats the styles of its parent.
      if (layout.styles[i].length && tag(n) !== '#text') styles.set(n, stylesOf(snapshot, layout.styles[i]));
      if (!bounds.has(n)) bounds.set(n, { x, y, w, h });
    });
    const above = (n: number) => {
      const out: number[] = [];
      for (let m = nodes.parentIndex[n]; m >= 0; m = nodes.parentIndex[m]) out.push(m);
      return out;
    };
    const sourceOf = (n: number) => `${tag(n).replace(/^::/, '')}${(attribute(n, 'class') ?? '').trim().replace(/^|\s+/g, '.').replace(/^\.$/, '')}`;

    const things: Thing[] = [];
    const pseudos = new Set<string>();
    layout.nodeIndex.forEach((n, i) => {
      if (pseudo.has(n)) {
        // The snapshot lists a pseudo-element twice.
        const key = `${nodes.parentIndex[n]} ${pseudo.get(n)}`;
        if (pseudos.has(key)) return;
        pseudos.add(key);
      }
      const parents = above(n);
      const chain = [n, ...parents];
      if (parents.some((m) => tag(m) === 'svg')) return;
      const style = chain.map((m) => styles.get(m)).find(Boolean);
      if (!style || style.visibility === 'hidden' || tag(n) === 'html' || tag(n) === 'body' || tag(n) === '#document') return;
      if (chain.some((m) => styles.get(m)?.['clip-path'].startsWith('inset('))) return;
      const opacity = chain.reduce((o, m) => o * Number(styles.get(m)?.opacity ?? 1), 1);
      const marked = chain.map((m) => attribute(m, 'data-parity-item')).find((v) => v !== undefined);
      const item = marked === undefined ? null : Number(marked);
      const clips = parents.filter((m) => tag(m) !== 'html' && tag(m) !== 'body' && styles.get(m) && styles.get(m)!['overflow-x'] !== 'visible').map((m) => bounds.get(m)!);
      const owner = chain.find((m) => nodes.nodeType[m] === 1 && !pseudo.has(m))!;
      const source = sourceOf(owner) + (pseudo.has(n) ? `::${pseudo.get(n)}` : '');
      const common = { item, source };
      const isCut = (r: Rect) => {
        const shown = clip(r, clips);
        return r.w - shown.w > 0.5 || r.h - shown.h > 0.5;
      };

      if (layout.text[i] >= 0) {
        const boxes = textBoxes.layoutIndex.flatMap((l, k) => (l === i ? [{ rect: textBoxes.bounds[k], start: textBoxes.start[k], length: textBoxes.length[k] }] : []));
        const line = { ...common, block: blockOf(chain, styles), underline: underlined(chain, styles) };
        things.push(...this.texts(string(layout.text[i]), boxes, style, opacity, line, clips));
        return;
      }
      if (!styles.has(n)) return;
      const rect = bounds.get(n)!;
      const shown = clip(rect, clips);
      if (!shown.w || !shown.h) return;
      if (tag(n) === 'svg') {
        const colours = layout.nodeIndex.filter((m) => above(m).includes(n) && styles.has(m)).flatMap((m) => {
          const s = styles.get(m)!;
          const o = opacity * chainOpacity(m, n, nodes.parentIndex, styles);
          return tag(m) === 'g' ? [] : [s.fill, s.stroke].filter((c) => c !== 'none').map((c) => this.colour(c, o));
        });
        things.push({ kind: 'icon', ...common, ...rect, cut: isCut(rect), colours: distinct(colours) });
        return;
      }
      if (/^(img|canvas|video)$/.test(tag(n))) {
        things.push({ kind: 'icon', ...common, ...rect, cut: isCut(rect), colours: [] });
        return;
      }
      if (style.appearance !== 'none' && (tag(n) === 'progress' || tag(n) === 'meter' || (tag(n) === 'input' && NATIVE.test(attribute(n, 'type') ?? '')))) {
        this.problems.add(`${source} is drawn by the browser, so it can't be measured. Set appearance to none and style it`);
      }
      if (style['background-image'] !== 'none') this.problems.add(`${source} has a background image, which can't be measured`);
      if (style.filter !== 'none') this.problems.add(`${source} has a filter, which can't be measured`);
      if (style['mask-image'] !== 'none') this.problems.add(`${source} has a mask, which can't be measured`);

      const fill = this.colour(style['background-color'], opacity);
      if (style['clip-path'].startsWith('polygon(')) {
        things.push({ kind: 'icon', ...common, ...rect, cut: isCut(rect), colours: fill[3] ? [fill] : [] });
        return;
      }
      const edges = SIDES.map((s): Edge => ({ width: Number.parseFloat(style[`border-${s}-width`]), colour: this.colour(style[`border-${s}-color`], opacity) }));
      const turn = /^matrix\(([^)]*)\)$/.exec(style.transform)?.[1].split(',').map(Number);
      if (turn && Math.abs(turn[1]) > 1e-6) {
        // Not a box any more, so it counts as an icon, as large as what it paints.
        const painted = turned(rect, { w: Number.parseFloat(style.width), h: Number.parseFloat(style.height) }, turn, fill[3] ? null : edges);
        const colours = distinct([fill, ...edges.filter((e) => e.width > 0).map((e) => e.colour)].filter((c) => c[3] > 0));
        if (painted && colours.length) things.push({ kind: 'icon', ...common, ...painted, cut: isCut(painted), colours });
        return;
      }
      const radius = CORNERS.map((c) => corner(style[`border-${c}-radius`], rect));
      const shadows = this.shadows(style['box-shadow'], opacity);
      things.push({ kind: 'box', ...common, ...rect, cut: isCut(rect), fill: fill[3] ? fill : null, edges, radius, shadows });

      const field = fields[Number(attribute(n, 'data-parity-field') ?? -1)];
      if (field?.wraps) this.problems.add(`${source} wraps its text, which can't be measured`);
      for (const [k, line] of (field?.lines ?? []).entries()) {
        const shownLine = clip({ x: line.x, y: line.y, w: line.w, h: line.h }, [...clips, rect]);
        things.push({
          kind: 'text', ...common, ...line, x: shownLine.x, w: shownLine.w, cut: line.w - shownLine.w > 0.5, block: n * 1000 + k, underline: false,
          ...fontParts(style), colour: this.colour(field.colour, opacity),
        });
      }

      const ring = Number.parseFloat(style['outline-width']);
      if (style['outline-style'] !== 'none' && ring > 0) {
        const out = ring + Number.parseFloat(style['outline-offset']);
        const ringRect = grow(rect, out);
        const edge = { width: ring, colour: this.colour(style['outline-color'], opacity) };
        things.push({ kind: 'box', ...common, ...ringRect, source: `${source} outline`, cut: isCut(ringRect), ring: true, fill: null, edges: [edge, edge, edge, edge], radius: radius.map((r) => (r ? r + out : 0)), shadows: [] });
      }
    });
    return things;
  }

  /** One piece for each line of a text node, without the spaces at its ends. Cut text is as wide as what shows. */
  private texts(text: string, boxes: { rect: number[]; start: number; length: number }[], style: Styles, opacity: number,
    line: { item: number | null; source: string; block: number; underline: boolean }, clips: Rect[]): Thing[] {
    const { ascent, space } = this.fonts.get(fontOf(style))!;
    const step = space + (Number.parseFloat(style['letter-spacing']) || 0);
    return boxes.flatMap(({ rect: [x, y, w, h], start, length }): Thing[] => {
      const raw = text.slice(start, start + length);
      const before = raw.length - raw.trimStart().length;
      const after = raw.length - raw.trimEnd().length;
      const full = { x: x + before * step, y, w: w - (before + after) * step, h };
      const shown = clip(full, clips);
      if (!raw.trim() || !shown.w || !shown.h) return [];
      return [{
        kind: 'text', ...line, ...full, x: shown.x, w: shown.w, cut: full.w - shown.w > 0.5, text: raw.trim().replace(/\s+/g, ' '), baseline: y + ascent,
        colour: this.colour(style.color, opacity), ...fontParts(style),
      }];
    });
  }

  private shadows(css: string, opacity: number): Shadow[] {
    if (css === 'none') return [];
    return [...css.matchAll(new RegExp(`${COLOUR.source}((?: -?[\\d.]+px){4})( inset)?`, 'g'))].map(([, colour, lengths, inset]) => {
      const [x, y, blur, spread] = lengths.trim().split(' ').map(Number.parseFloat);
      return { inset: !!inset, x, y, blur, spread, colour: this.colour(colour, opacity) };
    });
  }
}

const COLOUR = /((?:[a-z]+\([^)]*\)|#[0-9a-f]+))/g;

const stylesOf = (snapshot: Snapshot, indexes: number[]) => Object.fromEntries(STYLES.map((name, k) => [name, snapshot.strings[indexes[k]] ?? ''])) as Styles;

const fontOf = (style: Styles) => `${style['font-style']} ${style['font-weight']} ${style['font-size']} ${style['font-family']}`;

const fontParts = (style: Styles) => ({
  size: Number.parseFloat(style['font-size']), weight: Number(style['font-weight']), italic: style['font-style'] !== 'normal',
  family: style['font-family'].split(',')[0].replaceAll('"', '').trim(),
});

/** The nearest element that isn't inline, whose lines the text is in. */
const blockOf = (chain: number[], styles: Map<number, Styles>) => chain.find((m) => styles.get(m) && !/^(inline|contents)$/.test(styles.get(m)!.display)) ?? -1;

/** Decoration isn't inherited: it is drawn by an element around the text, up to the first block of its own. */
function underlined(chain: number[], styles: Map<number, Styles>): boolean {
  for (const m of chain) {
    const style = styles.get(m);
    if (style?.['text-decoration-line'].includes('underline')) return true;
    if (style?.display.startsWith('inline-')) return false;
  }
  return false;
}

function chainOpacity(from: number, to: number, parents: number[], styles: Map<number, Styles>): number {
  let opacity = 1;
  for (let m = from; m !== to; m = parents[m]) opacity *= Number(styles.get(m)?.opacity ?? 1);
  return opacity;
}

/** The rectangle around a rotated box, or around its edges alone. The box turns about the middle of where it was seen. */
function turned(seen: Rect, box: { w: number; h: number }, [a, b, c, d]: number[], edges: Edge[] | null): Rect | null {
  const parts: Rect[] = edges
    ? [
        { x: 0, y: 0, w: box.w, h: edges[0].width }, { x: box.w - edges[1].width, y: 0, w: edges[1].width, h: box.h },
        { x: 0, y: box.h - edges[2].width, w: box.w, h: edges[2].width }, { x: 0, y: 0, w: edges[3].width, h: box.h },
      ].filter((r) => r.w > 0 && r.h > 0)
    : [{ x: 0, y: 0, ...box }];
  if (!parts.length) return null;
  const middle = { x: seen.x + seen.w / 2, y: seen.y + seen.h / 2 };
  const corners = parts.flatMap((r) => [[r.x, r.y], [r.x + r.w, r.y], [r.x, r.y + r.h], [r.x + r.w, r.y + r.h]]).map(([x, y]) => [x - box.w / 2, y - box.h / 2])
    .map(([x, y]) => [middle.x + a * x + c * y, middle.y + b * x + d * y]);
  const [left, top] = [0, 1].map((i) => Math.min(...corners.map((p) => p[i])));
  return { x: left, y: top, w: Math.max(...corners.map((p) => p[0])) - left, h: Math.max(...corners.map((p) => p[1])) - top };
}

function corner(css: string, rect: Rect): number {
  const value = Number.parseFloat(css);
  return css.split(' ')[0].endsWith('%') ? (value / 100) * rect.w : value;
}

const distinct = (colours: Rgba[]) => colours.filter((c, i) => colours.findIndex((d) => d.join() === c.join()) === i);

const grow = (r: Rect, by: number): Rect => ({ x: r.x - by, y: r.y - by, w: r.w + 2 * by, h: r.h + 2 * by });

function clip(rect: Rect, clips: Rect[]): Rect {
  let { x, y } = rect;
  let [right, bottom] = [rect.x + rect.w, rect.y + rect.h];
  for (const c of clips) {
    x = Math.max(x, c.x);
    y = Math.max(y, c.y);
    right = Math.min(right, c.x + c.w);
    bottom = Math.min(bottom, c.y + c.h);
  }
  return { x, y, w: Math.max(0, right - x), h: Math.max(0, bottom - y) };
}

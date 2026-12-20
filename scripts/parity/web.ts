// Measures web previews in headless Chromium: every box, text and icon that is painted, with the item it belongs to.
import { join } from 'node:path';
import type { Browser, CDPSession, Page as BrowserPage } from '@playwright/test';
import { previewDocument } from '../../site/src/lib/preview.ts';
import type { Edge, Item, Measurement, Page, Rect, Rgba, Shadow, Shot, Theme, Thing } from './measurement.ts';

const STYLES = [
  'appearance', 'background-color', 'background-image', 'background-position-x', 'background-position-y', 'background-repeat', 'background-size', 'border-top-width', 'border-right-width', 'border-bottom-width', 'border-left-width',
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
/** Built by the browser from elements that a snapshot leaves out, such as the thumb of a slider. */
const BUILT = 'input, progress, meter';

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
    const reader = new Reader(tab, await tab.context().newCDPSession(tab), page.items);
    const shots = [await reader.shot(null, 'at rest')];
    for (const i of items.keys()) shots.push(await reader.hover(i, `[data-parity-item="${i}"]`, 'hover'));
    await reader.rest();
    for (const [i, item] of items.entries()) {
      for (let part = 0; part < item.stops + item.rows; part++) shots.push(...(await reader.use(i, part)));
    }
    return { items, shots, labels, problems: [...reader.problems] };
  } finally {
    await tab.close();
  }
}

/** A radio button that is shown. `group` is the same for the options that exclude each other. */
export type Radio = { group: string; checked: boolean; off: boolean };

/** The radio buttons that Tab passes by: it stops at one option of a group, the chosen one, or else the first that isn't off. */
export function passedRadios(radios: Radio[]): number[] {
  return [...radios.keys()].filter((i) => {
    const group = radios.filter((r) => r.group === radios[i].group && !r.off);
    return radios[i] !== (group.find((r) => r.checked) ?? group[0]);
  });
}

/** Numbers the items, and what is used in them: the keyboard stops and the rows of menus. So a snapshot can tell them apart. Leaves out items that aren't shown. */
async function markItems(tab: BrowserPage, selector: string): Promise<{ items: Item[]; labels: string[] }> {
  const radios = await tab.evaluate(() => {
    const forms = [...document.forms];
    return [...document.querySelectorAll<HTMLInputElement>('input[type="radio"]')].filter((r) => r.checkVisibility({ visibilityProperty: true })).map((r, i) => {
      r.setAttribute('data-parity-radio', String(i));
      // A radio without a name is a group of its own.
      return { group: r.name ? `${r.form ? forms.indexOf(r.form) : ''} ${r.name}` : `alone ${i}`, checked: r.checked, off: r.matches(':disabled') };
    });
  });
  return tab.evaluate(({ selector, passed }) => {
    const all = [...document.querySelectorAll<HTMLElement>(selector)].filter((e) => e.checkVisibility({ visibilityProperty: true }));
    all.forEach((e, i) => e.setAttribute('data-parity-item', String(i)));
    const shown = [...document.querySelectorAll<HTMLElement>('body *')].filter((e) => e.checkVisibility({ visibilityProperty: true }));
    const isOff = (e: Element) => e.matches(':disabled, [aria-disabled="true"]');
    const inItem = (item: HTMLElement | null) => shown.filter((e) => e.closest('[data-parity-item]') === item);
    const labelsIn = (item: HTMLElement | null) => inItem(item).flatMap((e) => e.getAttribute('aria-label') || []);
    const items = all.map((e, i) => {
      const isRow = (s: Element) => s.matches('[role="menuitem"], [role="menuitemcheckbox"], [role="menuitemradio"]');
      const used = inItem(e).filter((s) => (s.tabIndex >= 0 || isRow(s)) && !isOff(s) && !passed.includes(s.getAttribute('data-parity-radio') ?? ''));
      used.forEach((s, k) => s.setAttribute('data-parity-use', `${i} ${k}`));
      const rows = used.filter(isRow).length;
      const enabled = !isOff(e) && (used.length > 0 || !inItem(e).some(isOff));
      const parent = e.parentElement?.closest('[data-parity-item]');
      const words = (e.getAttribute('aria-label') ?? e.innerText ?? '').replace(/\s+/g, ' ').trim();
      return { name: `${e.classList[0] ?? e.localName}${words ? ` "${words.slice(0, 40)}"` : ''}`, parent: parent ? Number(parent.getAttribute('data-parity-item')) : null, enabled, stops: used.length - rows, rows, labels: labelsIn(e) };
    });
    return { items, labels: labelsIn(null) };
  }, { selector, passed: passedRadios(radios).map(String) });
}

/** What every thing that one element paints has in common. */
type Common = Pick<Thing, 'item' | 'source' | 'clip'>;

type Field = { lines: (Rect & { text: string; baseline: number })[]; colour: string };

/**
 * The text in inputs, text areas and selects, which a snapshot leaves out. Runs in the page. The browser centres the
 * lines in the content box, and only a text area starts at its top and wraps its lines.
 */
function readFields(): Field[] {
  const context = document.createElement('canvas').getContext('2d')!;
  /** The lines of a text area, from a copy of its text in a block as wide. */
  const wrap = (text: string, style: CSSStyleDeclaration, width: number): string[] => {
    const copy = document.createElement('div');
    for (const name of ['font', 'letter-spacing', 'line-height', 'white-space', 'overflow-wrap', 'word-break', 'tab-size', 'text-indent']) copy.style.setProperty(name, style.getPropertyValue(name));
    Object.assign(copy.style, { position: 'fixed', top: '0', left: '0', width: `${width}px`, visibility: 'hidden' });
    copy.textContent = text;
    document.body.append(copy);
    const range = document.createRange();
    const lines: string[] = [];
    let last = Number.NEGATIVE_INFINITY;
    for (let i = 0; i < text.length; i++) {
      if (text[i] === '\n') {
        // The next line starts here, also when it is empty.
        if (last === Number.NEGATIVE_INFINITY) lines.push('');
        last = Number.NEGATIVE_INFINITY;
        continue;
      }
      range.setStart(copy.firstChild!, i);
      range.setEnd(copy.firstChild!, i + 1);
      const { top, width: shown } = range.getBoundingClientRect();
      // A space that hangs over the end of a line stays on it.
      if (top > last + 1 && (shown || last === Number.NEGATIVE_INFINITY)) {
        lines.push('');
        last = top;
      }
      lines[lines.length - 1] += text[i];
    }
    copy.remove();
    return lines;
  };
  const all = [...document.querySelectorAll<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>('input, textarea, select')];
  return all.map((e, i) => {
    e.setAttribute('data-parity-field', String(i));
    const style = getComputedStyle(e);
    const typed = e instanceof HTMLSelectElement ? (e.selectedOptions[0]?.text ?? '') : /^(checkbox|radio|range|color|file|image|hidden)$/.test(e.type) ? '' : e.value;
    const hint = typed === '' && !(e instanceof HTMLSelectElement) ? e.placeholder : '';
    const colour = hint ? getComputedStyle(e, '::placeholder').color : style.color;
    if (!typed && !hint) return { lines: [], colour };
    context.font = `${style.fontStyle} ${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
    context.letterSpacing = style.letterSpacing === 'normal' ? '0px' : style.letterSpacing;
    const box = e.getBoundingClientRect();
    const px = (name: string) => Number.parseFloat(style.getPropertyValue(name)) || 0;
    const left = box.x + px('border-left-width') + px('padding-left');
    const width = e.clientWidth - px('padding-left') - px('padding-right');
    const top = box.y + px('border-top-width') + px('padding-top');
    const height = box.bottom - px('border-bottom-width') - px('padding-bottom') - top;
    const texts = e instanceof HTMLTextAreaElement ? wrap(typed || hint, style, width) : [typed || hint];
    // The space where a line wraps isn't part of it.
    const metrics = texts.map((t) => context.measureText(t.trimEnd()));
    const { fontBoundingBoxAscent: ascent, fontBoundingBoxDescent: descent } = metrics[0];
    const step = px('line-height') || ascent + descent;
    const start = e instanceof HTMLTextAreaElement ? top - e.scrollTop : top + (height - step) / 2;
    const lines = texts.map((text, k) => {
      const free = width - metrics[k].width;
      const x = left + (style.textAlign === 'center' ? free / 2 : /^(right|end)$/.test(style.textAlign) ? free : 0);
      const y = start + k * step + (step - ascent - descent) / 2;
      return { text: text.trim().replace(/\s+/g, ' '), x, y, w: metrics[k].width, h: ascent + descent, baseline: y + ascent };
    });
    return { lines: lines.filter((l) => l.text), colour };
  });
}

/**
 * The part of each svg that is drawn, in steps of a quarter pixel. It is null when it can't be read, and has no size when
 * nothing is drawn. Runs in the page. The
 * browser's own boxes leave out the stroke or count sharp corners that aren't there, so this asks for points.
 */
function readInks(): (Rect | null)[] {
  const STEP = 0.25;
  const isPaint = (colour: string, opacity: string) => colour !== 'none' && Number(opacity) > 0 && !/^rgba\(.*, 0\)$/.test(colour);
  return [...document.querySelectorAll<SVGSVGElement>('svg')].map((svg, i) => {
    svg.setAttribute('data-parity-svg', String(i));
    const parts = [...svg.querySelectorAll<SVGElement>('*')].filter((e) => !/^(g|title|desc)$/.test(e.localName));
    if (!parts.every((e) => e instanceof SVGGeometryElement)) return null;
    const shapes = parts.flatMap((shape) => {
      const style = getComputedStyle(shape);
      const matrix = shape.getScreenCTM();
      return matrix && style.display !== 'none' && style.visibility !== 'hidden' ? [{ shape, toShape: matrix.inverse(), fill: isPaint(style.fill, style.fillOpacity), stroke: isPaint(style.stroke, style.strokeOpacity) }] : [];
    });
    const box = svg.getBoundingClientRect();
    const isDrawn = (x: number, y: number) => shapes.some(({ shape, toShape, fill, stroke }) => {
      const point = new DOMPoint(box.x + x * STEP, box.y + y * STEP).matrixTransform(toShape);
      return (fill && shape.isPointInFill(point)) || (stroke && shape.isPointInStroke(point));
    });
    const [columns, rows] = [Math.round(box.width / STEP), Math.round(box.height / STEP)];
    const range = (n: number) => Array.from({ length: n + 1 }, (_, k) => k);
    const top = range(rows).find((y) => range(columns).some((x) => isDrawn(x, y)));
    if (top === undefined) return { x: box.x, y: box.y, w: 0, h: 0 };
    const bottom = range(rows).findLast((y) => range(columns).some((x) => isDrawn(x, y)))!;
    const between = range(rows).slice(top, bottom + 1);
    const left = range(columns).find((x) => between.some((y) => isDrawn(x, y)))!;
    const right = range(columns).findLast((x) => between.some((y) => isDrawn(x, y)))!;
    return { x: box.x + left * STEP, y: box.y + top * STEP, w: (right - left) * STEP, h: (bottom - top) * STEP };
  });
}

/** A part of something that the browser builds, with the opacity and the clips inside its host. */
type Built = { source: string; style: Styles; rect: Rect; opacity: number; clips: Rect[] };
type Node = { nodeId: number; nodeType: number; localName: string; attributes?: string[]; children?: Node[]; shadowRoots?: Node[] };

type Snapshot = {
  documents: {
    nodes: { parentIndex: number[]; nodeType: number[]; nodeName: number[]; backendNodeId: number[]; attributes: number[][]; pseudoType: { index: number[]; value: number[] } };
    layout: { nodeIndex: number[]; styles: number[][]; bounds: number[][]; text: number[]; paintOrders: number[] };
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
  private readonly selector: string;

  constructor(tab: BrowserPage, cdp: CDPSession, selector: string) {
    this.tab = tab;
    this.cdp = cdp;
    this.selector = selector;
  }

  /** Puts the pointer on the middle of something. False when something else is there. */
  private async point(selector: string): Promise<boolean> {
    const box = (await this.tab.locator(selector).boundingBox())!;
    await this.tab.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
    return this.tab.locator(selector).evaluate((e) => e.matches(':hover'));
  }

  async hover(item: number, selector: string, state: string): Promise<Shot> {
    await this.point(selector);
    return this.shot(item, state);
  }

  /** The states of one keyboard stop or row of a menu, with real pointer and focus input. */
  async use(item: number, part: number): Promise<Shot[]> {
    const selector = `[data-parity-use="${item} ${part}"]`;
    const number = part ? ` ${part + 1}` : '';
    if (!(await this.point(selector))) this.problems.add(`the pointer can't reach ${selector}`);
    const hover = await this.shot(item, `hover on part ${part + 1}`);
    await this.rest();
    // The same as arriving with the Tab key, which would stop at everything before it.
    const takesFocus = await this.tab.locator(selector).evaluate((e: HTMLElement) => {
      e.focus({ focusVisible: true } as FocusOptions);
      return document.activeElement === e;
    });
    if (!takesFocus) this.problems.add(`${selector} doesn't take the focus`);
    const focused = await this.shot(item, `focused${number}`);
    await this.tab.evaluate(() => (document.activeElement as HTMLElement | null)?.blur());

    await this.point(selector);
    // Pressing a select opens a list that the browser draws, and pressing a slider moves it, so they are pressed without the pointer's own action.
    await this.tab.locator(selector).evaluate((e) => e.matches('select, input[type=range]') && e.addEventListener('mousedown', (event) => event.preventDefault(), { once: true }));
    await this.tab.mouse.down();
    const pressed = await this.shot(item, `pressed${number}`);
    // Away from it, so nothing is clicked. A divider follows the pointer, so what comes next gets a fresh page.
    await this.rest();
    await this.tab.mouse.up();
    await this.tab.reload();
    await this.tab.evaluate(() => document.fonts.ready);
    await markItems(this.tab, this.selector);
    return [hover, focused, pressed];
  }

  async rest(): Promise<void> {
    const { width, height } = this.tab.viewportSize()!;
    await this.tab.mouse.move(width - 1, height - 1);
  }

  async shot(item: number | null, state: string): Promise<Shot> {
    const frames = await this.tab.evaluate(() => [...document.querySelectorAll('[data-parity-item]')]
      .sort((a, b) => Number(a.getAttribute('data-parity-item')) - Number(b.getAttribute('data-parity-item')))
      .map((e) => e.getBoundingClientRect()).map((r) => ({ x: r.x, y: r.y, w: r.width, h: r.height })));
    // A tip that opens after a while stays closed, as it does on Avalonia. Everything else is shown at its end.
    await this.tab.evaluate(() => document.getAnimations().forEach((a) => {
      if (!(a instanceof CSSTransition)) return;
      if (Number(a.effect?.getTiming().delay) > 0) { a.pause(); a.currentTime = 0; } else a.finish();
    }));
    const fields = await this.tab.evaluate(readFields);
    const inks = item === null ? await this.tab.evaluate(readInks) : [];
    const built = await this.readBuilt();
    const snapshot = (await this.cdp.send('DOMSnapshot.captureSnapshot', { computedStyles: [...STYLES], includePaintOrder: true })) as unknown as Snapshot;
    await this.learn(snapshot, fields, built);
    return { item, state, frames, things: this.things(snapshot, fields, built, inks) };
  }

  /** The elements that the browser builds an input or a progress bar from, in the order they are painted, by the number that marks their host. */
  private async readBuilt(): Promise<Map<string, Built[]>> {
    const found = new Map<string, Built[]>();
    const hosts = await this.tab.evaluate((selector) => document.querySelectorAll(selector).length && [...document.querySelectorAll(selector)].map((e, i) => e.setAttribute('data-parity-built', String(i))).length, BUILT);
    if (!hosts) return found;
    await this.cdp.send('DOM.enable');
    await this.cdp.send('CSS.enable');
    const { root } = await this.cdp.send('DOM.getDocument', { depth: -1, pierce: true });
    const attribute = (node: Node, name: string) => {
      const i = (node.attributes ?? []).findIndex((a, k) => k % 2 === 0 && a === name);
      return i < 0 ? undefined : node.attributes![i + 1];
    };
    const read = async (node: Node, into: Built[], above: { opacity: number; clips: Rect[] }): Promise<void> => {
      let inside = above;
      if (node.nodeType === 1) {
        const { computedStyle } = await this.cdp.send('CSS.getComputedStyleForNode', { nodeId: node.nodeId });
        const all = new Map(computedStyle.map(({ name, value }) => [name, value]));
        const style = Object.fromEntries(STYLES.map((name) => [name, all.get(name) ?? ''])) as Styles;
        // Without a box there is nothing in it either.
        const model = await this.cdp.send('DOM.getBoxModel', { nodeId: node.nodeId }).catch(() => null);
        if (!model || style.display === 'none') return;
        const [x, y, , , right, bottom] = model.model.border;
        const rect = { x, y, w: right - x, h: bottom - y };
        const opacity = above.opacity * Number(style.opacity);
        if (style.visibility !== 'hidden' && opacity > 0) into.push({ source: `::${attribute(node, 'pseudo') ?? attribute(node, 'id') ?? node.localName}`, style, rect, opacity, clips: above.clips });
        inside = { opacity, clips: style['overflow-x'] === 'visible' ? above.clips : [...above.clips, rect] };
      }
      for (const child of node.children ?? []) await read(child, into, inside);
    };
    const walk = async (node: Node): Promise<void> => {
      const mark = attribute(node, 'data-parity-built');
      const parts: Built[] = [];
      if (mark !== undefined) {
        for (const shadow of node.shadowRoots ?? []) await read(shadow, parts, { opacity: 1, clips: [] });
        found.set(mark, parts);
      }
      for (const child of node.children ?? []) await walk(child);
    };
    await walk(root);
    return found;
  }

  /** Looks up every colour and font of a snapshot in one go, because only the page can resolve them. */
  private async learn(snapshot: Snapshot, fields: Field[], built: Map<string, Built[]>): Promise<void> {
    const colours = new Set<string>(fields.map((f) => f.colour));
    const fonts = new Set<string>();
    const used = [...snapshot.documents[0].layout.styles.filter((styles) => styles.length).map((styles) => stylesOf(snapshot, styles)), ...[...built.values()].flat().map((b) => b.style)];
    for (const style of used) {
      for (const k of STYLES) if (k === 'color' || k === 'fill' || k === 'stroke' || k.endsWith('-color')) colours.add(style[k]);
      for (const css of [style['box-shadow'], style['background-image']]) for (const [, c] of css.matchAll(COLOUR)) colours.add(c);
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

  private things(snapshot: Snapshot, fields: Field[], built: Map<string, Built[]>, inks: (Rect | null)[]): Thing[] {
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

    const painted: { order: number; things: Thing[] }[] = [];
    const pseudos = new Set<string>();
    layout.nodeIndex.forEach((n, i) => {
      if (pseudo.has(n)) {
        // The snapshot lists a pseudo-element twice.
        const key = `${nodes.parentIndex[n]} ${pseudo.get(n)}`;
        if (pseudos.has(key)) return;
        pseudos.add(key);
      }
      const things: Thing[] = [];
      painted.push({ order: layout.paintOrders[i], things });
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
      const common = { item, source, clip: clipOf(clips) };
      const isCut = (r: Rect) => isClipped(r, clips);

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
        const ink = inks[Number(attribute(n, 'data-parity-svg') ?? -1)] ?? undefined;
        if (ink && !ink.w && !ink.h) this.problems.add(`${source} draws nothing`);
        things.push({ kind: 'icon', ...common, ...rect, cut: isCut(rect), colours: distinct(colours), ink });
        return;
      }
      if (/^(img|canvas|video)$/.test(tag(n))) {
        things.push({ kind: 'icon', ...common, ...rect, cut: isCut(rect), colours: [] });
        return;
      }
      if (style.appearance !== 'none' && (tag(n) === 'progress' || tag(n) === 'meter' || (tag(n) === 'input' && NATIVE.test(attribute(n, 'type') ?? '')))) {
        this.problems.add(`${source} is drawn by the browser, so it can't be measured. Set appearance to none and style it`);
      }
      const hasBox = this.paint(things, common, style, rect, opacity, clips);
      if (!hasBox) return;
      const within = style['overflow-x'] === 'visible' ? clips : [...clips, rect];
      for (const part of built.get(attribute(n, 'data-parity-built') ?? '') ?? []) {
        const partClips = [...within, ...part.clips];
        const at = { item, source: source + part.source, clip: clipOf(partClips) };
        const visible = clip(part.rect, partClips);
        if (!visible.w || !visible.h) continue;
        if (part.style.appearance !== 'none') this.problems.add(`${at.source} is drawn by the browser, so it can't be measured. Set appearance to none and style it`);
        this.paint(things, at, part.style, part.rect, opacity * part.opacity, partClips);
      }

      const field = fields[Number(attribute(n, 'data-parity-field') ?? -1)];
      for (const [k, line] of (field?.lines ?? []).entries()) {
        const shownLine = clip({ x: line.x, y: line.y, w: line.w, h: line.h }, [...clips, rect]);
        things.push({
          kind: 'text', ...common, clip: clipOf([...clips, rect]), ...line, x: shownLine.x, w: shownLine.w, cut: line.w - shownLine.w > 0.5, block: n * 1000 + k, underline: false,
          ...fontParts(style), colour: this.colour(field.colour, opacity),
        });
      }

      const radius = CORNERS.map((c) => corner(style[`border-${c}-radius`], rect));
      const ring = Number.parseFloat(style['outline-width']);
      if (style['outline-style'] !== 'none' && ring > 0) {
        const out = ring + Number.parseFloat(style['outline-offset']);
        const ringRect = grow(rect, out);
        const edge = { width: ring, colour: this.colour(style['outline-color'], opacity) };
        things.push({ kind: 'box', ...common, ...ringRect, source: `${source} outline`, cut: isCut(ringRect), ring: true, fill: null, edges: [edge, edge, edge, edge], radius: radius.map((r) => (r ? r + out : 0)), shadows: [] });
      }
    });
    // Elements of one layer have the same number, and are painted in the order of the document.
    return painted.sort((a, b) => a.order - b.order).flatMap((p) => p.things);
  }

  /** Adds what one element paints itself: a box, or an icon when it has another shape. False when it has no shape to draw in. */
  private paint(things: Thing[], common: Common, style: Styles, rect: Rect, opacity: number, clips: Rect[]): boolean {
    const isCut = (r: Rect) => isClipped(r, clips);
    if (style.filter !== 'none') this.problems.add(`${common.source} has a filter, which can't be measured`);
    if (style['mask-image'] !== 'none') this.problems.add(`${common.source} has a mask, which can't be measured`);

    const fill = this.colour(style['background-color'], opacity);
    if (style['clip-path'].startsWith('polygon(')) {
      things.push({ kind: 'icon', ...common, ...rect, cut: isCut(rect), colours: fill[3] ? [fill] : [] });
      return true;
    }
    const edges = SIDES.map((s): Edge => ({ width: Number.parseFloat(style[`border-${s}-width`]), colour: this.colour(style[`border-${s}-color`], opacity) }));
    const turn = /^matrix\(([^)]*)\)$/.exec(style.transform)?.[1].split(',').map(Number);
    if (turn && Math.abs(turn[1]) > 1e-6) {
      // Not a box any more, so it counts as an icon, as large as what it paints.
      const painted = turned(rect, { w: Number.parseFloat(style.width), h: Number.parseFloat(style.height) }, turn, fill[3] ? null : edges);
      const colours = distinct([fill, ...edges.filter((e) => e.width > 0).map((e) => e.colour)].filter((c) => c[3] > 0));
      if (painted && colours.length) things.push({ kind: 'icon', ...common, ...painted, cut: isCut(painted), colours });
      return true;
    }
    const radius = CORNERS.map((c) => corner(style[`border-${c}-radius`], rect));
    const shadows = this.shadows(style['box-shadow'], opacity);
    things.push({ kind: 'box', ...common, ...rect, cut: isCut(rect), fill: fill[3] ? fill : null, edges, radius, shadows });
    things.push(...this.gradients(style, rect, opacity, common, clips));
    return true;
  }

  /** A gradient of one colour is how the CSS fills part of a box. Any other counts as an icon with the colours in it. */
  private gradients(style: Styles, rect: Rect, opacity: number, common: Common, clips: Rect[]): Thing[] {
    const css = style['background-image'];
    if (css === 'none') return [];
    const layers = css.split(/,\s*(?=[a-z-]+gradient\(|url\()/);
    if (layers.some((l) => !/^[a-z-]+gradient\(/.test(l))) {
      this.problems.add(`${common.source} has a background image, which can't be measured`);
      return [];
    }
    if (layers.length > 1) {
      this.problems.add(`${common.source} has several backgrounds, which can't be measured`);
      return [];
    }
    const [w, h = 'auto'] = style['background-size'].split(/ (?![^(]*\))/);
    const size = { w: w === 'auto' ? rect.w : lengthOf(w, rect.w), h: h === 'auto' ? rect.h : lengthOf(h, rect.h) };
    if (Number.isNaN(size.w + size.h) || (style['background-repeat'] !== 'no-repeat' && (size.w < rect.w || size.h < rect.h))) {
      this.problems.add(`${common.source} repeats its background or sizes it in a way that can't be measured`);
      return [];
    }
    const area = { x: rect.x + lengthOf(style['background-position-x'], rect.w - size.w), y: rect.y + lengthOf(style['background-position-y'], rect.h - size.h), ...size };
    const seen = clip(area, [...clips, rect]);
    const stops = distinct([...css.matchAll(COLOUR)].map(([, c]) => this.colour(c, opacity)));
    const colours = stops.filter((c) => c[3] > 0);
    if (!seen.w || !seen.h || !colours.length) return [];
    if (stops.length > 1) return [{ kind: 'icon', ...common, ...seen, cut: isClipped(area, clips), colours }];
    const none = { width: 0, colour: [0, 0, 0, 0] as Rgba };
    return [{ kind: 'box', ...common, ...seen, cut: isClipped(area, clips), fill: colours[0], edges: [none, none, none, none], radius: [0, 0, 0, 0], shadows: [] }];
  }

  /** One piece for each line of a text node, without the spaces at its ends. Cut text is as wide as what shows. */
  private texts(text: string, boxes: { rect: number[]; start: number; length: number }[], style: Styles, opacity: number,
    line: Common & { block: number; underline: boolean }, clips: Rect[]): Thing[] {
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

const COLOUR = /((?:rgba?|hsla?|hwb|color|oklab|oklch|lab|lch)\([^)]*\)|#[0-9a-f]+)/g;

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

const isClipped = (r: Rect, clips: Rect[]) => {
  const shown = clip(r, clips);
  return r.w - shown.w > 0.5 || r.h - shown.h > 0.5;
};

/** A length such as 12px, 40% or calc(40% + 1.2px). NaN for anything else. */
function lengthOf(css: string, whole: number): number {
  const sum = css.replace(/^calc\((.*)\)$/, '$1').replace(/ - /g, ' + -').split(' + ');
  return sum.reduce((total, part) => total + (/^-?[\d.]+(px|%)$/.test(part) ? Number.parseFloat(part) * (part.endsWith('%') ? whole / 100 : 1) : Number.NaN), 0);
}

function corner(css: string, rect: Rect): number {
  const value = Number.parseFloat(css);
  return css.split(' ')[0].endsWith('%') ? (value / 100) * rect.w : value;
}

const distinct = (colours: Rgba[]) => colours.filter((c, i) => colours.findIndex((d) => d.join() === c.join()) === i);

const grow = (r: Rect, by: number): Rect => ({ x: r.x - by, y: r.y - by, w: r.w + 2 * by, h: r.h + 2 * by });

/** What is left in sight by everything that clips. */
const clipOf = (clips: Rect[]) => (clips.length ? clip(clips[0], clips) : undefined);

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

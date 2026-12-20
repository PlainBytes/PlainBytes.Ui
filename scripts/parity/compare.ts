// Compares what the web and Avalonia paint, part by part. Neither the pixels of a text nor the outline of an icon is
// compared, because the two sides draw those differently.
import type { Accepted } from './list.ts';
import type { Box, Edge, Icon, Measurement, Rect, Rgba, Shadow, Shot, Text, Thing } from './measurement.ts';

/** Sizes, insets, baselines and text widths have to differ by less than this, because Avalonia rounds layout to whole pixels. */
const SIZE = 1;
/** Font sizes, radii, edge widths and shadows are the same values on both sides. This only covers how they are stored. */
const EXACT = 0.01;
/** How much of an icon is drawn is looked up in steps of a quarter pixel on each side. */
const INK = 0.75;
/** Channels of 255, because the sides round mixed and translucent colours differently. */
const COLOUR = 2;
/** Avalonia gets font files of fixed weights, and the package has no 650, so the web's 650 shows as 700. A control may ask for either. */
const WEIGHTS = new Map([[650, 700]]);

export type Difference = { component: string; theme: string; state: string; item: string; property: string; web: string; avalonia: string };

/** Where a difference is. */
type Where = Pick<Difference, 'component' | 'theme'>;

type Pair<T> = { web: T; avalonia: T };

export function describe(d: Difference): string {
  return `${d.component}, ${d.theme}, ${d.state}, ${d.item}: ${d.property} is ${d.web} on the web and ${d.avalonia} on Avalonia`;
}

export function compare(where: Where, web: Measurement, avalonia: Measurement): Difference[] {
  const names = web.items.map((item, i) => avalonia.items[i]?.name ?? item.name);
  const problems = [...web.problems.map((p) => ({ web: p, avalonia: 'measured' })), ...avalonia.problems.map((p) => ({ web: 'measured', avalonia: p }))]
    .map((p): Difference => ({ ...where, state: 'at rest', item: 'the whole sample', property: 'measurement', ...p }));
  if (web.items.length !== avalonia.items.length) {
    const list = (m: Measurement) => `${m.items.length} (${m.items.map((i) => i.name).join(', ')})`;
    return [...problems, { ...where, state: 'at rest', item: 'the whole sample', property: 'number of items', web: list(web), avalonia: list(avalonia) }];
  }
  const nameOf = (i: number | null) => (i === null ? 'outside the items' : names[i]);
  const differences: Difference[] = web.items.flatMap((item, i) => {
    const other = avalonia.items[i].parent;
    return item.parent === other ? [] : [{ ...where, state: 'at rest', item: names[i], property: 'place', web: `in ${nameOf(item.parent)}`, avalonia: `in ${nameOf(other)}` }];
  });
  const add = (item: number | null, property: string, web: string, avalonia: string) => differences.push({ ...where, state: 'at rest', item: nameOf(item), property, web, avalonia });
  web.items.forEach((item, i) => {
    const other = avalonia.items[i];
    if (item.enabled !== other.enabled) add(i, 'enabled', item.enabled ? 'yes' : 'no', other.enabled ? 'yes' : 'no');
    if (item.stops !== other.stops) add(i, 'number of keyboard stops', String(item.stops), String(other.stops));
    if (item.rows !== other.rows) add(i, 'number of menu rows', String(item.rows), String(other.rows));
  });
  // Only names the web gives itself. Elsewhere the text is the name, and that is compared as text.
  for (const [item, labels, others] of [[null, web.labels, avalonia.labels] as const, ...web.items.map((item, i) => [i, item.labels, avalonia.items[i].labels] as const)]) {
    for (const label of labels) if (!others.includes(label)) add(item, 'accessible name', `"${label}"`, others.map((l) => `"${l}"`).join(', ') || 'none');
  }
  // An item in another place on one side is measured from the page on both, so the rest of it is compared all the same.
  const parents = web.items.map((item, i) => (item.parent === avalonia.items[i].parent ? item.parent : null));
  /** What is said about the sample at rest, and about each item when the pointer is on it, also when a stop in it is what takes the pointer. */
  const said = new Set<string>();
  for (const shot of web.shots) {
    // A state that one side lacks is a stop or row that isn't there, which is reported above.
    const other = avalonia.shots.find((s) => s.item === shot.item && s.state === shot.state);
    if (!other) continue;
    for (const d of new ShotComparison(where, nameOf, parents, shot, other).differences()) {
      const keyIn = (state: string) => [state, d.item, d.property, d.web, d.avalonia].join('\n');
      const isHover = shot.state.startsWith('hover');
      // Said once, not again for every state.
      if (shot.item !== null && (said.has(keyIn('at rest')) || (isHover && said.has(keyIn('hover'))))) continue;
      if (shot.item === null || isHover) said.add(keyIn(shot.item === null ? 'at rest' : 'hover'));
      differences.push(d);
    }
  }
  return [...problems, ...differences];
}

/** Takes out the differences that the list accepts, and adds one for each that no longer occurs. */
export function accept(differences: Difference[], accepted: Accepted[]): { left: Difference[]; unused: Accepted[] } {
  const isAccepted = (d: Difference, a: Accepted) => d.property === a.property && d.web === a.web && d.avalonia === a.avalonia
    && (!a.item || a.item === d.item) && (!a.theme || a.theme === d.theme) && (!a.state || a.state === d.state);
  return {
    left: differences.filter((d) => !accepted.some((a) => isAccepted(d, a))),
    unused: accepted.filter((a) => !differences.some((d) => isAccepted(d, a))),
  };
}

/** A pair of rectangles whose places are compared: an item, or something painted. */
type Part = Pair<Rect> & {
  name: string;
  /** The item it belongs to, or the parent of the item it is. */
  item: number | null;
  /** The item it is. */
  frame?: number;
  kind: 'item' | Thing['kind'];
  /** The font sizes of a text. */
  size?: Pair<number>;
};

/** The space on one side of a part, to the part there or else to the edge of what is around it. */
type Space = Pair<number> & { before: boolean; to?: Part };

/** Both sides measure from the top left of the page. Nothing is measured from its other edges. */
const PAGE: Rect = { x: 0, y: 0, w: 1e6, h: 1e6 };

class ShotComparison {
  private readonly where: Where;
  private readonly nameOf: (item: number | null) => string;
  private readonly web: Shot;
  private readonly avalonia: Shot;
  /** The items in the shot: every one at rest, and else the one it is about, with those inside it. */
  private readonly items: number[];
  private readonly parts: Part[] = [];
  private readonly page: Part;
  private containers = new Map<Part, Part>();
  /** The spaces between two parts that are compared already. */
  private readonly measured = new Set<string>();
  private readonly found: Difference[] = [];

  constructor(where: Where, nameOf: (item: number | null) => string, parents: (number | null)[], web: Shot, avalonia: Shot) {
    this.where = where;
    this.nameOf = nameOf;
    this.web = web;
    this.avalonia = avalonia;
    this.page = { kind: 'item', name: 'page', item: null, web: PAGE, avalonia: PAGE };
    const isShown = (i: number | null): boolean => i !== null && (i === web.item || isShown(parents[i]));
    this.items = web.frames.flatMap((_, i) => (web.item === null || isShown(i) ? [i] : []));
    for (const i of this.items) this.parts.push({ kind: 'item', name: '', item: i === web.item ? null : parents[i], frame: i, web: web.frames[i], avalonia: avalonia.frames[i] });
  }

  differences(): Difference[] {
    for (const item of this.web.item === null ? [null, ...this.items] : this.items) this.compareThings(item);
    this.containers = new Map(this.parts.map((part) => [part, this.containerOf(part)]));
    for (const part of this.parts) this.comparePlace(part);
    return this.found;
  }

  private add(item: number | null, property: string, web: string, avalonia: string): void {
    this.found.push({ ...this.where, state: this.web.state, item: this.nameOf(item), property, web, avalonia });
  }

  private compareThings(item: number | null): void {
    const of = (shot: Shot) => findHidden(tidy(shot.things.map((t, order) => ({ ...t, order })).filter((t) => t.item === item)), shot.things);
    const [web, avalonia] = [of(this.web), of(this.avalonia)];
    const origin = item === null ? { web: { x: 0, y: 0 }, avalonia: { x: 0, y: 0 } } : { web: this.web.frames[item], avalonia: this.avalonia.frames[item] };
    for (const kind of ['box', 'text', 'icon'] as const) {
      const { pairs, extra } = pair(web.filter((t) => t.kind === kind), avalonia.filter((t) => t.kind === kind), origin);
      // What the web hides doesn't have to be on Avalonia.
      for (const t of extra.web.filter((t) => !t.hidden)) this.add(item, `an extra ${summary(t)}`, t.source, 'missing');
      for (const t of extra.avalonia) this.add(item, `an extra ${summary(t)}`, 'missing', t.source);
      const numbered = pairs.filter((p) => !(p.web.kind === 'box' && p.web.ring));
      pairs.forEach((p) => {
        if (p.web.hidden && p.avalonia.hidden) return;
        const ring = p.web.kind === 'box' && p.web.ring;
        const name = ring ? 'focus ring' : p.web.kind === 'text' ? `text "${p.web.text}"` : numbered.length > 1 ? `${kind} ${numbered.indexOf(p) + 1}` : kind;
        this.compareLook(item, name, p);
        this.parts.push({ kind, name, item, size: p.web.kind === 'text' && p.avalonia.kind === 'text' ? { web: p.web.size, avalonia: p.avalonia.size } : undefined, web: extent(p.web), avalonia: extent(p.avalonia) });
      });
    }
  }

  private compareLook(item: number | null, name: string, { web, avalonia }: Pair<Placed>): void {
    const check = (property: string, same: boolean, show: Pair<string>) => {
      if (!same) this.add(item, `${name} ${property}`, show.web, show.avalonia);
    };
    const exact = (property: string, a: number, b: number) => check(property, near(a, b, EXACT), { web: size(a), avalonia: size(b) });
    const colour = (property: string, a: Rgba | null, b: Rgba | null) => check(property, sameColour(a, b), { web: colourName(a), avalonia: colourName(b) });
    const flag = (property: string, a: boolean, b: boolean) => check(property, a === b, { web: a ? 'yes' : 'no', avalonia: b ? 'yes' : 'no' });

    flag('hidden behind another part', !!web.hidden, !!avalonia.hidden);
    flag('cut off', web.cut, avalonia.cut);
    if (web.kind === 'box' && avalonia.kind === 'box') {
      const [edge, other] = [web.edges[0], avalonia.edges[0]];
      colour('fill', web.fill, avalonia.fill);
      exact('border width', edge?.width ?? 0, other?.width ?? 0);
      if (edge && other) colour('border colour', edge.colour, other.colour);
      check('radius', web.radius.every((r, i) => near(r, avalonia.radius[i], EXACT)), { web: corners(web.radius), avalonia: corners(avalonia.radius) });
      check('shadow', sameShadows(web.shadows, avalonia.shadows), { web: shadowNames(web.shadows), avalonia: shadowNames(avalonia.shadows) });
    } else if (web.kind === 'text' && avalonia.kind === 'text') {
      check('words', web.text === avalonia.text, { web: `"${web.text}"`, avalonia: `"${avalonia.text}"` });
      exact('size', web.size, avalonia.size);
      check('weight', web.weight === avalonia.weight || WEIGHTS.get(web.weight) === avalonia.weight, { web: String(web.weight), avalonia: String(avalonia.weight) });
      check('family', web.family === avalonia.family, { web: web.family, avalonia: avalonia.family });
      colour('colour', web.colour, avalonia.colour);
      flag('italic', web.italic, avalonia.italic);
      flag('underline', web.underline, avalonia.underline);
      check('width', Math.abs(web.w - avalonia.w) < SIZE, { web: size(web.w), avalonia: size(avalonia.w) });
    } else if (web.kind === 'icon' && avalonia.kind === 'icon') {
      // What a drawing does with its colour is its own business, such as a paler track.
      const same = avalonia.drawing ? !web.colours.length || avalonia.colours.some((c) => web.colours.some((d) => sameColour(c, d))) : web.colours.every((c) => avalonia.colours.some((d) => sameColour(c, d))) && avalonia.colours.every((c) => web.colours.some((d) => sameColour(c, d)));
      check('colour', same, { web: web.colours.map(colourName).join(' and ') || 'none', avalonia: avalonia.colours.map(colourName).join(' and ') || 'none' });
      if (web.ink && avalonia.ink) {
        const [a, b] = [inkOf(web), inkOf(avalonia)];
        check('drawn area', a.every((v, i) => near(v, b[i], INK)), { web: inkName(a), avalonia: inkName(b) });
      }
    }
  }

  /**
   * Compares a part's size, and on each axis its distance to what is nearest: a part beside it, or the edge of the box
   * or item around it. The rest follows from the sizes, and takes up what the parts in between were rounded by.
   */
  private comparePlace(part: Part): void {
    const container = this.containers.get(part)!;
    // A box as large as its item would repeat the item's own difference, and so would its place.
    if (part.kind === 'box' && sameRect(part.web, container.web) && sameRect(part.avalonia, container.avalonia)) return;
    const say = (property: string, { web, avalonia }: Pair<number>) => {
      if (Math.abs(web - avalonia) >= SIZE) this.add(part.frame ?? part.item, part.name ? `${part.name} ${property}` : property, size(web), size(avalonia));
    };
    if (part.kind !== 'text') {
      say('height', { web: part.web.h, avalonia: part.avalonia.h });
      say('width', { web: part.web.w, avalonia: part.avalonia.w });
    }
    // Where an item is on the page is compared at rest.
    if (this.web.item !== null && part.frame === this.web.item) return;
    for (const space of this.spaces(part, container, 'x', 'w')) say(space.before ? 'space on the left' : 'space on the right', space);
    const vertical = this.spaces(part, container, 'y', 'h');
    if (part.kind !== 'text') {
      for (const space of vertical) say(space.before ? 'space above' : 'space below', space);
    } else {
      const above = this.side(part, container, 'y', 'h', true);
      say('baseline', { web: above.web + ABOVE * part.size!.web, avalonia: above.avalonia + ABOVE * part.size!.avalonia });
    }
  }

  /** The spaces to compare on one axis: the smaller of the two beside a part, and for the parts at the ends of a row the smaller of the two spaces around the row. */
  private spaces(part: Part, container: Part, at: 'x' | 'y', length: 'w' | 'h'): Space[] {
    const [before, after] = [this.side(part, container, at, length, true), this.side(part, container, at, length, false)];
    const near = Math.abs(before.web) <= Math.abs(after.web) ? before : after;
    const row = [part, ...this.beside(part, container, at)].map((p) => p.web);
    const ends = [Math.min(...row.map((r) => r[at])) - container.web[at], container.web[at] + container.web[length] - Math.max(...row.map((r) => r[at] + r[length]))];
    const edge = ends[0] <= ends[1] ? before : after;
    return [near, ...(edge !== near && !edge.to ? [edge] : [])].filter((space) => {
      if (!space.to) return true;
      // The other part measures the same space.
      const key = `${at} ${[part, space.to].map((p) => this.parts.indexOf(p)).sort((a, b) => a - b)}`;
      return !this.measured.has(key) && this.measured.add(key);
    });
  }

  /** The parts of a container in one row. Its own background fills it, so that is beside nothing. */
  private beside(part: Part, container: Part, at: 'x' | 'y'): Part[] {
    return this.parts.filter((p) => p !== part && this.containers.get(p) === container && !sameRect(p.web, container.web) && overlaps(p.web, part.web, at === 'x' ? 'y' : 'x'));
  }

  /** The space before or after a part, to the next part or else to the edge of the container. */
  private side(part: Part, container: Part, at: 'x' | 'y', length: 'w' | 'h', before: boolean): Space {
    const start = (r: Rect) => r[at];
    const end = (r: Rect) => r[at] + r[length];
    const beside = this.beside(part, container, at);
    const to = before
      ? beside.filter((p) => end(p.web) <= start(part.web) + SIZE / 2).sort((a, b) => end(b.web) - end(a.web))[0]
      : beside.filter((p) => start(p.web) >= end(part.web) - SIZE / 2).sort((a, b) => start(a.web) - start(b.web))[0];
    const space = (side: 'web' | 'avalonia') => (before
      ? start(part[side]) - (to ? end(to[side]) : start(container[side]))
      : (to ? start(to[side]) : end(container[side])) - end(part[side]));
    return { before, to, web: space('web'), avalonia: space('avalonia') };
  }

  /** The smallest box around a part, or else the item or the page it is in. */
  private containerOf(part: Part): Part {
    const frame = this.parts.find((p) => p.frame !== undefined && p.frame === part.item) ?? this.page;
    return this.parts
      .filter((p) => p.kind === 'box' && p.item === part.item && p !== part && inside(part.web, p.web) && area(p.web) > area(part.web) && area(p.web) < area(frame.web))
      .reduce((best, p) => (area(p.web) < area(best.web) ? p : best), frame);
  }
}

/** A thing with its place in the order of painting, and whether something painted later covers it. */
type Placed<T extends Thing = Thing> = T & { order?: number; hidden?: boolean };

/** Marks what an opaque box that is painted later covers completely. */
function findHidden(things: Placed[], painted: Thing[]): Placed[] {
  const covers = painted.flatMap((t, order) => (t.kind === 'box' && t.fill?.[3] === 1 ? [{ box: withRoundCorners(t), seen: inSight(t), order }] : []));
  return things.map((t) => ({ ...t, hidden: covers.some(({ box, seen, order }) => order > t.order! && inside(inSight(t), seen) && isCovered(inSight(t), box)) }));
}

/** The part of a thing that isn't clipped. */
function inSight(t: Thing): Rect {
  const r = extent(t);
  if (!t.clip) return r;
  const [x, y] = [Math.max(r.x, t.clip.x), Math.max(r.y, t.clip.y)];
  return { x, y, w: Math.max(0, Math.min(r.x + r.w, t.clip.x + t.clip.w) - x), h: Math.max(0, Math.min(r.y + r.h, t.clip.y + t.clip.h) - y) };
}

/** Whether a rectangle is inside a box, its round corners included. */
function isCovered(r: Rect, box: Box): boolean {
  if (!inside(r, box)) return false;
  const [left, top, right, bottom] = [r.x - box.x, r.y - box.y, box.x + box.w - r.x - r.w, box.y + box.h - r.y - r.h];
  return [[left, top], [right, top], [right, bottom], [left, bottom]].every(([x, y], i) => {
    const radius = box.radius[i];
    return x >= radius || y >= radius || Math.hypot(radius - x, radius - y) <= radius + 0.5;
  });
}

/** Joins and splits what one side paints, so that the two sides list the same things for the same look. */
function tidy(things: Placed[]): Placed[] {
  return [...joinText(things.filter((t) => t.kind === 'text')), ...joinBoxes(things.filter((t) => t.kind === 'box')).flatMap(splitEdges), ...things.filter((t) => t.kind === 'icon')];
}

/** Pieces of a paragraph that follow each other on a line in one style are one text, however they were written. So are pieces that touch, such as the two halves of a name that is cut in its middle. */
function joinText(texts: Placed<Text>[]): Placed<Text>[] {
  const joined: Placed<Text>[] = [];
  for (const t of texts) {
    const last = joined.at(-1);
    const gap = last ? t.x - (last.x + last.w) : 0;
    const same = last && (last.block === t.block || gap < 0.5) && near(last.baseline, t.baseline, 0.5) && gap > -0.5 && near(last.size, t.size, EXACT) && last.weight === t.weight
      && last.family === t.family && last.italic === t.italic && last.underline === t.underline && sameColour(last.colour, t.colour);
    if (same) joined[joined.length - 1] = { ...last, text: `${last.text}${gap > t.size / 10 ? ' ' : ''}${t.text}`, w: t.x + t.w - last.x, cut: last.cut || t.cut };
    else joined.push({ ...t, text: t.text.replace(/\s+/g, ' ') });
  }
  return joined;
}

/** Boxes of the same place and corners are one: Avalonia often draws the fill and the edge apart. */
function joinBoxes(boxes: Placed<Box>[]): Placed<Box>[] {
  const joined: Placed<Box>[] = [];
  for (const box of boxes.map(withRoundCorners).map(withInsetEdge)) {
    const i = joined.findIndex((b) => near(b.x, box.x, 0.1) && near(b.y, box.y, 0.1) && near(b.w, box.w, 0.1) && near(b.h, box.h, 0.1)
      && b.radius.every((r, k) => near(r, box.radius[k], EXACT)) && !(hasEdge(b) && hasEdge(box)));
    if (i < 0) joined.push(box);
    // A later box of the same size hides the edge under it.
    else joined[i] = { ...joined[i], order: box.order, fill: over(box.fill, joined[i].fill), edges: hasEdge(box) || box.fill?.[3] === 1 ? box.edges : joined[i].edges, shadows: [...joined[i].shadows, ...box.shadows], cut: joined[i].cut || box.cut };
  }
  return joined.map(withoutHiddenEdge).filter((b) => b.fill || hasEdge(b) || b.shadows.length);
}

const hasEdge = (box: Box) => box.edges.some(isDrawn);
const isDrawn = (edge: Edge) => edge.width > 0 && edge.colour[3] > 0;

/** A radius can't be larger than half of the box. */
function withRoundCorners<T extends Box>(box: T): T {
  const most = Math.min(box.w, box.h) / 2;
  return { ...box, radius: box.radius.map((r) => Math.min(r, most)) };
}

/** An inset shadow without offset or blur is how the CSS draws an edge that takes no space. */
function withInsetEdge<T extends Box>(box: T): T {
  const ring = box.shadows.find((s) => s.inset && !s.x && !s.y && !s.blur && s.spread > 0);
  if (!ring || hasEdge(box)) return box;
  const edge = { width: ring.spread, colour: ring.colour };
  return { ...box, edges: [edge, edge, edge, edge], shadows: box.shadows.filter((s) => s !== ring) };
}

/** An edge in the colour of the fill under it can't be seen. */
function withoutHiddenEdge<T extends Box>(box: T): T {
  return { ...box, edges: box.edges.map((e) => (box.fill?.[3] === 1 && sameColour(e.colour, box.fill) ? { ...e, width: 0 } : e)) };
}

/** Turns an edge that isn't the same all around into lines, because the other side may draw a line of its own. A box has one edge, or none, after this. */
function splitEdges(box: Placed<Box>): Placed<Box>[] {
  const [top, right, bottom, left] = box.edges;
  if (!hasEdge(box)) return [{ ...box, edges: [] }];
  if ([right, bottom, left].every((e) => isDrawn(e) && near(e.width, top.width, EXACT) && sameColour(e.colour, top.colour))) return [{ ...box, edges: [top] }];
  const line = (edge: Edge, rect: Rect): Placed<Box>[] => (isDrawn(edge) ? [{ ...box, ...rect, source: `${box.source} edge`, fill: edge.colour, edges: [], radius: [0, 0, 0, 0], shadows: [] }] : []);
  return [
    ...(box.fill || box.shadows.length ? [{ ...box, edges: [] }] : []),
    ...line(top, { x: box.x, y: box.y, w: box.w, h: top.width }),
    ...line(right, { x: box.x + box.w - right.width, y: box.y, w: right.width, h: box.h }),
    ...line(bottom, { x: box.x, y: box.y + box.h - bottom.width, w: box.w, h: bottom.width }),
    ...line(left, { x: box.x, y: box.y, w: left.width, h: box.h }),
  ];
}

/** Pairs the things of one kind that are nearest to each other in place, size and words, whatever order they are painted in. */
function pair(web: Placed[], avalonia: Placed[], origin: Pair<{ x: number; y: number }>): { pairs: Pair<Placed>[]; extra: { web: Placed[]; avalonia: Placed[] } } {
  const distance = (a: Placed, b: Placed) => {
    const [p, q] = [extent(a), extent(b)];
    return Math.abs(p.x - origin.web.x - (q.x - origin.avalonia.x)) + Math.abs(p.y - origin.web.y - (q.y - origin.avalonia.y)) + Math.abs(p.w - q.w) + Math.abs(p.h - q.h)
      + (a.kind === 'text' && b.kind === 'text' && a.text !== b.text ? 1000 : 0) + (a.hidden !== b.hidden ? 500 : 0);
  };
  const candidates = web.flatMap((a) => avalonia.map((b) => ({ web: a, avalonia: b, distance: distance(a, b) }))).sort((a, b) => a.distance - b.distance);
  const partner = new Map<Placed, Placed>();
  const taken = new Set<Placed>();
  for (const c of candidates) {
    if (partner.has(c.web) || taken.has(c.avalonia)) continue;
    partner.set(c.web, c.avalonia);
    taken.add(c.avalonia);
  }
  return {
    pairs: web.flatMap((t) => (partner.has(t) ? [{ web: t, avalonia: partner.get(t)! }] : [])),
    extra: { web: web.filter((t) => !partner.has(t)), avalonia: avalonia.filter((t) => !taken.has(t)) },
  };
}

/** How much of a text's size is above its baseline, near enough. Both sides use it, so it cancels out. */
const ABOVE = 0.75;

/** The place of a thing. A text is taken from its baseline and size, because the sides give its line another height. */
const extent = (t: Thing): Rect => (t.kind === 'text' ? { x: t.x, w: t.w, y: t.baseline - t.size * ABOVE, h: t.size } : { x: t.x, y: t.y, w: t.w, h: t.h });

const near = (a: number, b: number, most: number) => Math.abs(a - b) <= most + 1e-9;
const area = (r: Rect) => r.w * r.h;
const sameRect = (a: Rect, b: Rect) => near(a.x, b.x, 0.5) && near(a.y, b.y, 0.5) && near(a.w, b.w, 0.5) && near(a.h, b.h, 0.5);
const inside = (a: Rect, b: Rect) => a.x >= b.x - 0.5 && a.y >= b.y - 0.5 && a.x + a.w <= b.x + b.w + 0.5 && a.y + a.h <= b.y + b.h + 0.5;

function overlaps(a: Rect, b: Rect, axis: 'x' | 'y'): boolean {
  const length = axis === 'x' ? 'w' : 'h';
  return Math.min(a[axis] + a[length], b[axis] + b[length]) - Math.max(a[axis], b[axis]) > 0.5;
}

function sameColour(a: Rgba | null, b: Rgba | null): boolean {
  if (!a?.[3] || !b?.[3]) return !a?.[3] && !b?.[3];
  return [0, 1, 2].every((i) => near(a[i], b[i], COLOUR)) && near(a[3] * 255, b[3] * 255, COLOUR);
}

/** One colour painted over another. */
function over(top: Rgba | null, bottom: Rgba | null): Rgba | null {
  if (!top || !bottom) return top ?? bottom;
  const alpha = top[3] + bottom[3] * (1 - top[3]);
  const mix = (i: number) => (top[i] * top[3] + bottom[i] * bottom[3] * (1 - top[3])) / alpha;
  return [mix(0), mix(1), mix(2), alpha];
}

function sameShadows(a: Shadow[], b: Shadow[]): boolean {
  return a.length === b.length && a.every((s, i) => s.inset === b[i].inset && (['x', 'y', 'blur', 'spread'] as const).every((k) => near(s[k], b[i][k], EXACT)) && sameColour(s.colour, b[i].colour));
}

/** Where the drawing starts in its icon, and how large it is. */
const inkOf = (icon: Icon) => [icon.ink!.x - icon.x, icon.ink!.y - icon.y, icon.ink!.w, icon.ink!.h];
const inkName = ([x, y, w, h]: number[]) => `${size(w)} by ${size(h)} at ${size(x)}, ${size(y)}`;
const size = (value: number) => `${Math.round(value * 100) / 100}px`;
const corners = (radius: number[]) => (radius.every((r) => r === radius[0]) ? size(radius[0]) : radius.map(size).join(' '));
const hex = (value: number) => Math.round(value).toString(16).padStart(2, '0');
const colourName = (c: Rgba | null) => (c?.[3] ? `#${c.slice(0, 3).map(hex).join('')}${c[3] < 1 ? hex(c[3] * 255) : ''}` : 'none');
const shadowNames = (shadows: Shadow[]) => shadows.map((s) => `${s.inset ? 'inset ' : ''}${[s.x, s.y, s.blur, s.spread].map(size).join(' ')} ${colourName(s.colour)}`).join(', ') || 'none';

function summary(t: Thing): string {
  if (t.kind === 'text') return `text "${t.text}"`;
  return `${t.kind} of ${size(t.w)} by ${size(t.h)}${t.kind === 'box' && t.fill ? ` filled with ${colourName(t.fill)}` : ''}`;
}

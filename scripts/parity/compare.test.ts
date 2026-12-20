import { test } from 'node:test';
import assert from 'node:assert/strict';
import { accept, compare, describe } from './compare.ts';
import type { Box, Edge, Icon, Item, Measurement, Rgba, Shadow, Text, Thing } from './measurement.ts';

const INK: Rgba = [24, 24, 27, 1];
const INDIGO: Rgba = [79, 70, 216, 1];
const MAGENTA: Rgba = [176, 39, 159, 1];
const shadow: Shadow = { inset: false, x: 0, y: 8, blur: 24, spread: -4, colour: [0, 0, 0, 0.12] };
const edge = (width: number, colour = INK): Edge => ({ width, colour });
const all = (e: Edge): Edge[] => [e, e, e, e];
const NONE = all(edge(0));

const box = (x: number, y: number, w: number, h: number, more: Partial<Box> = {}): Box =>
  ({ kind: 'box', item: 0, source: 'box', cut: false, x, y, w, h, fill: INDIGO, edges: NONE, radius: [6, 6, 6, 6], shadows: [], ...more });
const text = (words: string, x: number, w: number, baseline: number, more: Partial<Text> = {}): Text =>
  ({ kind: 'text', item: 0, source: 'text', cut: false, text: words, x, w, y: baseline - 11, h: 15, baseline, colour: INK, size: 13, weight: 600, family: 'Archivo', italic: false, underline: false, block: 1, ...more });
const icon = (x: number, y: number, size: number, colours: Rgba[] = [INK]): Icon => ({ kind: 'icon', item: 0, source: 'icon', cut: false, x, y, w: size, h: size, colours });

const item = (name: string, more: Partial<Item> = {}): Item => ({ name, parent: null, enabled: true, stops: 0, rows: 0, labels: [], ...more });

/** A page with one item of 100 by 32 at 24, 24. */
const page = (things: Thing[], frame = { x: 24, y: 24, w: 100, h: 32 }): Measurement =>
  ({ items: [item('Save')], shots: [{ item: null, state: 'at rest', frames: [frame], things }], labels: [], problems: [] });

const found = (web: Measurement, avalonia: Measurement) => compare({ component: 'Button', theme: 'light' }, web, avalonia).map((d) => `${d.property}: ${d.web} / ${d.avalonia}`);

const button = (more: Partial<Box> = {}, label: Partial<Text> = {}) => [box(24, 24, 100, 32, more), icon(36, 32, 16), text('Save', 58, 54, 44, label)];

test('the same look has no differences', () => {
  assert.deepEqual(found(page(button()), page(button())), []);
});

test('layout rounded by less than a pixel is the same', () => {
  const rounded = page([box(24, 24, 100.9, 32.4), icon(36.5, 32, 16), text('Save', 58.6, 54.3, 44.8)], { x: 24, y: 24, w: 100.9, h: 32.4 });
  assert.deepEqual(found(page(button()), rounded), []);
});

test('one pixel more height, width or inset is a difference', () => {
  assert.deepEqual(found(page(button()), page([box(24, 24, 100, 33), icon(36, 32, 16), text('Save', 58, 54, 44)], { x: 24, y: 24, w: 100, h: 33 })), ['height: 32px / 33px']);
  assert.deepEqual(found(page(button()), page([box(24, 24, 102, 32), icon(37, 32, 16), text('Save', 59, 54, 44)], { x: 24, y: 24, w: 102, h: 32 })), ['width: 100px / 102px', 'icon space on the left: 12px / 13px']);
  assert.deepEqual(found(page(button()), page([...button().slice(0, 2), text('Save', 60, 54, 44)])), ['text "Save" space on the left: 6px / 8px']);
  assert.deepEqual(found(page(button()), page([...button().slice(0, 2), text('Save', 58, 54, 45)])), ['text "Save" baseline: 20px / 21px']);
  assert.deepEqual(found(page(button()), page([...button().slice(0, 2), text('Save', 58, 56, 44)])), ['text "Save" width: 54px / 56px']);
});

test('a row that is shifted as a whole is found', () => {
  assert.deepEqual(found(page(button()), page([box(24, 24, 100, 32), icon(40, 32, 16), text('Save', 62, 54, 44)])), ['icon space on the left: 12px / 16px']);
});

test('a place is measured from what is nearest, so a shift does not repeat', () => {
  const row = (x: number) => page([box(24, 24, 10, 10), box(x, 24, 10, 10), box(x + 20, 24, 10, 10)], { x: 24, y: 24, w: 100, h: 10 });
  assert.deepEqual(found(row(40), row(43)), ['box 2 space on the left: 6px / 9px']);
});

test('the background of an item is not beside the items inside it', () => {
  const row = (first: [x: number, w: number], second: [x: number, w: number]): Measurement => ({
    items: [item('Dialog'), item('Keep', { parent: 0 }), item('Delete', { parent: 0 })],
    shots: [{
      item: null, state: 'at rest', things: [box(24, 24, 200, 60)],
      frames: [{ x: 24, y: 24, w: 200, h: 60 }, ...[first, second].map(([x, w]) => ({ x, y: 40, w, h: 32 }))],
    }],
    labels: [], problems: [],
  });
  // At the right, so the rounded widths of both add up on the left, where nothing is.
  assert.deepEqual(found(row([64, 40], [112, 92]), row([62.8, 40.6], [111.4, 92.6])), []);
  assert.deepEqual(found(row([64, 40], [112, 92]), row([62, 40], [110, 92])), ['space on the right: 20px / 22px']);
});

test('the look of a box is compared', () => {
  const differs = (more: Partial<Box>, web: Partial<Box> = {}) => found(page(button(web)), page(button(more)));
  assert.deepEqual(differs({ fill: [79, 70, 219, 1] }), ['box fill: #4f46d8 / #4f46db']);
  assert.deepEqual(differs({ fill: [81, 68, 218, 1] }), []);
  assert.deepEqual(differs({ fill: null, edges: all(edge(1)) }, { edges: all(edge(1)) }), ['box fill: #4f46d8 / none']);
  assert.deepEqual(differs({ radius: [4, 6, 6, 6] }), ['box radius: 6px / 4px 6px 6px 6px']);
  assert.deepEqual(differs({ edges: all(edge(1)) }), ['box border width: 0px / 1px']);
  assert.deepEqual(differs({ edges: all(edge(1, MAGENTA)) }, { edges: all(edge(1)) }), ['box border colour: #18181b / #b0279f']);
  // An edge in the colour of the fill can't be seen.
  assert.deepEqual(differs({ edges: all(edge(1, INDIGO)) }), []);
  assert.deepEqual(differs({ shadows: [shadow] }), ['box shadow: none / 0px 8px 24px -4px #0000001f']);
  assert.deepEqual(differs({ shadows: [{ ...shadow, y: 9 }] }, { shadows: [shadow] }).length, 1);
  assert.deepEqual(differs({ cut: true }), ['box cut off: no / yes']);
});

test('a circle is a box whose radius is half its size', () => {
  const square = (r: number) => page([box(24, 24, 16, 16, { radius: [r, r, r, r] })], { x: 24, y: 24, w: 16, h: 16 });
  assert.deepEqual(found(square(2), square(8)), ['box radius: 2px / 8px']);
  assert.deepEqual(found(square(999), square(8)), []);
});

test('the look of a text and the colour of an icon are compared', () => {
  const differs = (more: Partial<Text>, web: Partial<Text> = {}) => found(page(button({}, web)), page(button({}, more)));
  assert.deepEqual(differs({ size: 14 }), ['text "Save" size: 13px / 14px']);
  assert.deepEqual(differs({ weight: 700 }), ['text "Save" weight: 600 / 700']);
  assert.deepEqual(differs({ weight: 700 }, { weight: 650 }), []);
  assert.deepEqual(differs({ weight: 650 }, { weight: 650 }), []);
  assert.deepEqual(differs({ weight: 650 }, { weight: 700 }), ['text "Save" weight: 700 / 650']);
  assert.deepEqual(differs({ family: 'Inter' }), ['text "Save" family: Archivo / Inter']);
  assert.deepEqual(differs({ colour: INDIGO }), ['text "Save" colour: #18181b / #4f46d8']);
  assert.deepEqual(differs({ underline: true }), ['text "Save" underline: no / yes']);
  assert.deepEqual(differs({ italic: true }), ['text "Save" italic: no / yes']);
  assert.deepEqual(differs({ text: 'Keep' }), ['text "Save" words: "Save" / "Keep"']);
  assert.deepEqual(found(page([icon(36, 32, 16)]), page([icon(36, 32, 16, [INDIGO])])), ['icon colour: #18181b / #4f46d8']);
  assert.deepEqual(found(page([icon(36, 32, 16, [INK, INDIGO])]), page([icon(36, 32, 16, [INK])])).length, 1);
});

test('something that only one side paints is found, in and outside the items', () => {
  const line = box(130, 28, 1, 24, { item: null, radius: [0, 0, 0, 0] });
  assert.deepEqual(found(page(button()), page([...button(), icon(100, 32, 16)])), ['an extra icon of 16px by 16px: missing / icon']);
  assert.deepEqual(found(page([...button(), line]), page(button())), ['an extra box of 1px by 24px filled with #4f46d8: box / missing']);
  assert.deepEqual(found(page([...button(), line]), page([...button(), { ...line, x: 132 }])), ['space on the right: 6px / 8px']);
});

test('another number of items, or an item inside another, is found', () => {
  const two: Measurement = { ...page([]), items: [item('a'), item('b')], shots: [{ item: null, state: 'at rest', frames: [{ x: 0, y: 0, w: 9, h: 9 }, { x: 1, y: 1, w: 3, h: 3 }], things: [] }] };
  assert.deepEqual(found(page([]), two), ['number of items: 1 (Save) / 2 (a, b)']);
  assert.deepEqual(found(two, { ...two, items: [two.items[0], item('b', { parent: 0 })] }), ['place: in outside the items / in a']);
});

test('an item in another place is still compared, from the page', () => {
  const tree = (parent: number | null, x: number, fill: Rgba): Measurement => ({
    items: [item('src', { parent: null }), item('cart.ts', { parent })],
    shots: [{ item: null, state: 'at rest', frames: [{ x: 24, y: 24, w: 200, h: 28 }, { x, y: 52, w: 100, h: 28 }], things: [box(x, 52, 100, 28, { item: 1, fill })] }],
    labels: [], problems: [],
  });
  const place = 'place: in outside the items / in src';
  assert.deepEqual(found(tree(null, 24, INDIGO), tree(0, 24, INDIGO)), [place]);
  assert.deepEqual(found(tree(null, 24, INDIGO), tree(0, 30, MAGENTA)), [place, 'box fill: #4f46d8 / #b0279f', 'space on the left: 24px / 30px']);
});

test('a name that is cut in its middle is one text', () => {
  const halves = [text('PaymentMethod', 58, 40, 44, { cut: true }), text('Cards.tsx', 98, 50, 44, { block: 2 })];
  const whole = [text('PaymentMethodCards.tsx', 58, 90, 44, { cut: true })];
  assert.deepEqual(found(page(halves), page(whole)), []);
  // Two texts with space between them stay two.
  assert.notDeepEqual(found(page([halves[0], { ...halves[1], x: 102, w: 46 }]), page(whole)), []);
});

test('what a side could not measure is a difference', () => {
  assert.deepEqual(found(page([]), { ...page([]), problems: ['Chart draws itself'] }), ['measurement: measured / Chart draws itself']);
});

test('the states of an item are compared, without repeating what differs at rest', () => {
  const used = (look: Partial<Box>, hover: Partial<Box>): Measurement => {
    const rest = page(button(look));
    return { ...rest, shots: [...rest.shots, { ...rest.shots[0], item: 0, state: 'hover', things: button({ ...look, ...hover }) }] };
  };
  const states = (a: Measurement, b: Measurement) => compare({ component: 'Button', theme: 'light' }, a, b).map((d) => `${d.state}, ${d.property}`);
  assert.deepEqual(states(used({}, { fill: INK }), used({}, { fill: INK })), []);
  assert.deepEqual(states(used({}, { fill: INK }), used({}, {})), ['hover, box fill']);
  assert.deepEqual(states(used({}, {}), used({ fill: INK }, {})), ['at rest, box fill']);
});

test('an item that is enabled, named or can take focus on one side only is found', () => {
  const as = (more: Partial<Item>): Measurement => ({ ...page(button()), items: [item('Save', more)] });
  assert.deepEqual(found(as({ enabled: false }), as({})), ['enabled: no / yes']);
  assert.deepEqual(found(as({ stops: 1 }), as({})), ['number of keyboard stops: 1 / 0']);
  assert.deepEqual(found(as({}), as({ stops: 1 })), ['number of keyboard stops: 0 / 1']);
  assert.deepEqual(found(as({ labels: ['Close'] }), as({ labels: ['Shut'] })), ['accessible name: "Close" / "Shut"']);
  assert.deepEqual(found(as({}), as({ labels: ['Shut'] })), []);
  assert.deepEqual(found({ ...as({}), labels: ['Tools'] }, as({})), ['accessible name: "Tools" / none']);
});

test('a drawing has one of the colours of the icon', () => {
  const [web, drawing] = [icon(36, 32, 16, [INK, INDIGO]), { ...icon(36, 32, 16, [INDIGO]), drawing: true }];
  assert.deepEqual(found(page([web]), page([drawing])), []);
  assert.deepEqual(found(page([icon(36, 32, 16)]), page([drawing])), ['icon colour: #18181b / #4f46d8']);
});

test('a fill and an edge drawn apart are one box', () => {
  const apart = [box(24, 24, 100, 32), box(24, 24, 100, 32, { fill: null, edges: all(edge(1)) })];
  assert.deepEqual(found(page([box(24, 24, 100, 32, { edges: all(edge(1)) })]), page(apart)), []);
  const inset = box(24, 24, 100, 32, { shadows: [{ inset: true, x: 0, y: 0, blur: 0, spread: 1, colour: INK }] });
  assert.deepEqual(found(page([inset]), page(apart)), []);
});

test('an edge on one side is the same as a line', () => {
  const square = { radius: [0, 0, 0, 0] };
  const tab = box(24, 24, 100, 32, { fill: null, edges: [edge(0), edge(0), edge(2), edge(0)] });
  assert.deepEqual(found(page([tab]), page([box(24, 54, 100, 2, { fill: INK, ...square })])), []);
  assert.deepEqual(found(page([tab]), page([box(24, 53, 100, 2, { fill: INK, ...square })])), ['box space below: 0px / 1px']);
});

test('pieces of a paragraph in one style are one text, and another style is another', () => {
  const pieces = [text('one', 24, 20, 40), text('two', 48, 20, 40)];
  assert.deepEqual(found(page([text('one two', 24, 44, 40)]), page(pieces)), []);
  assert.equal(found(page([text('one two', 24, 44, 40)]), page([pieces[0], { ...pieces[1], weight: 700 }])).length, 3);
  assert.equal(found(page([text('one two', 24, 44, 40)]), page([pieces[0], { ...pieces[1], block: 2 }])).length, 3);
});

test('the order in which things beside each other are painted does not matter', () => {
  const [edge, picture, label] = button();
  assert.deepEqual(found(page([edge, picture, label]), page([edge, label, picture])), []);
});

test('a difference names the component, theme, state, item, property and both values', () => {
  const [d] = compare({ component: 'Button', theme: 'dark' }, page(button()), page(button({ radius: [4, 4, 4, 4] })));
  assert.equal(describe(d), 'Button, dark, at rest, Save: box radius is 6px on the web and 4px on Avalonia');
});

test('a listed difference is accepted while it is the same one', () => {
  const differences = compare({ component: 'Button', theme: 'dark' }, page(button()), page(button({ radius: [4, 4, 4, 4] })));
  const listed = { item: 'Save', property: 'box radius', web: '6px', avalonia: '4px', reason: 'Because.' };
  assert.deepEqual(accept(differences, [listed]), { left: [], unused: [] });
  assert.deepEqual(accept(differences, [{ ...listed, avalonia: '5px' }]), { left: differences, unused: [{ ...listed, avalonia: '5px' }] });
  assert.equal(accept(differences, [{ ...listed, theme: 'light' }]).left.length, 1);
  assert.deepEqual(accept([], [listed]).unused, [listed]);
});

test('a part that a later opaque box covers is found', () => {
  const [mark, cover] = [box(28, 28, 8, 8, { fill: INK }), box(24, 24, 16, 16, { fill: INDIGO })];
  const hidden = ['box 2 hidden behind another part: no / yes'];
  assert.deepEqual(found(page([cover, mark]), page([mark, cover])), hidden);
  assert.deepEqual(found(page([mark, cover]), page([mark, cover])), []);
  // What can't be seen on the web doesn't have to be on Avalonia.
  assert.deepEqual(found(page([mark, cover]), page([cover])), []);
  assert.equal(found(page([cover]), page([mark, cover])).length, 1);
  // Glass and a box that leaves some of it in sight hide nothing.
  const glass = { ...cover, fill: [79, 70, 216, 0.5] as Rgba };
  assert.deepEqual(found(page([glass, mark]), page([mark, glass])), []);
  const wide = box(10, 28, 60, 8, { fill: INK });
  assert.deepEqual(found(page([cover, wide]), page([wide, cover])), []);
});

test('a box that is cut off covers with the part in sight', () => {
  const clip = { x: 0, y: 0, w: 40, h: 100 };
  const [mark, cover] = [box(28, 28, 8, 8, { fill: INK }), box(24, 24, 60, 16, { fill: INDIGO, cut: true, clip })];
  assert.deepEqual(found(page([cover, mark]), page([mark, cover])), ['box 2 hidden behind another part: no / yes']);
  // Past the clip nothing is covered.
  const beside = box(50, 28, 8, 8, { fill: INK });
  assert.deepEqual(found(page([cover, beside]), page([beside, cover])), []);
  // What sticks out of the same clip is covered as far as it shows.
  const under = box(28, 28, 80, 8, { fill: INK, cut: true, clip });
  assert.deepEqual(found(page([cover, under]), page([under, cover])), ['box 2 hidden behind another part: no / yes']);
});

test('a corner that shows beside a round box is not hidden', () => {
  const [under, round] = [box(24, 24, 15, 15, { fill: INK }), box(24, 24, 16, 16, { fill: INDIGO, radius: [8, 8, 8, 8] })];
  assert.deepEqual(found(page([round, under]), page([under, round])), []);
});

test('an icon draws the same part of its box', () => {
  const drawn = (x: number, w: number) => page([{ ...icon(36, 32, 16), ink: { x: 36 + x, y: 34, w, h: 12 } }]);
  assert.deepEqual(found(drawn(2, 12), drawn(2.5, 12.5)), []);
  assert.deepEqual(found(drawn(2, 12), drawn(0, 16)), ['icon drawn area: 12px by 12px at 2px, 2px / 16px by 12px at 0px, 2px']);
});

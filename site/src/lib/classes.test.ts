import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { BASE, block, indexClasses } from './classes.ts';

const names = (uses: { name: string }[]) => uses.map((u) => u.name);

test('lists BEM blocks, elements and modifiers with their component', () => {
  const { classes } = indexClasses({
    Button: '.pb-btn { color: red; } .pb-btn--primary:hover, .pb-btn:focus-visible { color: blue; }',
    AppShell: '.pb-side { display: flex; }\n.pb-side__item[aria-current="page"] > .pb-icon { color: red; }',
  });
  assert.deepEqual(classes, [
    { name: 'pb-btn', components: ['Button'] },
    { name: 'pb-btn--primary', components: ['Button'] },
    { name: 'pb-icon', components: ['AppShell'] },
    { name: 'pb-side', components: ['AppShell'] },
    { name: 'pb-side__item', components: ['AppShell'] },
  ]);
});

test('groups a block with its elements and modifiers', () => {
  const { classes } = indexClasses({ A: '.pb-side-toggle {} .pb-side__item {} .pb-side {} .pb-side--wide {}' });
  assert.deepEqual(names(classes), ['pb-side', 'pb-side--wide', 'pb-side__item', 'pb-side-toggle']);
  assert.equal(block('pb-side__item'), 'pb-side');
  assert.equal(block('pb-btn--primary'), 'pb-btn');
});

test('a class in several stylesheets lists each component once, Base included', () => {
  const { classes } = indexClasses({ Tabs: '.pb-icon { x: 1 } .pb-icon.pb-icon { x: 2 }', Button: '.pb-icon {}' }, ['.pb-icon {}']);
  assert.deepEqual(classes, [{ name: 'pb-icon', components: [BASE, 'Button', 'Tabs'] }]);
});

test('ignores comments, strings, url() values and declarations', () => {
  const css = `/* .pb-comment { } */
    .pb-a::before { content: ".pb-string"; background: url(img/.pb-url.png); font: 400 13px/1.5 var(--font-mono); }
    .pb-b { background: url(".pb-quoted.svg") }
    .pb-c { opacity: .5; margin: -.5em; }`;
  assert.deepEqual(names(indexClasses({ X: css }).classes), ['pb-a', 'pb-b', 'pb-c']);
});

test('reads selectors inside at-rules and skips the at-rule preludes', () => {
  const css = `@import url("x.css"); @media (max-width: 899.98px) { .pb-shell .pb-side__item { padding: 0 } }
    @supports (display: grid) { .pb-grid {} }`;
  assert.deepEqual(names(indexClasses({ X: css }).classes), ['pb-grid', 'pb-shell', 'pb-side__item']);
});

test('lists is-* states and data-pb-* attributes apart from the classes', () => {
  const css = '.pb-menu.is-open {} .pb-run.is-ok, .is-fail {} [data-pb-search] .pb-x {} [ data-pb-split="row"] {} [data-state] {} .open {}';
  const index = indexClasses({ Menu: css });
  assert.deepEqual(names(index.classes), ['pb-menu', 'pb-run', 'pb-x']);
  assert.deepEqual(names(index.states), ['is-fail', 'is-ok', 'is-open']);
  assert.deepEqual(index.attributes, [
    { name: 'data-pb-search', components: ['Menu'] },
    { name: 'data-pb-split', components: ['Menu'] },
  ]);
});

test('every component with a stylesheet contributes at least one class', () => {
  const root = new URL('../../../components/', import.meta.url).pathname;
  const sheets: Record<string, string> = {};
  for (const entry of readdirSync(root, { withFileTypes: true })) {
    if (!entry.isDirectory()) continue;
    const dir = join(root, entry.name);
    const files = readdirSync(dir).filter((f) => f.endsWith('.css'));
    if (files.length) sheets[entry.name] = files.map((f) => readFileSync(join(dir, f), 'utf8')).join('\n');
  }
  assert.ok(Object.keys(sheets).length > 20);
  const { classes } = indexClasses(sheets);
  for (const name of Object.keys(sheets)) assert.ok(classes.some((c) => c.components.includes(name)), `${name} defines no pb-* class`);
});

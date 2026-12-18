import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { concatCss, kebab } from './css.ts';
import { tokensCss, type Tokens } from './tokens.ts';

const root = new URL('../../', import.meta.url).pathname;
const tokens: Tokens = JSON.parse(readFileSync(join(root, 'tokens.json'), 'utf8'));

/** Custom properties that don't depend on the theme: sizes, type and component values. */
const properties = new Map([.../:root \{([^}]*)\}/.exec(tokensCss(tokens, '0.0.0'))![1].matchAll(/--([\w-]+): ([^;]+);/g)].map((m) => [m[1], m[2]]));

/** The component each component value belongs to, by custom property name. */
const owners = new Map<string, string>(Object.entries(tokens.component!).flatMap(([c, values]) => values.map((v) => [`${kebab(c)}-${v.name}`, c] as const)));

/** Writes out component values, and the one calc() that became a component value. Other tokens stay as they are. */
function expandComponents(css: string): string {
  return css
    .replace(/var\(--([\w-]+)\)/g, (use, name) => (owners.has(name) ? properties.get(name)! : use))
    .replaceAll('calc(var(--space-3) * 1.5)', `${Number.parseFloat(properties.get('space-3')!) * 1.5}px`)
    .replace(/(?<![\w.])\.(?=\d)/g, '0.');
}

const pieces = (rule: string) => rule.match(/var\(--[\w-]+\)|\s+|[(),:;\/]|[^\s(),:;\/]+/g)!;

/** Whether a rule is the fixture's: a token may replace a literal of its value, but never another token. */
function sameRule(fixture: string, rule: string): boolean {
  const [want, got] = [pieces(fixture), pieces(rule)];
  return want.length === got.length && want.every((w, i) => w === got[i] || (!w.startsWith('var(') && properties.get(/^var\(--([\w-]+)\)$/.exec(got[i])?.[1] ?? '') === w));
}

/** Literal sizes in a component's stylesheet that have a token, as `12px: space-3`. */
function hardCoded(component: string, css: string): string[] {
  const usable = [...properties].filter(([name]) => (owners.get(name) ?? component) === component);
  return [...css.replace(/\/\*[\s\S]*?\*\//g, '').matchAll(/(?<![\w.-])[\d.]+px\b/g)].flatMap(([size]) => {
    const names = usable.filter(([, value]) => value === size).map(([name]) => name);
    return names.length ? [`${size}: ${names.join(', ')}`] : [];
  });
}

/** Rules in source order: comments and @import dropped, whitespace collapsed, split at each top-level `}`. */
function rules(css: string): string[] {
  const text = css.replace(/\/\*[\s\S]*?\*\//g, '').replace(/^@import[^\n]*\n/gm, '');
  const out: string[] = [];
  let depth = 0;
  let start = 0;
  for (let i = 0; i < text.length; i++) {
    if (text[i] === '{') depth++;
    else if (text[i] === '}' && --depth === 0) {
      out.push(text.slice(start, i + 1).replace(/\s+/g, ' ').trim());
      start = i + 1;
    }
  }
  return out;
}

const fixtureRules = rules(expandComponents(readFileSync(join(root, 'scripts/fixtures/artifact-bundle.css'), 'utf8')));

/** The fixture rules a stylesheet still has, in the stylesheet's order. Rules that are not in the fixture are left out. */
const kept = (css: string) => rules(expandComponents(css)).flatMap((rule) => fixtureRules.find((f) => sameRule(f, rule)) ?? []);

test('components.css keeps every fixture rule in order', async () => {
  assert.deepEqual(kept(await concatCss(root)), fixtureRules);
});

test('the order test sees a token swapped for another of the same value', async () => {
  const css = await concatCss(root);
  const button = fixtureRules.find((r) => r.startsWith('.pb-btn {'))!;
  const swapped = css.replace(/(\.pb-btn \{[^}]*gap: )var\(--space-2\)/, '$1var(--radius-l)');
  assert.notEqual(swapped, css);
  assert.equal(properties.get('radius-l'), properties.get('space-2'));
  assert.deepEqual(kept(swapped), fixtureRules.filter((r) => r !== button));
});

test('the order test sees a font family token swapped for one that points to it', async () => {
  const css = await concatCss(root);
  const tip = fixtureRules.find((r) => r.startsWith('.pb-tip {'))!;
  const swapped = css.replace(/(\.pb-tip \{[^}]*)var\(--font-sans\)/, '$1var(--type-app-caption-family)');
  assert.notEqual(swapped, css);
  assert.equal(properties.get('type-app-caption-family'), 'var(--font-sans)');
  assert.deepEqual(kept(swapped), fixtureRules.filter((r) => r !== tip));
});

test('the order test allows rules that are not in the fixture', async () => {
  assert.deepEqual(kept(`.pb-new { gap: 0; }\n${await concatCss(root)}`), fixtureRules);
});

test('components with values in tokens.json use tokens for every size that has one', () => {
  for (const component of Object.keys(tokens.component!)) {
    const file = join(root, 'components', component, `${kebab(component)}.css`);
    if (existsSync(file)) assert.deepEqual(hardCoded(component, readFileSync(file, 'utf8')), [], `${component} hard-codes a size that has a token`);
  }
});

test('a hard-coded size is found by its token', () => {
  assert.deepEqual(hardCoded('Button', '.a { min-height: 40px; width: 41px; padding: 0 var(--space-3); } /* 32px */'), ['40px: control-l, type-title-size']);
  assert.deepEqual(hardCoded('Button', '.a { padding: 0 18px; }'), ['18px: button-side-padding']);
  assert.deepEqual(hardCoded('AppButton', '.a { padding: 0 18px; }'), []);
});

test('every stylesheet is listed once', () => {
  const order: string[] = JSON.parse(readFileSync(join(root, 'components/order.json'), 'utf8'));
  assert.equal(new Set(order).size, order.length, 'duplicate entry in order.json');
  const files = order.map((e) => (e.startsWith('styles/') ? e : `components/${e}/${kebab(e)}.css`));
  for (const f of files) assert.ok(existsSync(join(root, f)), `missing ${f}`);
  const onDisk = [
    ...readdirSync(join(root, 'styles')).filter((f) => f.endsWith('.css')).map((f) => `styles/${f}`),
    ...readdirSync(join(root, 'components'), { withFileTypes: true })
      .filter((d) => d.isDirectory() && existsSync(join(root, 'components', d.name, `${kebab(d.name)}.css`)))
      .map((d) => `components/${d.name}/${kebab(d.name)}.css`),
  ];
  assert.deepEqual([...onDisk].sort(), [...files].sort());
});

test('kebab turns component names into file names', () => {
  assert.equal(kebab('SplitView'), 'split-view');
  assert.equal(kebab('Button'), 'button');
});

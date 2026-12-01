import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { concatCss, kebab } from './css.ts';

const root = new URL('../../', import.meta.url).pathname;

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

test('components.css keeps every rule in order', async () => {
  const fixture = readFileSync(join(root, 'scripts/fixtures/artifact-bundle.css'), 'utf8');
  assert.deepEqual(rules(await concatCss(root)), rules(fixture));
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

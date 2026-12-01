import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { ansiJson, resolveColor, tokensAvalonia, tokensCss, tokensModule, type Tokens } from './tokens.ts';

const tokens: Tokens = JSON.parse(readFileSync(new URL('../../tokens.json', import.meta.url), 'utf8'));
const css = tokensCss(tokens, '0.1.0');
const axaml = tokensAvalonia(tokens, '0.1.0');
const mod = tokensModule(tokens, '0.1.0');

/** The block of the Light or Dark theme dictionary. */
function axamlTheme(key: 'Light' | 'Dark'): string {
  const start = axaml.indexOf(`<ResourceDictionary x:Key="${key}">`);
  return axaml.slice(start, axaml.indexOf('</ResourceDictionary>', start));
}

/** The body of the CSS block that starts with `selector {`. */
function cssBlock(selector: string): string {
  const start = css.indexOf(`${selector} {`);
  assert.notEqual(start, -1, `no block for ${selector}`);
  return css.slice(start, css.indexOf('}', start));
}

async function loadModule(): Promise<{ tokens: any; ansi: { light: string[]; dark: string[] }; brandRamp: Record<number, string> }> {
  return import(`data:text/javascript,${encodeURIComponent(mod.js)}`);
}

test('alias becomes var() in css', () => {
  assert.match(css, /--diff-add: var\(--signal-ok-tint\);/);
  assert.match(css, /--code-comment: var\(--ink-muted\);/);
  assert.doesNotMatch(css, /: \{/);
});

test('alias resolves to hex in axaml', () => {
  assert.match(axamlTheme('Light'), /<Color x:Key="DiffAdd">#EBF6F0<\/Color>/);
  assert.match(axamlTheme('Dark'), /<Color x:Key="DiffAdd">#10221A<\/Color>/);
  assert.doesNotMatch(axaml, /\{[a-z]/);
});

test('alpha hex reorders for avalonia', () => {
  assert.match(axamlTheme('Light'), /<Color x:Key="Scrim">#6614121F<\/Color>/);
  assert.match(axamlTheme('Dark'), /<Color x:Key="Scrim">#99000000<\/Color>/);
  assert.match(css, /--scrim: #14121f66;/);
});

test('style family override', () => {
  assert.match(css, /--type-app-mono-family: var\(--font-mono\);/);
  assert.match(css, /--type-app-body-family: var\(--font-sans\);/);
});

test('every dimension family is emitted', () => {
  assert.match(css, /--control-m: 32px;/);
  assert.match(css, /--sidebar-w: 240px;/);
  assert.match(axaml, /<x:Double x:Key="ControlM">32<\/x:Double>/);
  assert.match(axaml, /<CornerRadius x:Key="Radius1">2<\/CornerRadius>/);
});

test('forced themes', () => {
  assert.match(cssBlock(':root[data-theme="dark"]'), /--surface: #0f0e17;/);
  assert.match(cssBlock(':root, :root[data-theme="light"]'), /--surface: #ffffff;/);
  const media = css.slice(css.indexOf('@media (prefers-color-scheme: dark)'));
  assert.match(media, /:root:not\(\[data-theme="light"\]\) \{/);
  assert.match(media, /--surface: #0f0e17;/);
});

test('circular alias throws', () => {
  const loop = { ...tokens, color: { ...tokens.color, tokens: [{ name: 'a', value: '{b}' }, { name: 'b', value: '{a}' }] } } as Tokens;
  assert.throws(() => resolveColor(loop, 'a', 'light'), /a/);
});

test('missing alias throws', () => {
  const broken = { ...tokens, color: { ...tokens.color, tokens: [{ name: 'a', value: '{nope}' }] } } as Tokens;
  assert.throws(() => resolveColor(broken, 'a', 'dark'), /nope/);
});

test('ansi has 16 entries per theme', async () => {
  const { ansi } = await loadModule();
  assert.equal(ansi.light.length, 16);
  assert.equal(ansi.dark.length, 16);
  assert.equal(ansi.light[0], '#14121f');
  assert.equal(ansi.dark[15], '#ffffff');
  assert.deepEqual(JSON.parse(ansiJson(tokens)), ansi);
});

test('brand ramp', async () => {
  const { brandRamp } = await loadModule();
  assert.equal(Object.keys(brandRamp).length, 16);
  assert.equal(brandRamp[80], '#5039f2');
  assert.equal(brandRamp[100], '#8c7dff');
});

test('module exposes resolved colours, sizes and type', async () => {
  const m = await loadModule();
  assert.deepEqual(m.tokens.color.indigo, { light: '#5039f2', dark: '#8c7dff' });
  assert.deepEqual(m.tokens.color['diff-add'], { light: '#ebf6f0', dark: '#10221a' });
  assert.equal(m.tokens.size['control-m'], '32px');
  assert.equal(m.tokens.type['app-mono'].family, 'mono');
});

test('module types', () => {
  assert.match(mod.dts, /export declare const tokens/);
  assert.match(mod.dts, /export declare const ansi/);
  assert.match(mod.dts, /export declare const brandRamp/);
});

test('stamp', () => {
  const stamp = '@plainbytes/ui v0.1.0 — generated, do not edit';
  for (const out of [css, axaml, mod.js, mod.dts]) assert.ok(out.split('\n')[0].includes(stamp), out.split('\n')[0]);
});

test('per-style font families in axaml are plain family names', () => {
  const family = (key: string) => new RegExp(`<FontFamily x:Key="${key}">([^<]+)</FontFamily>`).exec(axaml)?.[1];
  assert.equal(family('FontMono'), 'JetBrains Mono, Menlo, Consolas');
  assert.equal(family('TypeAppMonoFamily'), family('FontMono'));
  assert.equal(family('TypeBodyFamily'), family('FontSans'));
  assert.doesNotMatch(axaml, />\{StaticResource/);
});

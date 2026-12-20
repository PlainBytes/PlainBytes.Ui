import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { ansiJson, resolveColor, tokensAvalonia, tokensAvaloniaPackage, tokensCss, tokensModule, versionProps, type Tokens } from './tokens.ts';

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
  assert.match(axamlTheme('Light'), /<Color x:Key="DiffAdd">#EDF6F0<\/Color>/);
  assert.match(axamlTheme('Dark'), /<Color x:Key="DiffAdd">#1A2A21<\/Color>/);
  assert.doesNotMatch(axaml, /\{[a-z]/);
});

test('alpha hex reorders for avalonia', () => {
  assert.match(axamlTheme('Light'), /<Color x:Key="Scrim">#6618181B<\/Color>/);
  assert.match(axamlTheme('Dark'), /<Color x:Key="Scrim">#99000000<\/Color>/);
  assert.match(css, /--scrim: #18181b66;/);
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
  assert.match(axaml, /<CornerRadius x:Key="RadiusM">6<\/CornerRadius>/);
});

test('shadows take the theme colour', async () => {
  assert.match(css, /--shadow-overlay: 0 8px 24px -4px var\(--shadow-color\);/);
  assert.match(axamlTheme('Light'), /<BoxShadows x:Key="ShadowOverlay">0 8 24 -4 #1F18181B<\/BoxShadows>/);
  assert.match(axamlTheme('Dark'), /<BoxShadows x:Key="ShadowOverlay">0 8 24 -4 #80000000<\/BoxShadows>/);
  assert.doesNotMatch(axaml, /<x:Double x:Key="ShadowOverlay">/);
  const m = await loadModule();
  assert.deepEqual(m.tokens.shadow['shadow-overlay'], { light: '0 8px 24px -4px #18181b1f', dark: '0 8px 24px -4px #00000080' });
  assert.equal(m.tokens.size['shadow-overlay'], undefined);
});

test('forced themes', () => {
  assert.match(cssBlock(':root[data-theme="dark"]'), /--surface: #18181b;/);
  assert.match(cssBlock(':root, :root[data-theme="light"]'), /--surface: #ffffff;/);
  const media = css.slice(css.indexOf('@media (prefers-color-scheme: dark)'));
  assert.match(media, /:root:not\(\[data-theme="light"\]\) \{/);
  assert.match(media, /--surface: #18181b;/);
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
  assert.equal(ansi.light[0], '#18181b');
  assert.equal(ansi.dark[15], '#ffffff');
  assert.deepEqual(JSON.parse(ansiJson(tokens)), ansi);
});

test('brand ramp', async () => {
  const { brandRamp } = await loadModule();
  assert.equal(Object.keys(brandRamp).length, 16);
  assert.equal(brandRamp[80], '#4f46d8');
  assert.equal(brandRamp[100], '#9b95f7');
});

test('module exposes resolved colours, sizes and type', async () => {
  const m = await loadModule();
  assert.deepEqual(m.tokens.color.indigo, { light: '#4f46d8', dark: '#9b95f7' });
  assert.deepEqual(m.tokens.color['diff-add'], { light: '#edf6f0', dark: '#1a2a21' });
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

test('the Avalonia package keys light as Default and bundles the fonts', () => {
  const pkg = tokensAvaloniaPackage(tokens, '0.1.0');
  assert.match(pkg, /<ResourceDictionary x:Key="Default">\n\s+<Color x:Key="Surface">#FFFFFF<\/Color>/);
  assert.doesNotMatch(pkg, /x:Key="Light"/);
  assert.match(pkg, /<FontFamily x:Key="FontSans">avares:\/\/PlainBytes\.Ui\.Avalonia\/Assets\/Fonts#Archivo, Helvetica Neue, Arial<\/FontFamily>/);
  assert.match(pkg, /<FontFamily x:Key="TypeAppMonoFamily">avares:\/\/PlainBytes\.Ui\.Avalonia\/Assets\/Fonts#JetBrains Mono, Menlo, Consolas<\/FontFamily>/);
  assert.match(pkg, /<Thickness x:Key="FocusWidthThickness">2<\/Thickness>/);
  assert.match(pkg, /<Thickness x:Key="FocusWidthOutset">-2<\/Thickness>/);
  assert.match(pkg, /<Thickness x:Key="Space3Inset">12,0<\/Thickness>/);
  assert.doesNotMatch(axaml, /Space3Inset/);
});

test('component values become custom properties', () => {
  assert.match(css, /--button-side-padding: 18px;/);
  assert.match(css, /--app-button-icon-gap: 6px;/);
  assert.match(css, /--button-primary-hover: color-mix\(in oklab, var\(--indigo\) 86%, var\(--ink\)\);/);
});

test('component values become typed resources', () => {
  assert.match(axaml, /<Thickness x:Key="ButtonSidePadding">18,0<\/Thickness>/);
  assert.match(axaml, /<FontWeight x:Key="TooltipKeyWeight">500<\/FontWeight>/);
  assert.match(axaml, /<x:Double x:Key="AppButtonIconGap">6<\/x:Double>/);
  assert.match(axaml, /<x:Double x:Key="ScrollBarWidth">8<\/x:Double>/);
});

test('a component padding is a CSS shorthand and a Thickness', () => {
  const padded = (value: string) => ({ ...tokens, component: { Bar: [{ name: 'padding', type: 'padding', value }] } }) as Tokens;
  const thickness = (value: string) => /<Thickness x:Key="BarPadding">([^<]+)</.exec(tokensAvalonia(padded(value), '0.1.0'))?.[1];
  assert.match(tokensCss(padded('0 {space-2} 6px'), '0.1.0'), /--bar-padding: 0 var\(--space-2\) 6px;/);
  // Avalonia starts at the left, CSS at the top.
  assert.equal(thickness('2px'), '2,2,2,2');
  assert.equal(thickness('{space-3} {space-2}'), '8,12,8,12');
  assert.equal(thickness('6px {space-2} {space-3}'), '8,6,8,12');
  assert.equal(thickness('0 {space-2} 1px {space-3}'), '12,0,8,1');
  assert.equal(thickness('-4px 0'), '0,-4,0,-4');
  assert.throws(() => thickness('{nope}'), /bar-padding: \{nope\}/);
  assert.throws(() => thickness('1em'), /bar-padding: 1em/);
  assert.throws(() => thickness('1px 1px 1px 1px 1px'), /one to four sides/);
});

test('hover mixes are worked out per theme in axaml', () => {
  for (const [theme, primary, danger] of [['Light', '#4641BB', '#A6372B'], ['Dark', '#A6A2F7', '#F39281']] as const) {
    const block = axamlTheme(theme);
    assert.ok(block.includes(`<Color x:Key="ButtonPrimaryHover">${primary}</Color>`), block.match(/.*ButtonPrimaryHover">.*/)?.[0]);
    assert.ok(block.includes(`<Color x:Key="AppButtonDangerFillHover">${danger}</Color>`), block.match(/.*DangerFillHover">.*/)?.[0]);
    assert.ok(block.includes('<SolidColorBrush x:Key="ButtonPrimaryHoverBrush" Color="{DynamicResource ButtonPrimaryHover}" />'));
  }
});

test('a component colour that is not a mix of two tokens throws', () => {
  const broken = (value: string) => ({ ...tokens, component: { Button: [{ name: 'hover', type: 'color', value }] } }) as Tokens;
  assert.throws(() => tokensAvalonia(broken('#ffffff'), '0.1.0'), /button-hover/);
  assert.throws(() => tokensAvalonia(broken('color-mix(in oklab, {nope} 86%, {ink})'), '0.1.0'), /nope/);
  assert.throws(() => tokensAvalonia(broken('color-mix(in oklab, {scrim} 86%, {ink})'), '0.1.0'), /opaque/);
});

test('no two tokens share a name', () => {
  const names = [...`${cssBlock(':root')}${cssBlock(':root, :root[data-theme="light"]')}`.matchAll(/^\s*--([\w-]+):/gm)].map((m) => m[1]);
  assert.deepEqual(names.filter((n, i) => names.indexOf(n) !== i), []);
});

test('version props carry the package version', () => {
  assert.match(versionProps('1.2.3'), /<Version>1\.2\.3<\/Version>/);
});

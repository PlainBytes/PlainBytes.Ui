// Turns tokens.json into tokens.css, an Avalonia resource dictionary, a typed JS module and the ANSI palette.
// Ported from PlainBytes.Marketplace/scripts/lib/tokens.ts and extended for aliases, alpha colours,
// per-style font families, any dimension family, component values and forced themes.

import { kebab } from './css.ts';
import { mixOklab } from './ramp.ts';

type Theme = 'light' | 'dark';
type Themed = { light: string; dark: string };
type Token = { name: string; value: string | Themed; usage?: string };
/** A dimension token; `color` names a colour token that completes it per theme (shadows). */
type Dimension = { name: string; value: string; color?: string; usage?: string };
type TypeStyle = {
  name: string;
  fontSize: string;
  lineHeight: string;
  fontWeight: number;
  letterSpacing?: string;
  family?: 'sans' | 'mono';
};
/**
 * A value only one component uses. `inset` is left and right padding;
 * `padding` is one to four sides as CSS writes them, each a length or `{a spacing token}`; `color` is `color-mix(in oklab, {a} <n>%, {b})` of two colour tokens.
 */
type ComponentValue = { name: string; type: 'size' | 'inset' | 'padding' | 'number' | 'weight' | 'color'; value: string; usage?: string };
export type Tokens = {
  name?: string;
  version?: number;
  color: { themes?: unknown; tokens: Token[] };
  component?: Record<string, ComponentValue[]>;
  type: { families: { sans: string; mono: string }; groups: { name: string; family: 'sans' | 'mono'; styles: TypeStyle[] }[] };
} & Record<string, unknown>;

const RESERVED = new Set(['name', 'version', 'color', 'type', 'component']);
const ANSI = ['black', 'red', 'green', 'yellow', 'blue', 'magenta', 'cyan', 'white'];
const ANSI_NAMES = [...ANSI.map((c) => `ansi-${c}`), ...ANSI.map((c) => `ansi-bright-${c}`)];
const RAMP_STEPS = Array.from({ length: 16 }, (_, i) => (i + 1) * 10);

const stamp = (version: string) => `@plainbytes/ui v${version} — generated, do not edit`;
const themed = (v: Token['value']): v is Themed => typeof v === 'object';
const aliasOf = (v: string) => /^\{([^}]+)\}$/.exec(v)?.[1];
const raw = (t: Token, theme: Theme) => (themed(t.value) ? t.value[theme] : t.value);

/** Every top-level `{ tokens: [...] }` family other than colour and type, in file order. */
function dimensionFamilies(t: Tokens): [string, Dimension[]][] {
  return Object.entries(t)
    .filter(([k, v]) => !RESERVED.has(k) && Array.isArray((v as { tokens?: unknown })?.tokens))
    .map(([k, v]) => [k, (v as { tokens: Dimension[] }).tokens]);
}

/** Dimension tokens that carry a themed colour, such as `shadow-overlay`. */
const coloured = (t: Tokens) => dimensionFamilies(t).flatMap(([, list]) => list.filter((d) => d.color));

/** A coloured dimension with its colour resolved for one theme. */
const withColor = (t: Tokens, d: Dimension, theme: Theme) => `${d.value} ${resolveColor(t, d.color!, theme)}`;

/** Component values named `<component>-<value>`, in file order. */
function componentValues(t: Tokens): ComponentValue[] {
  return Object.entries(t.component ?? {}).flatMap(([component, values]) => values.map((v) => ({ ...v, name: `${kebab(component)}-${v.name}` })));
}

/** A component's colour mix worked out for one theme. */
function mixedColor(t: Tokens, v: ComponentValue, theme: Theme): string {
  const [, a, share, b] = /^color-mix\(in oklab, \{([^}]+)\} ([\d.]+)%, \{([^}]+)\}\)$/.exec(v.value) ?? [];
  if (!a) throw new Error(`${v.name}: expected color-mix(in oklab, {a} <n>%, {b}), got ${v.value}`);
  const [from, to] = [a, b].map((name) => resolveColor(t, name, theme));
  if (from.length !== 7 || to.length !== 7) throw new Error(`${v.name}: only opaque colours can be mixed`);
  return mixOklab(from, to, num(share) / 100);
}

function typeStyles(t: Tokens): (TypeStyle & { family: 'sans' | 'mono' })[] {
  return t.type.groups.flatMap((g) => g.styles.map((s) => ({ ...s, family: s.family ?? g.family })));
}

/** The colour a token ends at in a theme, following aliases. Throws on a missing or circular alias. */
export function resolveColor(t: Tokens, name: string, theme: Theme, seen: string[] = []): string {
  if (seen.includes(name)) throw new Error(`Circular colour alias: ${[...seen, name].join(' → ')}`);
  const token = t.color.tokens.find((c) => c.name === name);
  if (!token) throw new Error(`Unknown colour token: ${name}${seen.length ? ` (alias from ${seen.at(-1)})` : ''}`);
  const value = raw(token, theme);
  const alias = aliasOf(value);
  return alias ? resolveColor(t, alias, theme, [...seen, name]) : value.toLowerCase();
}

/** A colour as CSS writes it: aliases become var() so they follow the theme. */
function cssColor(value: string): string {
  const alias = aliasOf(value);
  return alias ? `var(--${alias})` : value;
}

export function tokensCss(t: Tokens, version: string): string {
  const root: string[] = ['  color-scheme: light dark;'];
  for (const [, list] of dimensionFamilies(t)) for (const d of list) root.push(`  --${d.name}: ${d.value}${d.color ? ` var(--${d.color})` : ''};`);
  root.push(`  --font-sans: ${t.type.families.sans};`, `  --font-mono: ${t.type.families.mono};`);
  for (const s of typeStyles(t)) {
    root.push(
      `  --type-${s.name}-family: var(--font-${s.family});`,
      `  --type-${s.name}-size: ${s.fontSize};`,
      `  --type-${s.name}-line-height: ${s.lineHeight};`,
      `  --type-${s.name}-weight: ${s.fontWeight};`,
    );
    if (s.letterSpacing) root.push(`  --type-${s.name}-tracking: ${s.letterSpacing};`);
  }
  for (const v of componentValues(t)) root.push(`  --${v.name}: ${v.value.replace(/\{([^}]+)\}/g, 'var(--$1)')};`);
  const light = t.color.tokens.map((c) => `  --${c.name}: ${cssColor(raw(c, 'light'))};`);
  const dark = (indent: string) =>
    t.color.tokens.filter((c) => themed(c.value)).map((c) => `${indent}--${c.name}: ${cssColor(raw(c, 'dark'))};`);
  return [
    `/* ${stamp(version)}. PlainBytes design tokens: light and dark follow the system; data-theme forces one. */`,
    ':root {', ...root, '}', '',
    ':root, :root[data-theme="light"] {', ...light, '}', '',
    ':root[data-theme="light"] {', '  color-scheme: light;', '}', '',
    ':root[data-theme="dark"] {', '  color-scheme: dark;', ...dark('  '), '}', '',
    '@media (prefers-color-scheme: dark) {', '  :root:not([data-theme="light"]) {', ...dark('    '), '  }', '}', '',
  ].join('\n');
}

const pascal = (kebab: string) => kebab.split('-').map((p) => p[0].toUpperCase() + p.slice(1)).join('');
const num = (v: string) => Number.parseFloat(v);
const round = (n: number) => String(Math.round(n * 100) / 100);
const GENERIC_FONTS = new Set(['sans-serif', 'serif', 'monospace', 'ui-monospace', 'system-ui']);
const xamlFamily = (css: string) =>
  css.split(',').map((f) => f.trim().replace(/^"(.*)"$/, '$1')).filter((f) => !GENERIC_FONTS.has(f)).join(', ');

/** `#rrggbb` → `#RRGGBB`; `#rrggbbaa` → `#AARRGGBB`, the order Avalonia reads. */
function xamlColor(hex: string): string {
  const h = hex.replace('#', '').toUpperCase();
  if (h.length === 8) return `#${h.slice(6)}${h.slice(0, 6)}`;
  if (h.length === 6) return `#${h}`;
  throw new Error(`Avalonia needs a 6 or 8 digit hex colour, got ${hex}`);
}

/** CSS padding of one to four sides, in the order Avalonia reads: left, top, right, bottom. */
function xamlPadding(t: Tokens, v: ComponentValue): string {
  const spaces = new Map((dimensionFamilies(t).find(([family]) => family === 'spacing')?.[1] ?? []).map((d) => [d.name, d.value]));
  const sides = v.value.split(/\s+/).map((side) => {
    const alias = aliasOf(side);
    const length = alias ? spaces.get(alias) : side;
    if (!length || !/^(0|-?[\d.]+px)$/.test(length)) throw new Error(`${v.name}: ${side} is neither a length in px nor a spacing token`);
    return round(num(length));
  });
  if (sides.length > 4) throw new Error(`${v.name}: padding has one to four sides, got ${v.value}`);
  const [top, right = top, bottom = top, left = right] = sides;
  return [left, top, right, bottom].join(',');
}

type AvaloniaOptions = {
  intro: string;
  /** The key of the light theme dictionary. */
  light: 'Light' | 'Default';
  /** Folder URI of bundled fonts, set on the first family of each list. */
  fonts?: string;
  /** Adds each line width as a Thickness and as the negative margin that puts an edge outside its control, and each space as left and right padding. */
  thickness?: boolean;
};

export function tokensAvalonia(t: Tokens, version: string): string {
  return avaloniaDictionary(t, version, { intro: 'Merge into App.axaml; colours follow the theme variant.', light: 'Light' });
}

/** The dictionary inside PlainBytes.Ui.Avalonia. Light sits under Default, so Fluent's light brushes can see it. */
export function tokensAvaloniaPackage(t: Tokens, version: string): string {
  return avaloniaDictionary(t, version, {
    intro: 'Part of PlainBytesTheme.',
    light: 'Default',
    fonts: 'avares://PlainBytes.Ui.Avalonia/Assets/Fonts',
    thickness: true,
  });
}

export function versionProps(version: string): string {
  return [
    `<!-- ${stamp(version)}. The version of packages/ui/package.json. -->`,
    '<Project>', '    <PropertyGroup>', `        <Version>${version}</Version>`, '    </PropertyGroup>', '</Project>', '',
  ].join('\n');
}

function avaloniaDictionary(t: Tokens, version: string, o: AvaloniaOptions): string {
  const fontFamily = (css: string) => `${o.fonts ? `${o.fonts}#` : ''}${xamlFamily(css)}`;
  const theme = (key: Theme) => {
    const lines = [`      <ResourceDictionary x:Key="${key === 'light' ? o.light : 'Dark'}">`];
    const color = (name: string, hex: string) => lines.push(
      `        <Color x:Key="${pascal(name)}">${xamlColor(hex)}</Color>`,
      `        <SolidColorBrush x:Key="${pascal(name)}Brush" Color="{DynamicResource ${pascal(name)}}" />`,
    );
    for (const c of t.color.tokens) color(c.name, resolveColor(t, c.name, key));
    for (const v of componentValues(t)) if (v.type === 'color') color(v.name, mixedColor(t, v, key));
    for (const d of coloured(t)) {
      const [x, y, blur, spread] = d.value.split(/\s+/).map(num);
      const color = xamlColor(resolveColor(t, d.color!, key));
      lines.push(`        <BoxShadows x:Key="${pascal(d.name)}">${[x, y, blur, spread ?? 0].map(round).join(' ')} ${color}</BoxShadows>`);
    }
    lines.push('      </ResourceDictionary>');
    return lines;
  };
  const shared: string[] = [];
  for (const [family, list] of dimensionFamilies(t)) {
    for (const d of list) {
      if (d.color) continue;
      const n = num(String(d.value));
      if (Number.isNaN(n)) continue;
      if (family === 'radius') shared.push(`  <CornerRadius x:Key="${pascal(d.name)}">${round(n)}</CornerRadius>`);
      else shared.push(`  <x:Double x:Key="${pascal(d.name)}">${round(n)}</x:Double>`);
      if (o.thickness && family === 'line-width') {
        shared.push(
          `  <Thickness x:Key="${pascal(d.name)}Thickness">${round(n)}</Thickness>`,
          `  <Thickness x:Key="${pascal(d.name)}Outset">${round(-n)}</Thickness>`,
        );
      }
      if (o.thickness && family === 'spacing') shared.push(`  <Thickness x:Key="${pascal(d.name)}Inset">${round(n)},0</Thickness>`);
    }
  }
  shared.push(
    `  <FontFamily x:Key="FontSans">${fontFamily(t.type.families.sans)}</FontFamily>`,
    `  <FontFamily x:Key="FontMono">${fontFamily(t.type.families.mono)}</FontFamily>`,
  );
  for (const s of typeStyles(t)) {
    const key = `Type${pascal(s.name)}`;
    const size = num(s.fontSize);
    shared.push(
      `  <FontFamily x:Key="${key}Family">${fontFamily(t.type.families[s.family])}</FontFamily>`,
      `  <x:Double x:Key="${key}Size">${round(size)}</x:Double>`,
      `  <x:Double x:Key="${key}LineHeight">${round(size * num(s.lineHeight))}</x:Double>`,
      `  <FontWeight x:Key="${key}Weight">${s.fontWeight}</FontWeight>`,
      `  <x:Double x:Key="${key}LetterSpacing">${round(size * (s.letterSpacing ? num(s.letterSpacing) : 0))}</x:Double>`,
    );
  }
  for (const v of componentValues(t)) {
    const key = pascal(v.name);
    switch (v.type) {
      case 'color': break;
      case 'weight': shared.push(`  <FontWeight x:Key="${key}">${v.value}</FontWeight>`); break;
      case 'inset': shared.push(`  <Thickness x:Key="${key}">${round(num(v.value))},0</Thickness>`); break;
      case 'padding': shared.push(`  <Thickness x:Key="${key}">${xamlPadding(t, v)}</Thickness>`); break;
      case 'size':
      case 'number': shared.push(`  <x:Double x:Key="${key}">${round(num(v.value))}</x:Double>`); break;
      default: throw new Error(`${v.name}: unknown type ${v.type satisfies never}`);
    }
  }
  return [
    `<!-- ${stamp(version)}. PlainBytes design tokens for Avalonia. ${o.intro} -->`,
    '<ResourceDictionary xmlns="https://github.com/avaloniaui"',
    '                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">',
    '  <ResourceDictionary.ThemeDictionaries>',
    ...theme('light'), ...theme('dark'),
    '  </ResourceDictionary.ThemeDictionaries>',
    ...shared,
    '</ResourceDictionary>', '',
  ].join('\n');
}

function ansi(t: Tokens): { light: string[]; dark: string[] } {
  return {
    light: ANSI_NAMES.map((n) => resolveColor(t, n, 'light')),
    dark: ANSI_NAMES.map((n) => resolveColor(t, n, 'dark')),
  };
}

export function ansiJson(t: Tokens): string {
  return `${JSON.stringify(ansi(t), null, 2)}\n`;
}

export function tokensModule(t: Tokens, version: string): { js: string; dts: string } {
  const color = Object.fromEntries(
    t.color.tokens.map((c) => [c.name, { light: resolveColor(t, c.name, 'light'), dark: resolveColor(t, c.name, 'dark') }]),
  );
  const size = Object.fromEntries(
    dimensionFamilies(t).flatMap(([, list]) => list.filter((d) => !d.color).map((d) => [d.name, String(d.value)])),
  );
  const shadow = Object.fromEntries(
    coloured(t).map((d) => [d.name, { light: withColor(t, d, 'light'), dark: withColor(t, d, 'dark') }]),
  );
  const type = Object.fromEntries(
    typeStyles(t).map((s) => [
      s.name,
      { family: s.family, size: s.fontSize, lineHeight: s.lineHeight, weight: s.fontWeight, ...(s.letterSpacing ? { tracking: s.letterSpacing } : {}) },
    ]),
  );
  const brandRamp = Object.fromEntries(RAMP_STEPS.map((step) => [step, resolveColor(t, `brand-${step}`, 'light')]));
  const header = `// ${stamp(version)}. PlainBytes design tokens with aliases resolved.`;
  const js = [
    header,
    `export const tokens = ${JSON.stringify({ color, size, shadow, type }, null, 2)};`,
    `export const ansi = ${JSON.stringify(ansi(t), null, 2)};`,
    `export const brandRamp = ${JSON.stringify(brandRamp, null, 2)};`,
    '',
  ].join('\n');
  const union = (names: string[]) => names.map((n) => JSON.stringify(n)).join(' | ');
  const dts = [
    header,
    `export type ColorName = ${union(Object.keys(color))};`,
    `/** Every dimension token (spacing, radius, chamfer, angle, line width, size). */`,
    `export type SizeName = ${union(Object.keys(size))};`,
    `export type ShadowName = ${union(Object.keys(shadow))};`,
    `export type TypeName = ${union(Object.keys(type))};`,
    'export interface TypeStyle { family: "sans" | "mono"; size: string; lineHeight: string; weight: number; tracking?: string }',
    'export declare const tokens: {',
    '  color: Record<ColorName, { light: string; dark: string }>;',
    '  size: Record<SizeName, string>;',
    '  /** Box shadows with the theme\'s colour, as CSS writes them. */',
    '  shadow: Record<ShadowName, { light: string; dark: string }>;',
    '  type: Record<TypeName, TypeStyle>;',
    '};',
    '/** The 16 ANSI colours in index order (black … bright white) for each theme. */',
    'export declare const ansi: { light: string[]; dark: string[] };',
    `/** Fluent UI brand ramp, steps 10 to 160. */`,
    `export declare const brandRamp: Record<${RAMP_STEPS.join(' | ')}, string>;`,
    '',
  ].join('\n');
  return { js, dts };
}

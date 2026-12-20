// Checks that every component is in components/parity.json, has what its status promises on both sides, and shows
// its variants and states in the web preview and the Avalonia samples.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { basename, join } from 'node:path';
import { kebab } from '../lib/css.ts';
import { checkEntries, readList, themesOf, type Entry } from './list.ts';

const THEMES = 'avalonia/PlainBytes.Ui.Avalonia/Components';
const SAMPLES = 'avalonia/PlainBytes.Ui.Avalonia.Gallery/Samples';

type Tag = { name: string; classes: Set<string>; attributes: Map<string, string> };
type Needs = { classes: string[]; attributes: { name: string; value?: string }[] };
/** A variant or a state, named as the problems and the exceptions in the list name it. */
type Variant = Needs & { label: string };
/** Part of a selector that one element has to match, such as `.pb-btn--m:disabled`. */
type Part = Needs & { name?: string; variants: Variant[] };
/** One selector of a selector list, as its parts. */
type Selector = { parts: Part[] };

/** Form controls, which a disabled fieldset around them disables too. */
const CONTROL = /^(button|fieldset|input|select|textarea)$/i;
const VOID = /^(area|base|br|col|embed|hr|img|input|link|meta|source|track|wbr)$/i;

/** The text that a sticky pattern finds at a place, or nothing. */
function textAt(pattern: RegExp, text: string, at: number): string {
  pattern.lastIndex = at;
  return pattern.exec(text)?.[0] ?? '';
}

/** Start and end tags of some HTML or XAML as written, without comments and what is in scripts. Reads the text once, from start to end. */
function* scan(markup: string): Generator<{ name: string; attributes: Map<string, string>; isClosed: boolean }> {
  const lower = markup.toLowerCase();
  const past = (text: string, from: number) => {
    const at = markup.indexOf(text, from);
    return at < 0 ? markup.length : at + text.length;
  };
  for (let at = markup.indexOf('<'); at >= 0; at = markup.indexOf('<', at)) {
    if (markup.startsWith('<!--', at)) {
      at = past('-->', at + 4);
      continue;
    }
    const name = textAt(/\/?[\w:.-]+/y, markup, ++at);
    if (!name) continue;
    at += name.length;
    const attributes = new Map<string, string>();
    let isClosed = false;
    while (at < markup.length && markup[at] !== '>') {
      const key = textAt(/[^\s=>\/]+/y, markup, at);
      if (!key) {
        isClosed = markup.startsWith('/>', at);
        at++;
        continue;
      }
      at += key.length;
      let value = '';
      const equals = textAt(/\s*=\s*/y, markup, at);
      if (equals) {
        at += equals.length;
        const quote = markup[at];
        if (quote === '"' || quote === "'") {
          const end = past(quote, at + 1);
          value = markup.slice(at + 1, end - 1);
          at = end;
        } else {
          value = textAt(/[^\s>]+/y, markup, at);
          at += value.length;
        }
      }
      attributes.set(key, value);
    }
    yield { name, attributes, isClosed };
    if (name.toLowerCase() === 'script' && !isClosed) {
      const end = lower.indexOf('</script', at);
      at = end < 0 ? markup.length : end;
    }
  }
}

/** Start tags of some HTML or XAML, without those in comments. XAML property elements, such as <Button.Styles>, are kept but match nothing. States that HTML sets by itself are added as attributes. */
function tags(markup: string): Tag[] {
  /** The open elements, and whether a fieldset disables what is in them. */
  const open: { name: string; isOff: boolean; hasLegend?: boolean }[] = [];
  return [...scan(markup)].flatMap(({ name, attributes, isClosed }) => {
    if (name.startsWith('/')) {
      const at = open.findLastIndex((e) => e.name === name.slice(1));
      if (at >= 0) open.length = at;
      return [];
    }
    const on = [...attributes].flatMap(([k, v]) => (k.startsWith('Classes.') && v !== 'False' ? [k.slice('Classes.'.length)] : []));
    const classes = `${attributes.get('class') ?? ''} ${attributes.get('Classes') ?? ''}`.split(/\s+/).filter(Boolean);
    const around = open.at(-1);
    let isOff = around?.isOff ?? false;
    if (isOff && CONTROL.test(name)) attributes.set('disabled', '');
    // The first legend of a disabled fieldset stays enabled.
    if (around?.name === 'fieldset' && name === 'legend' && !around.hasLegend) {
      around.hasLegend = true;
      isOff = open.at(-2)?.isOff ?? false;
    }
    if (name === 'progress' && !attributes.has('value')) attributes.set('indeterminate', '');
    if (!isClosed && !VOID.test(name)) open.push({ name, isOff: isOff || (name === 'fieldset' && attributes.has('disabled')) });
    return [{ name, classes: new Set([...classes, ...on]), attributes }];
  });
}

/** The selector lists of a stylesheet, without those of keyframes. */
function cssRules(css: string): string[] {
  return [...css.replace(/\/\*[\s\S]*?\*\//g, '').replace(/@keyframes[^{]*\{(?:[^{}]*\{[^{}]*\})*[^{}]*\}/g, '').matchAll(/([^{};]+)\{/g)]
    .map((m) => m[1].trim()).filter((s) => !s.startsWith('@'));
}

const xamlRules = (xaml: string) => [...scan(xaml)].flatMap((tag) => (tag.name === 'Style' ? [tag.attributes.get('Selector') ?? ''] : [])).filter(Boolean).map((selector) => selector.replaceAll('&gt;', '>'));

/** Splits at a separator that isn't inside brackets. */
function split(text: string, separator: RegExp): string[] {
  const parts = [''];
  let depth = 0;
  for (const c of text) {
    if ('(['.includes(c)) depth++;
    if (')]'.includes(c)) depth--;
    if (depth === 0 && separator.test(c)) parts.push('');
    else parts[parts.length - 1] += c;
  }
  return parts.map((p) => p.trim()).filter(Boolean);
}

/** What a :not() or another function asks for is left out, so it counts neither as shown nor as missing. */
const plain = (compound: string) => compound.replace(/:+[\w-]+\((?:[^()]|\([^()]*\))*\)/g, '');

const classesIn = (text: string) => [...text.replace(/\[[^\]]*\]/g, '').matchAll(/\.([\w-]+)/g)].map((m) => m[1]);

const classVariant = (name: string): Variant => ({ label: name, classes: [name], attributes: [] });

function webSelector(selector: string): Selector {
  const parts = split(selector, /[\s>+~]/).map(plain).map((text): Part => {
    const classes = classesIn(text);
    const attributes: Needs['attributes'] = [...text.matchAll(/\[([\w-]+)(?:[~|^$*]?="?([^"\]]*)"?)?\]/g)].map((m) => ({ name: m[1], value: m[2] }));
    const variants = [
      ...classes.filter((c) => c.includes('--') || c.startsWith('is-')).map(classVariant),
      ...attributes.filter((a) => a.name.startsWith('aria-') || a.name === 'open').map((a): Variant => ({ label: `[${a.name}${a.value === undefined ? '' : `="${a.value}"`}]`, classes: [], attributes: [a] })),
    ];
    for (const state of ['disabled', 'checked', 'indeterminate'].filter((s) => new RegExp(`:${s}\\b`).test(text))) {
      attributes.push({ name: state });
      variants.push({ label: `:${state}`, classes: [], attributes: [{ name: state }] });
    }
    return { name: /^[a-z][\w-]*/.exec(text)?.[0], classes, attributes, variants };
  });
  return { parts };
}

/** Control types are left out: a sample may use a class on a derived control, and the selector may say :is(). */
function xamlSelector(selector: string): Selector {
  const parts = split(selector.replaceAll('/template/', ' '), /[\s>]/).map(plain).map((text): Part => {
    const classes = classesIn(text);
    return { classes, attributes: [], variants: classes.map(classVariant) };
  });
  return { parts };
}

function matches(tag: Tag, needs: Needs & { name?: string }): boolean {
  return (!needs.name || tag.name.toLowerCase() === needs.name)
    && needs.classes.every((c) => tag.classes.has(c))
    && needs.attributes.every((a) => tag.attributes.has(a.name) && (a.value === undefined || tag.attributes.get(a.name) === a.value));
}

/** The variants and states that no element shows. A rule whose selector list has one that is shown counts as shown. */
function notShown(rules: Selector[][], elements: Tag[]): string[] {
  const missing = new Set<string>();
  for (const selectors of rules) {
    const lacking = selectors.map((s) => s.parts.filter((p) => p.variants.length && !elements.some((e) => matches(e, p))));
    if (lacking.some((parts) => parts.length === 0)) continue;
    for (const part of lacking.flat()) {
      // `.s` alone in `.icon.s` when something has icon. The combination when each is shown, but never together.
      const alone = part.variants.filter((v) => !elements.some((e) => matches(e, v)));
      for (const label of alone.length ? alone.map((v) => v.label) : [part.variants.map((v) => v.label).join(' with ')]) missing.add(label);
    }
  }
  return [...missing];
}

const read = (file: string) => (existsSync(file) ? readFileSync(file, 'utf8') : '');

const names = (folder: string) => (existsSync(folder) ? readdirSync(folder).filter((f) => f.endsWith('.axaml')).map((f) => basename(f, '.axaml')) : []);

/** Every problem in a repo's parity list, components, themes and samples. */
export function checkPresence(root: string): string[] {
  const list = readList(root);
  const components = readdirSync(join(root, 'components'), { withFileTypes: true }).filter((d) => d.isDirectory()).map((d) => d.name);
  const themes = names(join(root, THEMES));
  const samples = names(join(root, SAMPLES));
  const entries = Object.entries(list);
  const problems = checkEntries(list);

  for (const c of components) if (!list[c]) problems.push(`${c}: components/${c} has no entry in components/parity.json`);
  for (const s of samples) if (!list[s]) problems.push(`${s}: the gallery sample has no entry in components/parity.json`);
  for (const t of themes) {
    if (!entries.some(([name, entry]) => themesOf(name, entry).includes(t))) problems.push(`${t}: ${THEMES}/${t}.axaml belongs to no entry in components/parity.json`);
  }

  for (const [name, entry] of entries) {
    const web = components.includes(name);
    const sample = samples.includes(name);
    const missingThemes = themesOf(name, entry).filter((t) => !themes.includes(t));
    if (entry.status === 'avalonia only') {
      if (web) problems.push(`${name}: is Avalonia only, but components/${name} exists`);
      for (const t of missingThemes) problems.push(`${name}: ${THEMES}/${t}.axaml doesn't exist`);
      continue;
    }
    if (!web) problems.push(`${name}: components/${name} doesn't exist`);
    if (entry.status === 'matched') {
      for (const t of missingThemes) problems.push(`${name}: ${THEMES}/${t}.axaml doesn't exist`);
      if (!sample) problems.push(`${name}: is matched, but has no gallery sample`);
    } else if (sample) {
      problems.push(`${name}: is ${entry.status}, but has a gallery sample. Make it matched`);
    } else if (entry.status !== 'pending' && missingThemes.length < themesOf(name, entry).length) {
      problems.push(`${name}: is ${entry.status}, but has an Avalonia theme`);
    }
  }

  const sampleTags = samples.flatMap((s) => tags(read(join(root, SAMPLES, `${s}.axaml`))));
  for (const [name, entry] of entries.filter(([, e]) => e.status === 'matched')) problems.push(...checkShown(root, name, entry, sampleTags));
  return problems;
}

function checkShown(root: string, name: string, entry: Entry, sampleTags: Tag[]): string[] {
  const problems: string[] = [];
  const folder = join(root, 'components', name);
  const css = cssRules(read(join(folder, `${kebab(name)}.css`))).map((r) => split(r, /,/).map(webSelector));
  const web = notShown(css, tags(read(join(folder, 'preview.html'))));

  const xaml = themesOf(name, entry).map((t) => read(join(root, THEMES, `${t}.axaml`))).join('\n');
  // A class that the theme puts on its own template parts isn't a variant that a sample could use.
  const avalonia = notShown(xamlRules(xaml).map((r) => split(r, /,/).map(xamlSelector)), [...sampleTags, ...tags(xaml)]);

  const sides = [
    { side: 'web' as const, missing: web, where: "the preview doesn't show it" },
    { side: 'avalonia' as const, missing: avalonia, where: 'no gallery sample uses it' },
  ];
  for (const { side, missing, where } of sides) {
    const listed = (entry.notShown ?? []).flatMap((x) => x[side] ?? []);
    for (const v of missing) if (!listed.includes(v)) problems.push(`${name}: ${v} is in the ${side === 'web' ? 'CSS' : 'Avalonia theme'}, but ${where}`);
    for (const v of listed) if (!missing.includes(v)) problems.push(`${name}: the exception for ${v} is no longer needed`);
  }
  return problems;
}

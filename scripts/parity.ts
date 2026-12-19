// Compares every matched component's web preview with its Avalonia gallery sample, in light and dark.
// Usage: node scripts/parity.ts [--self-check], after npm run build. It needs the .NET 10 SDK and Playwright's Chromium.
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { parseArgs } from 'node:util';
import { chromium } from '@playwright/test';
import { parseCard } from '../site/src/lib/cards.ts';
import { accept, compare, describe } from './parity/compare.ts';
import { readList } from './parity/list.ts';
import { THEMES, type Measurement, type Page, type Theme } from './parity/measurement.ts';
import { measureWeb } from './parity/web.ts';

const root = new URL('../', import.meta.url).pathname;
const PROJECT = 'avalonia/PlainBytes.Ui.Avalonia.Parity';
/** The width of a preview whose card gives none. The catalogue tests use the same. */
const WIDTH = 1280;

type Measured = Record<string, Record<Theme, Measurement>>;

async function web(pages: Page[]): Promise<Measured> {
  // Without hinting, so a text is as wide as its font says. Hinted letters are whole pixels wide, and Avalonia's are not.
  const browser = await chromium.launch({ args: ['--font-render-hinting=none'] });
  try {
    const results = await Promise.all(pages.map(async (page) => {
      const [light, dark] = await Promise.all(THEMES.map((theme) => measureWeb(browser, root, page, theme)));
      return [page.name, { light, dark }] as const;
    }));
    return Object.fromEntries(results);
  } finally {
    await browser.close();
  }
}

async function avalonia(pages: Page[]): Promise<Measured> {
  const folder = mkdtempSync(join(tmpdir(), 'pb-parity-'));
  try {
    const [input, output] = [join(folder, 'pages.json'), join(folder, 'measurements.json')];
    writeFileSync(input, JSON.stringify(pages.map(({ name, width, height, fixture }) => ({ name, width, height, fixture }))));
    const run = spawn('dotnet', ['run', '--project', PROJECT, '-c', 'Release', '--', input, output], { cwd: root, stdio: ['ignore', 2, 2] });
    const [code] = await once(run, 'exit');
    if (code !== 0) throw new Error(`${PROJECT} ended with ${code}`);
    return JSON.parse(readFileSync(output, 'utf8'));
  } finally {
    rmSync(folder, { recursive: true });
  }
}

/** Compares the matched components, and returns what differs. */
async function checkComponents(): Promise<string[]> {
  const list = readList(root);
  const pages = Object.entries(list).flatMap(([name, entry]): Page[] => {
    if (entry.status !== 'matched') return [];
    const html = readFileSync(join(root, 'components', name, 'preview.html'), 'utf8');
    const card = parseCard(html);
    return [{ name, html, items: entry.items!, width: card.width ?? WIDTH, height: card.height }];
  });
  const [onWeb, onAvalonia] = await Promise.all([web(pages), avalonia(pages)]);
  const problems = pages.flatMap(({ name }) => {
    const differences = THEMES.flatMap((theme) => compare({ component: name, theme }, onWeb[name][theme], onAvalonia[name][theme]));
    const { left, unused } = accept(differences, list[name].accepted ?? []);
    return [...left.map(describe), ...unused.map((a) => `${name}: the accepted difference in ${a.item ? `${a.item}, ` : ''}${a.property} no longer occurs. Remove it from components/parity.json`)];
  });
  if (!problems.length) console.log(`${pages.length} components look the same on the web and Avalonia.`);
  return problems;
}

/** A pair of files in scripts/parity/fixtures, with a change to the web side and the properties that then have to differ, and no others. */
type Fixture = { name: string; files: string; css?: string; html?: string; expect: string[] };

/** Proves that the check finds what it is for, by running broken fixtures through both sides. */
async function checkItself(): Promise<string[]> {
  const folder = join(root, 'scripts/parity/fixtures');
  const fixtures: Fixture[] = JSON.parse(readFileSync(join(folder, 'fixtures.json'), 'utf8'));
  const pages = fixtures.map(({ name, files, css = '', html = '' }): Page => ({
    name, items: '.fx-item', width: 600, height: 560, fixture: `${files}.axaml`,
    html: readFileSync(join(folder, `${files}.html`), 'utf8').replace('</head>', `<style>${css}</style></head>`).replace('</body>', `${html}</body>`),
  }));
  const files = new Map(pages.map((p) => [p.fixture!, { ...p, name: p.fixture! }]));
  const [onWeb, onAvalonia] = await Promise.all([web(pages), avalonia([...files.values()])]);
  const problems = fixtures.flatMap(({ name, expect }, i) => THEMES.flatMap((theme) => {
    const differences = compare({ component: name, theme }, onWeb[name][theme], onAvalonia[pages[i].fixture!][theme]);
    const missing = expect.filter((property) => !differences.some((d) => d.property === property));
    return [
      ...differences.filter((d) => !expect.includes(d.property)).map((d) => `Not expected: ${describe(d)}`),
      ...missing.map((property) => `Not found: ${name}, ${theme}: ${property}`),
    ];
  }));
  if (!problems.length) console.log(`The check finds what it should in ${fixtures.length} fixtures.`);
  return problems;
}

const { values } = parseArgs({ options: { 'self-check': { type: 'boolean', default: false } } });
const problems = await (values['self-check'] ? checkItself() : checkComponents());
for (const problem of problems) console.error(problem);
if (problems.length) {
  console.error(`${problems.length} problems.`);
  process.exitCode = 1;
}

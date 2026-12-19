// Compares every matched component's web preview with its Avalonia gallery sample, in light and dark.
// Usage: node scripts/parity.ts, after npm run build. It needs the .NET 10 SDK and Playwright's Chromium.
import { execFileSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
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

function avalonia(pages: Page[]): Measured {
  const folder = mkdtempSync(join(tmpdir(), 'pb-parity-'));
  try {
    const [input, output] = [join(folder, 'pages.json'), join(folder, 'measurements.json')];
    writeFileSync(input, JSON.stringify(pages.map(({ name, width, height }) => ({ name, width, height }))));
    execFileSync('dotnet', ['run', '--project', PROJECT, '-c', 'Release', '--', input, output], { cwd: root, stdio: ['ignore', 2, 2] });
    return JSON.parse(readFileSync(output, 'utf8'));
  } finally {
    rmSync(folder, { recursive: true });
  }
}

const list = readList(root);
const pages = Object.entries(list).flatMap(([name, entry]): Page[] => {
  if (entry.status !== 'matched') return [];
  const html = readFileSync(join(root, 'components', name, 'preview.html'), 'utf8');
  const card = parseCard(html);
  return [{ name, html, items: entry.items!, width: card.width ?? WIDTH, height: card.height }];
});
const [onWeb, onAvalonia] = [await web(pages), avalonia(pages)];

const problems = pages.flatMap(({ name }) => {
  const differences = THEMES.flatMap((theme) => compare({ component: name, theme }, onWeb[name][theme], onAvalonia[name][theme]));
  const { left, unused } = accept(differences, list[name].accepted ?? []);
  return [...left.map(describe), ...unused.map((a) => `${name}: the accepted difference in ${a.item}, ${a.property} no longer occurs. Remove it from components/parity.json`)];
});

for (const problem of problems) console.error(problem);
if (problems.length) {
  console.error(`${problems.length} differences between the web and Avalonia.`);
  process.exit(1);
}
console.log(`${pages.length} components look the same on the web and Avalonia.`);

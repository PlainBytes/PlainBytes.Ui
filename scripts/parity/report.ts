// Saves what both sides look like: one image per component and theme, and a page with the images and the differences.
import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import type { Browser } from '@playwright/test';
import { THEMES, type Theme } from './measurement.ts';

export type Result = { name: string; problems: string[] };

/** The file of a component in one theme: in the report, and in the folders that each side saves to. */
export const imageName = (name: string, theme: Theme) => `${name}-${theme}.png`;

const escape = (text: string) => text.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('"', '&quot;');

const STYLE = `
body { margin: 0; padding: 24px; font: 14px/1.45 system-ui, sans-serif; color: #18181b; background: #fff; }
figure { margin: 0; }
figcaption { padding: 0 0 8px; font-weight: 600; }
img { display: block; }
`;

/** The page with every image and what differs. */
export function reportPage(results: Result[]): string {
  const failed = results.filter((r) => r.problems.length).length;
  const sections = results.map(({ name, problems }) => `<section>
<h2>${escape(name)}</h2>
${problems.length ? `<ul>\n${problems.map((p) => `<li>${escape(p)}</li>`).join('\n')}\n</ul>` : '<p>No differences.</p>'}
${THEMES.map((theme) => `<a href="${escape(imageName(name, theme))}"><img src="${escape(imageName(name, theme))}" alt="${escape(`${name}, ${theme}: web on the left, Avalonia on the right`)}"></a>`).join('\n')}
</section>`);
  return `<!doctype html>
<html lang="en"><head><meta charset="utf-8"><title>Web and Avalonia side by side</title>
<style>${STYLE}section { margin: 32px 0; }
section img { max-width: 100%; margin: 12px 0; border: 1px solid #e4e4e7; }
</style></head>
<body>
<h1>Web and Avalonia side by side</h1>
<p>${failed ? `${failed} of ${results.length} components differ.` : `All ${results.length} components look the same.`}</p>
${sections.join('\n')}
</body></html>
`;
}

/** Puts the two images of a component next to each other. */
export function pairPage(name: string, theme: Theme, web: Buffer, avalonia: Buffer): string {
  const figure = (side: string, png: Buffer) => `<figure><figcaption>${escape(name)}, ${theme}: ${side}</figcaption><img src="data:image/png;base64,${png.toString('base64')}" alt=""></figure>`;
  return `<!doctype html><html><head><meta charset="utf-8"><style>${STYLE}body { display: flex; align-items: flex-start; gap: 24px; width: max-content; }</style></head>
<body>${figure('web', web)}${figure('Avalonia', avalonia)}</body></html>`;
}

/** Replaces the folder with a new report, from the images that each side saved. */
export async function writeReport(browser: Browser, folder: string, images: { web: string; avalonia: string }, results: Result[]): Promise<void> {
  rmSync(folder, { recursive: true, force: true });
  mkdirSync(folder, { recursive: true });
  const tab = await browser.newPage({ deviceScaleFactor: 1 });
  for (const { name } of results) {
    for (const theme of THEMES) {
      const file = imageName(name, theme);
      await tab.setContent(pairPage(name, theme, readFileSync(join(images.web, file)), readFileSync(join(images.avalonia, file))));
      const body = await tab.evaluate(() => ({ width: document.body.offsetWidth, height: document.body.offsetHeight }));
      await tab.setViewportSize(body);
      await tab.screenshot({ path: join(folder, file) });
    }
  }
  await tab.close();
  writeFileSync(join(folder, 'index.html'), reportPage(results));
}

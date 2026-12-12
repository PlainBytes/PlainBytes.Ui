import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, mkdtempSync, readdirSync, readFileSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { buildSite } from './lib/site.ts';

const repo = new URL('../', import.meta.url).pathname;
// Inside the repo: Astro moves its output with rename(), which cannot cross filesystems.
const dist = mkdtempSync(join(repo, 'site/.test-dist-'));
const BASE = '/PlainBytes.Ui/';
let pages: string[] = [];

before(() => {
  buildSite(repo, { base: BASE, outDir: dist });
  pages = (readdirSync(dist, { recursive: true }) as string[]).filter((f) => f.endsWith('.html'));
});

after(() => rmSync(dist, { recursive: true, force: true }));

/** The file a root-absolute URL under BASE serves, or undefined when it lies outside BASE. */
function target(url: string): string | undefined {
  const path = url.split(/[?#]/)[0];
  if (!path.startsWith(BASE)) return undefined;
  const rel = path.slice(BASE.length);
  return rel === '' || rel.endsWith('/') ? join(dist, rel, 'index.html') : join(dist, rel);
}

test('every root-absolute link stays under the base and resolves', () => {
  const broken: string[] = [];
  for (const page of pages) {
    const html = readFileSync(join(dist, page), 'utf8');
    for (const [, url] of html.matchAll(/\s(?:href|src)="(\/[^"]*)"/g)) {
      const file = target(url);
      if (!file || !existsSync(file)) broken.push(`${page}: ${url}`);
    }
  }
  assert.deepEqual(broken, []);
});

test('one component page and two preview pages per preview', () => {
  const names = readdirSync(join(repo, 'components')).filter((n) => existsSync(join(repo, 'components', n, 'preview.html')));
  for (const n of names) {
    assert.ok(pages.includes(join('components', n, 'index.html')), n);
    for (const theme of ['light', 'dark']) assert.ok(pages.includes(join('previews', n, theme, 'index.html')), `${n} ${theme}`);
  }
  assert.ok(pages.includes(join('components', 'index.html')), 'component list');
  assert.equal(pages.filter((p) => p.startsWith('components/') && p !== join('components', 'index.html')).length, names.length);
});

test('the catalogue links back to the project on the PlainBytes site', () => {
  for (const page of ['components/index.html', 'tokens/index.html']) {
    const html = readFileSync(join(dist, page), 'utf8');
    for (const url of ['https://plainbytes.github.io/', 'https://plainbytes.github.io/ui/', 'https://plainbytes.github.io/ui/changelog/']) {
      assert.ok(html.includes(`href="${url}"`), `${page} links ${url}`);
    }
  }
});

test('the root is only a redirect to the component list', () => {
  const html = readFileSync(join(dist, 'index.html'), 'utf8');
  assert.match(html, /<meta http-equiv="refresh" content="0;url=\/PlainBytes\.Ui\/components\/"/);
  assert.match(html, /<link rel="canonical" href="[^"]*\/PlainBytes\.Ui\/components\/"/);
  assert.match(html, /<a href="\/PlainBytes\.Ui\/components\/">/);
  assert.doesNotMatch(html, /data-pagefind-body/);
});

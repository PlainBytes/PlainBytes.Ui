// The nav's search box against the real Pagefind index that `npm run site:build` writes.
import { readFileSync } from 'node:fs';
import { expect, test } from '@playwright/test';

// The main site has no index yet: its bundle answers 404, and the box must carry on with its own.
const MAIN = 'https://plainbytes.github.io/pagefind/';

test.beforeEach(async ({ page }) => {
  await page.route(`${MAIN}**`, (route) => route.fulfill({ status: 404, body: 'Not found' }));
});

test('search finds a component and Enter opens it', async ({ page }) => {
  const warnings: string[] = [];
  const errors: string[] = [];
  page.on('console', (m) => (m.type() === 'warning' ? warnings : m.type() === 'error' ? errors : []).push(`${m.text()} ${m.location().url}`));
  page.on('pageerror', (e) => errors.push(e.message));

  await page.goto('components/');
  const box = page.getByRole('combobox', { name: 'Search PlainBytes' });
  await box.focus();
  await box.pressSequentially('Dialog');

  const results = page.getByRole('listbox', { name: 'Search results' });
  const first = results.getByRole('option').first();
  await expect(first.locator('.pb-search__title')).toHaveText('Dialog');
  await expect(first).toHaveAttribute('href', '/PlainBytes.Ui/components/Dialog/');
  await expect(first.locator('.pb-search__project')).toHaveText('Ui');
  await expect(first.locator('.pb-search__excerpt mark').first()).toHaveText(/dialog/i);
  await expect(page.locator('.pb-search__note')).toBeHidden();
  await expect(page.locator('.pb-search__filters')).toBeHidden();
  expect(warnings.some((w) => w.includes(`skipped the index at ${MAIN}`))).toBe(true);

  await box.press('Enter');
  await expect(page).toHaveURL(/\/PlainBytes\.Ui\/components\/Dialog\/$/);
  await expect(page.getByRole('heading', { level: 1 }).first()).toHaveText('Dialog');
  expect(errors.filter((e) => !e.includes(MAIN))).toEqual([]);
});

test('a search with no matches says so', async ({ page }) => {
  await page.goto('tokens/');
  const box = page.getByRole('combobox', { name: 'Search PlainBytes' });
  await box.focus();
  await box.pressSequentially('zzqxv');
  await expect(page.locator('.pb-search__note')).toHaveText('No results for “zzqxv”');
});

test('the root redirect and the previews are not indexed', async ({ page }) => {
  await page.goto('components/');
  const urls = await page.evaluate(async () => {
    const pf = await import(/* @vite-ignore */ `${location.origin}/PlainBytes.Ui/pagefind/pagefind.js`);
    await pf.options({ baseUrl: '/PlainBytes.Ui/' });
    const search = await pf.search(null, { filters: { project: 'Ui' } });
    const all = await Promise.all(search.results.map((r: { data: () => Promise<{ url: string }> }) => r.data()));
    return all.map((d: { url: string }) => d.url);
  });
  expect(urls).toContain('/PlainBytes.Ui/components/Dialog/');
  expect(urls.filter((u: string) => u === '/PlainBytes.Ui/' || u.includes('/previews/'))).toEqual([]);
});

test('a reachable merged index adds its results under its own site', async ({ page }) => {
  // Stands in for the main site's index with a copy of this one, served cross-origin.
  const bundle = new URL('../site/dist/pagefind/', import.meta.url);
  await page.unroute(`${MAIN}**`);
  await page.route(`${MAIN}**`, (route) => {
    const file = new URL(route.request().url().slice(MAIN.length), bundle);
    try {
      route.fulfill({ body: readFileSync(file), headers: { 'Access-Control-Allow-Origin': '*' } });
    } catch {
      route.fulfill({ status: 404, body: 'Not found' });
    }
  });

  await page.goto('components/');
  const box = page.getByRole('combobox', { name: 'Search PlainBytes' });
  await box.focus();
  await box.pressSequentially('Dialog');
  const options = page.getByRole('listbox', { name: 'Search results' }).getByRole('option');
  await expect(options.filter({ has: page.locator('.pb-search__title', { hasText: /^Dialog$/ }) })).toHaveCount(2);
  const hrefs = await options.evaluateAll((els) => els.map((e) => e.getAttribute('href')));
  expect(hrefs).toContain('/PlainBytes.Ui/components/Dialog/');
  expect(hrefs).toContain('https://plainbytes.github.io/components/Dialog/');
});

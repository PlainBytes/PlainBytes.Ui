import { expect, test } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { components } from './components.ts';

// Relative to the base URL in playwright.config.ts.
const PAGES = ['./', 'components/', 'tokens/', 'rules/', 'rules/apps/', ...components.map((c) => `components/${c.name}/`)];
const serious = (v: { impact?: string | null }) => v.impact === 'serious' || v.impact === 'critical';

for (const scheme of ['light', 'dark'] as const) {
  for (const path of PAGES) {
    test(`axe ${scheme} ${path}`, async ({ page }) => {
      await page.emulateMedia({ colorScheme: scheme });
      await page.goto(path);
      const { violations } = await new AxeBuilder({ page }).exclude('iframe').analyze();
      expect(violations.filter(serious).map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)).toEqual([]);
    });
  }
}

test('width switch resizes both frames', async ({ page }) => {
  await page.goto('components/SplitView/');
  const option = page.getByRole('button', { name: '390', exact: true });
  await option.click();
  await expect(option).toHaveAttribute('aria-pressed', 'true');
  for (const frame of await page.locator('iframe').all()) await expect(frame).toHaveAttribute('width', '390');
});

test('keyboard reaches the sidebar links with a visible focus ring', async ({ page }) => {
  await page.goto('components/');
  const names = ['PlainBytes', 'Ui', 'Search PlainBytes', 'Components', 'Tokens', 'Rules', 'App rules', 'Project page', 'Changelog'];
  for (const name of names) {
    await page.keyboard.press('Tab');
    const focused = page.locator(':focus');
    if (name === 'Search PlainBytes') await expect(focused).toHaveAccessibleName(name);
    else await expect(focused).toHaveText(name);
    const outline = await focused.evaluate((el) => getComputedStyle(el).outlineWidth);
    expect(outline).toBe('2px');
  }
});

test('landing says what the package is and how to start', async ({ page }) => {
  await page.goto('./');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Tokens and components for PlainBytes sites and apps');
  await expect(page.locator('.pb-header nav').getByRole('link')).toHaveText(['Components', 'Rules', 'GitHub']);
  await expect(page.getByRole('heading', { level: 2, name: 'Getting started' })).toBeVisible();
  await expect(page.locator('#start .pb-codeview').last()).toContainText('class="pb-btn pb-btn--primary"');
});

test('landing links reach the catalogue', async ({ page }) => {
  await page.goto('./');
  await page.locator('.pb-header nav').getByRole('link', { name: 'Components' }).click();
  await expect(page).toHaveURL(/\/components\/$/);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Components');
});

test('landing fits a 360px phone without sideways scroll', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await page.goto('./');
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(360);
  const header = await page.locator('.pb-header').boundingBox();
  expect(header!.height).toBeLessThan(80);
});

test('component list shows every component', async ({ page }) => {
  await page.goto('components/');
  for (const c of components) await expect(page.locator('main').getByRole('link', { name: c.name, exact: true })).toBeVisible();
});

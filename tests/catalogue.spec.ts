import { expect, test } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { components } from './components.ts';

// Relative to the base URL in playwright.config.ts.
const PAGES = ['components/', 'tokens/', 'classes/', 'rules/', 'rules/apps/', ...components.map((c) => `components/${c.name}/`)];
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
  await expect(page).toHaveURL(/#width=390$/);
});

test('theme switch shows only the dark frame and keeps it in the hash', async ({ page }) => {
  await page.goto('components/SplitView/');
  const group = page.getByRole('group', { name: 'Preview theme' });
  await expect(group.getByRole('button', { name: 'Both', exact: true })).toHaveAttribute('aria-pressed', 'true');
  const length = await page.evaluate(() => history.length);
  const dark = group.getByRole('button', { name: 'Dark', exact: true });
  await dark.click();
  await expect(dark).toHaveAttribute('aria-pressed', 'true');
  await expect(page.locator('iframe[title$="light theme"]')).toBeHidden();
  await expect(page.locator('iframe[title$="dark theme"]')).toBeVisible();
  await expect(page.locator('.cat-frame__label', { hasText: 'Light' })).toBeHidden();
  await expect(page).toHaveURL(/#theme=dark$/);
  expect(await page.evaluate(() => history.length)).toBe(length);
  await group.getByRole('button', { name: 'Both', exact: true }).click();
  await expect(page).not.toHaveURL(/#/);
});

test('the hash restores the preview theme and width', async ({ page }) => {
  await page.goto('components/SplitView/#theme=light&width=390');
  await expect(page.getByRole('group', { name: 'Preview theme' }).getByRole('button', { name: 'Light', exact: true })).toHaveAttribute('aria-pressed', 'true');
  await expect(page.getByRole('group', { name: 'Preview width' }).getByRole('button', { name: '390', exact: true })).toHaveAttribute('aria-pressed', 'true');
  await expect(page.locator('iframe[title$="light theme"]')).toHaveAttribute('width', '390');
  await expect(page.locator('iframe[title$="dark theme"]')).toBeHidden();
});

test('invalid hash values fall back to the defaults and other anchors are kept', async ({ page }) => {
  await page.goto('components/SplitView/#theme=sepia&width=333');
  await expect(page.getByRole('button', { name: 'Both', exact: true })).toHaveAttribute('aria-pressed', 'true');
  await expect(page.getByRole('button', { name: '1100', exact: true })).toHaveAttribute('aria-pressed', 'true');
  await page.goto('components/SplitView/#usage');
  await expect(page.getByRole('button', { name: 'Both', exact: true })).toHaveAttribute('aria-pressed', 'true');
  await expect(page).toHaveURL(/#usage$/);
});

for (const name of ['SplitView', 'Button']) {
  test(`each preview box is filled by its frame at 1440: ${name}`, async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto(`components/${name}/`);
    for (const box of await page.locator('.cat-frame__box').all()) {
      const frame = box.locator('iframe');
      await expect(frame).toHaveAttribute('width', /\d+/);
      const inner = await box.evaluate((el) => el.clientWidth);
      const scaled = (await frame.boundingBox())!.width;
      expect(Math.abs(inner - scaled)).toBeLessThanOrEqual(2);
    }
  });
}

test('keyboard reaches the sidebar links with a visible focus ring', async ({ page }) => {
  await page.goto('components/');
  // The component links follow, then Project page and Changelog after the spacer.
  const names = ['PlainBytes', 'Ui', 'Search PlainBytes', 'Components', 'Tokens', 'Classes', 'Rules', 'App rules'];
  for (const name of names) {
    await page.keyboard.press('Tab');
    const focused = page.locator(':focus');
    if (name === 'Search PlainBytes') await expect(focused).toHaveAccessibleName(name);
    else await expect(focused).toHaveText(name);
    const outline = await focused.evaluate((el) => getComputedStyle(el).outlineWidth);
    expect(outline).toBe('2px');
  }
});

test('the class index links each class to its component and deep-links a row', async ({ page }) => {
  await page.goto('classes/');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Classes');
  await expect(page.locator('.pb-pagehead__meta')).toHaveText(/^\d+ classes$/);
  await expect(page.getByRole('navigation', { name: 'Catalogue' }).getByRole('link', { name: 'Classes', exact: true })).toHaveAttribute('aria-current', 'page');
  const row = (name: string) => page.locator('main tr').filter({ has: page.locator(`code[id="${name}"]`) });
  await expect(row('pb-side__item').getByRole('link', { name: 'AppShell', exact: true })).toHaveAttribute('href', '/PlainBytes.Ui/components/AppShell/');
  await expect(row('pb-btn--primary').getByRole('link', { name: 'Button', exact: true })).toHaveAttribute('href', '/PlainBytes.Ui/components/Button/');
  await page.goto('classes/#pb-split__handle');
  await expect(row('pb-split__handle')).toBeInViewport();
  await expect(row('pb-split__handle').getByRole('link', { name: 'SplitView', exact: true })).toBeVisible();
});

test('the root redirects to the component list', async ({ page }) => {
  await page.goto('./');
  await expect(page).toHaveURL(/\/PlainBytes\.Ui\/components\/$/);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Components');
});

test('the brand link opens the component list directly', async ({ page }) => {
  await page.goto('tokens/');
  await expect(page.locator('.cat-brand').getByRole('link', { name: 'Ui', exact: true })).toHaveAttribute('href', '/PlainBytes.Ui/components/');
});

test('component list shows every component', async ({ page }) => {
  await page.goto('components/');
  for (const c of components) await expect(page.locator('main').getByRole('link', { name: c.name, exact: true })).toBeVisible();
});

test('each component card is one link and its thumbnails are not focusable', async ({ page }) => {
  await page.goto('components/');
  const cards = page.locator('main .cat-card');
  await expect(cards).toHaveCount(components.length);
  for (const card of await cards.all()) {
    const links = card.getByRole('link');
    await expect(links).toHaveCount(1);
    const name = (await card.locator('.cat-card__name').textContent())!.trim();
    await expect(links).toHaveAccessibleName(name);
    await links.focus();
    await expect(links).toBeFocused();
    for (const frame of await card.locator('iframe').all()) {
      await expect(frame).toHaveAttribute('tabindex', '-1');
      await expect(frame).toHaveAttribute('aria-hidden', 'true');
    }
  }
  // Tab moves from one card to the next.
  const first = cards.nth(0).getByRole('link');
  await first.focus();
  await page.keyboard.press('Tab');
  await expect(cards.nth(1).getByRole('link')).toBeFocused();
});

test('below 900px the sidebar is an icon rail', async ({ page }) => {
  await page.setViewportSize({ width: 800, height: 800 });
  await page.goto('components/SplitView/');
  const nav = page.getByRole('navigation', { name: 'Catalogue' });
  await expect(page.getByRole('combobox', { name: 'Search PlainBytes' })).toBeHidden();
  await expect(nav.getByRole('link', { name: 'SplitView', exact: true })).toBeHidden();
  await expect(page.getByRole('button', { name: 'Menu' })).toBeHidden();
  const components = nav.getByRole('link', { name: 'Components', exact: true });
  await expect(components).toBeVisible();
  await expect(components).toHaveAccessibleName('Components');
  expect((await nav.boundingBox())!.width).toBeLessThan(80);
  await expect(nav.getByRole('link', { name: 'Changelog', exact: true })).toBeVisible();
});

test('on a phone the menu button opens the sidebar as a drawer', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await page.goto('components/SplitView/');
  const nav = page.getByRole('navigation', { name: 'Catalogue' });
  const menu = page.getByRole('button', { name: 'Menu' });
  await expect(nav).toBeHidden();
  await expect(menu).toHaveAttribute('aria-expanded', 'false');
  await menu.click();
  await expect(menu).toHaveAttribute('aria-expanded', 'true');
  await expect(nav).toBeVisible();
  await expect(nav.getByRole('link', { name: 'SplitView', exact: true })).toBeVisible();
  await expect(page.locator(':focus')).toHaveText('PlainBytes');
  await expect(page.locator('main')).toHaveJSProperty('inert', true);
  await nav.getByRole('link', { name: 'Changelog', exact: true }).focus();
  await page.keyboard.press('Tab');
  expect(await page.evaluate(() => !!document.activeElement?.closest('main, .cat-top'))).toBe(false);
  await page.keyboard.press('Escape');
  await expect(menu).toHaveAttribute('aria-expanded', 'false');
  await expect(nav).toBeHidden();
  await expect(menu).toBeFocused();
  await expect(page.locator('main')).toHaveJSProperty('inert', false);
  await menu.click();
  await page.mouse.click(380, 400);
  await expect(nav).toBeHidden();
  await expect(menu).toBeFocused();
});

test('the component list scrolls to the current component', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 700 });
  await page.goto('components/Terminal/');
  await expect(page.getByRole('navigation', { name: 'Catalogue' }).getByRole('link', { name: 'Terminal', exact: true })).toBeInViewport();
});

test('the arrow keys switch to the HTML tab, which shows the markup instead of the previews', async ({ page }) => {
  await page.goto('components/Button/');
  const tablist = page.getByRole('tablist', { name: 'Button views' });
  const preview = tablist.getByRole('tab', { name: 'Preview' });
  const html = tablist.getByRole('tab', { name: 'HTML' });
  await expect(preview).toHaveAttribute('aria-selected', 'true');
  await expect(preview).toHaveAttribute('tabindex', '0');
  await expect(html).toHaveAttribute('tabindex', '-1');
  const code = page.getByRole('region', { name: 'HTML of Button' });
  await expect(code).toBeHidden();
  await preview.focus();
  await page.keyboard.press('ArrowRight');
  await expect(html).toBeFocused();
  await expect(html).toHaveAttribute('aria-selected', 'true');
  await expect(html).toHaveAttribute('tabindex', '0');
  await expect(preview).toHaveAttribute('tabindex', '-1');
  await expect(code).toBeVisible();
  await expect(code).toHaveAttribute('tabindex', '0');
  await expect(code).toContainText('pb-btn pb-btn--primary');
  await expect(page.locator('iframe').first()).toBeHidden();
  await expect(page.getByRole('tabpanel', { name: 'HTML' }).locator('.pb-panehead__meta')).toHaveText(/^\d+ lines$/);
  await expect(page).toHaveURL(/#html$/);
  await page.keyboard.press('Home');
  await expect(preview).toBeFocused();
  await expect(preview).toHaveAttribute('aria-selected', 'true');
  await expect(page.locator('iframe').first()).toBeVisible();
  await expect(page).not.toHaveURL(/#/);
});

test('#html opens the HTML tab', async ({ page }) => {
  await page.goto('components/SplitView/#html');
  await expect(page.getByRole('tab', { name: 'HTML' })).toHaveAttribute('aria-selected', 'true');
  await expect(page.getByRole('region', { name: 'HTML of SplitView' })).toBeVisible();
  await expect(page.locator('iframe').first()).toBeHidden();
  await page.evaluate(() => { location.hash = 'usage'; });
  await expect(page).toHaveURL(/#usage$/);
  await expect(page.getByRole('tab', { name: 'HTML' })).toHaveAttribute('aria-selected', 'true');
  await expect(page.getByRole('region', { name: 'HTML of SplitView' })).toBeVisible();
  await expect(page.getByRole('region', { name: 'HTML of SplitView' })).not.toContainText('<script');
});

test('Copy HTML puts the markup in the clipboard', async ({ page, context }) => {
  await context.grantPermissions(['clipboard-read', 'clipboard-write']);
  await page.goto('components/Button/#html');
  await page.getByRole('button', { name: 'Copy HTML' }).click();
  await expect(page.getByRole('tabpanel', { name: 'HTML' }).getByRole('status')).toHaveText('HTML copied');
  await expect(page.getByRole('tabpanel', { name: 'HTML' }).getByRole('button', { name: 'Copied' })).toBeVisible();
  const text = await page.evaluate(() => navigator.clipboard.readText());
  expect(text.startsWith('<div style="display:flex')).toBe(true);
  expect(text).toContain('<a class="pb-btn pb-btn--primary" href="#">Read the docs</a>');
  expect(text).not.toContain('@dsCard');
  expect(text).not.toMatch(/^\s*\d/);
  await expect(page.getByRole('button', { name: 'Copy HTML' })).toBeVisible({ timeout: 4000 });
});

test('SplitView links its related components and its neighbours', async ({ page }) => {
  await page.goto('components/SplitView/');
  await expect(page.getByRole('link', { name: 'PaneHeader', exact: true }).and(page.locator('.cat-related__link'))).toHaveAttribute('href', '/PlainBytes.Ui/components/PaneHeader/');
  const pager = page.getByRole('navigation', { name: 'Components' });
  await expect(pager.getByRole('link', { name: 'Previous PaneHeader' })).toHaveAttribute('href', '/PlainBytes.Ui/components/PaneHeader/');
  await expect(pager.getByRole('link', { name: 'Next Stepper' })).toHaveAttribute('href', '/PlainBytes.Ui/components/Stepper/');
  // SplitView's README has no h2 or h3 headings, so it has no outline.
  await expect(page.getByRole('navigation', { name: 'On this page' })).toHaveCount(0);
});

test('the first and last components have one neighbour each', async ({ page }) => {
  await page.goto('components/Search/');
  const first = page.getByRole('navigation', { name: 'Components' });
  await expect(first.getByRole('link')).toHaveCount(1);
  await expect(first.getByRole('link', { name: 'Next SiteHeader' })).toBeVisible();
  await page.goto('components/Cover/');
  const last = page.getByRole('navigation', { name: 'Components' });
  await expect(last.getByRole('link')).toHaveCount(1);
  await expect(last.getByRole('link', { name: 'Previous AppExample' })).toBeVisible();
});

test('the outline links to the README headings, and a heading anchor keeps the HTML tab', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto('components/Search/#html');
  const toc = page.getByRole('navigation', { name: 'On this page' });
  const links = toc.getByRole('link');
  await expect(links).toHaveText(['Markup', 'Data attributes', 'Merging', 'Keyboard']);
  const target = (await links.first().getAttribute('href'))!;
  expect(target).toBe('#markup');
  await expect(page.locator(target)).toHaveCount(1);
  // On wide screens the outline sits beside the README.
  const prose = (await page.locator('.cat-prose').boundingBox())!;
  expect((await toc.boundingBox())!.x).toBeGreaterThan(prose.x + prose.width);
  const heading = page.getByRole('heading', { name: /^Data attributes/ });
  const anchor = heading.getByRole('link', { name: 'Link to Data attributes' });
  await expect(anchor).toHaveText('#');
  await heading.hover();
  await anchor.click();
  await expect(page).toHaveURL(/#data-attributes$/);
  await expect(page.getByRole('tab', { name: 'HTML' })).toHaveAttribute('aria-selected', 'true');
  await expect(page.getByRole('region', { name: 'HTML of Search' })).toBeVisible();
});

test('below 1200px the outline sits above the README', async ({ page }) => {
  await page.setViewportSize({ width: 1000, height: 900 });
  await page.goto('components/Search/');
  const toc = (await page.getByRole('navigation', { name: 'On this page' }).boundingBox())!;
  const prose = (await page.locator('.cat-prose').boundingBox())!;
  expect(toc.y + toc.height).toBeLessThanOrEqual(prose.y);
});

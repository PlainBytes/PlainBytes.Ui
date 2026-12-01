import { expect, test } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { components } from './components.ts';

const serious = (v: { impact?: string | null }) => v.impact === 'serious' || v.impact === 'critical';

for (const c of components) {
  for (const theme of ['light', 'dark'] as const) {
    for (const width of c.width ? [c.width] : [1280, 390]) {
      test(`${c.name} ${theme} ${width}`, async ({ page }) => {
        await page.setViewportSize({ width, height: Math.max(c.height + 48, 200) });
        const response = await page.goto(`/previews/${c.name}/${theme}/`);
        expect(response?.status()).toBe(200);
        await expect(page.locator('html')).toHaveAttribute('data-theme', theme);
        await page.evaluate(() => document.fonts.ready);
        await expect(page).toHaveScreenshot(`${c.name}-${theme}-${width}.png`, { fullPage: true });
        const { violations } = await new AxeBuilder({ page }).analyze();
        expect(violations.filter(serious).map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)).toEqual([]);
        if (!c.width) {
          const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
          expect(scrollWidth, 'page scrolls sideways').toBeLessThanOrEqual(width);
        }
      });
    }
  }
}

// How the controls behave with the keyboard and the pointer, in their light previews. tests/previews.spec.ts checks the look.
import { expect, test } from '@playwright/test';

test.describe('Tooltip', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('previews/Tooltip/light/');
  });

  test('opens on hover after a delay and stays open under the pointer', async ({ page }) => {
    const button = page.getByRole('button', { name: 'Move down' });
    const tip = page.locator('.pb-tip', { hasText: 'Move down' });
    await expect(tip).toBeHidden();
    const delay = () => tip.evaluate((el) => getComputedStyle(el).transitionDelay);
    await button.hover();
    expect(await delay()).toBe('0.4s');
    await expect(tip).toBeVisible();
    const [b, t] = [(await button.boundingBox())!, (await tip.boundingBox())!];
    expect(t.y - (b.y + b.height)).toBe(8);
    // Through the gap, then onto the tip.
    await page.mouse.move(b.x + b.width / 2, b.y + b.height + 4);
    await expect(tip).toBeVisible();
    await tip.hover();
    await expect(tip).toBeVisible();
    await page.mouse.move(0, 0);
    await expect(tip).toBeHidden();
  });

  test('opens on keyboard focus, Escape closes it, and it opens again after leaving', async ({ page }) => {
    const button = page.getByRole('button', { name: 'Move down' });
    const tip = page.locator('.pb-tip', { hasText: 'Move down' });
    for (let i = 0; i < 3; i++) await page.keyboard.press('Tab');
    await expect(button).toBeFocused();
    expect(await tip.evaluate((el) => getComputedStyle(el).transitionDelay)).toBe('0s');
    await expect(tip).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(tip).toBeHidden();
    await expect(button).toBeFocused();
    await page.keyboard.press('Shift+Tab');
    await page.keyboard.press('Tab');
    await expect(button).toBeFocused();
    await expect(tip).toBeVisible();
  });

  test('Escape closes a hovered tip until the pointer leaves', async ({ page }) => {
    const button = page.getByRole('button', { name: 'Move down' });
    const tip = page.locator('.pb-tip', { hasText: 'Move down' });
    await button.hover();
    await expect(tip).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(tip).toBeHidden();
    await page.mouse.move(0, 0);
    await button.hover();
    await expect(tip).toBeVisible();
  });

  test('a tip that adds something describes its control', async ({ page }) => {
    await expect(page.getByRole('button', { name: 'Sign off' })).toHaveAccessibleDescription('Merges the worktree');
    await expect(page.getByRole('button', { name: 'Run again', exact: true })).toHaveAccessibleDescription('');
  });
});

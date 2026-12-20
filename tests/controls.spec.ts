// How the controls behave with the keyboard and the pointer, in their light previews. tests/previews.spec.ts checks the look.
import { expect, test, type Locator, type Page } from '@playwright/test';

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

  test('a closed tip adds nothing to scroll to, and still opens after the delay', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 600 });
    await page.evaluate(() => {
      const tip = (words: string) => `<span class="pb-tooltip"><button class="pb-iconbtn" aria-label="${words}"></button><span class="pb-tip" aria-hidden="true">${words}</span></span>`;
      document.body.innerHTML = `<div class="pb-toolbar" style="justify-content:flex-end">${tip('Open in a new window')}</div>
        <div class="pb-pane__scroll" style="height:118px;overflow:auto"><div style="height:86px"></div><div class="pb-toolbar">${tip('Last row')}</div></div>`;
    });
    const sizes = () => page.evaluate(() => [document.documentElement, document.querySelector('.pb-pane__scroll')!].flatMap((el) => [el.scrollWidth - el.clientWidth, el.scrollHeight - el.clientHeight]));
    expect(await sizes()).toEqual([0, 0, 0, 0]);
    const tip = page.locator('.pb-tip', { hasText: 'Open in a new window' });
    await page.getByRole('button', { name: 'Open in a new window' }).hover();
    expect(await tip.evaluate((el) => {
      const { display, transitionDelay } = getComputedStyle(el);
      const [wait] = el.getAnimations();
      return { display, transitionDelay, waits: wait?.effect?.getTiming().delay };
    })).toEqual({ display: 'block', transitionDelay: '0.4s', waits: 400 });
    await expect(tip).toBeVisible();
    await page.mouse.move(0, 300);
    await expect(tip).toBeHidden();
    expect(await sizes()).toEqual([0, 0, 0, 0]);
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

  test('after Escape a tip with focus and hover stays closed until both have left', async ({ page }) => {
    const button = page.getByRole('button', { name: 'Move down' });
    const tip = page.locator('.pb-tip', { hasText: 'Move down' });
    const wrapper = page.locator('.pb-tooltip').nth(2);
    const both = async () => {
      for (let i = 0; i < 3; i++) await page.keyboard.press('Tab');
      await button.hover();
      await expect(tip).toBeVisible();
      await page.keyboard.press('Escape');
      await expect(tip).toBeHidden();
    };
    await both();
    await page.mouse.move(0, 0);
    await expect(wrapper).toHaveClass(/is-dismissed/);
    await expect(tip).toBeHidden();
    await page.keyboard.press('Shift+Tab');
    await expect(wrapper).not.toHaveClass(/is-dismissed/);
    await page.reload();
    await both();
    await page.keyboard.press('Shift+Tab');
    await expect(wrapper).toHaveClass(/is-dismissed/);
    await page.mouse.move(0, 0);
    await expect(wrapper).not.toHaveClass(/is-dismissed/);
  });

  // Chromium turns :focus-visible on with the key press itself, so without the mark Escape would open the tip.
  test('Escape does not open the tip of a clicked button, and marks no other', async ({ page }) => {
    const button = page.getByRole('button', { name: 'Move down' });
    const tip = page.locator('.pb-tip', { hasText: 'Move down' });
    await button.click();
    await page.mouse.move(0, 0);
    await expect(button).toBeFocused();
    await expect(tip).toBeHidden();
    await page.keyboard.press('Escape');
    await expect(tip).toBeHidden();
    for (const i of [0, 1]) await expect(page.locator('.pb-tooltip').nth(i)).not.toHaveClass(/is-dismissed/);
    await page.keyboard.press('Shift+Tab');
    await expect(page.locator('.is-dismissed')).toHaveCount(0);
    await page.keyboard.press('Tab');
    await expect(tip).toBeVisible();
  });

  test('a tip that adds something describes its control', async ({ page }) => {
    await expect(page.getByRole('button', { name: 'Sign off' })).toHaveAccessibleDescription('Merges the worktree');
    await expect(page.getByRole('button', { name: 'Run again', exact: true })).toHaveAccessibleDescription('');
  });
});

test.describe('Field', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('previews/Field/light/');
  });

  test('a checkbox for several items shows a bar until it is used', async ({ page }) => {
    const all = page.getByRole('checkbox', { name: 'All checks' });
    const bar = () => all.evaluate((el) => [getComputedStyle(el, '::after').width, getComputedStyle(el, '::after').height]);
    await expect(all).toHaveJSProperty('indeterminate', true);
    expect(await bar()).toEqual(['8px', '2px']);
    await all.focus();
    await page.keyboard.press('Space');
    await expect(all).toHaveJSProperty('indeterminate', false);
    await expect(all).toBeChecked();
    expect(await bar()).not.toEqual(['8px', '2px']);
  });

  test('disabled controls do not change and cannot be reached', async ({ page }) => {
    for (const [role, name] of [['checkbox', 'Sign commits'], ['switch', 'Audit log']] as const) {
      await page.getByText(name).click({ force: true });
      await expect(page.getByRole(role, { name })).toBeDisabled();
      await expect(page.getByRole(role, { name })).toBeChecked();
    }
    for (let i = 0; i < 13; i++) {
      await page.keyboard.press('Tab');
      await expect(page.locator(':disabled:focus')).toHaveCount(0);
    }
  });

  test('only a disabled select has the disabled chevron', async ({ page }) => {
    const chevron = (markup: string) => page.evaluate((markup) => {
      document.body.insertAdjacentHTML('beforeend', `<span class="pb-select">${markup}</span>`);
      return getComputedStyle(document.body.lastElementChild!, '::after').borderRightColor;
    }, markup);
    const enabled = await chevron('<select class="pb-input"><option>iterate</option></select>');
    expect(await chevron('<select class="pb-input"><option disabled selected>Choose</option><option>iterate</option></select>')).toBe(enabled);
    expect(await chevron('<select class="pb-input" disabled><option>iterate</option></select>')).not.toBe(enabled);
  });

  test('a disabled input keeps its look under the pointer', async ({ page }) => {
    const input = page.getByRole('textbox', { name: 'Repository' });
    const look = () => input.evaluate((el) => [getComputedStyle(el).borderColor, getComputedStyle(el).backgroundColor, getComputedStyle(el).opacity]);
    const before = await look();
    await input.hover({ force: true });
    expect(await look()).toEqual(before);
    expect(before[2]).toBe('1');
  });

  test('selected text stays readable on a mix of the accent', async ({ page }) => {
    const input = page.getByRole('textbox', { name: 'Run name' });
    const { color, text } = await input.evaluate((el) => ({ color: getComputedStyle(el, '::selection').color, text: getComputedStyle(el).color }));
    expect(color).toBe(text);
    const background = await input.evaluate((el) => getComputedStyle(el, '::selection').backgroundColor);
    expect(background).not.toBe('rgba(0, 0, 0, 0)');
  });
});

test.describe('Radio', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('previews/Radio/light/');
  });

  test('Tab reaches the checked option, and the arrows move past the disabled one and select', async ({ page }) => {
    const keep = page.getByRole('radio', { name: 'Keep the worktree' });
    const merge = page.getByRole('radio', { name: 'Merge into main' });
    await page.keyboard.press('Tab');
    await expect(keep).toBeFocused();
    await page.keyboard.press('ArrowDown');
    await expect(merge).toBeFocused();
    await expect(merge).toBeChecked();
    await expect(keep).not.toBeChecked();
    await page.keyboard.press('ArrowDown');
    await expect(keep).toBeChecked();
    await page.keyboard.press('ArrowUp');
    await expect(merge).toBeChecked();
  });

  test('Space selects in a group without a choice', async ({ page }) => {
    const first = page.getByRole('radio', { name: 'Same model' });
    await page.keyboard.press('Tab');
    await page.keyboard.press('Tab');
    await expect(first).toBeFocused();
    await expect(first).not.toBeChecked();
    await page.keyboard.press('Space');
    await expect(first).toBeChecked();
  });

  test('a click on the label selects, and disabled options do not change', async ({ page }) => {
    await page.getByText('Merge into main').click();
    await expect(page.getByRole('radio', { name: 'Merge into main' })).toBeChecked();
    await page.getByText('Open a pull request').click({ force: true });
    await expect(page.getByRole('radio', { name: 'Open a pull request' })).not.toBeChecked();
    await expect(page.getByRole('radio', { name: 'Merge into main' })).toBeChecked();
    await page.getByText('Working folder').click({ force: true });
    await expect(page.getByRole('radio', { name: 'Working folder' })).not.toBeChecked();
    await expect(page.getByRole('radio', { name: 'New worktree' })).toBeChecked();
  });

  test('the invalid group has its name and its error', async ({ page }) => {
    const group = page.getByRole('radiogroup', { name: 'Reviewer' });
    await expect(group).toHaveAttribute('aria-invalid', 'true');
    await expect(group).toHaveAccessibleDescription('Pick a reviewer');
  });
});

test.describe('NumberInput', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('previews/NumberInput/light/');
  });

  test('the arrow keys add and remove one step, up to the limit', async ({ page }) => {
    const input = page.getByRole('spinbutton', { name: 'Parallel runs' });
    await page.keyboard.press('Tab');
    await expect(input).toBeFocused();
    await page.keyboard.press('ArrowUp');
    await expect(input).toHaveValue('4');
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('ArrowDown');
    await expect(input).toHaveValue('2');
    await input.fill('8');
    await page.keyboard.press('ArrowUp');
    await expect(input).toHaveValue('8');
  });

  test('a click on the top half adds a step and on the bottom half removes one', async ({ page }) => {
    const input = page.getByRole('spinbutton', { name: 'Parallel runs' });
    const box = (await input.boundingBox())!;
    expect(box.height).toBe(32);
    expect((await page.locator('.pb-number').first().boundingBox())!.height).toBe(32);
    const right = box.x + box.width;
    // The edges of the 32px wide button, just inside and just outside.
    for (const x of [right - 3, right - 16, right - 30]) {
      await page.mouse.click(x, box.y + 4);
      await expect(input).toHaveValue('4');
      await page.mouse.click(x, box.y + 28);
      await expect(input).toHaveValue('3');
    }
    await page.mouse.click(right - 40, box.y + 4);
    await expect(input).toHaveValue('3');
  });

  test('a disabled number does not change', async ({ page }) => {
    const input = page.getByRole('spinbutton', { name: 'Timeout in minutes' });
    const box = (await input.boundingBox())!;
    await page.mouse.click(box.x + box.width - 16, box.y + 8);
    await page.keyboard.press('ArrowUp');
    await expect(input).toBeDisabled();
    await expect(input).toHaveValue('30');
  });
});

test.describe('Slider', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('previews/Slider/light/');
  });

  test('the arrows, Home and End move the slider and its filled part', async ({ page }) => {
    const slider = page.getByRole('slider', { name: 'Context to keep' });
    const filled = () => slider.evaluate((el) => el.style.getPropertyValue('--value'));
    await page.keyboard.press('Tab');
    await expect(slider).toBeFocused();
    for (const [key, value, part] of [['ArrowRight', '41', '0.41'], ['ArrowLeft', '40', '0.4'], ['End', '100', '1'], ['Home', '0', '0']]) {
      await page.keyboard.press(key);
      await expect(slider).toHaveValue(value);
      expect(await filled()).toBe(part);
      await expect(page.getByRole('status')).toHaveText(`${value}%`);
    }
    await page.keyboard.press('PageUp');
    expect(Number(await slider.inputValue())).toBeGreaterThan(1);
  });

  test('each slider updates its own value', async ({ page }) => {
    await page.evaluate(() => document.querySelector('.pb-field')!.insertAdjacentHTML('beforebegin', '<output for="other">untouched</output>'));
    await page.getByRole('slider', { name: 'Context to keep' }).press('ArrowRight');
    await expect(page.locator('output[for="s1"]')).toHaveText('41%');
    await expect(page.locator('output[for="other"]')).toHaveText('untouched');
  });

  test('a disabled slider does not change', async ({ page }) => {
    const slider = page.getByRole('slider', { name: 'Log detail' });
    const box = (await slider.boundingBox())!;
    await page.mouse.click(box.x + box.width - 10, box.y + box.height / 2);
    await page.keyboard.press('ArrowRight');
    await expect(slider).toBeDisabled();
    await expect(slider).toHaveValue('1');
  });
});

test.describe('ProgressBar', () => {
  test('a bar has its name and value, and cannot be focused', async ({ page }) => {
    await page.goto('previews/ProgressBar/light/');
    const bar = page.getByRole('progressbar', { name: 'Indexing files' });
    await expect(bar).toHaveJSProperty('value', 62);
    await page.keyboard.press('Tab');
    await expect(page.locator('.pb-progress:focus')).toHaveCount(0);
  });

  test('a bar without a value is empty and still', async ({ page }) => {
    await page.goto('previews/ProgressBar/light/');
    const bar = page.getByRole('progressbar', { name: 'Queued' });
    const empty = await bar.screenshot({ animations: 'allow' });
    await bar.evaluate((el) => el.removeAttribute('value'));
    await expect(bar).toHaveJSProperty('position', -1);
    expect((await bar.screenshot({ animations: 'allow' })).equals(empty)).toBe(true);
    expect(await bar.evaluate((el) => el.getAnimations({ subtree: true }).length)).toBe(0);
  });
});

test.describe('Expander', () => {
  test('Enter and Space open and close it', async ({ page }) => {
    await page.goto('previews/Expander/light/');
    const head = page.locator('summary', { hasText: 'Environment' });
    const body = page.getByText('No variables set.');
    await expect(body).toBeHidden();
    await page.keyboard.press('Tab');
    await page.keyboard.press('Tab');
    await expect(head).toBeFocused();
    await page.keyboard.press('Enter');
    await expect(body).toBeVisible();
    await page.keyboard.press('Enter');
    await expect(body).toBeHidden();
    await page.keyboard.press('Space');
    await expect(body).toBeVisible();
    await page.keyboard.press('Space');
    await expect(body).toBeHidden();
    await head.click();
    await expect(body).toBeVisible();
  });
});

test.describe('Forced colours', () => {
  /** The colours a locator shows at the given points, as fractions of its size. */
  async function colours(page: Page, locator: Locator, points: [number, number][]): Promise<string[]> {
    const png = (await locator.screenshot()).toString('base64');
    return page.evaluate(async ({ png, points }) => {
      const image = await createImageBitmap(await (await fetch(`data:image/png;base64,${png}`)).blob());
      const canvas = new OffscreenCanvas(image.width, image.height);
      const context = canvas.getContext('2d')!;
      context.drawImage(image, 0, 0);
      return points.map(([x, y]) => context.getImageData(Math.floor(x * image.width), Math.floor(y * image.height), 1, 1).data.join());
    }, { png, points });
  }

  /** What a system colour is here, as a computed style writes it. */
  const systemColour = (page: Page, name: string) => page.evaluate((name) => {
    const probe = document.createElement('i');
    probe.style.color = name;
    document.body.append(probe);
    const { color } = getComputedStyle(probe);
    probe.remove();
    return color;
  }, name);

  for (const colorScheme of ['light', 'dark'] as const) {
    test.describe(colorScheme, () => {
      test.beforeEach(async ({ page }) => {
        await page.emulateMedia({ forcedColors: 'active', colorScheme });
      });

      test('a checkbox shows which of its three states it has', async ({ page }) => {
        await page.goto(`previews/Field/${colorScheme}/`);
        // The middle, the long end of the tick, and a corner of the box.
        const seen = async (name: string) => {
          const [middle, tick, ground] = await colours(page, page.getByRole('checkbox', { name }), [[0.5, 0.5], [0.66, 0.35], [0.2, 0.2]]);
          return [middle !== ground, tick !== ground];
        };
        expect(await seen('Keep the branch')).toEqual([false, false]);
        for (const name of ['Run in a new worktree', 'Sign commits']) expect((await seen(name))[1], name).toBe(true);
        for (const name of ['All checks', 'All files']) expect(await seen(name), name).toEqual([true, false]);
      });

      test('the switch has a track, a thumb and a focus ring', async ({ page }) => {
        await page.goto(`previews/Field/${colorScheme}/`);
        for (const [name, on] of [['Remote access', true], ['Notify me', false], ['Audit log', true], ['Send reports', false]] as const) {
          // A switch at a fractional height starts on the screenshot's second row.
          const [left, right, middle, ...edge] = await colours(page, page.getByRole('switch', { name }), [[0.25, 0.5], [0.75, 0.5], [0.5, 0.5], [0.5, 0], [0.5, 0.07]]);
          expect(left !== middle, name).toBe(!on);
          expect(right !== middle, name).toBe(on);
          expect(edge.some((c) => c !== middle), name).toBe(true);
        }
        const toggle = page.getByRole('switch', { name: 'Notify me' });
        for (let i = 0; i < 20 && !(await toggle.evaluate((el) => el === document.activeElement)); i++) await page.keyboard.press('Tab');
        await expect(toggle).toHaveCSS('outline-color', await systemColour(page, 'Highlight'));
        await expect(toggle).toHaveCSS('outline-width', '2px');
        await expect(toggle).toHaveCSS('outline-offset', '2px');
      });

      test('disabled text is grey', async ({ page }) => {
        await page.goto(`previews/Field/${colorScheme}/`);
        const grey = await systemColour(page, 'GrayText');
        await expect(page.getByRole('textbox', { name: 'Repository' })).toHaveCSS('color', grey);
        await expect(page.getByRole('combobox', { name: 'Model' })).toHaveCSS('color', grey);
        await expect(page.locator('.pb-check', { hasText: 'Sign commits' })).toHaveCSS('color', grey);
        await expect(page.locator('.pb-check', { hasText: 'Send reports' })).toHaveCSS('color', grey);
        await expect(page.getByRole('textbox', { name: 'Run name' })).not.toHaveCSS('color', grey);
      });

      test('the chosen radio has a mark', async ({ page }) => {
        await page.goto(`previews/Radio/${colorScheme}/`);
        for (const [name, marked] of [['Keep the worktree', true], ['Merge into main', false], ['New worktree', true], ['Working folder', false]] as const) {
          const [mark, box] = await colours(page, page.getByRole('radio', { name }), [[0.5, 0.5], [0.16, 0.5]]);
          expect(mark !== box, name).toBe(marked);
        }
      });

      test('the slider has a track, a filled part, a thumb and a focus ring', async ({ page }) => {
        await page.goto(`previews/Slider/${colorScheme}/`);
        for (const [name, at] of [['Context to keep', 0.4], ['Log detail', 0.25]] as const) {
          const [filled, track, thumb, ground] = await colours(page, page.getByRole('slider', { name }), [[0.1, 0.5], [0.9, 0.5], [at, 0.2], [0.9, 0.2]]);
          expect(filled, name).not.toBe(ground);
          expect(track, name).not.toBe(ground);
          expect(thumb, name).not.toBe(ground);
        }
        const slider = page.getByRole('slider', { name: 'Context to keep' });
        await page.keyboard.press('Tab');
        await expect(slider).toHaveCSS('outline-color', await systemColour(page, 'Highlight'));
      });

      test('the progress bar has an edge and a filled part', async ({ page }) => {
        await page.goto(`previews/ProgressBar/${colorScheme}/`);
        // A bar at a fractional height starts on the screenshot's second row.
        const points: [number, number][] = [[0.3, 0.5], [0.9, 0.5], [0.9, 0], [0.9, 0.15]];
        const [filled, rest, ...edge] = await colours(page, page.getByRole('progressbar', { name: 'Indexing files' }), points);
        expect(filled).not.toBe(rest);
        expect(edge.some((c) => c !== rest)).toBe(true);
        const [none, empty, ...emptyEdge] = await colours(page, page.getByRole('progressbar', { name: 'Queued' }), points);
        expect(none).toBe(empty);
        expect(emptyEdge.some((c) => c !== empty)).toBe(true);
      });
    });
  }
});

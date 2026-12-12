import { defineConfig, devices } from '@playwright/test';

// The catalogue is served under a base path, as on GitHub Pages. `npm run test:site` builds it with the same BASE.
const BASE = '/PlainBytes.Ui/';
const origin = 'http://127.0.0.1:4329';

export default defineConfig({
  testDir: 'tests',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  expect: { toHaveScreenshot: { maxDiffPixelRatio: 0.001 } },
  use: { baseURL: `${origin}${BASE}`, colorScheme: 'light' },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: {
    command: `node scripts/serve.ts 4329 ${BASE}`,
    url: `${origin}${BASE}`,
    reuseExistingServer: false,
  },
});

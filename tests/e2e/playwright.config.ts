import { defineConfig, devices } from '@playwright/test'

export default defineConfig({
  testDir: '.',
  forbidOnly: !!process.env.CI,
  retries: 0,
  // Each test signs in several people, and the first use of each feature after a restart is slow.
  workers: 2,
  expect: { timeout: 10_000 },
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5173',
    // Set to "msedge" or "chrome" to use an installed browser instead of downloading one.
    channel: process.env.E2E_BROWSER_CHANNEL,
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'desktop', use: { viewport: { width: 1280, height: 800 } } },
    { name: 'mobile', use: { viewport: devices['Pixel 7'].viewport, hasTouch: true } },
  ],
})

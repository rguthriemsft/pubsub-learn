import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './tests',
  timeout: 30_000,
  retries: 0,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: 'http://localhost:5173',
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'chromium',
      use: { browserName: 'chromium' },
      grepInvert: /@real-backend/,
    },
    {
      name: 'real-backend',
      use: {
        browserName: 'chromium',
        baseURL: 'http://localhost:5173',
        video: 'retain-on-failure',
        trace: 'retain-on-failure',
      },
      grep: /@real-backend/,
      timeout: 60_000,
    },
  ],
  webServer: {
    command: 'npm run dev',
    cwd: '../../portal',
    url: 'http://localhost:5173',
    reuseExistingServer: true,
    timeout: 30_000,
  },
});

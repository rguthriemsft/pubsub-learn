import { test as base, expect } from '@playwright/test';

// ---------------------------------------------------------------------------
// Shared mock data that matches portal/src/types/api.ts shapes
// ---------------------------------------------------------------------------

export const mockJobAccepted = {
  jobId: 'test-job-001',
  jobType: 'move',
  status: 'Submitted',
  statusUrl: '/api/jobs/test-job-001/status',
};

const now = new Date().toISOString();

export const mockJobStatuses = [
  {
    jobId: 'test-job-001',
    state: 'Submitted',
    jobType: 'move',
    createdAt: now,
    updatedAt: now,
  },
  {
    jobId: 'test-job-001',
    state: 'Processing',
    jobType: 'move',
    createdAt: now,
    updatedAt: now,
  },
  {
    jobId: 'test-job-001',
    state: 'Completed',
    jobType: 'move',
    createdAt: now,
    updatedAt: now,
    completedAt: now,
  },
];

// ---------------------------------------------------------------------------
// Custom fixture that sets up Playwright route mocks for every API endpoint
// ---------------------------------------------------------------------------

export const test = base.extend<{
  mockApi: void;
}>({
  mockApi: [async ({ page }, use) => {
    // -- File operation endpoints (POST, return 202 Accepted) ---------------

    await page.route('**/api/files/move', route => {
      route.fulfill({
        status: 202,
        contentType: 'application/json',
        body: JSON.stringify({ ...mockJobAccepted, jobType: 'move' }),
      });
    });

    await page.route('**/api/files/create', route => {
      route.fulfill({
        status: 202,
        contentType: 'application/json',
        body: JSON.stringify({ ...mockJobAccepted, jobType: 'create' }),
      });
    });

    await page.route('**/api/files/upload', route => {
      route.fulfill({
        status: 202,
        contentType: 'application/json',
        body: JSON.stringify({ ...mockJobAccepted, jobType: 'upload' }),
      });
    });

    await page.route('**/api/files/delete', route => {
      route.fulfill({
        status: 202,
        contentType: 'application/json',
        body: JSON.stringify({ ...mockJobAccepted, jobType: 'delete' }),
      });
    });

    // -- Job status endpoint (GET, returns progressive states) --------------
    let statusCallCount = 0;
    await page.route('**/api/jobs/*/status', route => {
      const status =
        mockJobStatuses[Math.min(statusCallCount, mockJobStatuses.length - 1)];
      statusCallCount++;
      route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(status),
      });
    });

    await use();
  }, { auto: false }],
});

export { expect };

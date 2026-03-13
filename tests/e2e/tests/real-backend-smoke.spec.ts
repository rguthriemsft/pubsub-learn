import { test, expect } from '@playwright/test';

test.describe('Real-Backend Smoke Tests @real-backend', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('nav').first()).toBeVisible();
  });

  async function clickSidebarItem(page: import('@playwright/test').Page, name: string) {
    await page.locator('nav').first().getByRole('button', { name }).click();
  }

  // ---------------------------------------------------------------------------
  // T065: Submit a move operation and verify real job lifecycle
  // ---------------------------------------------------------------------------

  test('should submit move operation and observe real job status transitions @real-backend', async ({
    page,
  }) => {
    await test.step('Navigate to Move File page', async () => {
      await clickSidebarItem(page, 'Move File');
      await expect(page.getByLabel('Source Path')).toBeVisible();
    });

    await test.step('Fill and submit the move form', async () => {
      await page.getByLabel('Source Path').fill('/documents/smoke-test.pdf');
      await page.getByLabel('Destination Path').fill('/archive/smoke-test.pdf');
      await page.getByRole('button', { name: /submit move file/i }).click();
    });

    await test.step('Verify job accepted with a real job ID', async () => {
      await expect(page.getByText('Job Accepted')).toBeVisible({ timeout: 15_000 });

      const statusRegion = page.locator('[aria-live="polite"]');
      await expect(statusRegion).toBeVisible({ timeout: 10_000 });

      // The status region should display a real job state (not a hardcoded mock)
      await expect(
        statusRegion.getByText(/Submitted|Processing|Completed/)
      ).toBeVisible({ timeout: 10_000 });
    });

    await test.step('Poll until job progresses beyond Submitted', async () => {
      const statusRegion = page.locator('[aria-live="polite"]');

      // Wait for at least Processing — real backends take time
      await expect(
        statusRegion.getByText(/Processing|Completed/)
      ).toBeVisible({ timeout: 45_000 });
    });
  });

  // ---------------------------------------------------------------------------
  // T066: Job History page displays real job entries
  // ---------------------------------------------------------------------------

  test('should display real job entries on Job History page @real-backend', async ({
    page,
  }) => {
    await test.step('Submit a move operation to ensure at least one job exists', async () => {
      await clickSidebarItem(page, 'Move File');
      await page.getByLabel('Source Path').fill('/documents/history-test.pdf');
      await page.getByLabel('Destination Path').fill('/archive/history-test.pdf');
      await page.getByRole('button', { name: /submit move file/i }).click();

      await expect(page.getByText('Job Accepted')).toBeVisible({ timeout: 15_000 });
    });

    await test.step('Navigate to Job History page', async () => {
      await clickSidebarItem(page, 'Job History');

      const main = page.getByRole('main');
      await expect(main.getByText('Job History').first()).toBeVisible();
    });

    await test.step('Verify job entries are displayed from real backend', async () => {
      const jobTable = page.getByRole('table', { name: 'Job history' });
      await expect(jobTable).toBeVisible({ timeout: 15_000 });

      const rows = jobTable.locator('tbody tr');
      await expect(rows).not.toHaveCount(0, { timeout: 10_000 });
    });

    await test.step('Verify at least one job has a valid state and timestamp', async () => {
      const jobTable = page.getByRole('table', { name: 'Job history' });
      const firstRow = jobTable.locator('tbody tr').first();

      // State column should contain a recognized job state badge
      const stateBadge = firstRow.locator('.fui-Badge');
      await expect(stateBadge).toBeVisible();
      const stateText = await stateBadge.textContent();
      expect(['Submitted', 'Processing', 'Completed', 'Failed']).toContain(stateText);

      // Created column should contain a relative time string (e.g. "0s ago", "2 min ago")
      await expect(firstRow.getByText(/\d+[smhd]\s*ago/)).toBeVisible();
    });
  });
});

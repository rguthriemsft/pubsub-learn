import { test, expect } from '../fixtures/test-fixtures';

test.describe('Job Polling', () => {
  test('should show progressive job status updates through to completion', async ({
    page,
    mockApi,
  }) => {
    await page.goto('/');
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Move File' }).click();

    // Fill and submit the move form
    await page.getByLabel('Source Path').fill('/docs/file.pdf');
    await page.getByLabel('Destination Path').fill('/archive/file.pdf');
    await page.getByRole('button', { name: /submit move file/i }).click();

    // The mock returns Submitted -> Processing -> Completed across 3 polls.
    // The "Completed" text appears in both a Fluent UI Badge and a "Completed"
    // timestamp row, so we target the Badge element specifically.
    await expect(page.locator('.fui-Badge', { hasText: 'Completed' })).toBeVisible({ timeout: 15000 });
  });

  test('should display polling indicator while job is in progress', async ({
    page,
    mockApi,
  }) => {
    await page.goto('/');
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Move File' }).click();

    await page.getByLabel('Source Path').fill('/docs/file.pdf');
    await page.getByLabel('Destination Path').fill('/archive/file.pdf');
    await page.getByRole('button', { name: /submit move file/i }).click();

    // The Spinner + "Polling..." text appear while isPolling is true
    await expect(page.getByText(/Polling\.\.\./)).toBeVisible({ timeout: 10000 });
  });
});

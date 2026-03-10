import { test, expect } from '@playwright/test';

test.describe('Error Handling', () => {
  test('should show error message when API returns 500', async ({ page }) => {
    // Mock the move endpoint to return a server error
    await page.route('**/api/files/move', route => {
      route.fulfill({
        status: 500,
        contentType: 'application/json',
        body: JSON.stringify({
          type: 'about:blank',
          title: 'Internal Server Error',
          status: 500,
        }),
      });
    });

    await page.goto('/');
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Move File' }).click();

    await page.getByLabel('Source Path').fill('/docs/file.pdf');
    await page.getByLabel('Destination Path').fill('/archive/file.pdf');
    await page.getByRole('button', { name: /submit move file/i }).click();

    // OperationForm catches ApiError and renders a MessageBar with the title
    await expect(page.getByText('Internal Server Error')).toBeVisible({ timeout: 5000 });
  });

  test('should show error message when API returns 400 with validation errors', async ({
    page,
  }) => {
    await page.route('**/api/files/move', route => {
      route.fulfill({
        status: 400,
        contentType: 'application/json',
        body: JSON.stringify({
          type: 'about:blank',
          title: 'Validation Failed',
          status: 400,
          errors: {
            sourcePath: ['Path does not exist.'],
          },
        }),
      });
    });

    await page.goto('/');
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Move File' }).click();

    await page.getByLabel('Source Path').fill('/invalid/path');
    await page.getByLabel('Destination Path').fill('/archive/file.pdf');
    await page.getByRole('button', { name: /submit move file/i }).click();

    // OperationForm shows the title in a MessageBar and field-level errors
    await expect(page.getByText('Validation Failed')).toBeVisible({ timeout: 5000 });
    await expect(page.getByText('Path does not exist.')).toBeVisible();
  });

  test('should show error when network request fails', async ({ page }) => {
    // Abort the request to simulate a network failure
    await page.route('**/api/files/move', route => {
      route.abort('connectionrefused');
    });

    await page.goto('/');
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Move File' }).click();

    await page.getByLabel('Source Path').fill('/docs/file.pdf');
    await page.getByLabel('Destination Path').fill('/archive/file.pdf');
    await page.getByRole('button', { name: /submit move file/i }).click();

    // The catch block in OperationForm falls through to the generic Error handler
    // which renders a MessageBar containing "Error" in its title
    await expect(page.getByText(/error/i)).toBeVisible({ timeout: 5000 });
  });
});

import { test, expect } from '../fixtures/test-fixtures';

test.describe('File Operations', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('nav').first()).toBeVisible();
  });

  // Helper: click a sidebar nav item (scoped to sidebar <nav> to avoid
  // matching the HomePage quick-action cards which also have role="button").
  async function clickSidebarItem(page: import('@playwright/test').Page, name: string) {
    await page.locator('nav').first().getByRole('button', { name }).click();
  }

  // -----------------------------------------------------------------------
  // Move
  // -----------------------------------------------------------------------

  test('should submit move operation and show job status', async ({ page, mockApi }) => {
    await clickSidebarItem(page, 'Move File');

    await page.getByLabel('Source Path').fill('/documents/test.pdf');
    await page.getByLabel('Destination Path').fill('/archive/test.pdf');

    await page.getByRole('button', { name: /submit move file/i }).click();

    await expect(page.getByText('Job Accepted')).toBeVisible({ timeout: 5000 });
    const statusRegion = page.locator('[aria-live="polite"]');
    await expect(statusRegion.getByText(/Submitted|Processing|Completed/)).toBeVisible({ timeout: 10000 });
  });

  // -----------------------------------------------------------------------
  // Create
  // -----------------------------------------------------------------------

  test('should submit create operation and show job status', async ({ page, mockApi }) => {
    await clickSidebarItem(page, 'Create File');

    await page.getByLabel('File Path').fill('/documents/new-file.txt');

    await page.getByRole('button', { name: /submit create file/i }).click();

    await expect(page.getByText('Job Accepted')).toBeVisible({ timeout: 5000 });
    const statusRegion = page.locator('[aria-live="polite"]');
    await expect(statusRegion.getByText(/Submitted|Processing|Completed/)).toBeVisible({ timeout: 10000 });
  });

  // -----------------------------------------------------------------------
  // Upload
  // -----------------------------------------------------------------------

  test('should submit upload operation and show job status', async ({ page, mockApi }) => {
    await clickSidebarItem(page, 'Upload File');

    await page.getByLabel('Destination Path').fill('/uploads/photo.png');
    await page.getByLabel('Blob Reference').fill('temp-uploads/abc123');

    await page.getByRole('button', { name: /submit upload file/i }).click();

    await expect(page.getByText('Job Accepted')).toBeVisible({ timeout: 5000 });
    const statusRegion = page.locator('[aria-live="polite"]');
    await expect(statusRegion.getByText(/Submitted|Processing|Completed/)).toBeVisible({ timeout: 10000 });
  });

  // -----------------------------------------------------------------------
  // Delete
  // -----------------------------------------------------------------------

  test('should submit delete operation and show job status', async ({ page, mockApi }) => {
    await clickSidebarItem(page, 'Delete File');

    await page.getByLabel('Source Path').fill('/documents/old-file.txt');

    await page.getByRole('button', { name: /submit delete file/i }).click();

    await expect(page.getByText('Job Accepted')).toBeVisible({ timeout: 5000 });
    const statusRegion = page.locator('[aria-live="polite"]');
    await expect(statusRegion.getByText(/Submitted|Processing|Completed/)).toBeVisible({ timeout: 10000 });
  });

  // -----------------------------------------------------------------------
  // Validation — browser native HTML validation
  // -----------------------------------------------------------------------
  // The OperationForm uses <Field required>, which passes the HTML `required`
  // attribute to the <input>. Submitting an empty form triggers the browser's
  // built-in constraint validation BEFORE the custom validate() function runs.
  // We verify that the form stays put and the required inputs are invalid.

  test('should prevent submission when move form fields are empty', async ({ page }) => {
    await clickSidebarItem(page, 'Move File');

    // Submit without filling required fields
    await page.getByRole('button', { name: /submit move file/i }).click();

    // Browser validation blocks submission — form stays visible, no "Job Accepted"
    await expect(page.getByLabel('Source Path')).toBeVisible();
    await expect(page.getByText('Job Accepted')).not.toBeVisible();

    // The required input should be in an invalid state
    const isInvalid = await page.getByLabel('Source Path').evaluate(
      (el: HTMLInputElement) => !el.validity.valid,
    );
    expect(isInvalid).toBe(true);
  });

  test('should prevent submission when create form fields are empty', async ({ page }) => {
    await clickSidebarItem(page, 'Create File');
    await page.getByRole('button', { name: /submit create file/i }).click();

    await expect(page.getByLabel('File Path')).toBeVisible();
    await expect(page.getByText('Job Accepted')).not.toBeVisible();

    const isInvalid = await page.getByLabel('File Path').evaluate(
      (el: HTMLInputElement) => !el.validity.valid,
    );
    expect(isInvalid).toBe(true);
  });

  test('should prevent submission when upload form fields are empty', async ({ page }) => {
    await clickSidebarItem(page, 'Upload File');
    await page.getByRole('button', { name: /submit upload file/i }).click();

    await expect(page.getByLabel('Destination Path')).toBeVisible();
    await expect(page.getByText('Job Accepted')).not.toBeVisible();

    const isInvalid = await page.getByLabel('Destination Path').evaluate(
      (el: HTMLInputElement) => !el.validity.valid,
    );
    expect(isInvalid).toBe(true);
  });

  test('should prevent submission when delete form fields are empty', async ({ page }) => {
    await clickSidebarItem(page, 'Delete File');
    await page.getByRole('button', { name: /submit delete file/i }).click();

    await expect(page.getByLabel('Source Path')).toBeVisible();
    await expect(page.getByText('Job Accepted')).not.toBeVisible();

    const isInvalid = await page.getByLabel('Source Path').evaluate(
      (el: HTMLInputElement) => !el.validity.valid,
    );
    expect(isInvalid).toBe(true);
  });

  // -----------------------------------------------------------------------
  // Reset
  // -----------------------------------------------------------------------

  test('should reset form fields when reset button is clicked', async ({ page }) => {
    await clickSidebarItem(page, 'Move File');

    // Fill form
    await page.getByLabel('Source Path').fill('/some/path');
    await page.getByLabel('Destination Path').fill('/other/path');

    // Click Reset
    await page.getByRole('button', { name: 'Reset' }).click();

    // Fields should be empty
    await expect(page.getByLabel('Source Path')).toHaveValue('');
    await expect(page.getByLabel('Destination Path')).toHaveValue('');
  });
});

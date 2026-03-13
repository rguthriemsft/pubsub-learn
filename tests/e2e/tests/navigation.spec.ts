import { test, expect } from '@playwright/test';

test.describe('Portal Navigation', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/');
    // Wait for the app to render — sidebar nav should be present
    await expect(page.locator('nav').first()).toBeVisible();
  });

  // -----------------------------------------------------------------------
  // Sidebar
  // -----------------------------------------------------------------------

  test('should display sidebar with all operation links', async ({ page }) => {
    // The sidebar is the first <nav> in the DOM (Breadcrumb also renders a
    // <nav> inside <main>, so we scope to .first() for the sidebar).
    const sidebar = page.locator('nav').first();
    await expect(sidebar).toBeVisible();

    // Sidebar nav items use the labels defined in Sidebar.tsx navItems[]
    await expect(sidebar.getByRole('button', { name: 'Home' })).toBeVisible();
    await expect(sidebar.getByRole('button', { name: 'Move File' })).toBeVisible();
    await expect(sidebar.getByRole('button', { name: 'Create File' })).toBeVisible();
    await expect(sidebar.getByRole('button', { name: 'Upload File' })).toBeVisible();
    await expect(sidebar.getByRole('button', { name: 'Delete File' })).toBeVisible();
    await expect(sidebar.getByRole('button', { name: 'Job History' })).toBeVisible();
  });

  // -----------------------------------------------------------------------
  // Header
  // -----------------------------------------------------------------------

  test('should display header with app title', async ({ page }) => {
    await expect(page.getByText('Portal Job System')).toBeVisible();
    await expect(page.getByText('File Operations Management')).toBeVisible();
  });

  // -----------------------------------------------------------------------
  // Default page
  // -----------------------------------------------------------------------

  test('should display home page by default', async ({ page }) => {
    // HomePage renders "File Operations" hero heading and Quick Actions
    await expect(page.getByText('File Operations').first()).toBeVisible();
    await expect(page.getByText('Quick Actions')).toBeVisible();
  });

  // -----------------------------------------------------------------------
  // Navigation to each operation page
  // -----------------------------------------------------------------------

  test('should navigate to move operation page', async ({ page }) => {
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Move File' }).click();

    // OperationPage for "move" shows Source Path and Destination Path fields
    await expect(page.getByText('Source Path')).toBeVisible();
    await expect(page.getByText('Destination Path')).toBeVisible();
  });

  test('should navigate to create operation page', async ({ page }) => {
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Create File' }).click();

    // OperationPage for "create" shows File Path
    await expect(page.getByText('File Path')).toBeVisible();
  });

  test('should navigate to upload operation page', async ({ page }) => {
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Upload File' }).click();

    await expect(page.getByText('Destination Path')).toBeVisible();
    await expect(page.getByText('Blob Reference')).toBeVisible();
  });

  test('should navigate to delete operation page', async ({ page }) => {
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Delete File' }).click();

    await expect(page.getByText('Source Path')).toBeVisible();
  });

  test('should navigate to job history page', async ({ page }) => {
    // Mock the jobs endpoint to return empty list (no backend in chromium project)
    await page.route('**/api/jobs?*', route => {
      route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          items: [],
          totalCount: 0,
          page: 1,
          pageSize: 100,
        }),
      });
    });

    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Job History' }).click();

    // JobHistoryPage renders within <main>. Verify the heading and empty state
    const main = page.getByRole('main');
    await expect(main.getByText('Job History').first()).toBeVisible();
    await expect(main.getByText('No jobs found.')).toBeVisible();
    await expect(main.getByText('Submit file operations from the sidebar to see jobs tracked here.')).toBeVisible();
  });

  // -----------------------------------------------------------------------
  // Sidebar collapse / expand
  // -----------------------------------------------------------------------

  test('should toggle sidebar collapse', async ({ page }) => {
    const sidebar = page.locator('nav').first();

    // Initially expanded — labels are visible as text spans
    await expect(sidebar.locator('button span', { hasText: 'Move File' })).toBeVisible();

    // Click the hamburger to collapse
    await sidebar.getByRole('button', { name: 'Collapse sidebar' }).click();

    // After collapse, text label spans are gone; buttons use title/aria-label
    await expect(sidebar.locator('button span', { hasText: 'Move File' })).toBeHidden();

    // Re-expand
    await sidebar.getByRole('button', { name: 'Expand sidebar' }).click();
    await expect(sidebar.locator('button span', { hasText: 'Move File' })).toBeVisible();
  });
});

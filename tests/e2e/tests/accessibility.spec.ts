import { test, expect } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';

test.describe('Accessibility', () => {
  test('home page should have no critical axe violations', async ({ page }) => {
    await page.goto('/');
    await page.waitForLoadState('networkidle');

    const results = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa'])
      // Fluent UI's internal tabster elements create dummy focusable nodes
      // with aria-hidden="true" which trigger false-positive violations.
      .exclude('[data-tabster-dummy]')
      .analyze();

    const critical = results.violations.filter(
      v => v.impact === 'critical',
    );

    if (critical.length > 0) {
      console.log(
        'Accessibility violations:',
        JSON.stringify(critical, null, 2),
      );
    }

    expect(critical).toHaveLength(0);
  });

  test('move operation page should have no critical axe violations', async ({
    page,
  }) => {
    await page.goto('/');
    const sidebar = page.locator('nav').first();
    await sidebar.getByRole('button', { name: 'Move File' }).click();
    await page.waitForLoadState('networkidle');

    const results = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa'])
      .exclude('[data-tabster-dummy]')
      .analyze();

    const critical = results.violations.filter(
      v => v.impact === 'critical',
    );

    if (critical.length > 0) {
      console.log(
        'Accessibility violations:',
        JSON.stringify(critical, null, 2),
      );
    }

    expect(critical).toHaveLength(0);
  });

  test('sidebar navigation should be keyboard accessible', async ({ page }) => {
    await page.goto('/');

    // Scope to sidebar nav — the first <nav> in the DOM
    const sidebar = page.locator('nav').first();
    const navButtons = sidebar.locator('button');
    const count = await navButtons.count();

    // There should be at least the hamburger + 6 nav items
    expect(count).toBeGreaterThanOrEqual(7);

    // Verify each nav button has an accessible name
    for (let i = 0; i < count; i++) {
      const button = navButtons.nth(i);
      const name = await button.getAttribute('aria-label') ?? await button.textContent();
      expect(name?.trim().length).toBeGreaterThan(0);
    }
  });
});

# Playwright E2E Testing Specification

**Version**: 1.0.0
**Status**: Approved
**Constitution**: §10, §8.1
**Branch**: `007-security-observability-e2e`

## 1. Purpose

Add end-to-end browser tests using Playwright to verify the portal SPA
works correctly with the full backend stack. The current 335 tests are all
unit/contract/integration — zero tests prove the system works at the browser
level.

## 2. Scope

### In Scope

- Playwright TypeScript test suite for portal workflows
- Test scenarios for all 4 file operation types
- Job polling and terminal state verification
- Error handling and validation feedback
- Accessibility audit with axe-core
- CI integration in GitHub Actions

### Out of Scope

- Visual regression screenshots (future phase)
- Cross-browser testing beyond Chromium (future phase)
- Performance testing via Playwright (separate phase)

## 3. Test Framework Setup

### 3.1. Location

Tests reside in `tests/e2e/` at the repository root, separate from
portal source code per constitution §10.5 (all tests in `tests/`).

### 3.2. Dependencies

```json
{
  "@playwright/test": "latest",
  "@axe-core/playwright": "latest"
}
```

### 3.3. Configuration

`tests/e2e/playwright.config.ts`:
- Base URL: `http://localhost:5173` (Vite dev server)
- Browser: Chromium only (learning scope)
- Timeout: 30 seconds per test
- Retries: 0 (fail fast for learning)
- Reporter: HTML + list
- Web server: Start portal dev server before tests

### 3.4. Test Helper

Create a base fixture that:
- Navigates to the portal home page
- Waits for the app to be interactive (Sidebar visible)
- Provides helper methods for common operations

## 4. Test Scenarios

### 4.1. Navigation Tests

| Test | Description |
|------|-------------|
| `should display sidebar with operation links` | Verify all 4 operations appear in sidebar |
| `should navigate to operation page` | Click operation → verify breadcrumb and form |
| `should display home page by default` | Root URL shows HomePage content |
| `should toggle sidebar collapse` | Click collapse → verify sidebar contracts |

### 4.2. Operation Form Tests

For each operation type (move, create, upload, delete):

| Test | Description |
|------|-------------|
| `should display correct form fields` | Verify form has expected inputs per operation |
| `should show validation errors for empty fields` | Submit empty → verify error messages |
| `should submit form and show job status` | Fill form → submit → verify job card appears |

### 4.3. Job Polling Tests

| Test | Description |
|------|-------------|
| `should show processing state during polling` | Submit → verify spinner/processing indicator |
| `should show completed state when job finishes` | Wait for terminal state → verify success UI |

### 4.4. Error Handling Tests

| Test | Description |
|------|-------------|
| `should show error when API is unreachable` | Block API → submit → verify error display |

### 4.5. Accessibility Tests

| Test | Description |
|------|-------------|
| `should pass axe accessibility audit on home page` | Run axe on HomePage |
| `should pass axe accessibility audit on operation page` | Run axe on OperationPage |

## 5. Mock Strategy

### 5.1. API Mocking

Use Playwright's `page.route()` to intercept API calls and return
controlled responses. This avoids requiring the full backend stack for
E2E tests.

```typescript
await page.route('**/api/files/**', route => {
  route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ jobId: 'test-job-id', status: 'Accepted' })
  });
});
```

### 5.2. Polling Mock

Mock the job status endpoint to return progressive states:
1. First call: `{ state: "Created" }`
2. Second call: `{ state: "Processing" }`
3. Third call: `{ state: "Completed" }`

This verifies the polling UI without requiring real backend processing.

## 6. CI Integration

### 6.1. GitHub Actions

Add an `e2e-tests` job to `.github/workflows/ci.yml`:

```yaml
e2e-tests:
  runs-on: ubuntu-latest
  needs: [portal-checks]
  steps:
    - uses: actions/checkout@v4
    - uses: actions/setup-node@v4
      with:
        node-version: '22'
    - name: Install portal dependencies
      run: cd portal && npm ci
    - name: Install Playwright
      run: cd tests/e2e && npm ci && npx playwright install chromium
    - name: Run E2E tests
      run: cd tests/e2e && npx playwright test
    - uses: actions/upload-artifact@v4
      if: failure()
      with:
        name: playwright-report
        path: tests/e2e/playwright-report/
```

### 6.2. Test Execution

- Tests run against the portal dev server with mocked API routes
- No backend required (Playwright route interception)
- Headless Chromium in CI

## 7. File Structure

```
tests/e2e/
├── package.json
├── playwright.config.ts
├── tests/
│   ├── navigation.spec.ts
│   ├── operations.spec.ts
│   ├── job-polling.spec.ts
│   ├── error-handling.spec.ts
│   └── accessibility.spec.ts
└── fixtures/
    └── test-fixtures.ts
```

## 8. Acceptance Criteria

- [ ] Playwright tests pass for all 4 operation types
- [ ] Navigation tests verify sidebar, breadcrumb, and routing
- [ ] Job polling test verifies state transitions in the UI
- [ ] Accessibility tests pass axe audit with no critical violations
- [ ] E2E tests run in CI via GitHub Actions
- [ ] All existing tests continue to pass
- [ ] Test report is uploadable as CI artifact on failure

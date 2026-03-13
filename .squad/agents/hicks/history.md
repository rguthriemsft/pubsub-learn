# Hicks — DevOps Engineer

## Project Context

- **Owner:** Richard Guthrie
- **Project:** Portal job processing system — C#/.NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL
- **Stack:** C# 14, .NET 10, FastEndpoints, Azure Event Grid, Redis, Azure SQL, GitHub Spec Kit
- **Platform:** GitHub, GitHub Actions, Azure (Bicep deployments)
- **Created:** 2026-03-12

## Learnings

### 2026-03-12 — Onboarding Context

- **Split from Kane**: Hicks was created to take over DevOps/Cloud responsibilities that were overloading Kane. Kane retains Platform (Aspire, Docker, local dev). Hicks owns CI/CD, Azure deployment, dev tunnels, and integration test infrastructure.
- **Key gap**: Zero integration/E2E tests. This is the team's #1 technical debt, identified in two retros (March 8 and March 12). Building integration test infrastructure in CI is Hicks' first priority.
- **Dev tunnel knowledge**: Ephemeral tunnels (`devtunnel host -p 7071 --allow-anonymous`) are reliable. Pre-created tunnels frequently fail to forward traffic. Scripts in `scripts/devtunnel-*.sh`.
- **Current CI state**: No GitHub Actions workflows exist yet. Build/test is manual: `dotnet build` from root, `dotnet test --filter "FullyQualifiedName!~Integration"`.
- **Aspire in CI**: Unknown if Aspire can run in GitHub Actions. Needs research. Testcontainers.Redis is used for integration tests locally.
- **Azure target**: Bicep templates in `infra/`. Deployment target TBD.

### 2026-03-13 — Playwright Project Separation in CI

- **Issue**: CI job `e2e-tests` was running ALL Playwright projects (chromium + real-backend) but only starting the Vite dev server. The `real-backend` project requires Aspire AppHost to be running for API access. Result: 27 tests failing with `ECONNREFUSED` on API calls.
- **Root cause**: `npx playwright test` without `--project` flag runs all projects defined in `playwright.config.ts`.
- **Fix**: Changed `e2e-tests` job (line 191) to run only `--project=chromium`, which uses mocked APIs via `grepInvert: /@real-backend/`.
- **Architecture**: Two separate CI jobs for two Playwright project types:
  - `e2e-tests` (required): Fast mocked tests, chromium project only, no backend needed
  - `e2e-real-backend` (optional, line 308+): Full-stack tests with Aspire backend, `continue-on-error: true`
- **Playwright config pattern**: Use `grep` and `grepInvert` with test tags (e.g., `@real-backend`) to separate test suites. Projects can have different baseURLs, timeouts, and video/trace settings.
- **Spec alignment**: Integration Testing Spec §6.2 and §4.7 describe this architecture but don't explicitly state the CI job structure. Recommended adding clarity about Playwright project-to-CI-job mapping.
- **Lesson**: Always specify `--project` when running Playwright in CI if your config defines multiple projects, unless you truly want all projects to run together.

# Hudson — React Frontend Engineer

## Project Context
Portal Job Processing System — C# 14, .NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL.
User: Richard Guthrie. Using GitHub Spec Kit for spec-driven development.
Portal UI will be a React SPA at portal/ that polls job status and displays file operation results.

## Learnings
- Feature 5 (portal-ui) not yet started — needs full Speckit pipeline first
- Job status polling endpoint planned at GET /api/jobs/{id}/status
- React app scaffolding with Vite (when ready)
- **Demo Observations:** Portal resilience is production-solid (retries, error boundaries, polling backoff). Demo failures were infra (port config, API gaps), not frontend. Add startup health check + .env template + demo checklist before next demo.
- **Cross-Agent Note** (2026-03-11): Parker's pre-demo checklist includes portal dev server health check. Coordinate `.env.local.example` creation with Parker's demo validation script. Startup output enhancement should display API target URL for debugging.
- **E2E Testing API Mocking** (2025-01-27): Pages that fetch data on mount need API mocking in chromium project tests. Use `page.route('**/api/endpoint?*', ...)` directly in tests to mock endpoints. The JobHistoryPage calls `/api/jobs?page=1&pageSize=100` on mount, so navigation test needed mocking to avoid ECONNREFUSED. Pattern documented in `.squad/decisions/inbox/hudson-playwright-api-mocking.md`. Real-backend tests need separate CI job with Aspire running (already exists as `e2e-real-backend`).

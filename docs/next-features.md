# Proposed Next Features — Portal Job System

**Purpose**: Features designed to teach specific skills through the Spec Kit pipeline while filling real gaps in the system.

---

## Phase 7: Bug Fix Sprint (Foundation)

**Why first**: 20 bugs identified in bug bash. Fix the critical/high ones before adding features.

| Feature | Teaches | Bugs Addressed |
|---------|---------|---------------|
| 7a. Fix MockJobsService with in-memory storage | DI patterns, state management | BUG-003 |
| 7b. CORS + EventGrid config hardening | Security config, fail-fast patterns | BUG-001, BUG-002 |
| 7c. Middleware ordering fix | ASP.NET pipeline understanding | BUG-008 |
| 7d. Portal polling cleanup + retry | React lifecycle, resilience patterns | BUG-004, BUG-010, BUG-011 |

---

## Phase 8: Security Hardening (Feature 6)

**Spec**: `specs/api/security-hardening.spec.md`
**Branch**: `006-security-hardening`

### What to build
- Rate limiting middleware (per-IP and per-correlation-ID)
- Input sanitization beyond path validation (request size limits, content type enforcement)
- Security headers (CSP, HSTS, X-Content-Type-Options, X-Frame-Options)
- CORS lockdown with environment-based origin lists
- Request logging with PII redaction

### What it teaches
- OWASP Top 10 applied to real code
- ASP.NET middleware pipeline ordering
- Security-by-default configuration patterns
- Spec Kit workflow for cross-cutting concerns (not just features)

---

## Phase 9: Observability Deep-Dive (Feature 7)

**Spec**: `specs/observability/telemetry.spec.md`
**Branch**: `007-observability`

### What to build
- Custom OpenTelemetry metrics: job submission rate, processing latency histogram, failure rate counter
- Distributed tracing: portal → API → Event Grid → Worker with W3C trace context propagation
- Structured logging standardization across all services
- Health check dashboard endpoint (`/health` returning Redis + SQL + EventGrid status)
- Aspire Dashboard integration with custom metrics panels

### What it teaches
- OpenTelemetry SDK in .NET and React
- Distributed tracing across async boundaries (Event Grid)
- Structured logging with semantic conventions
- Health check patterns for microservices

---

## Phase 10: Performance & Load Testing (Feature 8)

**Spec**: `specs/performance/load-testing.spec.md`
**Branch**: `008-performance`

### What to build
- k6 load test scripts for all API endpoints
- Redis connection pooling optimization
- API response compression (Brotli/gzip)
- Portal bundle splitting and lazy loading
- Benchmark tests for Jobs Service operations
- Performance budgets enforced in CI

### What it teaches
- Load testing methodology and tooling
- Redis performance tuning
- React performance optimization (React DevTools Profiler, lighthouse)
- Performance regression detection in CI/CD

---

## Phase 11: End-to-End Testing with Playwright (Feature 9)

**Spec**: `specs/portal/e2e-tests.spec.md`
**Branch**: `009-playwright-e2e`

### What to build
- Playwright test suite for portal workflows
- Submit move operation → poll → verify completion
- Validation error scenarios (empty paths, traversal attempts)
- Sidebar navigation and page transitions
- Error boundary triggering and recovery
- Accessibility audit tests (axe-core integration)

### What it teaches
- Playwright test patterns (.NET edition per constitution)
- Accessibility testing automation
- E2E test architecture (page objects, fixtures)
- Test environment management (Aspire + Playwright)

---

## Phase 12: Infrastructure as Code (Feature 10)

**Spec**: `specs/infrastructure/azure-resources.spec.md`
**Branch**: `010-infrastructure`

### What to build
- Bicep modules: Functions, Event Grid, Redis, SQL, Storage, App Service
- Managed Identity configuration for all service-to-service auth
- GitHub Actions CI/CD pipeline (build → test → deploy)
- Environment configuration (dev, staging, production)
- Cost estimation documentation

### What it teaches
- Azure Bicep module patterns
- Managed Identity (passwordless auth)
- CI/CD pipeline design
- Infrastructure cost optimization

---

## Phase 13: Brownfield Evolution (Feature 11)

**Spec**: `specs/api/read-operations.spec.md`
**Branch**: `011-read-operations`

### What to build
- GET /api/files — list files in root
- GET /api/files?path=/documents — list files in directory
- GET /api/files/{path}/properties — file metadata
- PATCH /api/files/{path}/properties — update metadata

### What it teaches
- Adding features to an existing codebase without breaking changes
- API versioning considerations
- Read vs write endpoint patterns (caching, idempotency)
- Database schema evolution

---

## Feature Priority

| Phase | Feature | Impact | Effort | Recommended Order |
|-------|---------|--------|--------|-------------------|
| 7 | Bug Fix Sprint | Critical | Low | 1st — foundation |
| 8 | Security Hardening | High | Medium | 2nd — before any deployment |
| 9 | Observability | High | Medium | 3rd — visibility before scale |
| 11 | Playwright E2E | High | Medium | 4th — quality gate |
| 10 | Performance | Medium | Medium | 5th — optimize what works |
| 12 | Infrastructure | High | High | 6th — deploy what's tested |
| 13 | Read Operations | Medium | Medium | 7th — brownfield evolution |

---

## Learning Plan Improvements

### What's Missing from the Current Plan

1. **No security phase** — The plan jumps from features to infrastructure without hardening
2. **No observability depth** — Aspire Dashboard exists but no custom metrics or tracing
3. **No performance testing** — 296 tests but zero load tests
4. **No E2E tests** — Unit and contract tests only; no browser automation
5. **No bug fix workflow** — The plan doesn't teach how to handle bugs found in production
6. **No brownfield evolution** — All features are greenfield; no teaching of adding to existing code
7. **Spec-first was violated** — Feature 5 was built YOLO; the plan should enforce the pipeline

### Structural Improvements

1. **Add a "Bug Fix Sprint" template** — Teach spec-driven bug fixing (spec the fix, plan, implement, review)
2. **Add cross-cutting concern specs** — Security and observability aren't features; they need their own spec pattern
3. **Add a "Brownfield Evolution" phase** — Teach adding features to existing code with backward compatibility
4. **Enforce spec-first with a gate** — No implementation branch without a passing checklist
5. **Add performance budgets to constitution** — API latency, bundle size, test execution time
6. **Add security requirements to constitution** — OWASP Top 10 compliance checklist per feature
7. **Create a "Day 2 Operations" phase** — Monitoring, alerting, incident response, rollback procedures

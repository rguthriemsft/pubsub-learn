# Proposed Next Features — Portal Job System

**Updated**: 2026-03-10
**Purpose**: Features designed to teach specific skills through the Spec Kit pipeline while filling real gaps. Brutally honest about what's missing and why.

---

## Honest Assessment: What's Missing

This project is a **great learning demo** but it's **not production-ready**. Here's what's missing:

1. **Security**: No rate limiting, no CSP headers, CORS is wide open, EventGrid uses access keys not Managed Identity
2. **Observability**: Using Aspire defaults only — no custom metrics, no distributed trace span across EventGrid, health checks are shallow
3. **Performance**: No load tests, no benchmarks, no idea where the bottleneck is, no caching strategy
4. **End-to-End Testing**: 333 tests but zero that prove the whole system works together
5. **Error Recovery**: No dead letter queue, no retry dashboard, no manual retry mechanism
6. **Data**: No real persistence — MockJobsService loses everything on restart

These are all **great learning features** because they teach skills that are critical for production systems and hard to learn from tutorials alone.

---

## Phase 8: Bug Fix Sprint (Foundation)

**Why first**: 23 unfixed bugs. Fix critical + high before adding features.

| Sub-phase | Teaches | Bugs |
|-----------|---------|------|
| 8a. CORS + EventGrid hardening | Security config, fail-fast patterns | BUG-001, BUG-002 |
| 8b. Portal polling cleanup + retry | React lifecycle, error boundaries | BUG-004, BUG-007, BUG-010, BUG-011 |
| 8c. Middleware ordering + health checks | ASP.NET pipeline, defense in depth | BUG-008, BUG-009 |
| 8d. Type alignment + UX polish | Contract compliance, user experience | BUG-005, BUG-013, BUG-012, BUG-015 |

**Spec Kit lesson**: Bug fixes still follow spec-first. Each sub-phase gets a mini-spec documenting the problem, the fix, and the acceptance criteria. This teaches that spec-driven isn't just for greenfield — it's for every change.

---

## Phase 9: Security Hardening (Feature 8)

**Spec**: `specs/api/security-hardening.spec.md`
**Branch**: `008-security-hardening`

### What to Build
- Rate limiting middleware (per-IP, per-correlation-ID, configurable)
- Input sanitization depth (request size limits, path traversal prevention, regex DoS)
- Security headers (CSP, HSTS, X-Content-Type-Options, X-Frame-Options, Referrer-Policy)
- CORS lockdown with environment-based origin lists (fail-fast in prod)
- Request/response logging with PII redaction
- Managed Identity for EventGrid + Redis + SQL (replace access keys)

### What It Teaches
- OWASP Top 10 applied to real code (not a tutorial)
- ASP.NET middleware pipeline ordering (security middleware goes first)
- Security-by-default configuration patterns
- Spec Kit workflow for cross-cutting concerns (not just features)
- How to write a security spec that's testable

### Why It Matters for the Learning Plan
The current codebase has zero security hardening. A learner completing this phase will understand why security is a feature, not an afterthought. The spec-first approach means security requirements are documented before any middleware is written.

---

## Phase 10: Observability Deep-Dive (Feature 9)

**Spec**: `specs/observability/telemetry.spec.md`
**Branch**: `009-observability`

### What to Build
- Custom OpenTelemetry metrics: job submission rate counter, processing latency histogram, failure rate by operation type
- Distributed tracing: portal → API → EventGrid → Worker → completion with W3C trace context
- Structured logging standardization with correlation ID in every log entry
- Deep health checks: `/health` returns Redis + SQL + EventGrid status with latency
- Aspire Dashboard custom metrics panels
- Alert threshold definitions (spec-only — implementation deferred to Azure Monitor)

### What It Teaches
- OpenTelemetry SDK beyond the defaults (custom meters, histograms, tags)
- Distributed tracing across async boundaries (EventGrid breaks the trace — how to bridge it)
- Health check patterns (liveness vs readiness vs startup probes)
- How to spec observability requirements (SLIs, SLOs, alert thresholds)

### Why It Matters for the Learning Plan
The current plan mentions observability (constitution §6.4) but only teaches the default Aspire integration. A serious production system needs custom metrics and deep health checks. This phase bridges "turn it on" to "actually understand it."

---

## Phase 11: Playwright E2E Testing (Feature 10)

**Spec**: `specs/portal/e2e-testing.spec.md`
**Branch**: `010-playwright-e2e`

### What to Build
- Playwright test suite for portal workflows:
  - Submit each operation type (move, create, upload, delete)
  - Verify polling shows status updates
  - Verify terminal states (Completed, Failed) stop polling
  - Verify error handling (invalid inputs, API errors)
- Accessibility audit with Playwright axe integration
- Visual regression screenshots
- CI integration (Playwright in GitHub Actions)

### What It Teaches
- Playwright setup with React + Vite
- End-to-end testing patterns (arrange → act → assert at browser level)
- Accessibility testing (WCAG compliance, screen reader compatibility)
- CI integration with browser testing (headless Chrome in GitHub Actions)

### Why It Matters for the Learning Plan
333 tests is impressive but hollow without E2E proof. The portal has never been tested at the browser level. This phase teaches the testing pyramid — unit tests are fast but E2E tests prove the system works.

---

## Phase 12: Performance & Load Testing (Feature 11)

**Spec**: `specs/performance/load-testing.spec.md`
**Branch**: `011-performance`

### What to Build
- k6 load test scripts for all API endpoints
- Performance baseline: p50, p95, p99 latency under load
- Redis optimization: connection pooling, pipeline batching, memory analysis
- Portal bundle analysis and code splitting with React.lazy
- API response compression (gzip/brotli)
- SQL query plan analysis for the fallback reader
- Performance budget enforcement in CI

### What It Teaches
- Load testing methodology (not just "hit it hard" — proper ramp-up, steady state, cool-down)
- Performance profiling across the stack (API → Redis → SQL)
- React bundle optimization (tree shaking, code splitting, lazy loading)
- Performance budgets as CI gates

---

## Phase 13: Infrastructure Deployment (Feature 12)

**Spec**: `specs/infra/deployment.spec.md`
**Branch**: `012-deployment`

### What to Build
- OIDC federation setup guide (Azure AD → GitHub Actions)
- `az deployment group create` with the existing Bicep modules
- Post-deployment smoke test script
- Environment-specific app settings injection
- Managed Identity role assignments (Redis Data Owner, SQL db_datareader, EventGrid Data Sender)
- DNS + SSL configuration guide
- Cost monitoring with Azure Cost Management alerts

### What It Teaches
- Real Azure deployment end-to-end
- OIDC authentication for CI/CD (no stored secrets)
- Managed Identity role assignments (the hardest part of passwordless auth)
- Cost monitoring (the forgotten NFR)

---

## Phase 14: Brownfield Evolution — Read API (Feature 13)

**Spec**: `specs/api/read-operations-v2.spec.md`
**Branch**: `013-read-operations-v2`

### What to Build
- Full Redis implementation of ListJobsAsync (replace mock stub)
- SQL implementation of GetJobCountsByStateAsync for historical data
- Job History data grid in portal with sorting, filtering, pagination
- Real-time job count dashboard widget on HomePage
- Export job history to CSV

### What It Teaches
- Brownfield evolution on an existing API (extending without breaking)
- Redis SCAN for efficient key iteration
- SQL aggregation queries with Dapper
- Fluent UI DataGrid component
- Feature flag for switching between mock and real data

---

## Learning Plan Improvements — Brutally Honest Critique

### What's Wrong with the Current Learning Plan

1. **No security phase**. A learning plan that teaches building APIs without teaching how to secure them is incomplete. OWASP should be Phase 8, not "maybe someday."

2. **Observability is one paragraph**. Constitution §6.4 mandates OpenTelemetry but the learning plan says "add Aspire" and moves on. Custom metrics, distributed tracing, and health checks need their own phase.

3. **No E2E testing**. 333 tests and zero proof the system works. The testing pyramid is missing its top. Playwright should be a required phase.

4. **No performance baseline**. We have no idea how fast or slow this system is. k6 load testing should be required before calling anything "production-ready."

5. **The YOLO incident proves the plan needs guardrails**. The plan says "spec-first" but doesn't enforce it. The CI gate we added should have been in the plan from day one.

6. **Mock services are a crutch**. The plan should teach real integration earlier. MockJobsService hid BUG-003 for an entire feature. Integration tests with Testcontainers should be required, not optional.

7. **No deployment phase is actually completed**. The Bicep templates exist but nobody has deployed them. A learning plan that ends at "write the templates" doesn't teach deployment.

8. **Bug fix workflow is missing**. Real engineering is 50% bug fixes. The plan should include a bug fix phase that teaches spec-driven bug resolution.

9. **No retrospective process in the plan**. The retro we just did is the first one since the project started. The plan should mandate retros after every 2-3 features.

### What Should Change

| Current Gap | Proposed Fix |
|------------|-------------|
| No security phase | Add Phase 9 (Security Hardening) as required |
| Shallow observability | Add Phase 10 (Observability Deep-Dive) as required |
| No E2E tests | Add Phase 11 (Playwright) as required |
| No performance baseline | Add Phase 12 (Load Testing) as recommended |
| No YOLO safeguards | Add CI spec-first gate to Phase 0 (Environment Setup) |
| Mock-only development | Require Docker + integration tests from Phase 5 onward |
| No deployment | Add Phase 13 (Real Deployment) as the capstone |
| No bug fix workflow | Add Phase 8 (Bug Fix Sprint) between features and hardening |
| No retros | Mandate retro after every 2 features |

### Priority Order for a Revised Learning Plan

```
Phase 0:  Environment Setup (+ CI spec-first gate)
Phase 1:  Constitution
Phase 2:  Custom Agents
Phase 3:  System Specification
Phase 4:  Event Specifications
Phase 5:  Feature Specs + Implementation (5 features)
Phase 6:  Infrastructure (Bicep)
Phase 7:  Brownfield Evolution
Phase 8:  Bug Fix Sprint            ← NEW (teaches spec-driven bug resolution)
Phase 9:  Security Hardening        ← NEW (teaches OWASP, Managed Identity)
Phase 10: Observability Deep-Dive   ← NEW (teaches custom OTel, tracing)
Phase 11: Playwright E2E            ← NEW (teaches testing pyramid top)
Phase 12: Performance Testing       ← NEW (teaches load testing, profiling)
Phase 13: Real Deployment           ← NEW (teaches actual Azure deployment)
Phase 14: Retrospective & Skills    ← NEW (teaches continuous improvement)
```

This turns a 7-phase plan into a 14-phase plan. Phases 0-7 can be completed in 1-2 days. Phases 8-14 add another 2-3 days. Total: **3-5 days for a comprehensive learning experience** that covers the full engineering lifecycle.

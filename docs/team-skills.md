# Team Skills — Portal Job System Squad

Skills the team should develop and have available for future work.

---

## Existing Skills (Demonstrated)

### Architecture & Design
- **spec-driven-development**: Full Spec Kit pipeline (constitution → specify → clarify → checklist → plan → tasks → implement)
- **fastendpoints-repr**: REPR pattern with groups, validators, and pre-processors
- **redis-optimistic-locking**: WATCH/MULTI/EXEC with retry for concurrent state transitions
- **aspire-orchestration**: AppHost resource wiring with health checks and dashboard

### Code Quality
- **gilfoyle-review**: Brutal quality gate catching constitution violations, security issues, and performance problems
- **contract-testing**: WebApplicationFactory + NSubstitute for HTTP contract verification
- **fluent-ui-theming**: Token-based styling with makeStyles() and zero hardcoded values

### React/Frontend
- **react-polling-hook**: Exponential backoff polling with cleanup and terminal state detection
- **fluent-ui-v9-components**: Breadcrumb, Card, Badge, MessageBar, Field, Input patterns
- **api-client-patterns**: Fetch-based client with correlation ID propagation and resilient error parsing

---

## Skills to Develop (Gaps Identified)

### Security Skills
- **owasp-api-security**: API security hardening (rate limiting, input sanitization, CORS lockdown)
- **azure-managed-identity**: Passwordless authentication for Redis, SQL, Event Grid, Storage
- **csp-headers**: Content Security Policy configuration for the portal SPA
- **input-validation-depth**: Path traversal prevention on both client and server, regex DoS prevention

### Performance Skills
- **redis-caching-strategy**: Cache invalidation patterns, TTL management, memory optimization
- **react-performance-profiling**: React DevTools Profiler, bundle analysis, code splitting
- **sql-query-optimization**: Index strategy, query plan analysis, N+1 detection
- **load-testing**: k6 or Locust for API endpoint stress testing

### Observability Skills
- **opentelemetry-custom-metrics**: Custom counters, histograms for job processing latency
- **distributed-tracing**: End-to-end trace from portal → API → Event Grid → Worker → completion
- **structured-logging-analysis**: Log correlation across services, alert rule creation
- **health-check-patterns**: Deep health checks (Redis + SQL + Event Grid connectivity)

### Infrastructure Skills
- **bicep-modules**: Modular Azure resource templates with parameter validation
- **azure-functions-isolated**: .NET isolated worker model for Azure Functions
- **event-grid-dead-letter**: Dead letter queue configuration and retry policies
- **github-actions-cicd**: Build → test → deploy pipeline with environment gates

### Testing Skills
- **playwright-e2e**: End-to-end browser tests for portal workflows
- **testcontainers-integration**: Redis + SQL containers for integration test isolation
- **mutation-testing**: Stryker.NET for measuring test quality beyond coverage
- **chaos-engineering**: Simbit/Polly fault injection for resilience testing

### Architecture Skills
- **event-sourcing-patterns**: Event-driven state reconstruction from Event Grid events
- **saga-pattern**: Distributed transaction management across services
- **feature-flags**: Environment-based service switching and gradual rollout
- **api-versioning**: Header-based or URL-based API version management

---

## Skill Priority Matrix

| Skill | Impact | Effort | Priority |
|-------|--------|--------|----------|
| owasp-api-security | High | Medium | 🔴 Critical |
| azure-managed-identity | High | Medium | 🔴 Critical |
| opentelemetry-custom-metrics | High | Low | 🟡 High |
| playwright-e2e | High | Medium | 🟡 High |
| bicep-modules | High | High | 🟡 High |
| load-testing | Medium | Low | 🟢 Medium |
| feature-flags | Medium | Low | 🟢 Medium |
| mutation-testing | Medium | Medium | 🟢 Medium |
| chaos-engineering | Medium | High | 🔵 Low |
| event-sourcing-patterns | Low | High | 🔵 Low |
|-----------|--------------|---------|------|
| C#/.NET 10 | Expert | 296 passing tests, async-first, DI throughout | No |
| FastEndpoints | Advanced | REPR pattern, preprocessors, validators | No (but should document quirks) |
| Redis/StackExchange | Advanced | WATCH/MULTI/EXEC, TTL, optimistic locking | No |
| xUnit Testing | Advanced | Contract tests, mocking patterns, NSubstitute | No |
| React/TypeScript | Intermediate | Working SPA, hooks, but Parker found 11 criticals | Yes — constitution compliance |
| Fluent UI v9 | Intermediate | Components used correctly but token discovery was manual | Yes — needs cheat sheet |
| Azure Functions | Intermediate | EventGrid triggers, Polly resilience | No |
| Spec Kit Pipeline | Advanced | Full pipeline exercised across 5 features | No |
| Infrastructure/Bicep | None | Phase 6 not started | Yes — critical gap |
| CI/CD (GitHub Actions) | None | No workflows exist | Yes — critical gap |
| OpenTelemetry (Frontend) | None | Portal has zero instrumentation | Yes |
| Security Testing | None | No OWASP scanning, no pen testing | Yes |
| Performance Testing | None | No load tests, no benchmarks | Yes |
| Accessibility Testing | Basic | ARIA labels present but no automated a11y tests | Yes |

---

## Recommended Skills to Add to the Team

### 1. `azure-bicep-specialist` (Priority: HIGH)
**Why**: Phase 6 (Infrastructure) is blocked without IaC expertise.
**Skills needed**: Bicep module composition, managed identity setup, Event Grid topic configuration, Redis/SQL provisioning, cost-optimized SKU selection.
**Deliverable**: `infra/main.bicep` + modules for all 5 Azure resources.

### 2. `github-actions-engineer` (Priority: HIGH)
**Why**: No CI/CD exists. All quality gates are manual. PRs merge on trust.
**Skills needed**: GitHub Actions workflow authoring, .NET build/test matrix, Node.js build/test, branch protection rules, status checks.
**Deliverable**: `.github/workflows/ci.yml` with build + test on PR, block merge on failure.

### 3. `otel-frontend-engineer` (Priority: MEDIUM)
**Why**: Constitution §6.4 says "All components MUST use OpenTelemetry." Portal has zero instrumentation.
**Skills needed**: `@opentelemetry/sdk-trace-web`, `@opentelemetry/exporter-otlp-http`, React error boundary integration, custom spans for API calls and polling.
**Deliverable**: Portal OTLP trace export to Aspire Dashboard.

### 4. `security-reviewer` (Priority: MEDIUM)
**Why**: No OWASP Top 10 analysis has been done. CORS is open to localhost. No rate limiting. No CSP headers. No input sanitization beyond path validation.
**Skills needed**: OWASP Top 10 checklist, CSP header configuration, rate limiting middleware, secrets scanning (detect accidentally committed keys).
**Deliverable**: Security hardening feature spec + implementation.

### 5. `performance-engineer` (Priority: MEDIUM)
**Why**: No load testing, no SLA targets, no benchmarks. System.md says "10-99 jobs/minute" but nobody verified it.
**Skills needed**: k6/Locust load testing, .NET BenchmarkDotNet, React Lighthouse audits, Redis connection pool tuning.
**Deliverable**: Performance baseline report + load test scripts.

### 6. `accessibility-specialist` (Priority: LOW)
**Why**: ARIA labels exist but no automated testing (axe-core, Playwright a11y). Keyboard navigation partially implemented.
**Skills needed**: axe-core integration with Vitest, WCAG 2.1 AA compliance audit, screen reader testing.
**Deliverable**: Accessibility test suite + compliance report.

---

## Skills Files to Create in `.github/agents/`

The following agent instruction files should be created for future work:

```
.github/agents/
├── azure-bicep-specialist.agent.md      # IaC generation & validation
├── github-actions-engineer.agent.md     # CI/CD workflow authoring
├── otel-frontend-engineer.agent.md      # Frontend observability
├── security-reviewer.agent.md           # OWASP analysis & hardening
├── performance-engineer.agent.md        # Load testing & benchmarks
└── accessibility-specialist.agent.md    # WCAG compliance & a11y tests
```

---

## Existing Skills to Document Better

### FastEndpoints Quirks (save the next team hours)
- `SendAsync` is an extension on `HttpResponse`, not on the endpoint base class
- `WriteAsJsonAsync` overrides `ContentType` — must pass explicit content type parameter
- `UseProblemDetails()` returns `application/problem+json`, not `application/json`
- 405 Method Not Allowed is NOT auto-generated — unmatched methods return 404
- EmptyBodyPreProcessor must skip GET/HEAD/OPTIONS methods

### Fluent UI v9 Token Cheat Sheet
- Brand blue: `tokens.colorBrandBackground` (not `#0078d4`)
- Dark sidebar: `tokens.colorNeutralBackground6` (not `#1b1a19`)
- Hover state: `tokens.colorBrandBackgroundHover`
- Standard spacing: `tokens.spacingHorizontalL` = 16px, `tokens.spacingHorizontalXXL` = 24px
- All styling via `makeStyles()` — never inline `style` props

### dotnet test Output Capture
- Use `script -q -c 'TERM=dumb dotnet test ...' /tmp/output.txt` to capture output
- Plain `TERM=dumb` with pipe/tee/grep fails due to ANSI code stripping
- Alternative: `--logger "trx"` for machine-readable XML output

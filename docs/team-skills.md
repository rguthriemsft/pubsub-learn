# Team Skills — Portal Job System Squad

**Updated**: 2026-03-10
**Purpose**: Skills demonstrated, gaps identified, and skills to create for future work.

---

## Skills Demonstrated (Expert Level)

These are skills the team has proven through delivered, tested, reviewed code.

### Spec-Driven Development
- **spec-kit-pipeline**: Full pipeline mastery — specify → clarify → checklist → plan → tasks → implement
- **constitution-governance**: RFC 2119 rule authoring, amendment process, version bumps
- **cross-artifact-analysis**: Detecting contradictions between specs, plans, and code
- **spec-first-enforcement**: Automated CI gates, PR templates, §8.4 YOLO prohibition

### Backend (.NET 10)
- **fastendpoints-repr**: REPR pattern with groups, validators, pre-processors, OpenAPI
- **redis-optimistic-locking**: WATCH/MULTI/EXEC with retry for concurrent state transitions
- **aspire-orchestration**: AppHost resource wiring, health checks, service discovery, dashboard
- **jobs-service-abstraction**: Interface-driven design with Redis primary + SQL fallback
- **async-first-design**: All I/O operations async/await, no blocking calls
- **dependency-injection**: Options pattern, scoped/singleton lifetimes, mock substitution
- **contract-testing**: WebApplicationFactory + NSubstitute for HTTP contract verification
- **brownfield-evolution**: Extending APIs without breaking existing contracts or tests

### Frontend (React + Fluent UI)
- **react-polling-hook**: Exponential backoff polling with cleanup and terminal state detection
- **fluent-ui-v9-theming**: Token-based styling with makeStyles(), zero hardcoded values
- **api-client-patterns**: Fetch-based client with correlation ID propagation, error parsing
- **error-boundary**: Class component error boundary with fallback UI

### Infrastructure
- **bicep-modules**: Modular Azure templates with parameter validation, cost-discipline compliance
- **github-actions-ci**: Multi-job pipeline with spec-first gate, build, test, validate, deploy
- **managed-identity**: User-assigned identity for inter-service authentication

### Process & Quality
- **gilfoyle-review**: Brutal quality gate that catches real issues (11 criticals on Feature 5)
- **bug-bash-methodology**: Systematic codebase audit identifying 20+ bugs across layers
- **agent-scope-management**: 5-8 tasks per agent for predictable completion
- **constitution-compliance**: Binary pass/fail against RFC 2119 rules

---

## Skills Gaps (Identified But Not Yet Demonstrated)

### 🔴 Critical — Blocking Production Readiness

| Skill | Why It's Critical | Learning Feature |
|-------|-------------------|------------------|
| **owasp-api-security** | No rate limiting, input sanitization incomplete, CORS too permissive | Feature 8: Security Hardening |
| **managed-identity-auth** | Bicep creates identity but apps don't use it for Redis/SQL/EventGrid auth yet | Feature 8 |
| **end-to-end-testing** | 333 tests but zero E2E — no proof the system works as a whole | Feature 9: Playwright E2E |

### 🟡 High — Important for Operational Excellence

| Skill | Why It Matters | Learning Feature |
|-------|---------------|------------------|
| **opentelemetry-custom-metrics** | Aspire gives us traces but no custom business metrics (job latency, failure rate) | Feature 10: Observability |
| **distributed-tracing-deep** | Traces exist but don't span portal → API → EventGrid → Worker → completion | Feature 10 |
| **health-check-deep** | Health endpoint only checks Redis, not SQL or EventGrid | Feature 10 |
| **playwright-testing** | Portal has no browser-level tests, no accessibility audit | Feature 9 |
| **load-testing** | No performance baseline, no stress test, no idea where bottlenecks are | Feature 11: Performance |

### 🟢 Medium — Important for Team Growth

| Skill | Context | Learning Feature |
|-------|---------|------------------|
| **react-performance-profiling** | Bundle size unknown, no code splitting, no lazy loading | Feature 11 |
| **sql-query-optimization** | SQL is currently just a fallback reader — no indexing strategy | Feature 11 |
| **feature-flags** | MockJobsService in production code without environment switching | Feature 8 |
| **api-versioning** | No versioning strategy — adding/changing endpoints will eventually break clients | Feature 12 |
| **mutation-testing** | 333 tests but unknown mutation score — tests might be shallow | Future |

### 🔵 Low — Nice to Have

| Skill | Context |
|-------|---------|
| **chaos-engineering** | What happens when Redis goes down? EventGrid is unreachable? |
| **event-sourcing** | Current model is CRUD — event sourcing would give full audit trail |
| **saga-pattern** | Multi-step operations (move = copy + delete) need orchestration |
| **container-publishing** | .NET built-in container support vs Dockerfile |

---

## Recommended Squad Skills to Create

These should be created as `.squad/skills/` files following the skill.md template:

### Immediate (create now)

1. **fastendpoints-quirks** — Document all the framework gotchas:
   - `SendAsync` is on HttpResponse, not endpoint base
   - `WriteAsJsonAsync` overrides content type
   - `UseProblemDetails()` error format
   - Validator registration and FluentValidation patterns

2. **fluent-ui-token-reference** — Quick reference card:
   - Color tokens (colorBrandBackground, colorNeutralForeground3, etc.)
   - Spacing tokens (spacingHorizontalL, spacingVerticalM, etc.)
   - Typography tokens (fontSizeBase200, fontWeightSemibold, etc.)
   - Common component patterns (Card, Badge, Field, MessageBar)

3. **aspire-local-dev** — How to run and debug with Aspire:
   - Pre-pull Docker images (redis:7.4, aspire-dashboard)
   - `dotnet run --project aspire/AppHost`
   - Dashboard URL and how to read traces
   - Connection string injection via WithReference()

4. **dotnet-test-output-capture** — The shell workaround:
   - `script -q -c 'TERM=dumb dotnet test ...' /tmp/output.txt`
   - Why ANSI codes break standard capture
   - Alternative: `dotnet test --logger "console;verbosity=detailed"`

### Future (create when the skill is demonstrated)

5. **owasp-api-hardening** — After Feature 8
6. **playwright-portal-testing** — After Feature 9
7. **opentelemetry-custom-metrics** — After Feature 10
8. **load-testing-k6** — After Feature 11
9. **bicep-deployment-patterns** — After production deployment

---

## Proficiency Summary

| Domain | Level | Evidence |
|--------|-------|---------|
| Spec Kit Pipeline | Expert | 7 features through full pipeline |
| C# / .NET 10 | Expert | 308 tests, async-first, DI patterns |
| FastEndpoints | Expert | 8 endpoints, validators, middleware |
| Redis (StackExchange) | Expert | Optimistic locking, TTL, connection management |
| xUnit Testing | Expert | Unit + contract + integration patterns |
| React / TypeScript | Intermediate | 25 tests, polling hooks, Fluent UI components |
| Fluent UI v9 | Intermediate | Token-based theming, 7 component types |
| Azure Functions | Intermediate | Event handlers, idempotency, resilience |
| Bicep / IaC | Intermediate | Modular templates, cost discipline |
| GitHub Actions | Intermediate | Multi-job CI with spec-first gate |
| Security (OWASP) | Gap | No hardening, no pen testing |
| Playwright / E2E | Gap | No browser tests exist |
| OpenTelemetry (custom) | Gap | Using defaults only, no custom metrics |
| Performance Testing | Gap | No load tests, no benchmarks |
| Accessibility (WCAG) | Gap | No audit, basic ARIA only |

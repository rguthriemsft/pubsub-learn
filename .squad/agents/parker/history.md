# Project Context

- **Owner:** Richard Guthrie
- **Project:** Portal job processing system — C#/.NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL
- **Stack:** C# 14, .NET 10, FastEndpoints, Azure Event Grid, Redis, Azure SQL, GitHub Spec Kit
- **Created:** 2026-03-07

## Learnings

<!-- Append new learnings below. Each entry is something lasting about the project. -->

### 2025-03-08: Demo Prep Quality Failures — Integration Smoke Test Gap

Analyzed 7 issues that wasted 95 minutes during demo preparation. Root cause: **we tested components in isolation but never verified the system works as a whole**.

**Key findings**:
1. **Redis TLS health check failure**: Integration tests didn't run against Aspire-orchestrated dependencies
2. **Aspire port mismatch**: Demo script claimed API on 5079, actual config is 7031 — documentation drift
3. **MockJobsService in production**: Development scaffolding left in Program.cs, no static analysis to catch it
4. **DI internal constructor failure**: No container validation at startup or in tests
5. **Missing SQL schema init**: Referenced SQL scripts missing from source, no build validation
6. **NotImplementedException stubs**: No static analysis rule to ban them in production code
7. **Demo script inaccuracies**: Test count claims didn't match reality, no automated verification

**What we had**: 383 tests covering components (unit, contract, E2E)  
**What we lacked**: Integration smoke test verifying "does the app start and process one request?"

**Critical insight**: Having extensive test coverage means nothing if none of the tests verify the system boots successfully. We built a car with perfect components but never turned the key.

**Solutions implemented**:
1. Created pre-demo smoke test script (`.squad/skills/pre-demo-checklist/SKILL.md`)
2. Documented CI/CD gaps: no integration smoke tests, no DI validation, no static analysis for anti-patterns
3. Recommended expanding Parker's role to include smoke test maintenance and pre-demo verification

**Quality principle learned**: The happy path ("does it start?") is not trivial — it's the most important test. Integration smoke tests must be part of CI, not just manual pre-demo checks.

**Decisions to propose**:
- Add CI job: integration smoke test after build
- Enable `ValidateOnBuild` for DI container in tests
- Add static analysis: ban NotImplementedException and Mock types in production code
- Add documentation drift detection: verify demo script ports/URLs match actual config
- Constitution addition: "All demos require passing smoke tests 24h before demo time"

### 2025-03-08: Demo Script Accuracy — Documentation as Code

Fixed 7 inaccuracies in `docs/demo-script.md` identified during team retro. Root cause: documentation drift from actual configuration.

**Inaccuracies corrected**:
1. Test count: "25 Vitest tests" → **27** (verified via `npm test` output)
2. Total test count: 383 → **385** (27 Vitest + 27 Playwright + 331 .NET)
3. API port: `http://localhost:5079` → **`https://localhost:7031`** (verified in `aspire/AppHost/Program.cs`)
4. API protocol: HTTP → **HTTPS** (Aspire AppHost configures HTTPS endpoint)
5. Swagger URL references: all updated to use correct port and protocol
6. Troubleshooting section curl command: updated to `https://localhost:7031/swagger -k`

**Improvements added**:
1. **Port pinning documentation**: Added explicit note after "Wait for all services" section explaining that ports are pinned in AppHost configuration for consistency
2. **Docker pre-pull rationale**: Enhanced comment explaining WHY pre-pulling matters (Aspire DCP has 20-second container startup timeout)
3. **Health check wait guidance**: Added explicit 15-30 second wait instruction after `dotnet run` for services to become healthy

**Quality principle reinforced**: Documentation must be verified against actual configuration, not assumed to be correct. Demo scripts are executable specifications — they must match reality or demos fail. This is the documentation equivalent of "does it start?" smoke testing.

**Prevention strategy**: Demo script inaccuracies could be prevented by:
1. Automated verification script that extracts ports from AppHost and validates against demo script
2. CI job that runs demo script commands in dry-run mode
3. Pre-demo checklist that includes "verify all URLs in demo script are correct"

### 2026-03-11 — Cross-Agent Dependency Notes

- **Parker ↔ Kane**: Smoke test script extracts port configs from `aspire/AppHost/Program.cs`. Kane's Aspire skill documents port-pinning patterns; coordinate script parsing logic.
- **Parker ↔ Lambert**: Roslyn analyzer recommendations (mock detection, NotImplementedException) require Lambert's compiler expertise. Static analysis to be implemented in parallel with smoke test setup.
- **Parker ↔ Hudson**: Demo checklist depends on Hudson's `.env.local.example` configuration. Include portal dev server startup output check in pre-demo sequence.
- **Scope expansion**: Parker now owns pre-demo validation, smoke test maintenance, and CI integration test job design.


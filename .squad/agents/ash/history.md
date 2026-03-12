# Project Context

- **Owner:** Richard Guthrie
- **Project:** Portal job processing system — C#/.NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL
- **Stack:** C# 14, .NET 10, FastEndpoints, Azure Event Grid, Redis, Azure SQL, GitHub Spec Kit
- **Created:** 2026-03-07

## Learnings

<!-- Append new learnings below. Each entry is something lasting about the project. -->

## Integration Testing Specification (2026-03-12)

**Context**: Richard identified integration/E2E testing as #1 technical debt (flagged in March 8 and March 12 retros). System has 333+ unit tests but ZERO integration tests. Manual smoke test script exists but is not automated.

**Decisions Made**:
1. **Test Infrastructure**: Testcontainers for Redis/SQL, Aspire.Hosting.Testing for E2E orchestration, Playwright for Portal UI tests
2. **Test Categories**: API integration (real Redis/SQL, mocked Event Grid), Worker integration (full pipeline), E2E flow (full system), Portal E2E (Playwright)
3. **Event Grid in E2E**: Use webhook URL override pattern (same as local dev) to deliver events without dev tunnels or real Azure resources
4. **Database Schema Sync**: Use MSBuild to link production schema script (`aspire/AppHost/SqlScripts/init-jobs-table.sql`) into test projects
5. **Execution Time Target**: < 5 minutes initially, < 4 minutes as stretch goal after optimization
6. **Test Count Targets**: 50+ integration tests, 10+ E2E tests, 5+ Playwright tests

**Patterns Discovered**:
- Testcontainers fixtures with `IAsyncLifetime` for container lifecycle management
- xUnit collections for test isolation and fixture sharing
- WebApplicationFactory with ConfigureTestServices for API integration tests
- Aspire test host for full system orchestration in E2E tests
- Unique key prefixes (`test:{guid}:*`) for Redis test isolation

**Architecture Insights**:
- Integration tests complement (not replace) smoke test script
- Mock Event Grid for integration tests, use webhook for E2E tests
- SQL Server container initialization requires script execution via Testcontainers
- Test execution time is critical: parallelize where safe, optimize container startup

**Risks Identified**:
- Event Grid emulation limitations (no official local emulator)
- Test flakiness due to timing issues (mitigate with explicit waits, test isolation)
- Container startup failures (mitigate with health checks, increased timeouts)
- Developer adoption resistance (mitigate with documentation, training)

**Implementation Plan**: 4 weeks, 5 phases (Foundation, API Tests, Worker Tests, E2E Tests, CI Integration)

## 2026-03-12 - Spec Directive: No Implementation Code

**Directive from Richard**: Specifications must define WHAT and WHY, not HOW. Code examples, class names, method signatures, and other implementation details belong in the implementation phase, not the specification.

**Applied to**: `specs/integration-testing/spec.md`
- Removed all C# code blocks (```csharp)
- Removed all GitHub Actions YAML code blocks
- Removed class names, method signatures, using statements, and attribute decorators
- Replaced code examples with descriptive requirements written in plain language
- Kept: test categories, acceptance criteria, infrastructure decisions, scope boundaries, success criteria, directory structure recommendations, CI pipeline requirements (WHAT needs to happen, not YAML HOW)

**Principle**: Lambert (or any implementation engineer) will write the actual code based on requirements. The spec defines requirements; the implementation plan defines approach; code belongs in the codebase.

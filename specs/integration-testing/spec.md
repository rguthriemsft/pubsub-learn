# Integration Testing Specification

**Status**: Draft  
**Author**: Ash (Spec Writer)  
**Requested By**: Richard Guthrie  
**Created**: 2026-03-12  
**Last Updated**: 2026-03-12

## Executive Summary

This specification defines the integration testing strategy for the Portal Job System. The system currently has 333+ unit tests with **zero integration or end-to-end (E2E) tests**. This gap was flagged as the #1 technical debt item in retrospectives on March 8 and March 12, 2026.

Integration testing will validate system boundaries, service interactions, and the complete job processing pipeline from Portal → API → Event Grid → Workers → Redis/SQL → Portal polling.

## 1. Problem Statement

### 1.1 Current State

- **Unit Test Coverage**: 308 .NET unit tests + 25 Vitest tests
- **Integration Test Coverage**: 0 (integration test project exists but is incomplete)
- **E2E Test Coverage**: 0
- **Manual Smoke Test**: `scripts/smoke-test.sh` exists but is not automated in CI
- **Contract Tests**: 13 contract tests validate HTTP protocol compliance

### 1.2 Pain Points

1. **Demo Failures**: 5 of 7 demo issues in March 11 retro were caught by contract tests but failed at runtime due to integration issues
2. **Dependency Gaps**: No validation that Redis, SQL, Event Grid, and Workers function together
3. **CI Blindness**: No automated integration testing in CI pipeline (no GitHub Actions workflows exist yet)
4. **Manual Testing Burden**: Developers rely on `smoke-test.sh` and manual testing to validate changes
5. **Regression Risk**: Changes to one service can break integrations without detection

### 1.3 Success Criteria

Integration testing is "done" when:

1. All critical integration paths have automated test coverage
2. Tests run reliably in both local and CI environments
3. Integration tests catch boundary failures before code review
4. Test execution time remains under 5 minutes for the full suite
5. Zero manual intervention required to run integration tests locally
6. Developers can run integration tests with a single command

## 2. Integration Test Scope

### 2.1 What We WILL Test

#### 2.1.1 API Integration Tests
- **API ↔ Redis**: Job creation, retrieval, updates, and deletion via RedisJobRepository
- **API ↔ SQL**: Fallback job retrieval via SqlJobFallbackReader
- **API ↔ Event Grid**: Event publishing (mocked for integration tests, real for E2E)
- **Health Checks**: Redis health endpoint validation

#### 2.1.2 Worker Integration Tests
- **Workers ↔ Redis**: Job status updates during processing
- **Workers ↔ SQL**: Job persistence after completion
- **Workers ↔ Azurite**: Event Grid trigger reception via Azure Storage emulator
- **Pipeline Steps**: EventValidator → IdempotencyGuard → OperationDispatcher → StatusUpdater

#### 2.1.3 End-to-End Flow Tests
- **Job Submission Flow**: Portal → API POST → Job Created → 202 Accepted
- **Event Delivery Flow**: API → Event Grid → Worker Trigger → Processing → Completion
  - **Note**: E2E tests use Aspire orchestration with webhook URL override (see §3.5.1) to deliver events locally without requiring dev tunnels or real Azure Event Grid
- **Status Polling Flow**: Portal polls `/api/jobs/{id}/status` → Redis → SQL fallback
- **Error Recovery Flow**: Event Grid failure → Cleanup attempt → 500 error
- **Correlation ID Propagation**: X-Correlation-ID header through entire pipeline

#### 2.1.4 Portal E2E Tests (Playwright)
- **Job Submission UI**: Form submission → Loading state → Job ID display
- **Job Status Display**: Polling loop → Status updates (Pending → Processing → Completed)
- **Error Handling**: Display of error messages when API returns 4xx/5xx
- **Visual Regression**: Screenshots of key UI states

### 2.2 What We Will NOT Test

1. **Azure Cloud Resources**: No testing against real Azure Event Grid, Azure SQL, or Azure Functions in integration tests (use local emulators/mocks instead)
2. **Third-Party Library Internals**: No testing of StackExchange.Redis, Dapper, or Azure SDK behavior
3. **Unit Test Redundancy**: No re-testing of business logic already covered by unit tests
4. **Performance Testing**: Load testing and performance benchmarks are out of scope (separate effort)
5. **Security Testing**: Penetration testing and security audits are out of scope (separate effort)
6. **Production Deployment**: No testing of ARM templates, Bicep, or infrastructure provisioning

## 3. Test Infrastructure

### 3.1 Technology Stack

| Component | Technology | Purpose |
|-----------|-----------|---------|
| Test Framework | xUnit 2.9+ | .NET test execution |
| Frontend E2E | Playwright | Browser automation |
| Containerization | Testcontainers | Redis, SQL Server containers |
| Aspire Test Host | Aspire.Hosting.Testing | Test orchestration |
| Mocking | NSubstitute | Event Grid publisher mocking |
| HTTP Client | WebApplicationFactory | API integration testing |
| Assertions | xUnit + FluentAssertions | Test assertions |

### 3.2 Local Development Setup

#### 3.2.1 Prerequisites
- Docker Desktop running (required for Testcontainers)
- .NET 10 SDK
- Node.js 18+ (for Playwright)
- Port availability: 7031 (API), 5173 (Portal), 7071 (Workers)

#### 3.2.2 Running Integration Tests Locally

Developers SHALL be able to run integration tests using standard dotnet test commands with category filters:
- Run all integration tests
- Run API integration tests only
- Run worker integration tests only
- Run E2E tests only
- Run Playwright tests using npm/npx commands

#### 3.2.3 Quick Start (30 Seconds)

For developers who want to run integration tests immediately:

1. Verify Docker is running
2. Run integration tests (Testcontainers will handle Redis/SQL setup automatically)

Testcontainers SHALL automatically:
- Pull Redis and SQL Server images (first run only)
- Start containers with random ports
- Run tests against real dependencies
- Clean up containers after tests complete

**Expected Output**: Tests should complete in 2-3 minutes on first run (image pull), 30-60 seconds on subsequent runs.

#### 3.2.4 Test Execution Time Targets

| Test Category | Target Time | Max Time |
|--------------|-------------|----------|
| API Integration | 30s | 60s |
| Worker Integration | 45s | 90s |
| E2E Flow Tests | 60s | 120s |
| Playwright E2E | 90s | 180s |
| **Total Suite** | **< 5 min** | **7 min** |

**Note**: Initial target is < 5 minutes for the full suite. After optimization and parallelization, the stretch goal is < 4 minutes.

### 3.3 CI/CD Integration

#### 3.3.1 GitHub Actions Workflow

Integration tests SHALL run in GitHub Actions with the following requirements:

**Trigger Conditions**:
- On pull requests to main branch
- On pushes to main branch

**Service Dependencies**:
- Redis container (redis:7-alpine on port 6379)
- SQL Server container (mcr.microsoft.com/mssql/server:2025-latest on port 1433 with EULA acceptance)

**Test Execution**:
- Run integration tests with category filter
- Run E2E tests separately
- Provide connection strings via environment variables

#### 3.3.2 Test Isolation Strategy

- **Database Isolation**: Each test class uses a unique database name or schema
- **Redis Isolation**: Each test uses a unique key prefix (e.g., `test:{guid}:*`)
- **Parallel Execution**: xUnit test classes run in parallel with isolated dependencies
- **Cleanup**: Tests SHALL ensure teardown of test data after each test

### 3.4 Testcontainers Configuration

#### 3.4.1 Redis Container

Tests SHALL use Testcontainers to:
- Start Redis 7 Alpine container with random host port
- Provide connection string to tests
- Automatically dispose container after tests complete

#### 3.4.2 SQL Server Container

Tests SHALL use Testcontainers to:
- Start SQL Server 2025 container with strong password
- Use random host port binding
- Execute initialization script from `SqlScripts/init-jobs-table.sql`
- Provide connection string to tests
- Automatically dispose container after tests complete

#### 3.4.3 Database Schema Versioning Strategy

**Challenge**: Test schemas must stay in sync with production schema changes.

**Solution**: Copy the production schema initialization script into each test project:

1. **Source of Truth**: `aspire/AppHost/SqlScripts/init-jobs-table.sql` is the production schema
2. **Test Projects**: Each integration test project SHALL copy this script to `SqlScripts/init-jobs-table.sql`
3. **Build Configuration**: Test projects SHALL be configured to copy SQL scripts to output directory
4. **Maintenance**: When production schema changes, update the script in `aspire/AppHost/SqlScripts/`, then copy to test projects

**Alternative Approach**: Use build tooling to automatically link or copy the script from Aspire AppHost during build to ensure test schemas are always in sync with production schemas without manual copying.

### 3.5 Aspire Test Host

For tests that require full service orchestration, the Aspire Test Host SHALL:
- Create distributed application test builder from AppHost project
- Build and start the distributed application
- Provide HTTP clients for API endpoints
- Provide connection strings for Redis and SQL resources
- Automatically dispose application after tests complete

#### 3.5.1 Event Grid Delivery in E2E Tests

**Challenge**: Event Grid webhook delivery requires publicly accessible URLs. In local dev, this requires dev tunnels. In E2E tests, this adds complexity.

**Solution**: E2E tests SHALL use Aspire orchestration with webhook URL override to deliver events locally:

1. **Test Host Configuration**: Configure Event Grid webhook URL to point to local worker endpoint
2. **Event Delivery**: Events published to Event Grid are redirected to local Azure Functions worker
3. **No Dev Tunnels Required**: E2E tests avoid dev tunnel dependency
4. **Aspire Benefit**: Aspire orchestration handles service discovery and webhook URL configuration

This approach ensures E2E tests validate the complete job processing pipeline without external infrastructure dependencies.

## 4. Test Categories and Test Scenarios

### 4.1 API Integration Tests

#### 4.1.1 Redis Integration Tests

Tests SHALL verify that the RedisJobRepository correctly:
- Creates jobs in Redis with proper key structure and TTL
- Retrieves jobs from Redis with correct deserialization
- Updates job status in Redis
- Deletes jobs from Redis
- Handles Redis connection failures gracefully
- Returns null when job doesn't exist

**Required Test Scenarios**:
- Job creation stores correct data with TTL
- Job retrieval returns correct job data
- Job update modifies status correctly
- Job deletion removes key from Redis
- Connection failure throws appropriate exception

#### 4.1.2 SQL Fallback Integration Tests

Tests SHALL verify that the SqlJobFallbackReader correctly:
- Retrieves jobs from SQL when Redis is unavailable
- Returns correct job data from SQL database
- Handles missing jobs appropriately
- Handles SQL connection failures gracefully
- Correctly queries the Jobs table with proper filtering

**Required Test Scenarios**:
- Job retrieval from SQL returns correct data
- Missing job returns null
- SQL connection failure throws appropriate exception

#### 4.1.3 API Endpoint Integration Tests with Real Dependencies

Tests SHALL verify that API endpoints correctly integrate with Redis, SQL, and mocked Event Grid:
- POST /api/jobs/{type} creates job in Redis and publishes event
- GET /api/jobs/{id} retrieves job from Redis with SQL fallback
- GET /api/jobs/{id}/status polls job status from Redis/SQL
- POST returns 202 Accepted with correct Location header
- Missing job returns 404 Not Found
- Event Grid publishing is called with correct event data

**Required Test Scenarios**:
- Creating a "copy" job stores job in Redis and returns 202
- Creating a "move" job stores job in Redis and returns 202
- Retrieving existing job returns 200 with correct job data
- Retrieving missing job returns 404
- Event Grid publisher is called once per job creation

### 4.2 Worker Integration Tests

#### 4.2.1 Worker Pipeline Integration Tests

Tests SHALL verify that the Worker pipeline correctly:
- Validates incoming events
- Checks idempotency guard
- Dispatches to correct operation handler
- Updates job status in Redis
- Persists completed job to SQL
- Propagates correlation IDs through the pipeline

**Required Test Scenarios**:
- Valid "copy" event processes successfully
- Valid "move" event processes successfully
- Duplicate event is detected by idempotency guard
- Invalid event data fails validation
- Job status updates to "Processing" then "Completed"
- Completed job is persisted to SQL

#### 4.2.2 Worker Error Handling Integration Tests

Tests SHALL verify that the Worker correctly handles errors:
- Returns failure status for invalid events
- Logs errors appropriately
- Updates job status to "Failed" in Redis
- Does not persist failed jobs to SQL
- Includes error details in status

**Required Test Scenarios**:
- Invalid event data results in "Failed" status
- Redis connection failure is handled
- SQL persistence failure is handled
- Error details are included in job status

### 4.3 End-to-End Flow Tests

#### 4.3.1 Full Job Processing Flow

Tests SHALL verify the complete job processing flow:
- Portal submits job via API
- API returns 202 Accepted with job ID
- Job is created in Redis
- Event is published to Event Grid
- Worker receives event trigger
- Worker processes job
- Job status updates to "Completed"
- Job is persisted to SQL
- Portal can poll for job status

**Required Test Scenario**:
An end-to-end test SHALL submit a "copy" job, wait for processing completion (with timeout), verify job status transitions from Pending → Processing → Completed, and verify the completed job exists in both Redis and SQL.

#### 4.3.2 Error Recovery Flow

Tests SHALL verify error recovery behavior:
- Invalid job submission returns appropriate error
- Worker failure updates job status to "Failed"
- Failed jobs are queryable via API
- Correlation IDs are preserved through error paths

**Required Test Scenario**:
An end-to-end test SHALL submit a job with invalid data, verify the API returns an error response, and confirm that no job is created in Redis.

### 4.4 Portal E2E Tests (Playwright)

#### 4.4.1 Playwright Configuration

Playwright tests SHALL be configured to:
- Use Chromium browser engine
- Run in headless mode in CI
- Capture screenshots on failure
- Use configurable base URL for API and Portal
- Disable parallelization to avoid port conflicts

#### 4.4.2 Job Submission UI Test

Tests SHALL verify that the Portal UI correctly:
- Displays job submission form
- Accepts job type selection
- Shows loading state during submission
- Displays success message with job ID
- Provides link to job status page

**Required Test Scenario**:
A Playwright test SHALL navigate to the Portal, select "Copy" job type, submit the form, wait for loading to complete, and verify that a job ID is displayed.

#### 4.4.3 Job Status Polling Test

Tests SHALL verify that the Portal correctly:
- Displays job status page
- Shows initial "Pending" status
- Polls for status updates
- Transitions status display (Pending → Processing → Completed)
- Shows completion time when job is done

**Required Test Scenario**:
A Playwright test SHALL submit a job, navigate to the job status page, and verify that the status updates from "Pending" to "Completed" within a reasonable timeout (e.g., 10 seconds).

#### 4.4.4 Error Handling UI Test

Tests SHALL verify that the Portal correctly:
- Displays error messages when API returns errors
- Shows appropriate error styling
- Preserves form data after error
- Allows user to retry after error

**Required Test Scenario**:
A Playwright test SHALL configure the API to return an error response, submit a job, and verify that an error message is displayed in the Portal UI.

## 5. Test Organization

### 5.1 Directory Structure

Integration and E2E tests SHALL be organized as follows:

```
tests/
├── integration/
│   ├── FileOperations.Integration.Tests/
│   │   ├── Api/
│   │   │   ├── RedisJobRepositoryTests.cs
│   │   │   ├── SqlJobFallbackReaderTests.cs
│   │   │   └── CreateEndpointTests.cs
│   │   ├── Fixtures/
│   │   │   ├── RedisFixture.cs
│   │   │   └── SqlServerFixture.cs
│   │   ├── SqlScripts/
│   │   │   └── init-jobs-table.sql
│   │   └── FileOperations.Integration.Tests.csproj
│   │
│   └── Workers.Integration.Tests/
│       ├── Functions/
│       │   ├── FileOperationFunctionTests.cs
│       │   └── WorkerErrorHandlingTests.cs
│       ├── Fixtures/
│       │   ├── RedisFixture.cs
│       │   └── SqlServerFixture.cs
│       ├── SqlScripts/
│       │   └── init-jobs-table.sql
│       └── Workers.Integration.Tests.csproj
│
└── e2e/
    ├── PortalJobSystem.E2E.Tests/
    │   ├── Flows/
    │   │   ├── JobProcessingFlowTests.cs
    │   │   └── ErrorRecoveryFlowTests.cs
    │   ├── Fixtures/
    │   │   └── AspireTestHostFixture.cs
    │   └── PortalJobSystem.E2E.Tests.csproj
    │
    └── Portal.E2E.Tests/
        ├── tests/
        │   ├── job-submission.spec.ts
        │   ├── job-status.spec.ts
        │   └── error-handling.spec.ts
        ├── playwright.config.ts
        ├── package.json
        └── README.md
```

### 5.2 Test Naming Conventions

#### 5.2.1 Test Class Names

Integration test classes SHALL follow the naming pattern:
- `{ComponentName}IntegrationTests` for integration tests
- `{FlowName}Tests` for E2E flow tests

#### 5.2.2 Test Method Names

Test methods SHALL use descriptive names that convey:
- The scenario being tested
- The expected outcome
- The test category (integration, E2E)

#### 5.2.3 Test Traits and Categories

Tests SHALL be categorized using xUnit traits:
- `[Trait("Category", "Integration")]` for integration tests
- `[Trait("Category", "ApiIntegration")]` for API-specific integration tests
- `[Trait("Category", "WorkerIntegration")]` for Worker-specific integration tests
- `[Trait("Category", "E2E")]` for end-to-end tests

## 6. Implementation Plan

### 6.1 Phase 1: Foundation (Week 1)

**Objective**: Set up test infrastructure and fixtures

#### Tasks
1. Create integration test projects with correct structure
2. Add NuGet dependencies (Testcontainers, xUnit, FluentAssertions, NSubstitute)
3. Implement Redis and SQL Server fixtures with Testcontainers
4. Implement Aspire test host fixture
5. Copy SQL initialization scripts to test projects
6. Write first "hello world" integration test to validate setup
7. Document local development setup process

**Success Criteria**:
- Developers can run `dotnet test` and see containers start/stop automatically
- Redis and SQL containers initialize correctly
- Test fixtures are reusable across test classes

### 6.2 Phase 2: API Integration Tests (Week 2)

**Objective**: Test API service integration with Redis, SQL, and Event Grid

#### Tasks
1. Write Redis integration tests for RedisJobRepository
2. Write SQL integration tests for SqlJobFallbackReader
3. Write API endpoint tests using WebApplicationFactory with real Redis/SQL
4. Mock Event Grid publisher using NSubstitute
5. Test health check endpoints
6. Test error handling and fallback scenarios

**Success Criteria**:
- All API integration tests pass locally
- Tests complete in under 60 seconds
- Code coverage for integration points is measurable

### 6.3 Phase 3: Worker Integration Tests (Week 2)

**Objective**: Test Worker function integration with Redis, SQL, and Azurite

#### Tasks
1. Write Worker pipeline integration tests
2. Test idempotency guard behavior
3. Test operation dispatcher routing
4. Test status updater behavior
5. Test error handling and retry logic
6. Test correlation ID propagation

**Success Criteria**:
- All Worker integration tests pass locally
- Tests complete in under 90 seconds
- Worker pipeline validation is comprehensive

### 6.4 Phase 4: E2E Tests (Week 3)

**Objective**: Test complete job processing flows using Aspire orchestration

#### Tasks
1. Implement Aspire test host fixture for full orchestration
2. Write full job processing flow tests (submit → process → complete)
3. Write error recovery flow tests
4. Write correlation ID propagation tests
5. Set up Playwright for Portal E2E tests
6. Write Portal UI tests (job submission, status polling, error handling)
7. Configure Playwright for CI execution

**Success Criteria**:
- Complete job flow tests pass reliably
- Playwright tests pass in both headed and headless modes
- E2E tests complete in under 3 minutes

### 6.5 Phase 5: CI Integration (Week 4)

**Objective**: Integrate tests into GitHub Actions CI pipeline

**Prerequisites**: Kane (Infrastructure) must have GitHub Actions workflows set up. Hicks (Automation) must provide guidance on workflow structure.

#### Tasks
1. Create GitHub Actions workflow for integration tests
2. Configure Redis and SQL Server service containers in CI
3. Run integration tests in CI with proper environment variables
4. Run E2E tests in CI with Aspire orchestration
5. Configure Playwright to run in CI (install dependencies, run headless)
6. Add test result reporting and artifact uploads
7. Configure test failure notifications
8. Add integration test badge to README
9. Document CI troubleshooting steps

**Success Criteria**:
- Integration tests run automatically on every PR
- CI test runs complete in under 7 minutes
- Test failures block PR merges
- Developers receive clear feedback on test failures

### 6.6 Success Metrics

Integration testing rollout is successful when:

| Metric | Target | Measurement |
|--------|--------|-------------|
| Integration Test Coverage | 50+ tests across 3 test projects | Test count from `dotnet test --list-tests` |
| E2E Test Coverage | 10+ E2E tests covering critical flows | Test count from E2E test projects |
| Playwright Test Coverage | 5+ UI tests covering Portal interactions | Test count from Playwright test suite |
| Local Test Execution Time | < 5 minutes for full suite | Time measurement from `dotnet test` |
| CI Test Execution Time | < 7 minutes for full suite | GitHub Actions workflow duration |
| Test Reliability | < 1% flake rate | Track test failures over 30 days |
| Developer Adoption | 100% of PRs run integration tests | GitHub Actions enforcement |

## 7. Maintenance and Evolution

### 7.1 Test Maintenance Strategy

Integration tests SHALL be maintained as follows:
- Update tests when service contracts change
- Refactor tests when infrastructure changes (e.g., new dependencies)
- Review and update test data when schema changes
- Monitor test execution time and optimize if tests exceed targets
- Review flaky tests and improve test isolation

### 7.2 When to Add Integration Tests

Add integration tests when:
- Adding new API endpoints that interact with Redis, SQL, or Event Grid
- Adding new Worker functions that process events
- Changing service integration points
- Adding new error handling or retry logic
- Implementing new job types or operations
- Modifying the job processing pipeline

### 7.3 When to Refactor Integration Tests

Refactor integration tests when:
- Test execution time exceeds targets
- Tests become flaky or unreliable
- Test code becomes duplicative (extract fixtures or helpers)
- Test infrastructure changes (e.g., upgrading Testcontainers)
- Test data becomes stale or unrealistic

## 8. Risks and Mitigations

### 8.1 Risks

| Risk | Likelihood | Impact | Description |
|------|-----------|--------|-------------|
| Test Flakiness | Medium | High | Tests fail intermittently due to timing issues, container startup delays, or resource contention |
| Slow Test Execution | Medium | Medium | Test suite takes too long, slowing down development workflow |
| CI Infrastructure Instability | Low | High | GitHub Actions runners fail, containers don't start, or network issues occur |
| Container Startup Failures | Medium | Medium | Testcontainers fails to start Redis or SQL Server on developer machines |
| Event Grid Emulation Limitations | High | Medium | Mocking Event Grid may not catch real integration issues with Azure Event Grid |
| Developer Adoption Resistance | Low | Medium | Developers skip running integration tests locally due to Docker setup complexity |

### 8.2 Mitigation Strategies

1. **Test Flakiness**: Use explicit waits, increase timeouts where necessary, ensure proper test isolation, and monitor flake rates
2. **Slow Test Execution**: Optimize fixtures, run tests in parallel where safe, use test categories to run subsets
3. **CI Infrastructure**: Add retry logic to GitHub Actions steps, use stable container images, document troubleshooting
4. **Container Startup**: Document Docker setup clearly, provide troubleshooting guide, ensure images are cached
5. **Event Grid Emulation**: Add manual E2E test against real Azure Event Grid before major releases, document limitations
6. **Developer Adoption**: Make running tests trivial (single command), provide clear documentation, enforce in CI

## 9. Dependencies and Prerequisites

### 9.1 Team Dependencies

Integration testing implementation depends on:
- **Kane (Infrastructure)**: GitHub Actions workflows must be set up before Phase 5
- **Hicks (Automation)**: Guidance on CI workflow structure and best practices
- **Lambert (Backend Engineer)**: Implementation of integration test code based on this spec
- **All Developers**: Adoption of integration testing practices in daily workflow

### 9.2 External Dependencies

Integration testing requires:
- Docker Desktop installed and running on developer machines
- GitHub Actions minutes available for CI runs
- Container images available: redis:7-alpine, mcr.microsoft.com/mssql/server:2025-latest
- .NET 10 SDK
- Node.js 18+ for Playwright

## 10. Acceptance Criteria

Integration testing specification is "done" when:

- [ ] All critical integration paths are defined with test scenarios
- [ ] Test infrastructure requirements are documented (Testcontainers, Aspire, Playwright)
- [ ] Test organization and directory structure are specified
- [ ] Implementation plan with phases and tasks is complete
- [ ] Success metrics are defined and measurable
- [ ] CI/CD integration strategy is documented
- [ ] Local development setup is documented
- [ ] Risks and mitigations are identified
- [ ] Dependencies and prerequisites are listed
- [ ] Spec is approved by Richard (Product Owner)

## 11. Out of Scope

The following items are explicitly out of scope for this integration testing effort:

1. **Performance and Load Testing**: Separate effort to be planned later
2. **Security and Penetration Testing**: Separate security audit effort
3. **Infrastructure as Code Testing**: Testing of Bicep/ARM templates is separate
4. **Production Monitoring**: Observability and monitoring strategy is separate
5. **Chaos Engineering**: Fault injection and resilience testing is separate
6. **Manual Testing**: This spec covers automated testing only; manual QA is separate
7. **User Acceptance Testing**: UAT is a separate effort with different criteria

## 12. Appendix

### 12.1 Reference Materials

- **Testcontainers for .NET**: https://dotnet.testcontainers.org/
- **.NET Aspire Testing**: https://learn.microsoft.com/en-us/dotnet/aspire/testing/
- **Playwright for .NET**: https://playwright.dev/dotnet/
- **xUnit Documentation**: https://xunit.net/
- **FastEndpoints Testing**: https://fast-endpoints.com/docs/integration-unit-testing
- **Azure Functions Testing**: https://learn.microsoft.com/en-us/azure/azure-functions/functions-test-a-function

### 12.2 Glossary

- **Integration Test**: Test that validates interaction between two or more system components
- **E2E Test**: End-to-end test that validates complete user workflow across all system layers
- **Testcontainers**: Library for managing Docker containers in tests
- **Aspire Test Host**: Testing framework for .NET Aspire distributed applications
- **WebApplicationFactory**: ASP.NET Core testing utility for hosting API in tests
- **Playwright**: Browser automation framework for UI testing
- **Fixture**: Reusable test setup that initializes dependencies

### 12.3 Troubleshooting

#### Common Issues and Solutions

**Issue: Docker containers fail to start**
- Solution: Verify Docker Desktop is running (`docker ps`)
- Check disk space (Docker requires several GB)
- Restart Docker Desktop
- Check firewall settings

**Issue: Port conflicts (7031, 5173, 7071)**
- Solution: Ensure no other processes are using these ports
- Use `lsof -i :7031` (macOS/Linux) or `netstat -ano | findstr :7031` (Windows) to find processes
- Stop conflicting processes or configure tests to use different ports

**Issue: SQL Server container startup timeout**
- Solution: Increase timeout in Testcontainers configuration
- Ensure Docker has enough memory (at least 4GB allocated)
- Verify SQL Server image is correctly downloaded
- Check SQL Server EULA acceptance

**Issue: Test database schema is out of sync**
- Solution: Copy latest `init-jobs-table.sql` from `aspire/AppHost/SqlScripts/`
- Rebuild test project to ensure scripts are copied to output
- Verify script execution during container initialization

**Issue: Playwright tests fail with "browser not found"**
- Solution: Run `npx playwright install` to download browser binaries
- Ensure Node.js version is 18 or higher
- Check Playwright installation documentation

**Issue: Integration tests are slow**
- Solution: Run test subset using category filters
- Check Docker performance settings
- Verify containers are reused across tests (fixtures should be shared)
- Profile test execution to identify bottlenecks

**Issue: Event Grid events not delivered in E2E tests**
- Solution: Verify Aspire test host configuration
- Check webhook URL override is correctly set
- Ensure Worker function is accessible on expected port
- Review correlation IDs and event payloads

### 12.4 Change Log

| Date | Version | Author | Changes |
|------|---------|--------|---------|
| 2026-03-12 | 1.0 | Ash | Initial specification |

# Comprehensive Validation Checklist: Integration Testing

**Purpose**: Validate the quality, completeness, clarity, and consistency of the integration testing feature requirements across spec.md, plan.md, and tasks.md — with particular emphasis on Constitution compliance.
**Created**: 2026-03-13
**Feature**: `specs/integration-testing/spec.md` (Draft v2)
**Requested By**: Richard Guthrie
**Depth**: Comprehensive | **Audience**: Reviewer (PR/Implementation Gate)

---

## Constitution Compliance — Spec-First & Structural Rules

- [ ] CHK001 — Does the spec explicitly prohibit implementation before spec approval, satisfying Constitution §8.1 spec-first mandate? [Completeness, Spec §8.2]
- [ ] CHK002 — Is the spec free of implementation details (C#, YAML, config snippets, framework-specific patterns) per Constitution §2.3? [Compliance, Spec §3.1]
- [ ] CHK003 — Are all new test file locations specified within the `tests/` directory tree organized by type (`integration/`, `e2e/`, `contract/`) per Constitution §10.5? [Compliance, Spec §3.1, Plan §Project Structure]
- [ ] CHK004 — Does the plan's Constitution Check table cover ALL relevant constitution sections, including §2.3, §4.5, §6.4, §7.6, §8.1, §10.1–§10.5? [Completeness, Plan §Constitution Check]
- [ ] CHK005 — Is the plan's Constitution Check gate explicitly required before Phase 0 research AND re-checked after Phase 1 design? [Completeness, Plan §Constitution Check]
- [ ] CHK006 — Does the spec reference Constitution §8.4 (YOLO Prohibition) or is that section's compliance implicitly covered by §8.1 references? [Coverage, Gap]
- [ ] CHK007 — Are the spec's governing references (§9) consistent with the actual constitution sections cited throughout the document? [Consistency, Spec §9]
- [ ] CHK008 — Does the spec acknowledge Constitution §5 (Agent Governance) constraints, given that agents will implement these tests? [Coverage, Gap]
- [ ] CHK009 — Is Constitution §11.7 (Task Completion Discipline) addressed in the tasks document to prevent agents from skipping or partially completing tasks? [Coverage, Gap]

## Requirement Completeness — Gap Coverage

- [ ] CHK010 — Does every gap identified in §2.1–§2.12 have at least one corresponding test category in §4? [Completeness, Spec §2, §4]
- [ ] CHK011 — Is gap §2.1 (Worker-to-Redis) fully addressed with acceptance scenarios for all state transitions (Submitted→Processing→Completed, Submitted→Processing→Failed)? [Completeness, Spec §4.1]
- [ ] CHK012 — Is gap §2.2 (SQL Persistence) addressed with both write validation (completed and failed jobs) AND read validation (query by job ID)? [Completeness, Spec §4.2]
- [ ] CHK013 — Is gap §2.3 (SQL Fallback Read Path) addressed with scenarios covering Redis-miss→SQL-hit, Redis-miss→SQL-miss (404), and TTL-expiry simulation? [Completeness, Spec §4.2, §4.3]
- [ ] CHK014 — Is gap §2.4 (Full-Pipeline E2E) addressed with the complete lifecycle: API submission→event delivery→Worker processing→Redis/SQL persistence→Status API polling? [Completeness, Spec §4.5]
- [ ] CHK015 — Is gap §2.5 (Event Grid Trigger Reception) addressed in the spec, and is the implementation approach (direct HTTP invocation vs Aspire webhook) deferred per §2.3? [Completeness, Spec §4.1, §4.5]
- [ ] CHK016 — Is gap §2.6 (Worker Idempotency with Real State) addressed with acceptance scenarios validating Constitution §4.5 (same event processed twice → same outcome)? [Completeness, Spec §4.1]
- [ ] CHK017 — Is gap §2.7 (Worker Error Recovery) addressed with Polly retry exhaustion, SQL fallback recording, and `JobFailed` event publication scenarios? [Completeness, Spec §4.4]
- [ ] CHK018 — Is gap §2.8 (Observability Validation) addressed with acceptance scenarios for trace spans, duration metrics, structured error logs, and correlation ID propagation per Constitution §6.4.1–§6.4.6? [Completeness, Spec §4.6]
- [ ] CHK019 — Is gap §2.9 (Health Check with Real Redis) addressed with both healthy and unhealthy (container stopped) scenarios? [Completeness, Spec §4.3]
- [ ] CHK020 — Is gap §2.10 (Playwright with Real Backend) addressed as supplementary smoke tests, not replacements for mocked tests? [Completeness, Spec §4.7]
- [ ] CHK021 — Is gap §2.11 (Event Schema Contract Tests) addressed for ALL four event types (JobCreated, JobStarted, JobCompleted, JobFailed) per Constitution §10.1? [Completeness, Spec §4.8]
- [ ] CHK022 — Is gap §2.12 (Malformed Event Handling) addressed with integration-level coverage through real trigger bindings, not just unit-level? [Completeness, Spec §2.12, §4.1]

## Requirement Clarity — Precision & Unambiguity

- [ ] CHK023 — Are test execution time targets in §6.3 qualified as "initial estimates" with a clear mechanism for revision after first implementation? [Clarity, Spec §6.3]
- [ ] CHK024 — Is the Event Grid simulation approach for full-pipeline E2E (§4.5) clearly deferred to implementation per §2.3, rather than prescribing a specific mechanism? [Clarity, Spec §4.5]
- [ ] CHK025 — Is "reasonable time bound" in §4.5 acceptance scenario 4 sufficiently defined, or is it left as an ambiguous term requiring clarification? [Ambiguity, Spec §4.5]
- [ ] CHK026 — Are the Testcontainers image versions specified precisely (e.g., `redis:7-alpine`, `mcr.microsoft.com/mssql/server:2022-latest`) in the plan? [Clarity, Plan §R1, §R2]
- [ ] CHK027 — Is the distinction between "required" and "optional" CI jobs clearly defined — which block merge vs. which are advisory? [Clarity, Spec §6.2]
- [ ] CHK028 — Are the spec §5 exclusions (What We Will NOT Test) clearly bounded — is each exclusion justified and not inadvertently covering an in-scope gap? [Clarity, Spec §5]
- [ ] CHK029 — Is the term "smoke-level" in §4.7 (Playwright with Real Backend) defined with a specific scope or test count expectation? [Ambiguity, Spec §4.7]
- [ ] CHK030 — Are the priority labels (P1 HIGH, P2 MEDIUM, P3 LOW) in §4 categories defined with clear criteria for classification? [Clarity, Gap]
- [ ] CHK031 — Is "test isolation" in §3.3 defined precisely — container-per-class vs. shared container with key prefixes — and is the chosen approach consistent? [Clarity, Spec §3.3]
- [ ] CHK032 — Does the plan clearly distinguish between "direct class instantiation" (R2) and "Aspire.Hosting.Testing" (R4) use cases, and are the selection criteria explicit? [Clarity, Plan §R2, §R4]

## Requirement Consistency — Cross-Document Alignment

- [ ] CHK033 — Is the existing test count (294 tests) consistent between the spec §1 inventory and the plan summary? [Consistency, Spec §1, Plan §Summary]
- [ ] CHK034 — Are the estimated new test counts consistent between spec §4 categories, plan deliverables, and tasks phase checkpoints? [Consistency, Spec §4, Plan, Tasks]
- [ ] CHK035 — Is the plan's project structure consistent with the spec's Constitution §10.5 test location requirements? [Consistency, Plan §Project Structure, Spec §8.2]
- [ ] CHK036 — Are the plan's research decisions (R1–R8) consistent with the spec's acceptance scenarios and not introducing scope not authorized by the spec? [Consistency, Plan §R1–R8, Spec §4]
- [ ] CHK037 — Do the tasks' user story mappings (US1–US9) align with the plan's phases (2.1–2.9) and the spec's gap analysis (§2.1–§2.12)? [Consistency, Tasks §Dependencies]
- [ ] CHK038 — Are the dependency orderings in the tasks document consistent with the plan's phase dependency graph? [Consistency, Tasks §Dependencies, Plan §Phases]
- [ ] CHK039 — Is the "50–80 new test cases" estimate in the plan consistent with the sum of individual test count estimates across all phases? [Consistency, Plan §Technical Context]
- [ ] CHK040 — Are the CI job names and configurations in tasks Phase 11 (US9) consistent with the spec's §6.2 pipeline requirements? [Consistency, Tasks §Phase 11, Spec §6.2]
- [ ] CHK041 — Are the assignee names in the tasks document consistent with the agent definitions required by Constitution §5.7? [Consistency, Tasks, Constitution §5.7]
- [ ] CHK042 — Is the spec's success criteria §7 consistent with all gaps identified in §2 — does every gap map to at least one success criterion? [Consistency, Spec §7, §2]

## Acceptance Criteria Quality — Measurability

- [ ] CHK043 — Are all acceptance scenarios in §4.1–§4.8 written as observable outcomes (state = X, field = Y) rather than process descriptions? [Measurability, Spec §4]
- [ ] CHK044 — Can each acceptance scenario in §4.1 be independently verified by querying Redis hash fields for expected values? [Measurability, Spec §4.1]
- [ ] CHK045 — Are SQL assertion criteria in §4.2 specific enough to validate (table name, column names, expected values) without being implementation details? [Measurability, Spec §4.2]
- [ ] CHK046 — Is the success criterion "test execution time stays under 5 minutes" (§7.8) measurable, and does the spec define how to measure it (wall clock, CI pipeline, local)? [Measurability, Spec §7]
- [ ] CHK047 — Can the observability acceptance scenarios (§4.6) be objectively measured using in-memory OTel exporters, or do they require subjective interpretation? [Measurability, Spec §4.6]
- [ ] CHK048 — Are the correlation ID propagation requirements (§4.5 scenario 3, §4.6 scenario 4) measurable — is the exact path of propagation (API→Redis→SQL→Worker events) specified? [Measurability, Spec §4.5, §4.6]
- [ ] CHK049 — Is the "8 min maximum" time target in §6.3 a hard gate (CI fails) or soft advisory, and is this explicitly stated? [Measurability, Spec §6.3]

## Scenario Coverage — Flow Completeness

- [ ] CHK050 — Are all Worker state transitions from the system spec §6.3 state machine covered in the acceptance scenarios (Submitted→Processing→Completed, Submitted→Processing→Failed)? [Coverage, Spec §4.1]
- [ ] CHK051 — Is the orphan job scenario (job in Redis but no event arrives) addressed in requirements, or explicitly excluded? [Coverage, Gap]
- [ ] CHK052 — Are concurrent event delivery scenarios addressed — what happens if two events arrive for the same job simultaneously? [Coverage, Gap]
- [ ] CHK053 — Is the Redis TTL expiry timing interaction addressed — what if TTL expires between Worker reading and writing? [Coverage, Edge Case, Gap]
- [ ] CHK054 — Are negative path scenarios defined for each API endpoint tested with real infrastructure (§4.3) — invalid request bodies, missing required fields? [Coverage, Spec §4.3]
- [ ] CHK055 — Are data type validation scenarios included for SQL persistence — does the spec define what happens when SQL schema drift occurs? [Coverage, Gap]
- [ ] CHK056 — Is the scenario where Aspire.Hosting.Testing fails to start the AppHost topology addressed in the full-pipeline E2E requirements? [Coverage, Edge Case, Spec §4.5]
- [ ] CHK057 — Are recovery/cleanup scenarios defined — what happens to containers and state after test failures or timeouts? [Coverage, Gap]
- [ ] CHK058 — Is the Playwright real-backend scenario coverage sufficient — are error states (API 500, timeout) included or only happy paths? [Coverage, Spec §4.7]

## Edge Case Coverage — Boundary Conditions

- [ ] CHK059 — Is the Redis key naming convention (`job:{jobId}`) consistently referenced across spec, plan, and tasks for all Redis-touching tests? [Consistency, Plan §Technical Context]
- [ ] CHK060 — Are boundary conditions for the 24-hour Redis TTL addressed — tests near TTL boundary, immediately after expiry? [Edge Case, Gap]
- [ ] CHK061 — Is the behavior defined when `infra/sql/init-jobs-table.sql` schema changes after tests are written — is schema drift detection in scope? [Edge Case, Gap]
- [ ] CHK062 — Are event payload size boundary conditions addressed — empty payload, maximum payload, unicode characters in fields? [Edge Case, Gap]
- [ ] CHK063 — Is the Docker availability prerequisite clearly documented for developer machines and CI runners? [Edge Case, Spec §8.1]
- [ ] CHK064 — Are Testcontainers startup failure scenarios addressed — what if container pull fails, what if Docker is unavailable? [Edge Case, Gap]
- [ ] CHK065 — Is the behavior defined for concurrent test class execution when multiple Testcontainers start simultaneously (port conflicts, resource exhaustion)? [Edge Case, Spec §3.3]

## Non-Functional Requirements — Performance, Observability, Local Dev

- [ ] CHK066 — Are Constitution §6.4.1–§6.4.6 (six MUST-level observability requirements) each individually traceable to a test acceptance scenario? [Traceability, Spec §4.6, Constitution §6.4]
- [ ] CHK067 — Is Constitution §6.4.6 (Aspire Dashboard for local trace visualization) addressed in requirements, or only the programmatic OTel export path? [Coverage, Gap]
- [ ] CHK068 — Are the "No Azure subscription required" constraints (Constitution §7.6) explicitly stated as acceptance criteria, not just design constraints? [Completeness, Spec §8.2]
- [ ] CHK069 — Is the `AddServiceDefaults()` requirement from Constitution §6.4.1 validated — do test acceptance scenarios verify that new test infrastructure projects call this method? [Coverage, Gap]
- [ ] CHK070 — Are performance targets per test category (§6.3 table) individually measurable, or only as an aggregate 5-minute total? [Clarity, Spec §6.3]
- [ ] CHK071 — Is the "stretch goal after optimization: < 4 minutes" (§6.3) clearly distinguished from the mandatory target? [Clarity, Spec §6.3]
- [ ] CHK072 — Are flaky test detection requirements (§6.4) specific enough — retry count, flaky vs. genuine failure classification criteria? [Clarity, Spec §6.4]

## Idempotency Requirements (Constitution §4.5)

- [ ] CHK073 — Is the idempotency key explicitly identified for Worker integration tests — is it the Event Grid envelope `id` or a domain-specific key (`jobId`) per Constitution §4.5? [Clarity, Spec §4.1]
- [ ] CHK074 — Are idempotency acceptance scenarios defined for ALL event types (JobCreated, JobStarted, JobCompleted, JobFailed) or only JobCreated? [Coverage, Spec §4.1]
- [ ] CHK075 — Is the observable outcome of idempotent reprocessing precisely defined — Redis state unchanged, SQL record count = 1, event published only once? [Measurability, Spec §4.1]
- [ ] CHK076 — Does the spec define idempotency behavior when the duplicate event arrives in a different Worker state (e.g., after partial processing)? [Edge Case, Gap]

## Local Development Parity (Constitution §7.6)

- [ ] CHK077 — Are the containerized service substitutions (Redis→`redis:7-alpine`, SQL→`mssql/server:2022-latest`) consistent with Constitution §7.6.2 local container table? [Consistency, Spec §3.2, Constitution §7.6.2]
- [ ] CHK078 — Is the requirement that "connection strings are injected by Aspire via `WithReference()`" (Constitution §7.6.3) addressed for full-pipeline E2E tests? [Coverage, Spec §4.5]
- [ ] CHK079 — Are the local development requirements in the quickstart documented — does the spec define what "no manual setup beyond Docker" means concretely? [Clarity, Spec §7.7, §7.9]
- [ ] CHK080 — Is Event Grid local substitution clearly defined — since there is no local emulator, is the workaround (direct HTTP invocation) consistently documented? [Clarity, Spec §2.5, §4.5]

## Dependencies & Assumptions

- [ ] CHK081 — Is the dependency on `infra/sql/init-jobs-table.sql` as the single source of truth for SQL schema explicitly documented and enforced? [Dependency, Spec §8.1]
- [ ] CHK082 — Is the assumption that Worker pipeline classes are testable via direct instantiation validated — does the Worker project structure actually support this? [Assumption, Spec §8.1]
- [ ] CHK083 — Is the Aspire.Hosting.Testing package's compatibility with .NET 10 and Aspire 13.1.2 validated as a dependency, or assumed? [Assumption, Spec §8.1, Plan §R4]
- [ ] CHK084 — Are the NuGet package versions in the plan (xUnit 2.9.3, Testcontainers, etc.) consistent with existing test projects, or do they introduce version conflicts? [Dependency, Plan §Technical Context]
- [ ] CHK085 — Is the dependency between Worker integration tests and `InternalsVisibleTo` attribute (T007) clearly documented — what fails if this attribute is missing? [Dependency, Tasks §Phase 2]
- [ ] CHK086 — Are cross-phase dependencies in the tasks document complete — does Phase 8 (Error Recovery) correctly list Phase 4 (Worker-to-Redis) as a prerequisite? [Dependency, Tasks §Dependencies]
- [ ] CHK087 — Is the Docker version/compatibility requirement specified for both developer machines and CI runners? [Dependency, Gap]

## Task-Level Requirement Quality

- [ ] CHK088 — Do all 77 tasks have clear, specific deliverables with exact file paths per the path conventions? [Completeness, Tasks §Path Conventions]
- [ ] CHK089 — Are task checkpoint criteria defined for each phase — can phase completion be objectively determined? [Measurability, Tasks §Checkpoints]
- [ ] CHK090 — Are parallel-eligible tasks ([P] marker) correctly identified — do any [P] tasks have hidden dependencies on non-[P] tasks? [Consistency, Tasks]
- [ ] CHK091 — Is the MVP strategy (US1 + US2 + US3 only) clearly defined with its own success criteria separate from the full feature? [Completeness, Tasks §Implementation Strategy]
- [ ] CHK092 — Are assignee responsibilities non-overlapping per Constitution §5.1, and does each agent operate within its declared scope per Constitution §5.5? [Consistency, Tasks, Constitution §5]
- [ ] CHK093 — Do the tasks correctly reference the plan's research decisions (R1–R8) for implementation guidance? [Traceability, Tasks, Plan]

## Traceability & Cross-Reference Integrity

- [ ] CHK094 — Does every spec §4 test category trace back to at least one spec §2 gap? [Traceability, Spec §2, §4]
- [ ] CHK095 — Does the spec's governing references table (§9) include all system spec sections actually referenced in the body of the spec? [Traceability, Spec §9]
- [ ] CHK096 — Are the analysis report findings (analysis.md) consistent with the spec v2.0.0 — have all analysis findings been incorporated or addressed? [Consistency, analysis.md]
- [ ] CHK097 — Is there a traceability path from each constitution MUST-level requirement relevant to testing (§4.5, §6.4, §7.6, §10.1–§10.5) to at least one acceptance scenario? [Traceability, Spec §9, Constitution]
- [ ] CHK098 — Are the system spec references (§3, §4.3, §6.3, §6.4, §7.1, §7.2, §7.4) accurately cited — do the referenced sections actually contain what the spec claims? [Traceability, Spec §9]

## Ambiguities & Potential Conflicts

- [ ] CHK099 — Is there a conflict between "Worker receives a `JobCreated` event for a job ID not found in Redis" (§4.1) and the system's requirement for Redis to always be seeded before event publish? [Conflict, Spec §4.1]
- [ ] CHK100 — Is the distinction between "Testcontainers manages Docker containers automatically" (spec §6.2) and manual Aspire.Hosting.Testing orchestration (spec §4.5) clear? [Ambiguity, Spec §4.5, §6.2]
- [ ] CHK101 — Is there ambiguity in "optional on draft PRs" (§6.2) — does this mean the job is skipped, or runs but doesn't block? [Ambiguity, Spec §6.2]
- [ ] CHK102 — Does the plan's "shared pattern — replicated per project" for SqlContainerFixture create a DRY violation, and is this intentional? [Ambiguity, Plan §Phase 1]
- [ ] CHK103 — Is there a potential conflict between Constitution §10.4 (infrastructure tests via `az bicep build`) being excluded (spec §5.6) while the CI pipeline already includes Bicep validation? [Conflict, Spec §5, Constitution §10.4]

## Spec Maturity & Prior Review Findings

- [ ] CHK104 — Has the spec addressed the critical v1.0 error that falsely claimed "zero integration or E2E tests" — does v2.0.0 start with an honest inventory? [Completeness, analysis.md §Executive Summary]
- [ ] CHK105 — Are all findings from the two rounds of speckit.analyze documented and resolved, with no outstanding items? [Completeness, analysis.md]
- [ ] CHK106 — Does the analysis report confirm PASS status for all constitution compliance checks (§2.3, §8.1, §10.1–§10.5, §6.4, §7.6)? [Completeness, analysis.md §1]
- [ ] CHK107 — Is the spec version (2.0.0) and rewrite date (2026-03-13) correctly reflected, and is it clear this is a rewrite not an amendment? [Clarity, Spec header]

---

## Notes

- Check items off as completed: `[x]`
- Add comments or findings inline after each checked item
- Items marked `[Gap]` indicate requirements that may be missing entirely
- Items marked `[Ambiguity]` indicate requirements needing clarification
- Items marked `[Conflict]` indicate potential contradictions between documents
- Cross-reference constitution sections at `specs/constitution.md` (v1.4.0)
- Cross-reference system spec at `specs/system.md`
- All spec section references (§X.Y) refer to `specs/integration-testing/spec.md` unless prefixed with "Constitution" or "System Spec"

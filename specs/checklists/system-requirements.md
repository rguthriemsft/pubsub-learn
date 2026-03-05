# Requirements Quality Checklist: System Specification

**Purpose**: Validate the completeness, clarity, consistency, and measurability of requirements in `specs/system.md`
**Created**: 2025-07-14
**Feature**: [specs/system.md](../system.md)
**Focus**: General requirements quality
**Depth**: Standard
**Audience**: Reviewer (PR / spec review)

---

## Requirement Completeness

- [x] CHK001 — Are request/response payload shapes defined or explicitly deferred for all five API endpoints? [Completeness, Spec §9] *(Resolved: §9 explicitly defers to feature specs — "Detailed contracts are defined in feature specifications under `specs/api/`.")*
- [x] CHK002 — Are error response status codes (400, 404, 500) specified alongside success codes in the API Surface Summary? [Completeness, Spec §9] *(Resolved: §9 now includes 404 for Status endpoint and a note that all operation endpoints return 400/500; complete contracts deferred to feature specs)*
- [x] CHK003 — Is the mechanism for Worker Functions accessing Redis defined — direct client or via Jobs Service? [Completeness, Spec §3 step 8 vs §6.3] *(Resolved: Workers use Jobs Service — system.md §3, §6.2, §6.3 updated)*
- [x] CHK004 — Is the mechanism for Worker Functions writing to SQL defined — direct access or through a service abstraction? [Completeness, Spec §3 steps 11a/12a] *(Resolved: Workers access SQL directly — §6.3 says "persist result to SQL" and "record error in SQL"; Jobs Service §6.2 only handles Redis)*
- [x] CHK005 — Are the "audit/logging" consumers listed in the Event Catalog (§8) defined as a component in §2 Actors or §6 Component Boundaries? [Completeness, Gap] *(Resolved: removed as consumer — audit/logging is a cross-cutting concern via structured logging)*
- [x] CHK006 — Is the retry policy for Event Grid delivery specified or explicitly deferred to the infrastructure specification? [Completeness, Spec §6.6] *(Resolved: §6.6 explicitly defers — "Retry policy and dead-letter configuration defined in the infrastructure specification.")*
- [x] CHK007 — Are dead-letter handling requirements defined or explicitly deferred for failed event deliveries? [Completeness, Spec §6.6] *(Resolved: §6.6 explicitly defers — "Retry policy and dead-letter configuration defined in the infrastructure specification.")*
- [x] CHK008 — Are CI/CD pipeline and deployment strategy requirements documented or explicitly placed out of scope? [Completeness, Gap] *(Resolved: Added to §10 Out of Scope — "CI/CD pipeline configuration and deployment automation")*
- [x] CHK009 — Are input validation rules for operation endpoints specified or deferred to feature specs with explicit cross-references? [Completeness, Spec §6.1] *(Resolved: §6.1 step 1 says "Validate the incoming request against the operation contract"; §9 defers contracts to feature specs under `specs/api/`)*
- [x] CHK010 — Is the correlation ID propagation mechanism fully specified — format, injection point, and how it flows across events and database writes? [Completeness, Spec §7.1] *(Resolved: §7.1 now specifies GUID v4 default from jobId, X-Correlation-ID header override, carried in correlationId event field and structured log property)*

## Requirement Clarity

- [x] CHK011 — Is the term "long-running" in §1 quantified with expected duration ranges or thresholds? [Clarity, Spec §1] *(Resolved: §1 now says "operations that may take seconds to minutes, exceeding typical synchronous response times")*
- [x] CHK012 — Is "tens of jobs per minute" in §7.5 quantified with a specific numeric range (e.g., 10–99)? [Clarity, Spec §7.5] *(Resolved: §7.5 now says "10–99 jobs per minute")*
- [x] CHK013 — Is the relationship between `jobType` (§6.3) and `operationType` (event spec data payloads) clarified — are these the same field or different? [Clarity, Spec §6.3] *(Resolved: standardized on `jobType` everywhere)*
- [x] CHK014 — Is the `id` in "Duplicate detection MUST use the `id`" (§4.3) explicitly identified as the Event Grid envelope `id` vs the job ID? [Clarity, Spec §4.3] *(Resolved: Constitution §4.7 clarifies — "The `id` field corresponds to the Event Grid standard schema's top-level `id` property.")*
- [x] CHK015 — Is "configurable TTL (default: 24 hours)" in §7.4 defined as a requirement or an implementation suggestion? [Clarity, Spec §7.4] *(Resolved: Changed MAY to MUST — §7.4 now says "Entries MUST have a configurable TTL. The default TTL is 24 hours.")*
- [x] CHK016 — Is the distinction between "Azure Functions" and "Durable Functions" in §2, §5, and §6.3 resolved — which is baseline and which is optional? [Clarity, Spec §2, §5, §6.3] *(Resolved: Functions = baseline, Durable = optional with justification)*
- [x] CHK017 — Is "historical queries" capability mentioned in the SQL Database actor description (§2) defined with any requirements or acceptance criteria? [Clarity, Spec §2] *(Resolved: §2 SQL Database row updated — "Historical query requirements are deferred to a future specification.")*

## Requirement Consistency

- [x] CHK018 — Does the High-Level Workflow (§3 step 8) align with §6.3 on whether Workers update Redis directly or via the Jobs Service? [Consistency, Spec §3 vs §6.3] *(Resolved: Workers call Jobs Service — consistent across §3, §6.2, §6.3)*
- [x] CHK019 — Is the "independently deployable" constraint (§4.6) consistent with the Jobs Service being "in-process" (§6.2) and co-deployed with Operation APIs? [Consistency, Spec §4.6 vs §6.2] *(Resolved: Jobs Service is now a shared NuGet package — deployable with both API and Worker projects)*
- [x] CHK020 — Are the Event Catalog consumers (§8: "Status API, Portal SPA, audit/logging") consistent with how Status API actually works (reads Redis, not events) per §6.4? [Consistency, Spec §8 vs §6.4] *(Resolved: removed incorrect consumers — events have no active consumer, Status API reads Redis)*
- [x] CHK021 — Is the "out of scope" exclusion of authentication (§10) consistent with security requirements in §7.3 (CORS, Key Vault, input validation)? [Consistency, Spec §7.3 vs §10] *(Resolved: Constitution §10.3 updated to remove "Authentication and authorization enforcement" from API boundary test requirements — now consistent with auth being out of scope)*
- [x] CHK022 — Does the Workers actor description "Azure Functions (or Durable Functions)" match consistently across §2, §5, and §6.3, or do these sections make different assumptions? [Consistency, Spec §2, §5, §6.3] *(Resolved: all sections now say Azure Functions baseline, Durable optional)*
- [x] CHK023 — Is the endpoint table in §6.1 identical to the API Surface Summary in §9, or are there discrepancies? [Consistency, Spec §6.1 vs §9] *(Resolved: Consistent — §6.1 lists 4 operation endpoints, §9 lists same 4 plus Status endpoint defined separately in §6.4; no discrepancies)*

## Acceptance Criteria & Measurability

- [x] CHK024 — Can the constraint "All communication between the API layer and the processing layer MUST occur through Event Grid" (§4.1) be objectively verified in code review or testing? [Measurability, Spec §4.1] *(Resolved: Verifiable by architectural test — API project has no reference to Worker project; communication only through Event Grid publisher interface. Constitution §10.1 requires contract tests for this.)*
- [x] CHK025 — Are "key operations" that "MUST record duration metrics" (§7.1) enumerated or defined with measurable selection criteria? [Measurability, Spec §7.1] *(Resolved: §7.1 now enumerates: job creation (API handler), event publication, file operation execution (Worker), and status reads (Status API))*
- [x] CHK026 — Is "sufficient context for diagnosis" (§7.1) defined with measurable criteria for what constitutes sufficient logging? [Measurability, Spec §7.1] *(Resolved: §7.1 now lists required fields: correlation ID, job ID, job type, job state, error code or exception type, and component name)*
- [x] CHK027 — Are acceptance criteria defined for what constitutes a successful file operation for each of the four operation types? [Measurability, Gap] *(Resolved: Deferred to feature specs — file-operations.spec.md §10 defines acceptance scenarios per operation; worker feature spec will define per-operation success criteria)*

## Scenario Coverage

- [x] CHK028 — Are requirements defined for what happens when a Worker Function crashes mid-execution (after setting `Processing` but before publishing completion/failure)? [Coverage, Spec §3, Exception Flow] *(Resolved: §3 Recovery subsection added — job remains in Processing until TTL expires; orphan detection deferred to future amendment)*
- [x] CHK029 — Are requirements defined for how the system handles Event Grid delivery failures or delays? [Coverage, Gap, Exception Flow] *(Resolved: §6.6 defers retry and dead-letter config to infrastructure spec; all event specs define at-least-once delivery with exponential backoff)*
- [x] CHK030 — Are requirements defined for the scenario where Redis is unavailable when a Worker tries to update job state? [Coverage, Gap, Exception Flow] *(Resolved: §7.2 now specifies Polly retry with exponential backoff; if exhausted, record error in SQL, publish JobFailed with REDIS_WRITE_FAILED, terminate processing)*
- [x] CHK031 — Are requirements defined for how orphaned jobs (stuck in `Processing`) are detected and resolved? [Coverage, Gap, Recovery Flow] *(Resolved: §3 Recovery subsection — orphaned jobs expire via TTL; active detection deferred to future amendment)*
- [x] CHK032 — Are requirements defined for concurrent operations on the same file (e.g., delete while move is in progress)? [Coverage, Gap, Alternate Flow] *(Resolved: Added to §10 Out of Scope — "Concurrent file operation conflict detection")*
- [x] CHK033 — Are requirements defined for the Portal SPA polling strategy — interval, backoff, maximum attempts, timeout? [Coverage, Spec §6.5] *(Resolved: §6.5 now defers polling details to the Portal UI feature specification)*

## Edge Case Coverage

- [x] CHK034 — Is the behavior specified when a job ID does not exist in the Status API query? [Edge Case, Spec §6.4] *(Resolved: §6.4 now specifies Redis lookup → SQL fallback → 404 Not Found if not in either store)*
- [x] CHK035 — Is the behavior specified when Redis TTL expires before the Portal polls for a completed job's status? [Edge Case, Spec §7.4] *(Resolved: §7.4 now specifies SQL fallback — final outcomes remain in SQL; transient states (Submitted, Processing) are lost)*
- [x] CHK036 — Is the behavior specified when a `JobCreated` event is delivered but the Worker cannot find job state in Redis? [Edge Case, Gap] *(Resolved: §6.3 now specifies — Worker logs at Warning level and acknowledges without processing; no state update or event published)*
- [x] CHK037 — Is the behavior specified for file operations targeting non-existent paths or files? [Edge Case, Gap] *(Resolved: §6.3 now specifies — Workers handle file-not-found as failures with structured error in SQL, Redis state to Failed, and JobFailed event. Error codes defined in job-failed.md §4.4)*
- [x] CHK038 — Is the maximum payload size for `upload` operations defined? [Edge Case, Gap] *(Resolved: Upload sends a blobReference, not file content. Kestrel default 30 MB limit defined in file-operations.spec.md §5.11. No system.md change needed.)*

## Non-Functional Requirements

- [x] CHK039 — Are latency requirements specified for Status API read operations (SLA for Redis lookups)? [Non-Functional, Gap] *(Resolved: §7.5 now states "No formal latency SLA or availability target is defined for this learning project.")*
- [x] CHK040 — Are availability requirements specified for any system component? [Non-Functional, Gap] *(Resolved: §7.5 now states no formal availability target for this learning project)*
- [x] CHK041 — Is the .NET 10 "Long-term support runtime" justification (§5) accurate and does it need validation? [Non-Functional, Spec §5] *(Resolved: .NET 10 follows Microsoft’s even-numbered = LTS pattern. Claim is accurate.)*
- [x] CHK042 — Are rate-limiting or throttling requirements defined for API endpoints? [Non-Functional, Gap] *(Resolved: §7.3 now states "Rate limiting for API endpoints is deferred to the infrastructure specification.")*
- [x] CHK043 — Are data consistency requirements specified between Redis (transient) and SQL (durable) stores? [Non-Functional, Gap] *(Resolved: §7.4 now defines authoritative sources — Redis for current state, SQL for completed results; SQL is the only remaining source when Redis state is lost)*

## Dependencies & Assumptions

- [x] CHK044 — Is the dependency on the infrastructure specification (§6.6, §11) documented with specific sections expected from that unwritten spec? [Dependency, Spec §6.6, §11] *(Resolved: §11 now lists infrastructure.md as pending; retry/dead-letter deferred in §6.6; rate limiting deferred in §7.3)*
- [x] CHK045 — Are the nine feature specifications referenced in §11 documented as planned/pending, or could they be mistaken for existing documents? [Dependency, Spec §11] *(Resolved: §11 now includes a note listing all five pending specs with a MUST-author-before-implementation requirement)*
- [x] CHK046 — Is the assumption that Azure Storage Account is only for "Function app storage requirement" (§5) validated — or could blob storage be needed for file operations? [Assumption, Spec §5] *(Resolved: §5 Blob Storage justification changed to "Function app storage and staging container for upload operations" — single account, separate containers)*
- [x] CHK047 — Is the assumption that polling is sufficient for status updates (vs. push notifications) justified with rationale beyond "out of scope"? [Assumption, Spec §10] *(Resolved: §10 now includes rationale — "polling is sufficient at learning-project scale and simpler to implement, test, and debug")*

## Cross-Reference Accuracy

- [x] CHK048 — Does the Event Catalog (§8) list the same required metadata fields as Constitution §4.7? [Cross-Reference, Spec §8 vs Constitution §4.7] *(Resolved: Both list `id`, `eventType`, `subject`, `eventTime`, `dataVersion` — exact match)*
- [x] CHK049 — Do the architectural constraints (§4) align with all corresponding Constitution rules (§4.1–§4.6, §6.1–§6.5)? [Cross-Reference, Spec §4 vs Constitution §4, §6] *(Resolved: §4.1↔C§4.1/4.3, §4.2↔C§4.3, §4.3↔C§4.5, §4.4↔C§6.1, §4.7↔C§1.1–1.4 — all aligned)*
- [x] CHK050 — Does the technology stack (§5) comply with the Constitution's SKU baseline table (Constitution §7.2)? [Cross-Reference, Spec §5 vs Constitution §7.2] *(Resolved: SKUs match exactly — Functions Consumption, Event Grid Custom Topic, Redis Basic C0, SQL Serverless, Storage Standard LRS)*
- [x] CHK051 — Does the repository structure implied by §11 Governing References match the Constitution's required layout (Constitution §9)? [Cross-Reference, Spec §11 vs Constitution §9] *(Resolved: §11 references align with Constitution §9 directory tree — specs/events/, specs/api/, specs/worker/, specs/portal/ all match)*

## Notes

- Check items off as completed: `[x]`
- Items marked `[Gap]` indicate requirements that may be missing entirely from the spec
- Items with `[Spec §X]` reference specific sections of `specs/system.md`
- Items with `[Constitution §X]` reference `specs/constitution.md` for governance alignment
- 51 items total across 9 categories

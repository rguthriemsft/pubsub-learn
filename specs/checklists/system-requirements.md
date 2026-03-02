# Requirements Quality Checklist: System Specification

**Purpose**: Validate the completeness, clarity, consistency, and measurability of requirements in `specs/system.md`
**Created**: 2025-07-14
**Feature**: [specs/system.md](../system.md)
**Focus**: General requirements quality
**Depth**: Standard
**Audience**: Reviewer (PR / spec review)

---

## Requirement Completeness

- [ ] CHK001 — Are request/response payload shapes defined or explicitly deferred for all six API endpoints? [Completeness, Spec §9]
- [ ] CHK002 — Are error response status codes (400, 404, 500) specified alongside success codes in the API Surface Summary? [Completeness, Spec §9]
- [x] CHK003 — Is the mechanism for Worker Functions accessing Redis defined — direct client or via Jobs Service? [Completeness, Spec §3 step 8 vs §6.3] *(Resolved: Workers use Jobs Service — system.md §3, §6.2, §6.3 updated)*
- [ ] CHK004 — Is the mechanism for Worker Functions writing to SQL defined — direct access or through a service abstraction? [Completeness, Spec §3 steps 11a/12a]
- [x] CHK005 — Are the "audit/logging" consumers listed in the Event Catalog (§8) defined as a component in §2 Actors or §6 Component Boundaries? [Completeness, Gap] *(Resolved: removed as consumer — audit/logging is a cross-cutting concern via structured logging)*
- [ ] CHK006 — Is the retry policy for Event Grid delivery specified or explicitly deferred to the infrastructure specification? [Completeness, Spec §6.6]
- [ ] CHK007 — Are dead-letter handling requirements defined or explicitly deferred for failed event deliveries? [Completeness, Spec §6.6]
- [ ] CHK008 — Are CI/CD pipeline and deployment strategy requirements documented or explicitly placed out of scope? [Completeness, Gap]
- [ ] CHK009 — Are input validation rules for operation endpoints specified or deferred to feature specs with explicit cross-references? [Completeness, Spec §6.1]
- [ ] CHK010 — Is the correlation ID propagation mechanism fully specified — format, injection point, and how it flows across events and database writes? [Completeness, Spec §7.1]

## Requirement Clarity

- [ ] CHK011 — Is the term "long-running" in §1 quantified with expected duration ranges or thresholds? [Clarity, Spec §1]
- [ ] CHK012 — Is "tens of jobs per minute" in §7.5 quantified with a specific numeric range (e.g., 10–99)? [Clarity, Spec §7.5]
- [x] CHK013 — Is the relationship between `jobType` (§6.3) and `operationType` (event spec data payloads) clarified — are these the same field or different? [Clarity, Spec §6.3] *(Resolved: standardized on `jobType` everywhere)*
- [ ] CHK014 — Is the `id` in "Duplicate detection MUST use the `id`" (§4.3) explicitly identified as the Event Grid envelope `id` vs the job ID? [Clarity, Spec §4.3]
- [ ] CHK015 — Is "configurable TTL (default: 24 hours)" in §7.4 defined as a requirement or an implementation suggestion? [Clarity, Spec §7.4]
- [x] CHK016 — Is the distinction between "Azure Functions" and "Durable Functions" in §2, §5, and §6.3 resolved — which is baseline and which is optional? [Clarity, Spec §2, §5, §6.3] *(Resolved: Functions = baseline, Durable = optional with justification)*
- [ ] CHK017 — Is "historical queries" capability mentioned in the SQL Database actor description (§2) defined with any requirements or acceptance criteria? [Clarity, Spec §2]

## Requirement Consistency

- [x] CHK018 — Does the High-Level Workflow (§3 step 8) align with §6.3 on whether Workers update Redis directly or via the Jobs Service? [Consistency, Spec §3 vs §6.3] *(Resolved: Workers call Jobs Service — consistent across §3, §6.2, §6.3)*
- [x] CHK019 — Is the "independently deployable" constraint (§4.6) consistent with the Jobs Service being "in-process" (§6.2) and co-deployed with Operation APIs? [Consistency, Spec §4.6 vs §6.2] *(Resolved: Jobs Service is now a shared NuGet package — deployable with both API and Worker projects)*
- [x] CHK020 — Are the Event Catalog consumers (§8: "Status API, Portal SPA, audit/logging") consistent with how Status API actually works (reads Redis, not events) per §6.4? [Consistency, Spec §8 vs §6.4] *(Resolved: removed incorrect consumers — events have no active consumer, Status API reads Redis)*
- [ ] CHK021 — Is the "out of scope" exclusion of authentication (§10) consistent with security requirements in §7.3 (CORS, Key Vault, input validation)? [Consistency, Spec §7.3 vs §10]
- [x] CHK022 — Does the Workers actor description "Azure Functions (or Durable Functions)" match consistently across §2, §5, and §6.3, or do these sections make different assumptions? [Consistency, Spec §2, §5, §6.3] *(Resolved: all sections now say Azure Functions baseline, Durable optional)*
- [ ] CHK023 — Is the endpoint table in §6.1 identical to the API Surface Summary in §9, or are there discrepancies? [Consistency, Spec §6.1 vs §9]

## Acceptance Criteria & Measurability

- [ ] CHK024 — Can the constraint "All communication between the API layer and the processing layer MUST occur through Event Grid" (§4.1) be objectively verified in code review or testing? [Measurability, Spec §4.1]
- [ ] CHK025 — Are "key operations" that "MUST record duration metrics" (§7.1) enumerated or defined with measurable selection criteria? [Measurability, Spec §7.1]
- [ ] CHK026 — Is "sufficient context for diagnosis" (§7.1) defined with measurable criteria for what constitutes sufficient logging? [Measurability, Spec §7.1]
- [ ] CHK027 — Are acceptance criteria defined for what constitutes a successful file operation for each of the five operation types? [Measurability, Gap]

## Scenario Coverage

- [ ] CHK028 — Are requirements defined for what happens when a Worker Function crashes mid-execution (after setting `Processing` but before publishing completion/failure)? [Coverage, Spec §3, Exception Flow]
- [ ] CHK029 — Are requirements defined for how the system handles Event Grid delivery failures or delays? [Coverage, Gap, Exception Flow]
- [ ] CHK030 — Are requirements defined for the scenario where Redis is unavailable when a Worker tries to update job state? [Coverage, Gap, Exception Flow]
- [ ] CHK031 — Are requirements defined for how orphaned jobs (stuck in `Processing`) are detected and resolved? [Coverage, Gap, Recovery Flow]
- [ ] CHK032 — Are requirements defined for concurrent operations on the same file (e.g., delete while move is in progress)? [Coverage, Gap, Alternate Flow]
- [ ] CHK033 — Are requirements defined for the Portal SPA polling strategy — interval, backoff, maximum attempts, timeout? [Coverage, Spec §6.5]

## Edge Case Coverage

- [ ] CHK034 — Is the behavior specified when a job ID does not exist in the Status API query? [Edge Case, Spec §6.4]
- [ ] CHK035 — Is the behavior specified when Redis TTL expires before the Portal polls for a completed job's status? [Edge Case, Spec §7.4]
- [ ] CHK036 — Is the behavior specified when a `JobCreated` event is delivered but the Worker cannot find job state in Redis? [Edge Case, Gap]
- [ ] CHK037 — Is the behavior specified for file operations targeting non-existent paths or files? [Edge Case, Gap]
- [ ] CHK038 — Is the maximum payload size for `upload-file` operations defined? [Edge Case, Gap]

## Non-Functional Requirements

- [ ] CHK039 — Are latency requirements specified for Status API read operations (SLA for Redis lookups)? [Non-Functional, Gap]
- [ ] CHK040 — Are availability requirements specified for any system component? [Non-Functional, Gap]
- [ ] CHK041 — Is the .NET 10 "Long-term support runtime" justification (§5) accurate and does it need validation? [Non-Functional, Spec §5]
- [ ] CHK042 — Are rate-limiting or throttling requirements defined for API endpoints? [Non-Functional, Gap]
- [ ] CHK043 — Are data consistency requirements specified between Redis (transient) and SQL (durable) stores? [Non-Functional, Gap]

## Dependencies & Assumptions

- [ ] CHK044 — Is the dependency on the infrastructure specification (§6.6, §11) documented with specific sections expected from that unwritten spec? [Dependency, Spec §6.6, §11]
- [ ] CHK045 — Are the nine feature specifications referenced in §11 documented as planned/pending, or could they be mistaken for existing documents? [Dependency, Spec §11]
- [ ] CHK046 — Is the assumption that Azure Storage Account is only for "Function app storage requirement" (§5) validated — or could blob storage be needed for file operations? [Assumption, Spec §5]
- [ ] CHK047 — Is the assumption that polling is sufficient for status updates (vs. push notifications) justified with rationale beyond "out of scope"? [Assumption, Spec §10]

## Cross-Reference Accuracy

- [ ] CHK048 — Does the Event Catalog (§8) list the same required metadata fields as Constitution §3.7? [Cross-Reference, Spec §8 vs Constitution §3.7]
- [ ] CHK049 — Do the architectural constraints (§4) align with all corresponding Constitution rules (§3.1–§3.6, §5.1–§5.5)? [Cross-Reference, Spec §4 vs Constitution §3, §5]
- [ ] CHK050 — Does the technology stack (§5) comply with the Constitution's SKU baseline table (Constitution §6.2)? [Cross-Reference, Spec §5 vs Constitution §6.2]
- [ ] CHK051 — Does the repository structure implied by §11 Governing References match the Constitution's required layout (Constitution §8)? [Cross-Reference, Spec §11 vs Constitution §8]

## Notes

- Check items off as completed: `[x]`
- Items marked `[Gap]` indicate requirements that may be missing entirely from the spec
- Items with `[Spec §X]` reference specific sections of `specs/system.md`
- Items with `[Constitution §X]` reference `specs/constitution.md` for governance alignment
- 51 items total across 9 categories

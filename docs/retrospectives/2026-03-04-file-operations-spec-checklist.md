# Retrospective: file-operations.spec.md Checklist Workflow

**Date**: 2026-03-04
**Spec**: `specs/api/file-operations.spec.md`
**Phase**: Phase 4 — Feature Specifications (Spec Kit Pipeline)
**Previous Chat**: "Checklist completion verification request"

---

## Table of Contents

- [TL;DR](#tldr)
- [What Happened](#what-happened)
- [Failure Analysis](#failure-analysis)
- [Root Cause: 3 Prompting Failures](#root-cause-3-prompting-failures)
- [Cost Analysis](#cost-analysis)
- [3 Prompting Changes (Ranked by Impact)](#3-prompting-changes-ranked-by-impact)
- [Expected Improvement](#expected-improvement)
- [Quick Reference: Prompting Templates](#quick-reference-prompting-templates-for-remaining-specs)

---

## TL;DR

The first feature spec (`file-operations.spec.md`) took **7 rounds** and **4 checklist documents** to reach a clean pass. The learning plan prescribes **3 steps**. A 45% checklist failure rate (26/58 items) was caused by three specific prompting gaps — not by Spec Kit itself. Fixing these gaps should reduce failure rates to <10% and bring the workflow back to the prescribed 3-step pipeline.

---

## What Happened

The `specify → clarify → checklist` pipeline for `file-operations.spec.md` produced the following artifacts across 7 rounds of work:

| Round | Artifact | Items | Result |
|-------|----------|-------|--------|
| 1 | `@speckit.specify` → spec created | — | First draft of `file-operations.spec.md` |
| 2 | `@speckit.clarify` → 5 questions answered | — | Spec updated with clarifications (rate limiting, Redis cleanup, DELETE→POST, automated tests, deduplication) |
| 3 | `@speckit.checklist` → `api.md` | 58 items | **32 PASS / 26 FAIL (45% failure rate)** |
| 4 | Fix cycle → `remaining-issues.md` | 26 items | Consolidated deduplicated issue list, all fixes applied |
| 5 | Re-validation → `post-edit.md` | 27 items | Post-edit checks on modified sections, all 27 PASS |
| 6 | Final validation → `validation.md` | 26 + 3 items | 26 re-verified PASS, 3 new issues found |
| 7 | Fix + re-check | 3 items | 3 new issues fixed, clean pass |

**Prescribed pipeline**: 3 steps (specify → clarify → checklist)
**Actual workflow**: 7 rounds across 4 checklist documents (114+ total items evaluated)

---

## Failure Analysis

### Breakdown of the 26 Failures

The 26 failing items from the initial checklist (`api.md`) decompose into four categories:

| Category | Count | Items | Root Cause |
|----------|-------|-------|------------|
| Cross-document conflicts | 8 | CHK018-021, CHK057-058, + 2 others | Spec contradicted `system.md` and `job-created.md` |
| Within-spec gaps | 13 | CHK009-021 subset | Missing details: CORS headers, log levels, URL encoding, `submittedBy` field, etc. |
| Missing acceptance scenarios | 4 | CHK022-025 | Path traversal, space chars, concurrent delete, boundary conditions |
| Dependency issues | 1 | CHK026 | Broken cross-reference to non-existent section |

### Key Cross-Document Conflicts

| Issue | What Went Wrong | Fix Applied |
|-------|----------------|-------------|
| DELETE→POST mismatch | `system.md` listed `DELETE /api/files/delete`, spec used `POST` (correct per clarify decision) | Updated `system.md` §10 to add out-of-scope note; cascade fix |
| `job-created.md` producer field | Event spec listed wrong producer for file operations | Corrected producer field in `job-created.md` |
| Broken §-references | Spec referenced section numbers that didn't exist | 3 cross-references fixed |
| `submittedBy` missing from workflow | Field defined in contracts but absent from handler workflow §6 step 4 | Added to §6 step 4 |

### Key Within-Spec Gaps

These were details that should have been in the spec from the start but weren't asked about during clarify:

- CORS details (allowed origins, headers, methods)
- Structured logging format and log levels per operation
- URL encoding requirements for path parameters
- Number formatting consistency (`1,024` vs `1024`)
- Path validation for `blobReference` field
- Space character handling in file paths

---

## Root Cause: 3 Prompting Failures

### Failure 1: Under-Contexted Specify Prompt

**What happened**: The `speckit.specify` agent auto-loads `constitution.md` and the spec template, but it does **NOT** auto-read upstream specs (`system.md`, `job-created.md`, event specs). Without explicit instruction to cross-reference these documents, the agent:

- Hallucinated section numbers for cross-references
- Missed the `submittedBy` field defined in the Jobs Service contract
- Used `DELETE` verb (matching the logical operation) when `system.md` had already been updated to use `POST`

**Impact**: Caused all 8 cross-document conflicts + broken references (31% of failures).

**Evidence from agent definition** (`speckit.specify.agent.md`):
- Agent loads constitution from `.specify/memory/constitution.md`
- Agent loads template from `.specify/templates/spec-template.md`
- Agent does NOT load any other spec files unless explicitly told to

### Failure 2: Generic Clarify Prompt

**What happened**: The `speckit.clarify` agent scans specs for **ambiguity**, not **completeness**. The 13 within-spec gaps (CORS, logging, encoding, etc.) weren't ambiguous — they were **absent**. Without focus area priming, the agent's 5-question budget was spent on genuine ambiguities (rate limiting, Redis cleanup, DELETE→POST) while completeness gaps went undetected.

**Impact**: Caused 13 within-spec gaps + 4 missing scenarios (65% of failures).

**Evidence from agent definition** (`speckit.clarify.agent.md`):
- Agent uses a 10-category taxonomy scan, prioritized by `Impact × Uncertainty`
- Agent is capped at 5 questions per session (max 10 across full session)
- Agent scans for ambiguity by design — completeness gaps require explicit focus area hints

### Failure 3: No Pre-Checklist Cross-Reference Cascade

**What happened**: The `DELETE → POST` decision from the clarify phase wasn't propagated to `system.md` or `job-created.md` before running the checklist. This meant the checklist correctly identified contradictions between documents, but fixing them required a multi-round loop:

1. Checklist identifies conflict
2. Fix applied to spec
3. Cascading fix needed in `system.md`
4. Cascading fix needed in `job-created.md`
5. Re-validate all fixes
6. New issues found during re-validation
7. Fix and re-validate again

**Impact**: Increased rounds from 3 (prescribed) to 7 (actual). Generated 3 additional checklist documents.

---

## Cost Analysis

| Metric | Prescribed (Target) | Actual | Overhead |
|--------|-------------------|--------|----------|
| Pipeline steps | 3 (specify → clarify → checklist) | 7 rounds | 2.3× |
| Checklist documents | 1 | 4 | 4× |
| Total items evaluated | ~40-58 | 114+ | ~2× |
| Cross-document fixes | 0 (if specify is contexted) | 8 | — |
| Within-spec gap fixes | ~5 (if clarify is focused) | 13 | 2.6× |
| Time to clean pass | ~30 min (estimate) | ~90+ min | 3× |

The overhead is almost entirely attributable to the 3 prompting failures. The Spec Kit agents performed correctly given their inputs — the issue was insufficient input context.

---

## 3 Prompting Changes (Ranked by Impact)

### Change 1: Front-Load Upstream Context into Specify Prompt

**Priority**: CRITICAL — eliminates 31% of failures

**Problem**: The specify agent doesn't auto-read upstream specs.

**Fix**: Explicitly list every upstream document and the specific sections/fields the agent must cross-reference.

**Template**:
```
@speckit.specify Create the [feature-name] feature spec.

Context documents to cross-reference:
- specs/system.md §3 (workflow steps), §5 (component boundaries), §7 (API surface)
- specs/events/job-created.md (payload schema, required fields)
- specs/events/job-completed.md (payload schema)
- specs/events/job-failed.md (payload schema)
- specs/constitution.md §3 (event-driven principles), §5 (implementation rules)

Cross-reference requirements:
- All §-references MUST point to sections that exist in this spec
- All field names MUST match the upstream event schemas exactly
- HTTP verbs MUST match system.md §7 API surface summary
- Component boundaries MUST align with system.md §5
```

**Why it works**: The specify agent will read these documents as context and validate against them during generation, preventing cross-document conflicts at the source.

### Change 2: Focus Clarify on Completeness Gaps

**Priority**: HIGH — eliminates 65% of failures

**Problem**: The clarify agent spent its 5-question budget on ambiguity, not completeness.

**Fix**: Prime the clarify agent with specific focus areas that target completeness, not just ambiguity.

**Template**:
```
@speckit.clarify Review specs/api/[feature].spec.md

Focus areas (prioritize completeness over ambiguity):
1. Cross-cutting concerns: Are CORS, logging, URL encoding, and error response formats fully specified?
2. Field completeness: Does every field referenced in contracts appear in the handler workflow?
3. Acceptance scenarios: Are there scenarios for path traversal, special characters, concurrent operations, and boundary values?
4. NFR specifics: Are log levels, metric names, and cache TTLs explicitly stated (not just "should log")?
5. Constitution compliance: Does every MUST rule in constitution §5 have a corresponding requirement?
```

**Why it works**: Giving the clarify agent a targeted lens means its 5-question budget addresses gaps that would otherwise become checklist failures, rather than spending questions on less impactful ambiguities.

### Change 3: Cascade Cross-Document Changes Before Checklist

**Priority**: MEDIUM — eliminates the multi-round fix loop

**Problem**: Changes from the clarify phase weren't propagated to upstream docs before running the checklist.

**Fix**: After the clarify phase, explicitly propagate any decisions that affect upstream documents before running the checklist.

**Process**:
```
After @speckit.clarify completes, before running @speckit.checklist:

1. Review the clarify answers for any decisions that affect upstream docs:
   - Did any HTTP verb, route, or field name change?
   - Did any event schema field get added or renamed?
   - Did any component boundary shift?

2. If yes, update the affected upstream documents FIRST:
   - system.md (API surface, workflow steps)
   - Event specs (producer, consumer, payload fields)

3. Only then run @speckit.checklist with clean cross-references.
```

**Why it works**: The checklist agent validates cross-document consistency. If upstream docs are already consistent, the checklist catches only genuine spec quality issues, not stale cross-references.

---

## Expected Improvement

| Metric | Before (Actual) | After (Projected) | Improvement |
|--------|-----------------|-------------------|-------------|
| Checklist failure rate | 45% (26/58) | <10% (~5/58) | 4.5× fewer failures |
| Checklist documents | 4 | 1 | Single-pass validation |
| Pipeline rounds | 7 | 3 (prescribed) | Back to spec |
| Cross-document conflicts | 8 | 0-1 | Eliminated at source |
| Within-spec gaps | 13 | 3-5 | Caught during clarify |
| Time to clean pass | ~90+ min | ~30-40 min | 2-3× faster |

---

## Quick Reference: Prompting Templates for Remaining Specs

### Remaining Specs

| Spec | Key Upstream References |
|------|----------------------|
| `jobs-service.spec.md` | `system.md` §3, §5; `file-operations.spec.md` §6 (handler workflow); all event specs (payload fields) |
| `job-status.spec.md` | `system.md` §7 (API surface); `jobs-service.spec.md` (Redis key patterns, state machine); constitution §5 |
| `file-workers.spec.md` | All event specs (consumer contracts); `system.md` §3 (workflow steps 6-9); `jobs-service.spec.md` (state transitions) |
| `portal-ui.spec.md` | `file-operations.spec.md` (request/response contracts); `job-status.spec.md` (polling contract); `system.md` §7 |

### Specify Template

```
@speckit.specify Create the [SPEC_NAME] feature spec.

Context documents to cross-reference:
- specs/system.md §3, §5, §7
- [LIST SPECIFIC UPSTREAM SPECS AND SECTIONS]
- specs/constitution.md §3, §5

Cross-reference requirements:
- All §-references MUST point to existing sections
- All field names MUST match upstream schemas exactly
- HTTP verbs MUST match system.md §7
- Component boundaries MUST align with system.md §5
```

### Clarify Template

```
@speckit.clarify Review specs/[path]/[SPEC_NAME].spec.md

Focus areas (prioritize completeness over ambiguity):
1. Cross-cutting concerns: CORS, logging, URL encoding, error formats
2. Field completeness: Every contract field appears in workflow
3. Acceptance scenarios: Edge cases, boundary values, error paths
4. NFR specifics: Measurable values, not vague statements
5. Constitution compliance: Every MUST has a requirement
```

### Pre-Checklist Cascade

```
Before running checklist, verify:
- [ ] All clarify decisions propagated to upstream docs
- [ ] system.md §7 matches spec's HTTP verbs and routes
- [ ] Event specs match spec's field names and types
- [ ] No §-references point to non-existent sections
```

### Checklist Template

```
@speckit.checklist Validate specs/[path]/[SPEC_NAME].spec.md

Additional cross-reference files:
- specs/system.md
- [LIST UPSTREAM SPECS]

Focus: Verify cross-document consistency alongside standard quality checks.
```

---

## Lessons Learned

1. **Spec Kit agents are only as good as their input context.** The agents performed correctly — they just didn't have enough upstream context to prevent cross-document conflicts.

2. **Clarify's 5-question budget is precious.** Without focus area priming, the budget gets spent on ambiguity (which the agent detects naturally) instead of completeness (which requires explicit guidance).

3. **Cross-document changes must cascade immediately.** Any decision during clarify that affects an upstream document should be propagated before the checklist runs — not after.

4. **The prescribed 3-step pipeline works** when the prompts are properly contexted. The 7-round experience wasn't a pipeline failure — it was a prompting failure.

5. **Checklists are the most valuable Spec Kit artifact.** The 58-item checklist caught real issues that would have become code bugs. The goal isn't zero failures on first pass — it's zero failures before planning begins.

---

## Applicability

These findings apply to all remaining Phase 4 specs:
- `specs/api/jobs-service.spec.md`
- `specs/api/job-status.spec.md`
- `specs/worker/file-workers.spec.md`
- `specs/portal/portal-ui.spec.md`

Each spec should use the improved prompting templates above, adjusted for its specific upstream references.

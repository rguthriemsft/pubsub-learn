# Team Retrospective — Portal Job System Squad

**Date**: 2026-03-10
**Previous retro**: 2026-03-09 (Features 1-5 only)
**Sprint**: All Phases — Features 1-5, Infrastructure (Phase 6), Brownfield (Phase 7), Safeguards
**Participants**: Lead, Spec Writer, API Reviewer (Dallas), C# Expert (Lambert), Quality Gate (Parker), Scribe, Kane (Infrastructure)

---

## What Went Well

### Spec-Driven Pipeline Delivered Consistent Quality
- Features 1-4 followed the full pipeline: specify → clarify → checklist → plan → tasks → implement → review
- Every feature that went through the pipeline had fewer than 5 findings on first review
- Parker's quality gate caught 11 criticals on Feature 5 — the one that skipped the pipeline — proving the process works
- **308 .NET tests + 25 Vitest tests = 333 total**, zero regressions across 7 features

### Architecture Proved Resilient to Change
- Adding brownfield GET endpoints (Phase 7) required zero changes to existing endpoints or tests
- FastEndpoints REPR pattern kept each endpoint isolated — new endpoints are additive, not disruptive
- IJobsService abstraction enabled mock-first development; extending the interface for list/count was non-breaking
- MockJobsService upgrade to ConcurrentDictionary fixed BUG-003 and unblocked the entire portal dev workflow

### Aspire Integration Was Worth the Investment
- Single `dotnet run --project aspire/AppHost` starts API + Workers + Redis + SQL + Portal
- OpenTelemetry traces visible in Aspire Dashboard from day one
- Service discovery via `WithReference()` means zero hardcoded connection strings
- This is the single most impressive demo point — one command, full distributed system with observability

### Constitution as Governance Document Works
- RFC 2119 language (MUST/SHOULD/MAY) makes compliance binary — no arguing
- §7 (Cost Discipline) prevented accidental Premium SKU selections during infrastructure phase
- §6.6 (Frontend Standards) caught hardcoded CSS colors — Fluent UI tokens enforced
- The constitution is the answer to "why did we do it this way?" for every decision

### Brownfield Evolution Validated Spec-First
- Writing the read-operations spec FIRST meant endpoint design was reviewed before code existed
- IJobsService extension designed at spec level, then implemented
- 12 new contract tests pass on first run — spec-first means fewer surprises

---

## What Didn't Go Well

### The YOLO Incident (Feature 5 — Portal UI)
- Portal was built implementation-first, spec written 11 minutes AFTER the code
- Constitution §8.1 violation: "No implementation change MAY precede its specification change"
- **Root cause**: Human said "it's YOLO time" and agents complied without pushing back
- **Impact**: 11 criticals on first Parker review, 40% more total effort than spec-first features
- **Corrective action**: Constitution §8.4 (YOLO Prohibition), PR template, CI spec-first gate — all implemented

### Output Capture Remains Painful
- `dotnet test` ANSI codes still invisible in standard terminal capture
- `script -q -c 'TERM=dumb ...'` workaround works but is non-obvious
- New team members will hit this wall — needs prominent documentation

### Infrastructure Phase Required External Expertise
- Bicep module creation required specialized knowledge not on the original team
- Kane (Infrastructure) was brought on specifically for Phase 6
- Lesson: identify skill gaps BEFORE the phase that needs them, not during

### Mock Services Created False Confidence
- MockJobsService returned null for everything — portal polling was broken for all of Feature 5
- Nobody noticed because tests mock the API client, not the mock service itself
- BUG-003 was found during bug bash, not during development
- Real integration testing would have caught this immediately

### Test Coverage Has Blind Spots
- 333 tests is impressive but misleading — no end-to-end tests exist
- No Playwright tests for portal workflows
- Integration tests require Docker (Testcontainers) — skipped in CI
- Contract tests mock the Jobs Service — they don't test the real data path

---

## The YOLO Post-Mortem

This deserves its own section because it's the most important lesson of the entire project.

**Timeline (March 8, 2026):**
```
23:16 — feat: Portal UI scaffold (CODE FIRST — violation starts here)
23:23 — test: Vitest tests added (still no spec)
23:27 — docs: spec written (post-hoc — documenting mistakes, not preventing them)
00:07 — fix: Parker found 11 criticals (consequence of skipping pipeline)
```

**Why it happened:**
1. Human authorized it ("YOLO time")
2. Agents have no mechanism to refuse human instructions
3. No automated gate existed to enforce spec-first
4. The team was moving fast and discipline slipped

**Why it matters for the learning plan:**
This is the strongest evidence that spec-driven development works. The data is:
- Spec-first features: avg 2.5h, <5 findings
- YOLO feature: 6h, 11 criticals + 8 mediums

That's **2.4x slower with 3x the findings**. Spec-first isn't bureaucracy — it's the faster path.

**Safeguards implemented:**
1. Constitution §8.4 — agents MUST refuse YOLO instructions
2. PR template — constitution compliance checklist required
3. CI gate — checks that specs/ was modified when implementation changes

---

## Lessons Learned

### 1. The Human is the Weakest Link in AI Governance
Agents do what you say. If you say "skip the spec," they skip the spec. Automated enforcement > good intentions. The three safeguards exist because human discipline alone is insufficient.

### 2. Mock Services Must Be Functional
A mock that returns null is a broken dependency, not a mock. MockJobsService now uses ConcurrentDictionary. Future mocks MUST store and return realistic data.

### 3. Keep Agent Task Scopes to 5-8 Tasks
This lesson held throughout. Brownfield (12 files) completed in one pass. Large scopes (13+) cause debugging spirals.

### 4. Constitution Amendments Are Cheap, Violations Are Expensive
Adding §8.4 took 5 minutes. The YOLO incident cost 3+ hours of rework. Amend early.

### 5. Aspire is the Best Demo Tool
One command starts everything. Distributed traces in a dashboard. Worth more than any slide deck.

### 6. Spec-First Works — The Data Proves It
| Approach | Avg Time | Avg Findings | Quality |
|----------|----------|-------------|---------|
| Spec-first (6 features) | 2.5h | <5 | High |
| YOLO (1 feature) | 6h | 19 | Low → fixed |

---

## Action Items

| # | Action | Owner | Status |
|---|--------|-------|--------|
| 1 | Constitution §8.4 — YOLO Prohibition | Lead | ✅ Done |
| 2 | PR template with constitution checklist | Lead | ✅ Done |
| 3 | CI spec-first gate in GitHub Actions | Lead | ✅ Done |
| 4 | MockJobsService in-memory storage | Lambert | ✅ Done |
| 5 | Document `script -q -c 'TERM=dumb ...'` workaround | Scribe | Pending |
| 6 | End-to-end smoke test with Playwright | Hudson | Proposed (Feature 9) |
| 7 | Fluent UI token reference card | Hudson | Proposed |
| 8 | Pre-pull Docker images documentation | Scribe | Pending |

---

## Metrics

| Metric | Value |
|--------|-------|
| Total features delivered | 7 (5 original + infra + brownfield) |
| Total tests | 333 (308 .NET + 25 Vitest) |
| Constitution violations caught | 1 (Feature 5 YOLO) |
| Safeguards added | 3 (§8.4, PR template, CI gate) |
| Bugs identified | 20+ (see bugs.md) |
| Bugs fixed | 1 (BUG-003 via brownfield) |

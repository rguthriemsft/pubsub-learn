# Team Retrospective — Portal Job System Squad

**Date**: 2025-03-09
**Sprint**: Features 1-5 (File Operations → Portal UI)
**Participants**: Lead, Spec Writer, API Reviewer (Dallas), C# Expert, Quality Gate (Parker), Scribe

---

## What Went Well

### Spec-Driven Development Pipeline
- The constitution → specify → plan → tasks → implement → review pipeline produced consistent, high-quality artifacts
- Parker (Gilfoyle) quality gate caught real issues every time — hardcoded colors, missing error boundaries, contract mismatches
- Spec Kit workflow enforced discipline: no code without a spec, no merge without review

### Test Coverage
- **296 .NET tests** across unit, contract, and integration layers — zero regressions through 5 features
- **25 Vitest tests** for portal with component, hook, and service coverage
- Contract tests caught real bugs (content type mismatches, response format issues)

### Architecture Decisions
- FastEndpoints REPR pattern kept endpoints clean and focused
- Jobs Service abstraction (IJobsService) enabled mock-first development
- Aspire integration gave us a real dashboard from day one
- Redis WATCH/MULTI/EXEC for optimistic locking was the right call

### Team Coordination
- Parker's brutal reviews improved code quality measurably each iteration
- Agent-based parallel work (explore + implement + review) saved significant time
- Keeping agents scoped to 5-8 tasks prevented the 109-minute debugging spirals we saw early on

---

## What Didn't Go Well

### Output Capture Hell
- `dotnet test` output was invisible due to ANSI escape code stripping in the shell environment
- Spent significant debugging time before discovering `script -q -c 'TERM=dumb ...'` workaround
- This should have been documented as a known issue immediately after first encounter

### Feature 5 Spec Was Post-Hoc
- Portal UI was built implementation-first in YOLO mode, spec written after
- This violated the constitution's spec-first mandate (§2.3)
- The spec ended up documenting what was built rather than driving what should be built

### Parker Finding Volume
- 11 criticals on first portal review indicates the initial implementation was rushed
- Constitution §6.6 (Fluent UI tokens) violations were pervasive — suggests the requirement wasn't internalized before coding
- The team should have read §6.6 carefully before writing a single component

### Mock Services Still in Production Code
- MockJobsService and hardcoded EventGrid credentials remain in Program.cs
- No feature flag or environment-based switching
- This will bite us when deploying to real infrastructure

### Missing Infrastructure Phase
- Phase 6 (Bicep/Azure) never started
- No local SQL Server container despite constitution requiring it
- The system can't actually process a real job end-to-end

---

## What We Learned

1. **Parker reviews are non-negotiable** — Every skip results in 2x rework later
2. **Constitution compliance is binary** — "Close enough" with hardcoded colors creates technical debt
3. **Test output capture matters** — `script` command + `TERM=dumb` is the reliable pattern
4. **Agent scope matters** — 5-8 tasks per agent, never 13+
5. **Spec-first works** — The features built from specs (1-4) had fewer Parker findings than the YOLO feature (5)
6. **FastEndpoints quirks accumulate** — `SendAsync` extension method, `WriteAsJsonAsync` content type override, EmptyBodyPreProcessor skip logic all cost debugging time

---

## Action Items

| # | Action | Owner | Priority |
|---|--------|-------|----------|
| 1 | Create environment-based service switching (mock vs real) | C# Expert | High |
| 2 | Add SQL Server container to Aspire AppHost | C# Expert | High |
| 3 | Write spec BEFORE implementation for all future features | Spec Writer | Process |
| 4 | Add constitution compliance checklist to PR template | Lead | Process |
| 5 | Document shell quirks in CONTRIBUTING.md | Scribe | Medium |
| 6 | Create Fluent UI token reference card for the team | React Engineer | Medium |
| 7 | Add end-to-end smoke test (submit job → poll → terminal state) | Quality Gate | High |

---

## Team Velocity

| Feature | Spec | Implement | Review | Fix | Total |
|---------|------|-----------|--------|-----|-------|
| 1. File Operations | ✅ pre-existing | ~2h | 30m | 1h | ~3.5h |
| 2. Jobs Service | ✅ pre-existing | ~2h | 30m | 30m | ~3h |
| 3. Job Status | ✅ 30m | ~1h | 30m | 1h | ~3h |
| 4. File Workers | ✅ pre-existing | ~2h | 30m | 30m | ~3h |
| 5. Portal UI | ❌ post-hoc | ~3h | 45m | 2h | ~6h |

**Observation**: Features with pre-existing specs were 40% faster and had fewer review findings.

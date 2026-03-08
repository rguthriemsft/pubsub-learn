# Catch-Up Plan: Aligning Current State to Learning Plan

**Date**: 2026-03-05
**Status**: ✅ **Completed** (2026-03-08)
**Purpose**: Get your current project state aligned with the restructured
learning plan so you can exercise all phases end-to-end.

> **Note**: Steps 1–8 were completed during the catch-up sprint on
> `features/file-operations-spec` branch, merged via PR #3. Features
> 1 (file-operations) and 2 (jobs-service) are fully implemented with
> 250 passing tests. See the retrospective at
> `docs/retrospectives/2026-03-04-file-operations-spec-checklist.md`.

---

## Current State Summary

| Item | Status | Notes |
|------|--------|-------|
| Branch | `main` | PR #3 merged |
| Environment (Phase 0) | ✅ Done | Tools installed, Spec Kit + Squad scaffold present |
| Constitution (Phase 1) | ✅ Done | `specs/constitution.md` + `.specify/memory/constitution.md` |
| Custom Agents (Phase 2) | ✅ Done | `principal-engineer`, `api-engineer`, `quality-engineer` agents created |
| System Spec (Phase 3) | ✅ Done | `specs/system.md` + checklist passed |
| Event Specs (Phase 4) | ✅ Done | All 4 event specs exist |
| Feature 1: file-operations | ✅ Done | Full pipeline: spec → plan → tasks → implement → review → merge |
| Feature 2: jobs-service | ✅ Done | Full pipeline: spec → plan → tasks → implement → review → merge |
| Feature 3: job-status | 🔄 Spec only | Missing: clarify, checklist, plan, tasks, implementation |
| Feature 4: file-workers | ⬚ Not started | — |
| Feature 5: portal-ui | ⬚ Not started | — |
| Infrastructure (Phase 6) | ⬚ Not started | — |
| Squad (Phase 5a) | ✅ Done | Merged into Phase 5 as primary implementation path |
| Aspire Dashboard | ✅ Done | AppHost + ServiceDefaults for local observability |
| Brownfield (Phase 7) | ⬚ Not started | — |

---

## Step-by-Step Catch-Up

### 1. Commit current work on `003-job-status` (~2 min)

```bash
cd ~/projects/pubsub-learn
git add specs/api/job-status.spec.md
git add docs/learning-plan.md
git commit -m "add job-status spec draft + learning plan updates"
```

### 2. Merge jobs-service and job-status work to main (~3 min)

You've been working on main and `003-job-status` without the
per-feature branch workflow. Let's consolidate:

```bash
git checkout main
git merge 003-job-status
git push origin main
```

### 3. Create custom agents — Phase 2 catch-up (~15 min)

The restructured learning plan puts agents BEFORE feature work.
You need 3 core agents. Create them now:

```bash
# Use the agent template as a starting point
cat .specify/templates/agent-file-template.md
```

Create these files:

**`.github/agents/principal-engineer.agent.md`**
- Role: Validates architecture, enforces boundaries
- Context: reads all specs + constitution
- Constraint: MUST NOT implement code, only review

**`.github/agents/api-engineer.agent.md`**
- Role: Builds API endpoints, integrates Jobs Service
- Context: reads API specs, event specs
- Constraint: bounded to backend/api/ and shared/JobsService/

**`.github/agents/quality-engineer.agent.md`**
- Role: Enforces async correctness, DI, idempotency, tests
- Context: reads all implementation code + specs
- Constraint: reviews only, does not generate new features

> **Shortcut**: Ask Copilot to generate these from the constitution:
> ```
> @speckit.implement Create the principal-engineer agent file per
> specs/constitution.md §5.7 and the learning plan Phase 2.
> ```

Commit:
```bash
git add .github/agents/principal-engineer.agent.md
git add .github/agents/api-engineer.agent.md
git add .github/agents/quality-engineer.agent.md
git commit -m "Phase 2: create core custom agents"
```

### 4. Run missing checklists (~10 min)

Two specs are missing their checklist validation:

**jobs-service checklist**:
```
@speckit.checklist Validate specs/api/jobs-service.spec.md against
the constitution and checklist template.
```

**job-status checklist** (after clarify):
```
@speckit.clarify Review specs/api/job-status.spec.md for ambiguity.
```
Then:
```
@speckit.checklist Validate specs/api/job-status.spec.md against
the constitution and checklist template.
```

### 5. Complete job-status pipeline (~20 min)

job-status has only the spec. Run the remaining steps:

```
@speckit.plan Generate the implementation plan for the Job Status API.
Spec: specs/api/job-status.spec.md
```

```
@speckit.tasks Generate the ordered task list for the Job Status API.
Plan: specs/api/job-status/plan.md
```

### 6. Implement Feature 1: file-operations (~30 min)

This is the first feature to go through the full implement + review
cycle. Create a branch if you want to follow the workflow:

```bash
git checkout -b 001-file-operations-impl
```

Scaffold (already partially done — verify):
```bash
# If backend/api/ doesn't exist:
dotnet new web -o backend/api
cd backend/api
dotnet add package FastEndpoints
dotnet add package Azure.Messaging.EventGrid
dotnet add package Azure.Identity
cd ../..

# Create test projects if missing:
mkdir -p tests/contract/FileOperations
mkdir -p tests/integration/FileOperations
mkdir -p tests/unit/FileOperations
```

Implement:
```
@speckit.implement Generate code for file-operations.
Spec: specs/api/file-operations.spec.md
Plan: specs/api/file-operations/plan.md
Tasks: specs/api/file-operations/tasks.md
```

Review:
```
@quality-engineer Review the file-operations implementation
against specs/api/file-operations.spec.md
```
```
@principal-engineer Validate that the file-operations code
respects architectural boundaries per specs/system.md §6.1
```

Analyze + merge:
```
@speckit.analyze Perform cross-artifact analysis on all specs.
```
```bash
git add .
git commit -m "Feature 1: implement file-operations"
git checkout main && git merge 001-file-operations-impl
```

### 7. Implement Feature 2: jobs-service (~30 min)

```bash
git checkout -b 002-jobs-service-impl
```

Scaffold:
```bash
dotnet new classlib -o shared/JobsService
cd shared/JobsService
dotnet add package StackExchange.Redis
dotnet add package Dapper
dotnet add package Microsoft.Data.SqlClient
dotnet add package Microsoft.Extensions.DependencyInjection.Abstractions
dotnet add package Microsoft.Extensions.Configuration.Abstractions
dotnet add package Microsoft.Extensions.Logging.Abstractions
cd ../..
```

Then implement → review → analyze → merge (same pattern as step 6).

### 8. Implement Feature 3: job-status (~15 min)

No new scaffold needed — co-hosted in `backend/api/`.

```bash
git checkout -b 003-job-status-impl
```

Implement → review → analyze → merge.

### 9. Remaining features (~45 min each)

**Feature 4: file-workers**
- Create `worker-engineer.agent.md` first
- Scaffold: `dotnet new func -o worker/`
- Run full pipeline: specify → clarify → checklist → plan → tasks → implement → review

**Feature 5: portal-ui**
- Create `react-engineer.agent.md` first
- Scaffold: `npx create-react-app portal` or Vite
- Run full pipeline

### 10. Infrastructure — Phase 6 (~20 min)

```
@speckit.specify Create specs/infrastructure.md per system.md §5
and constitution §7.
```

Then: clarify → checklist → implement (Bicep generation).

### 11. Brownfield Evolution — Phase 7

Follow the steps in the learning plan — assess, update system spec,
create new feature specs for list/read/update operations.

---

## Quick Reference: What Exists vs What's Missing

### Specs

| Spec | Exists | Clarified | Checklist | Plan | Tasks |
|------|--------|-----------|-----------|------|-------|
| file-operations | ✅ | ✅ | ✅ | ✅ | ✅ |
| jobs-service | ✅ | ✅ | ❌ run it | ✅ | ✅ |
| job-status | ✅ | ❌ run it | ❌ | ❌ | ❌ |
| file-workers | ❌ | — | — | — | — |
| portal-ui | ❌ | — | — | — | — |
| infrastructure | ❌ | — | — | — | — |

### Project Scaffolds

| Project | Path | Exists |
|---------|------|--------|
| API | `backend/api/` | ❌ |
| Jobs Service | `shared/JobsService/` | ❌ |
| Workers | `worker/` | ❌ |
| Portal | `portal/` | ❌ |
| Tests | `tests/` | ❌ |
| Infra | `infra/` | ❌ |

### Custom Agents

| Agent | File | Exists |
|-------|------|--------|
| Principal Engineer | `.github/agents/principal-engineer.agent.md` | ❌ |
| API Engineer | `.github/agents/api-engineer.agent.md` | ❌ |
| Quality Engineer | `.github/agents/quality-engineer.agent.md` | ❌ |
| Worker Engineer | `.github/agents/worker-engineer.agent.md` | ❌ (Phase 5, feature 4) |
| React Engineer | `.github/agents/react-engineer.agent.md` | ❌ (Phase 5, feature 5) |

---

## Estimated Total Catch-Up Time

| Block | Time |
|-------|------|
| Git cleanup + merge | ~5 min |
| Create 3 custom agents | ~15 min |
| Run missing checklists | ~10 min |
| Complete job-status pipeline | ~20 min |
| Implement features 1–3 | ~75 min |
| Implement features 4–5 | ~90 min |
| Infrastructure | ~20 min |
| **Total** | **~4 hours** |

> **Priority order**: Steps 1–4 are blockers. Steps 5–8 can be done
> in sequence as the learning plan prescribes. Steps 9–11 are the
> remaining phases.

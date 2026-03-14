# Final Project Retrospective — Portal Job Processing System

**Facilitator:** Ripley (Lead — Architecture Review & Consensus)
**Date:** 2026-03-14
**Scope:** Entire project lifecycle (Feb 28 – Mar 13, 2026)
**Previous retros:** 2026-03-04 (File Ops spec checklist), 2026-03-10 (Features 1-7), 2026-03-12 (Skills + composition)

---

## 1. Project Summary

### What We Built

A distributed portal job processing system with event-driven architecture:

- **File Operations API** — FastEndpoints REPR pattern, 4 endpoints (Move, Create, Upload, Delete), full input validation, correlation IDs, ProblemDetails error responses
- **Jobs Service** — Shared C# library with Redis primary store, SQL fallback, state machine enforcement, TTL management
- **File Workers** — Azure Functions triggered by Event Grid, 64 unit tests
- **Portal UI** — React 19 + Fluent UI v9, job submission, status polling with backoff, job history page with time filters and clear-all
- **Aspire Orchestration** — Single-command startup for all services with OpenTelemetry dashboard, Redis TLS, SQL auto-init, port pinning
- **Event Grid Integration** — Real webhooks via dev tunnels, 3-tier publisher pattern (Real → Webhook → Local)
- **Integration Testing** — Testcontainers-based harness, pipeline E2E, CI jobs

### Key Metrics

| Metric | Value |
|--------|-------|
| Timeline | 14 days (Feb 28 – Mar 13) |
| Commits | 119 |
| Pull Requests | 12 merged |
| Tests | 385+ across 4 types (unit, contract, integration, E2E) |
| Test Projects | 10 .NET + Vitest + Playwright |
| Spec Files | 54 markdown documents |
| Skills Documented | 15 SKILL.md files |
| Agents | 11 (grew from 5 initial) |
| Bugs Found | 30 |
| Bugs Fixed | 26 (87%) |
| Constitution Amendments | 4 (§8.4 YOLO prohibition, §9, §10.5, spec-first gate) |

### The Squad

| Agent | Role | Verdict |
|-------|------|---------|
| Ripley | Lead | Active — retros, decisions, architecture |
| Ash | Spec Writer | Underutilized after early phases |
| Dallas | API Reviewer | Underutilized — covered by Lambert/Parker |
| Lambert | C# Expert | Core contributor — Jobs Service, DI, publishers |
| Parker | Quality Gate | High impact — caught issues in every review |
| Kane | Platform Engineer | Overloaded — 6+ responsibilities |
| Hicks | DevOps Engineer | Late addition (Mar 12), valuable for CI |
| Hudson | React Frontend | Solid — Portal UI, Playwright tests |
| Bishop | Worker Engineer | Blocked 5 days, then productive on Feature 4 |
| Scribe | Session Logger | Silent by design |
| Ralph | Work Monitor | Monitoring role |

---

## 2. What Went Well (Keep)

### Spec-First Pipeline Delivered Measurable Quality

The data from Feature 5 (YOLO) vs. Features 1-4 (spec-first) is the strongest evidence:

| Approach | Avg Time | Avg Findings | Rework |
|----------|----------|-------------|--------|
| Spec-first (6 features) | 2.5h | <5 | Minimal |
| YOLO (Feature 5 — Portal) | 6h | 19 criticals + mediums | 2.4x effort |

The full pipeline — `specify → clarify → checklist → plan → tasks → implement → review` — produced consistently higher quality. When we followed it, Parker found fewer than 5 issues on first review. When we skipped it, Parker found 11 criticals.

### Constitution as Governance Document

RFC 2119 language (MUST/SHOULD/MAY) made compliance binary. Key wins:
- §7 (Cost Discipline) prevented accidental Premium SKU selections
- §6.6 (Frontend Standards) caught hardcoded CSS colors
- §8.4 (YOLO Prohibition) — added after Feature 5 — prevented future bypasses
- §8.1 (Spec-first mandate) is the rule that makes everything else work

The constitution was amended 4 times. Each amendment took <5 minutes. The violations they prevented would have cost hours.

### Aspire Orchestration

Single `dotnet run --project aspire/AppHost` starts the entire distributed system with observability. This was the most impressive demo capability and the foundation that made integration testing possible. Service discovery via `WithReference()` eliminated hardcoded connection strings.

### Parker as Quality Gate

Parker caught significant issues in every review round. Multiple rounds of rejections were frustrating but produced genuinely better code. The pattern of "Parker rejects → fix → re-review" was the project's most effective quality mechanism.

### Skills System Captured Institutional Knowledge

15 SKILL.md files documented hard-won knowledge from debugging sessions. These skills were referenced by agents during implementation, preventing re-discovery of solutions to known problems. The "earned confidence" distinction (battle-tested vs. theoretical) was valuable.

### Team Composition Evolved

Starting with 5 agents and growing to 11 was the right approach. Adding Kane for infrastructure, Hudson for React, Bishop for Workers, and Hicks for DevOps addressed specific skill gaps as they emerged. The cast-on-demand pattern worked better than a large upfront team.

### Bug Bash Discipline

Systematic bug identification (30 found) and fix rate (87%) was strong. Using structured `bugs.md` with severity levels, file locations, and constitution references made triage efficient.

---

## 3. What Could Be Improved

### The .squad Files Tracking Saga

This was the project's most persistent operational pain. The cycle repeated multiple times:
1. Hicks untracks .squad files from git
2. Scribe re-commits them in the next session
3. Branch guard compliance fails
4. Someone fixes it again

**Root cause:** No `.gitignore` rule was enforced consistently, and session logger behavior wasn't constrained. This cost multiple commits and debugging cycles across PRs.

**What should have happened:** `.squad/` should have been in `.gitignore` from day one, with a single decision enforced by CI.

### Ash Writing Specs Without Reading Code (March 12 Incident)

Ash wrote the integration testing spec without reading the existing codebase. The spec had to be completely rewritten (`e724879 rewrite integration testing spec with accurate codebase inventory`). This is a fundamental failure of the spec-writing process — specs that don't account for existing code are fiction.

**Cost:** The full rewrite + analysis round added ~2-3 hours of rework.

### Agent Idle Time and Blocking

- **Bishop** waited 5 days for infrastructure (Azurite) before starting Feature 4
- **Ash** and **Dallas** were idle for most of the project after early phases
- **Kane** was overloaded with 6+ responsibilities while others sat idle

This is a coordination failure. The team had capacity (Ash, Dallas) but routed all work to already-busy agents (Kane, Lambert).

### Multiple Parker Rejection Rounds

While Parker's quality gate was valuable, the pattern of 3-4 rejection rounds per PR suggests we were submitting work too early. Code should have been self-reviewed against Parker's known criteria before submission.

### Dev Tunnel Reliability

~4 hours lost debugging persistent dev tunnels that silently fail ~50% of the time. The fix (ephemeral tunnels) was simple, but discovering it required exhaustive trial-and-error because no one on the team had prior experience.

### Integration Testing Identified But Not Addressed for 5 Days

The March 8 retro identified "zero E2E tests" as the #1 technical debt. It wasn't addressed until March 12-13. Retro action items without assigned owners and deadlines are wishes, not commitments.

### Mock Services Created False Confidence

333 tests passing with `MockJobsService` returning null gave false confidence. The system "worked" in tests but failed at runtime. This was discovered during bug bash, not during development.

---

## 4. Squad Usage Review

### What We Used Effectively

| Feature | How We Used It | Impact |
|---------|---------------|--------|
| **Agent charters** (`.squad/agents/*/charter.md`) | Every agent had clear role, scope, and responsibilities | High — prevented overlap, enabled delegation |
| **Team composition** (`.squad/team.md`) | Tracked active/idle status, capabilities matrix | Medium — informed retro recommendations |
| **Decision records** (`.squad/decisions.md`) | Documented architectural choices with rationale | High — DI patterns, SQL strategy, smoke test gates |
| **Skills system** (`.squad/skills/*/SKILL.md`) | 15 skills documented from debugging sessions | High — prevented knowledge loss between sessions |
| **Agent history** (`.squad/agents/*/history.md`) | Persistent learning per agent across sessions | Medium — enabled continuity |
| **Ceremonies** (`.squad/ceremonies.md`) | Design review + retro triggers defined | Medium — structured retrospectives |
| **SDK config** (`squad.config.ts`) | Model selection, routing rules, fallback chains | Low-Medium — mostly defaults |

### What We Did NOT Use That Would Have Helped

#### 1. `squad triage` and `squad triage --interval N` (Watch Mode)

**What it does:** Monitors for work items and routes them to appropriate agents automatically.

**How it would have helped:** Bishop was blocked for 5 days with no one noticing. Watch mode with periodic triage would have flagged blocked agents and unassigned work automatically. Instead, blocked status was only discovered during manual retros.

**Proposal:** Run `squad triage --interval 60` as a background process during active development. Configure it to alert when any agent has been blocked for >24 hours.

#### 2. `squad status`

**What it does:** Shows current team state — who's working on what, who's blocked, what's pending.

**How it would have helped:** Would have caught the Ash/Dallas idle problem and Bishop's 5-day block much earlier. We relied on manual retros to discover team state instead of querying it programmatically.

**Proposal:** Run `squad status` at the start of every session. Make it the first command before assigning any work.

#### 3. `squad nap` (Context Hygiene)

**What it does:** Puts agents to sleep, reducing context overhead.

**How it would have helped:** Ash and Dallas were idle for most of the project, consuming coordination overhead without contributing. `squad nap ash dallas` would have removed them from routing and reduced noise.

**Proposal:** When an agent has been idle for >3 days, run `squad nap <agent>`. Wake them with explicit activation when their skills are needed again.

#### 4. `squad doctor`

**What it does:** Diagnoses configuration issues and team health.

**How it would have helped:** Could have caught the .squad git tracking issue, configuration drift, and routing problems before they caused operational pain.

**Proposal:** Run `squad doctor` weekly and after every team composition change.

#### 5. Squad Interactive Shell (`squad` command)

**What it does:** Provides `@AgentName` routing, `/status`, `/history`, `/agents`, `/sessions`, `/resume` in an interactive session.

**How it would have helped:** Instead of manually invoking agents through separate Copilot sessions, `@lambert implement the SQL persistence layer` would have routed directly. `/history` would have surfaced context from previous sessions without manual file reading.

**Proposal:** Use the interactive shell as the primary interface for multi-agent work sessions. Use `@AgentName` routing instead of manually composing agent-specific prompts.

#### 6. Governance Hooks (File-Write Guards, PII Scrubbing)

**What it does:** Prevents agents from modifying files outside their scope.

**How it would have helped:** Would have prevented Scribe from re-committing .squad files after Hicks untracked them. File-write guards on `.gitignore` and `.squad/` would have enforced the branch guard compliance decision automatically.

**Proposal:** Configure file-write guards for `.squad/` (only Scribe + manual), `.gitignore` (only Hicks/DevOps), and `specs/constitution.md` (only Ripley/Lead approval).

#### 7. Session Persistence and `/resume`

**What it does:** Saves session state for crash recovery and continuation.

**How it would have helped:** Context loss between sessions was a recurring issue. Agents started work without reading previous session context. `/resume` would have automatically restored the working state.

**Proposal:** Use `/resume` at the start of every continued work session. Never start a session cold when prior context exists.

#### 8. `squad_decide` and `squad_memory` (SDK Custom Tools)

**What it does:** Programmatic decision recording and persistent memory across sessions.

**How it would have helped:** Decisions were recorded in `.squad/decisions.md` manually. `squad_decide` would have automated this with proper attribution and timestamps. `squad_memory` would have prevented the "Ash writes spec without reading code" incident by persisting codebase state knowledge.

**Proposal:** Use `squad_decide` for all architectural decisions. Use `squad_memory` to persist codebase inventory that agents MUST read before writing specs.

---

## 5. Spec-Kit Usage Review

### Pipeline Steps We Followed Consistently

| Step | Command | Consistency | Notes |
|------|---------|------------|-------|
| **Specify** | `/speckit.specify` | ✅ High | Used for all major features |
| **Plan** | `/speckit.plan` | ✅ High | Generated design artifacts for all features |
| **Tasks** | `/speckit.tasks` | ✅ High | Task breakdown used for implementation tracking |
| **Implement** | `/speckit.implement` | ✅ High | Task execution against generated plans |

### Pipeline Steps We Skipped or Underused

#### 1. `/speckit.clarify` — Skipped Too Often

**What it does:** Asks up to 5 targeted clarification questions before planning, then encodes answers back into the spec.

**Evidence of skipping:** The YOLO incident (Feature 5) had no clarification step. The integration testing spec was written without understanding the existing codebase — a clarification round would have asked "What test infrastructure already exists?" and caught the gap.

**Cost of skipping:** Feature 5 cost 2.4x more than spec-first features. The integration testing spec required a full rewrite.

**Proposal:** Make `/speckit.clarify` mandatory — no exceptions. Run it between specify and plan for every feature. The 5-question format is designed to be fast; skipping it to "save time" costs more time than it saves.

#### 2. `/speckit.checklist` — Used Early, Then Dropped

**What it does:** Generates a custom quality checklist — "unit tests for English."

**Evidence:** We have `specs/api/checklists/` with 4 checklist files from early phases and `docs/retrospectives/2026-03-04-file-operations-spec-checklist.md`. But later features (Portal UI, Job History, Integration Testing) don't have corresponding checklists.

**Cost of dropping:** Parker's multi-round rejections suggest the code didn't have a pre-submission quality checklist. If developers had run `/speckit.checklist` before submitting for review, many of Parker's findings would have been caught earlier.

**Proposal:** Run `/speckit.checklist` after task generation and before implementation starts. Give the checklist to the implementing agent as acceptance criteria. Run it again before submitting for Parker review.

#### 3. `/speckit.analyze` — Used Inconsistently

**What it does:** Cross-artifact consistency check (spec ↔ plan ↔ tasks ↔ code).

**Evidence:** We have `specs/integration-testing/analysis.md` and commits like `87add5d fix: correct spec analysis findings from speckit.analyze`. But this was run late in the project (after the integration testing spec rewrite), not as a continuous check.

**Cost of inconsistency:** Spec drift happened silently. The implementation diverged from specs in small ways that accumulated. Running analyze only at the end meant a batch of findings to fix instead of catching drift incrementally.

**Proposal:** Run `/speckit.analyze` after every feature implementation, before PR review. Make it a required step in the PR template. If analyze finds drift, fix it before requesting Parker review.

#### 4. `specify check` — Never Used

**What it does:** Checks for installed tools and proper configuration.

**How it would have helped:** Would have validated the Spec-Kit setup was correct and complete. Could have caught configuration issues early.

**Proposal:** Run `specify check` during project setup and after any tooling changes.

#### 5. `SPECIFY_FEATURE` Environment Variable — Never Used

**What it does:** Override feature detection for non-Git branches.

**How it would have helped:** Could have enabled Spec-Kit pipeline steps in contexts where branch detection wasn't working correctly.

**Proposal:** Document this in the team's development setup guide for edge cases.

---

## 6. Squad + Spec-Kit Integration

### Current State: Disconnected Tools

Squad and Spec-Kit were used side-by-side but not integrated. The workflow was:
1. Run Spec-Kit pipeline manually (specify → clarify → plan → tasks)
2. Assign Squad agents to implement tasks
3. Run Parker review manually
4. Fix issues, repeat

This left gaps: no automatic consistency checks, no automated routing of spec work to Ash, no trigger for analyze after implementation.

### Proposals for Better Integration

#### Proposal 1: Spec-Kit Pipeline as Squad Ceremony

**What:** Define a Squad ceremony (`speckit-pipeline`) that triggers automatically when a new feature branch is created.

**Workflow:**
```
Feature branch created
  → Squad triggers speckit-pipeline ceremony
  → Ash runs /speckit.specify + /speckit.clarify
  → Ripley reviews spec
  → Ash runs /speckit.plan + /speckit.tasks
  → /speckit.checklist generates quality criteria
  → Squad routes tasks to implementing agents
  → After implementation: /speckit.analyze runs automatically
  → Parker reviews with checklist as criteria
```

**Why:** Eliminates manual orchestration. The ceremony ensures no step is skipped.

#### Proposal 2: Ralph Watches for Spec Drift

**What:** Configure Ralph (Work Monitor) to run `/speckit.analyze` on a schedule or after every significant commit.

**Workflow:**
```
Ralph monitors git commits
  → Detects implementation changes without spec updates
  → Runs /speckit.analyze
  → If drift detected: creates work item + alerts Ripley
  → Ash updates spec to match implementation (or implementation is corrected)
```

**Why:** Spec drift was discovered late in our project. Continuous monitoring would catch it within hours, not days.

#### Proposal 3: Parker Review Includes speckit.checklist + speckit.analyze

**What:** Parker's quality gate review must include:
1. Run `/speckit.checklist` and verify all items pass
2. Run `/speckit.analyze` and verify zero drift findings
3. Traditional code review

**Why:** Parker found issues that checklists would have caught earlier. Adding these tools to Parker's process shifts defect detection left.

#### Proposal 4: Squad Parallel Execution with Spec-Kit Structured Pipeline

**What:** Use Squad's parallel agent execution for independent spec-kit tasks.

**Example:**
```
Ripley approves spec
  → Parallel:
     - Lambert implements backend tasks
     - Hudson implements frontend tasks
     - Kane implements infrastructure tasks
  → All complete
  → /speckit.analyze runs against all changes
  → Parker reviews holistically
```

**Why:** We already did this informally (Hudson built JobHistoryPage while Lambert wired publishers). Formalizing it with Squad routing and Spec-Kit checkpoints would make it repeatable.

#### Proposal 5: Skills Auto-Generated from Spec-Kit Artifacts

**What:** After a feature is complete and reviewed, automatically generate a SKILL.md from the spec + implementation learnings.

**Workflow:**
```
Feature complete + Parker approved
  → Compare spec predictions vs. implementation reality
  → Extract "what was harder than expected" and "what patterns emerged"
  → Generate SKILL.md with earned-confidence rating
  → Add to .squad/skills/
```

**Why:** We documented 15 skills manually. Automating this would capture knowledge that otherwise gets lost.

#### Proposal 6: speckit.clarify Before Agent Assignment

**What:** Before Squad routes work to an implementing agent, require that `/speckit.clarify` has been run and all questions resolved.

**Why:** The integration testing spec was assigned to Ash without clarification. Ash wrote a spec without reading the codebase. A clarification round would have asked "what test infrastructure exists?" and prevented the rewrite.

---

## 7. Action Items for Next Project

### Setup & Tooling

1. **Add `.squad/` to `.gitignore` on day one.** Never track Squad runtime files in git. This single action would have prevented the tracking/untracking saga that spanned multiple PRs.

2. **Run `specify check` and `squad doctor` before writing any code.** Validate tooling is correctly configured. Catch problems before they compound.

3. **Install Squad CLI globally (`npm install -g @bradygaster/squad-cli`).** Use the interactive shell as the primary interface for multi-agent work. Stop manually composing agent prompts.

4. **Configure file-write guards in Squad.** Protect `.gitignore`, `specs/constitution.md`, and critical infrastructure files from unauthorized agent modification.

### Process

5. **Make `/speckit.clarify` mandatory for every feature.** No exceptions. The 5-question format takes 10 minutes. Skipping it costs hours in rework. Add it to the PR template as a required checklist item.

6. **Run `/speckit.checklist` before implementation AND before review.** Generate the checklist after task creation. Give it to the implementing agent. Verify it before submitting for Parker review.

7. **Run `/speckit.analyze` after every feature implementation.** Make it a required PR check. Zero-drift before merge. No exceptions.

8. **Run `squad status` at the start of every work session.** Know who's blocked, who's idle, and what's pending before assigning new work.

9. **Use `squad nap` for idle agents.** If an agent hasn't been active for 3+ days, nap them. Reduces coordination overhead and makes team state clearer.

10. **Assign owners AND deadlines to retro action items.** "We should add integration tests" is a wish. "Parker + Kane deliver integration test harness by March 10" is an action item. Every retro output must have a name and a date.

### Architecture & Quality

11. **Write an ADR before implementing any new architectural pattern.** The 3-tier publisher pattern was good architecture but caused confusion because it appeared without documentation. Pattern first, code second.

12. **Require functional mocks, not null-returning stubs.** MockJobsService returning null passed tests but broke the system. Any mock must store and return realistic data. Add this to the constitution.

13. **Define "done" as: contract tests pass + integration smoke test passes + demo script validated + speckit.analyze clean.** Update the constitution with this definition.

14. **Identify specialist skill gaps BEFORE the phase that needs them.** Bishop waited 5 days. Kane was onboarded reactively. Look ahead at the next 2-3 phases and add specialists proactively.

### Team Composition

15. **Start with fewer agents, add on demand.** 5-6 focused agents outperform 11 agents where 4 are idle. The Ash/Dallas idle problem was a coordination tax that added no value.

16. **Split infrastructure responsibilities early.** Kane's 6+ responsibilities should have been split into Platform (local dev) and Cloud/DevOps (Azure, CI) from the start. One agent per concern.

17. **Use `squad triage --interval 60` for persistent monitoring.** Let Ralph + triage catch blocked agents and unassigned work automatically instead of waiting for manual retros.

### Workflow Integration

18. **Define the Spec-Kit pipeline as a Squad ceremony.** Automate the flow from feature branch → specify → clarify → plan → tasks → implement → analyze → review. Every step triggered, none skipped.

19. **Use Ralph to watch for spec drift.** Configure continuous `/speckit.analyze` monitoring. Alert on drift within hours, not days.

20. **Use Squad's parallel execution for independent feature work.** When backend, frontend, and infrastructure tasks are independent, route them to agents simultaneously. Converge with analyze before review.

---

## Appendix: Project Timeline

```
Feb 28  Constitution ratified
Mar 01  Phase 0-3, initial spec pipeline
Mar 02  File Operations API: specify → plan → tasks → implement
Mar 03  Custom agents (Phase 2), Squad team formation
Mar 04  Jobs Service: 9 phases, shared C# library
Mar 05  File Operations API: 8 phases, FastEndpoints
Mar 06  Squad team expanded, skills documented
Mar 07  .NET Aspire dashboard integration
Mar 08  Parker + Dallas reviews, bug bash, YOLO incident (Feature 5)
Mar 09  File Workers: specify → plan → tasks → implement
Mar 10  Bug bash: 22 of 24 bugs fixed, first retro
Mar 11  Security hardening, Event Grid integration, dev tunnels, demo
Mar 12  Second retro, Hicks onboarding, 6 new skills, integration spec
Mar 13  Integration testing: full pipeline, Testcontainers, CI, branch guard fix
```

---

*Retrospective facilitated by Ripley (Lead). Decisions logged to `.squad/decisions/inbox/ripley-final-retro.md`.*

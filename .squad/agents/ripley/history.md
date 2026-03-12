# Project Context

- **Owner:** Richard Guthrie
- **Project:** Portal job processing system — C#/.NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL
- **Stack:** C# 14, .NET 10, FastEndpoints, Azure Event Grid, Redis, Azure SQL, GitHub Spec Kit
- **Created:** 2026-03-07

## Learnings

<!-- Append new learnings below. Each entry is something lasting about the project. -->

### 2026-03-12: March 12 Retrospective — Key Learnings

**What happened**: Facilitated comprehensive retro covering skills, gaps, team composition, process, and priorities. Wrote output to `docs/retro-2026-03-12.md`. Proposed 6 decisions in `.squad/decisions/inbox/ripley-retro-march12.md`.

**Top findings**:
1. Kane is overloaded (6+ responsibilities). Proposed splitting into Platform (Kane) and Cloud/DevOps (new role).
2. Integration/E2E testing gap persists from March 8 retro — still zero E2E tests. This is now the team's #1 technical debt.
3. Ash and Dallas have been idle. Recommended activating Ash for remaining phase specs, retiring Dallas.
4. Bishop blocked for 5 days waiting on infrastructure. Weekly blocked-agent checks now required.
5. The 3-tier publisher pattern (Real → Webhook → Local) needs a formal ADR. Good architecture, poor communication.

**Leadership lessons**:
- Retro decisions without enforcement are wishes, not decisions. The March 8 "integration tests required" decision was never enforced in CI. This time: assign owners, set deadlines, make CI block on it.
- Idle agents are a coordination tax. Better to have 6 active agents than 10 agents where 4 are idle.
- "Silently failing infrastructure" is a class of problem that needs a pattern: always verify health after creation.

**Process change**: ADR required before any new architectural pattern. Prevents the confusion caused by WebhookEventGridPublisher appearing without context.

### 2026-03-11: Retrospective Decisions Locked

**What happened**: Post-demo retro identified 5 actionable improvements; team approved all.

**Decisions locked**:
1. Kane now owns infrastructure (Aspire config, DB migrations, CI tests, observability)
2. Integration validation added to Definition of Done (smoke tests gate all demos)
3. SQL scripts locked in; revisit if schema changes exceed 2/week
4. Smoke test script (`scripts/smoke-test.sh`) is hard gate — no exceptions
5. Demo script synchronization enforced by Parker before merge

**Leadership lesson**: Clear role assignment for infrastructure work prevents repeated debugging on the same class of issues. First infrastructure failure = specialist assignment.

**Process insight**: Contracts pass, demos fail = integration testing gap. Spec-driven development is orthogonal to systems validation.

### 2026-03-08: Demo Prep Retrospective

**Context**: Ran full demo walkthrough per `docs/demo-script.md`. Encountered 7 issues totaling 95 minutes of debugging.

**Root causes identified**:
1. **No integration smoke test gate** — 5 of 7 issues would have been caught by end-to-end tests with real dependencies
2. **Aspire configuration knowledge gap** — TLS defaults and port pinning APIs not understood
3. **Incomplete implementations merged** — MockJobsService and NotImplementedException stubs passed contract tests but failed integration
4. **No database migration strategy** — SQL container started but schema didn't exist
5. **Documentation drift** — Demo script had stale port numbers and test counts

**Critical insight**: Spec-driven development validates that code matches specifications, but **integration validation is orthogonal**. You can have perfect contract tests and still fail at system boundaries.

**Decisions proposed**:
- Require integration smoke tests before "demo-ready" status
- Add Dallas (Infrastructure specialist) for Aspire/Azure expertise
- Strengthen Constitution §2.1 to require integration validation
- Automate demo script validation against running system
- Document 5 new skills: Aspire Redis TLS, port pinning, internal constructor DI, SQL init scripts, Redis SCAN

**Team composition lesson**: When the same class of issue (infrastructure config) appears twice in one session, it signals need for a specialist, not just more generalist effort.

**"Done" redefined**: Feature complete now means: (1) contract tests pass, (2) integration smoke test passes, (3) demo script validated, (4) team can execute demo without debugging.

**Analogy to Feature 5 YOLO lesson**: Just as code-first development caused 2.4x time waste, integration-less development caused 380% demo time overrun. Both are shortcuts that backfire.

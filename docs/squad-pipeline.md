# Squad Integration: Multi-Agent Spec Pipeline

**Purpose**: Execute the Spec Kit pipeline with multiple agents
reviewing, discussing, and reaching consensus at each step before
advancing. This turns the single-agent pipeline into a team
deliberation workflow using [Squad](https://github.com/bradygaster/squad).


Youtube video on Squad - https://www.youtube.com/watch?v=nHZC-tl_ado&t=147s

> **⚠️ Alpha Software** — Squad is experimental (v0.8.x). APIs and
> commands may change between releases.

---

## How This Fits the Learning Plan

Use this document as the **Phase 5a optional upgrade path** from
[docs/learning-plan.md](docs/learning-plan.md). The default learning
plan still uses `@speckit.implement` for Step 7. Switch to Squad when
you want persistent decisions, parallel specialist review, and a team
orchestration layer on top of the standard Spec Kit pipeline.

In practice, the workflow is:

1. Finish Phase 0 setup and initialize Squad.
2. Run the normal Spec Kit flow through `specify → clarify → checklist → plan → tasks`.
3. Use this document to hand implementation and review coordination to Squad.
4. Run `@speckit.analyze` before merging back to `main`.

---

## Setup

### 1. Install Squad

```bash
cd ~/projects/pubsub-learn
npm install --save-dev @bradygaster/squad-cli
npx squad init
```

If you prefer a global install, `npm install -g @bradygaster/squad-cli`
also works.

This creates:
- `.github/agents/squad.agent.md` — the coordinator agent
- `.squad/` — team state directory with templates and skills

### 2. Authenticate GitHub

```bash
gh auth login
```

Required for GitHub Issues and PRs integration.

### 3. Open Copilot and Form Your Team

Start the Copilot CLI or open VS Code:

```bash
copilot
```

Select **Squad** from the `/agent` list (CLI) or `/agents` (VS Code).
Describe the project and the team you need:

```
This is an existing C#/.NET 10 project — a portal job processing
system using ASP.NET FastEndpoints, Azure Event Grid, Redis, and
Azure SQL. We use GitHub Spec Kit for spec-driven development.

I need a team with these roles:
- Lead (architecture review, consensus decisions)
- Spec Writer (produces specs, plans, tasks using Spec Kit pipeline)
- API Reviewer (validates endpoint contracts, REST patterns)
- C# Expert (validates .NET patterns, async, DI)
- Quality Gate (brutal final review — Gilfoyle-style)
- Scribe (silent — logs decisions)
```

Squad proposes a team with names from a themed universe. Accept or
customize:

```
Yes. Also add these directives:
- All specs must conform to specs/constitution.md
- Use RFC 2119 language (MUST, SHOULD, MAY) in all specs
- All I/O must use async/await — no synchronous blocking
- The Jobs Service is the sole interface for Redis — no direct access
- Every spec must have acceptance scenarios testable by automated tests
```

These directives persist in `.squad/decisions.md` and every agent
reads them before working.

### 4. Let the Team Explore the Codebase

Before giving tasks, let agents discover your project:

```
Team, review the codebase and tell me what you find.
Pay attention to specs/, .specify/, and .github/agents/.
```

Agents explore in parallel — each from their own perspective.
Their findings land in each agent's `history.md`. From now on,
agents know your specs, constitution, and patterns.

### 5. Commit Your Squad

```bash
git add .squad/ .github/agents/squad.agent.md .gitattributes
git commit -m "Add Squad team for multi-agent pipeline"
```

---

## The Agents

This pipeline uses agents from the
[Awesome Copilot](https://github.com/github/awesome-copilot/tree/main/agents)
repository. The following agents are already installed in
`.github/agents/` and map to Squad roles:

### Agent Roster

| Squad Role | Agent File | Source | Pipeline Steps |
|------------|-----------|--------|----------------|
| **Lead** | `principal-software-engineer.agent.md` | [awesome-copilot](https://github.com/github/awesome-copilot/blob/main/agents/principal-software-engineer.agent.md) | All — coordinates, reviews architecture, breaks ties |
| **Spec Writer** | `speckit.specify.agent.md` | Spec Kit (built-in) | Steps 1–5 — produces specs, plans, tasks |
| **API Reviewer** | `api-architect.agent.md` | [awesome-copilot](https://github.com/github/awesome-copilot/blob/main/agents/api-architect.agent.md) | Steps 1–5 — validates contracts, REST patterns |
| **C# Expert** | `CSharpExpert.agent.md` | Local repo agent | Step 6 — validates .NET patterns, async, DI, and logging |
| **Cloud Architect** | `azure-principal-architect.agent.md` | [awesome-copilot](https://github.com/github/awesome-copilot/blob/main/agents/azure-principal-architect.agent.md) | Steps 4–6 — validates Azure patterns, infrastructure alignment |
| **React Engineer** | `expert-react-frontend-engineer.agent.md` | [awesome-copilot](https://github.com/github/awesome-copilot/blob/main/agents/expert-react-frontend-engineer.agent.md) | Portal UI feature only |
| **Quality Gate** | `gilfoyle.agent.md` | [awesome-copilot](https://github.com/github/awesome-copilot/blob/main/agents/gilfoyle.agent.md) | Steps 5–6 — brutal final code review |
| **Scribe** | (Squad built-in) | Squad | All — silent decision logger |

Squad also routes to Spec Kit agents for pipeline-specific steps:

| Spec Kit Agent | Step |
|---------------|------|
| `speckit.specify` | Step 1 (produces initial spec) |
| `speckit.clarify` | Step 2 (identifies ambiguities) |
| `speckit.checklist` | Step 3 (validates against constitution) |
| `speckit.plan` | Step 4 (generates technical plan) |
| `speckit.tasks` | Step 5 (generates ordered task list) |
| `speckit.implement` | Step 6 (code generation) |
| `speckit.analyze` | After merge (cross-artifact analysis) |

### Routing Setup

After your team forms, set up routing rules that map to your
installed agents:

```
Route all spec writing to @speckit.specify
Route architecture reviews to @principal-software-engineer
Route all API contract reviews to @api-architect
Route all C# implementation reviews to @CSharpExpert
Route all Azure and infrastructure reviews to @azure-principal-architect
Route all React/frontend work to @expert-react-frontend-engineer
@gilfoyle reviews all tasks and implementation before merge
@principal-software-engineer breaks ties when reviewers disagree
```

These rules persist in `.squad/routing.md`.

---

## The Pipeline

```
Step 1: SPECIFY ─── @speckit.specify produces → @api-architect + @principal-software-engineer review
    │
Step 2: CLARIFY ─── @speckit.clarify identifies ambiguities → reviewers validate resolutions
    │
Step 3: CHECKLIST ── @speckit.checklist validates → @principal-software-engineer confirms findings
    │
Step 4: PLAN ────── @speckit.plan produces → architecture/API/cloud review → Consensus
    │
Step 5: TASKS ───── @speckit.tasks produces → @principal-software-engineer + @gilfoyle review
    │
Step 6: IMPLEMENT ── Squad coordinates implementation → @CSharpExpert + @gilfoyle review
```

---

## Step-by-Step Execution

> **How Squad routing works**: Say `"Team, ..."` for parallel
> fan-out across multiple agents. Say `"AgentName, ..."` for
> focused single-agent work. The coordinator auto-selects the
> right response mode based on your prompt.

### Step 1 — Specify (Produce the Spec)

**Tell the team** to produce and review the spec simultaneously:

```
Team, create the feature specification for the File Workers.

Output: specs/worker/file-workers.spec.md
Constitution: specs/constitution.md
System spec: specs/system.md (§6.3 defines Worker Functions)

@speckit.specify: produce the spec following the Spec Kit template.
Include responsibilities, MUST NOTs, endpoint contracts, acceptance
scenarios, and non-functional requirements.

@api-architect: after the spec is produced, review for contract
completeness — are all inputs, outputs, and error cases documented?

@principal-software-engineer: review for architectural alignment
with specs/system.md. Are component boundaries respected? Any
contradictions with existing specs?

Report APPROVE or REQUEST CHANGES with specific items.
```

Squad fans out — Spec Writer produces while the Scribe logs the
session. When the spec is ready, API Reviewer and Lead review.
Results come back labeled by agent.

**Consensus gate**: If a reviewer requests changes, the Lead
coordinates the rework. The reviewer who requested changes gets
the revised spec automatically. Repeat until all approve.

**Directive to capture after consensus**:

```
The file-workers spec has been reviewed and approved by Lead and
API Reviewer. Ready for clarify.
```

This lands in `decisions.md` for all future agents to reference.

---

### Step 2 — Clarify (Resolve Ambiguities)

```
Team, review specs/worker/file-workers.spec.md for ambiguity.

@speckit.clarify: identify up to 5 areas of ambiguity. For each,
present options with trade-offs.

@api-architect: are there remaining API contract ambiguities or
edge cases not covered?

@principal-software-engineer: are the ambiguity resolutions
consistent with the system architecture? Any new contradictions
introduced?
```

After ambiguities are identified, answer each question. Squad
applies the answers and the review panel validates the result.

**Consensus gate**: All reviewers approve the clarified spec.

---

### Step 3 — Checklist (Validate Against Constitution)

Run the Spec Kit checklist agent directly, then have
`@principal-software-engineer` review:

```
@speckit.checklist Validate specs/worker/file-workers.spec.md
against the constitution and checklist template.
```

Then bring `@principal-software-engineer` in:

```
@principal-software-engineer, review the checklist results for
file-workers. Are there any false passes — items marked passing
that should fail? Any missing checklist items the template didn’t
cover?
```

**Consensus gate**: All checklist items pass AND
`@principal-software-engineer` confirms no false passes. If items
fail, fix the spec and re-run.

---

### Step 4 — Plan (Technical Design)

```
Team, generate the implementation plan for File Workers.

Spec: specs/worker/file-workers.spec.md
Constitution: specs/constitution.md
System spec: specs/system.md

@speckit.plan: produce the plan with research, data model,
contracts, and ADRs.

@principal-software-engineer: review the plan for architectural
alignment. Does the constitution check pass all gates?

@api-architect: review the contracts. Do they match the spec
exactly?

@azure-principal-architect: review the Azure service choices and
infrastructure alignment. Are the patterns consistent with the
constitution’s cost discipline rules?

All reviewers: report APPROVE or REQUEST CHANGES.
```

**Consensus gate**: All three reviewers approve.

---

### Step 5 — Tasks (Ordered Implementation Tasks)

```
Team, generate the ordered task list for File Workers.

Plan: specs/worker/file-workers/plan.md
Spec: specs/worker/file-workers.spec.md

@speckit.tasks: produce the task list with dependencies, test
tasks, and traceability to spec acceptance scenarios.

@principal-software-engineer: does every acceptance scenario have
a test task? Are dependencies correct? Any boundary violations?

@gilfoyle: be ruthless. Are any tasks too vague to implement?
Missing edge cases? Is the ordering actually correct or will it
blow up? Are test tasks written first (TDD)?
```

**Consensus gate**: @principal-software-engineer approves AND
@gilfoyle doesn’t veto.

---

### Step 6 — Implement (Generate Code)

```
Team, implement the File Workers feature.

Spec: specs/worker/file-workers.spec.md
Plan: specs/worker/file-workers/plan.md
Tasks: specs/worker/file-workers/tasks.md

@speckit.implement: generate the implementation code following the
task list.

@CSharpExpert: review all generated code. Are async/await patterns
correct? Is DI used properly? Are nullable reference types respected?
Is structured logging via ILogger present?

@gilfoyle: final review. Be devastating. Is there anything that
would make Alan Turing cry? Race conditions? Memory leaks? Does the
code actually match the spec or did the agent hallucinate?
```

Squad fans out — the implementation is coordinated while the Scribe logs
decisions. When code is ready, @CSharpExpert and @gilfoyle review
in parallel.

**Consensus gate**: @CSharpExpert approves AND @gilfoyle doesn't
veto. Fix findings and re-run until clean.

After implementation passes review:

```
@speckit.analyze Perform cross-artifact analysis across all specs,
plans, and tasks.
```

Fix any contradictions before merging.

---

## Running the Full Pipeline for a Feature

### Example: File Workers (`specs/worker/file-workers.spec.md`)

This is the next unstarted feature. Here's the full Squad session:

```bash
# 0. Branch
git checkout main
git checkout -b 004-file-workers
export SPECIFY_FEATURE=file-workers
```

Open Copilot and select Squad:

```
# 1. Specify — Team produces and reviews the spec
Team, create the feature specification for File Workers.
Output: specs/worker/file-workers.spec.md
...
(Spec Writer produces. Lead + API Reviewer review. Consensus reached.)

# 2. Clarify — Team identifies and resolves ambiguities
Team, review specs/worker/file-workers.spec.md for ambiguity.
...
(Spec Writer identifies issues. Lead + API Reviewer validate fixes.)

# 3. Checklist — Spec Kit validates, @principal-software-engineer reviews
@speckit.checklist Validate specs/worker/file-workers.spec.md...
@principal-software-engineer, review the checklist results...
(All items pass. @principal-software-engineer confirms no false passes.)

# 4. Plan — Team produces and reviews the plan
Team, generate the implementation plan for File Workers.
...
(Spec Writer produces. @principal-software-engineer + @api-architect + @azure-principal-architect review.)

# 5. Tasks — Team produces, reviewers challenge the task order
Team, generate the ordered task list for File Workers.
...
(Spec Writer produces. @principal-software-engineer + @gilfoyle review.)

# 6. Implement — Team builds, @CSharpExpert and @gilfoyle review
Team, implement the File Workers feature.
...
(@speckit.implement produces code. @CSharpExpert + @gilfoyle review.)

# 7. Cross-artifact analysis
@speckit.analyze Perform cross-artifact analysis on all specs.

# 8. Commit and merge
git add .
git commit -m "Feature 4: file-workers — full pipeline with Squad consensus"
git checkout main && git merge 004-file-workers
```

### Checking Squad Status Between Steps

At any point during the pipeline:

```
Where are we?
```

Squad responds from memory — no agent spawn needed:

```
Last session: File Workers spec pipeline (step 4 — plan review)

Who worked:
- Spec Writer produced the technical plan
- Lead approved architecture alignment
- API Reviewer approved contracts
- @CSharpExpert requested changes to data model mapping

Key decisions:
- Azure Functions EventGrid trigger for all 4 job types
- Polly retry with exponential backoff for Redis state updates
- SQL persistence uses Dapper (read-only for Jobs Service)

Status: Waiting for @CSharpExpert's data model changes to be applied.
Next: Re-run @CSharpExpert review after changes.
```

### Viewing Decisions

```
Show me the decisions
```

Squad shows all captured decisions from `.squad/decisions.md`:

```
### 2026-03-06: EventGrid trigger per job type
**By:** Lead
**What:** Each operation (move, create, upload, delete) has a
dedicated Function trigger, not a single shared trigger.
**Why:** Matches the spec's 1:1 endpoint-to-jobType pattern.

### 2026-03-06: Polly retry owned by Worker, not Jobs Service
**By:** @CSharpExpert
**What:** The Jobs Service does NOT retry internally. Workers
configure Polly with exponential backoff per system.md §7.2.
**Why:** Clarification from jobs-service spec session 2026-03-04.
```

---

## Consensus Rules

| Situation | Action |
|-----------|--------|
| All reviewers APPROVE | Advance to next step |
| One reviewer requests changes | Apply changes, re-run ALL reviewers |
| Reviewers disagree | `@principal-software-engineer` breaks the tie |
| `@gilfoyle` says "pathetic" | Rework is mandatory |
| `@gilfoyle` says nothing about an issue | It passed (silence is approval) |
| Checklist has failures | Fix spec, re-run checklist + reviewer |
| Analyze finds contradictions | Fix before merging, re-run analyze |

---

## Tips for Effective Multi-Agent Review

1. **Say "Team" for parallel work** — `"Team, ..."` triggers
   parallel fan-out across all relevant agents. Named prompts
   (`"Lead, ..."`) target a single agent.

2. **Commit `.squad/` to git** — it's your team's brain. Anyone
   who clones the repo gets the team with all their accumulated
   knowledge and decisions.

3. **Use directives for sticky rules** — `"Always validate path
   inputs with the PathRules constants"` gets captured in
   `decisions.md` and every agent reads it before working.

4. **Check status anytime** — `"Where are we?"` gives you an
   instant summary from the coordinator without spawning agents.

5. **`@principal-software-engineer` breaks ties** — when reviewers
   disagree, the principal engineer’s architectural judgment is
   authoritative.

6. **`@gilfoyle` is your canary** — if he finds nothing wrong,
   the code is actually solid. Their harshness is calibrated.

7. **Knowledge compounds** — the first session is the slowest.
   After 2–3 spec pipelines, agents know your conventions and
   stop asking repeated questions.

8. **Run a design review for multi-agent tasks** — say `"Run a
   design review before we start the file-workers implementation"`
   to have the Lead facilitate a structured discussion.

---

## Squad Commands Reference

| Command | What It Does |
|---------|-------------|
| `squad` | Enter the interactive shell |
| `squad status` | Show which squad is active and current state |
| `squad doctor` | Check setup and diagnose issues |
| `squad export` | Export squad to a portable JSON snapshot |
| `squad import <file>` | Import squad from an export file |
| `squad nap` | Context hygiene — compress, prune, archive |
| `squad upgrade` | Update Squad-owned files to latest |

### Shell Commands

| Command | What It Does |
|---------|-------------|
| `/status` | Check your team and what's happening |
| `/agents` | List all team members |
| `/history` | See recent messages |
| `/sessions` | List saved sessions |
| `/resume <id>` | Restore a past session |
| `/help` | Show all commands |

---

## Agent Quick Reference

| Need | How to Ask Squad |
|------|-----------------|
| Generate a spec from scratch | `Team, create the feature specification for [FEATURE]` |
| Review architecture alignment | `@principal-software-engineer, review specs/[path]` |
| Review API contracts | `@api-architect, review specs/[path] for contract completeness` |
| Review Azure/infrastructure | `@azure-principal-architect, review the infrastructure alignment` |
| React/frontend work | `@expert-react-frontend-engineer, build the [component]` |
| Brutal code review | `@gilfoyle, review [artifact]. Be ruthless.` |
| Validate spec against constitution | `@speckit.checklist Validate specs/[path]` |
| Catch cross-spec contradictions | `@speckit.analyze Perform cross-artifact analysis` |
| Generate implementation code | `Team, implement the [FEATURE] feature` |
| Check current status | `Where are we?` |
| Set a permanent rule | `Always [rule description]` |
| Run a design review | `Run a design review before we start [task]` |
| View all decisions | `Show me the decisions` |

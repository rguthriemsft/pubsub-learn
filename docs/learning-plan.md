# Spec-Driven Development Learning Plan

## Portal Job Processing System (GitHub Spec Kit + Copilot)

---

## Table of Contents

| # | Phase | Description | Status |
|---|-------|-------------|--------|
| — | [Purpose](#1-purpose) | Project goals and scope | — |
| — | [Target Architecture](#2-target-architecture) | Event-driven model and principles | — |
| — | [Technology Stack](#3-technology-stack) | Layer-by-layer tech choices | — |
| — | [Repository Structure](#4-repository-structure) | Folder layout and conventions | — |
| — | [Learning Objectives](#5-learning-objectives) | What you will learn | — |
| — | [Development Philosophy](#6-development-philosophy) | Core rules and Spec Kit pipeline | — |
| 0 | [Environment Setup](#phase-0--environment-setup) | Install tools, verify Spec Kit scaffold | ✅ Done |
| 1 | [Constitution](#phase-1--constitution) | Governance root — RFC 2119 rules | ✅ Done |
| 2 | [System Specification](#phase-2--system-specification) | Architecture, actors, data flow | ✅ Done |
| 3 | [Event Specifications](#phase-3--event-specifications) | Integration contracts between layers | ✅ Done |
| 4 | [Feature Specifications](#phase-4--feature-specifications-full-per-feature-pipeline) | Full pipeline per branch: specify → clarify → checklist → plan → tasks | 🔄 In Progress |
| 5 | [Cross-Artifact Analysis](#phase-5--cross-artifact-analysis) | Validate consistency across all specs, plans, and tasks | ⬚ Not Started |
| 6 | [Custom Copilot Agents](#phase-6--custom-copilot-agents) | Project-specific domain agents | ⬚ Not Started |
| 7 | [Infrastructure](#phase-7--infrastructure-specification-and-build) | Azure resource specs + Bicep generation | ⬚ Not Started |
| 8 | [Implementation](#phase-8--implementation) | Code generation from specs | ⬚ Not Started |
| 9 | [System Evolution](#phase-9--system-evolution-exercise) | Change propagation exercise (SignalR) | ⬚ Not Started |

---

# 1. Purpose

This document defines the learning and implementation plan for building a **portal-based job processing system** using:

* **GitHub Spec Kit** — spec-driven development methodology and agent pipeline
* **GitHub Copilot** — AI-assisted multi-agent workflow
* **C# / .NET 10** — backend language and runtime
* **ASP.NET Web API + FastEndpoints** — API layer (operation and status endpoints)
* **Azure Functions** — serverless event-triggered compute (workers)
* **React SPA** — portal frontend
* **Azure Event Grid** — event routing between API and worker layers
* **Azure Cache for Redis** — transient job state
* **Azure SQL Database** — durable persistence
* **Bicep** — infrastructure as code

The objective is twofold:

1. **Learn spec-driven development** by working through the full Spec Kit pipeline (constitution → specify → clarify → checklist → plan → tasks → analyze → implement)
2. **Build a complete working application** — the Portal Job Processing System — so that by the end of this plan, you have both mastered the methodology and shipped a functional system

Every phase teaches a Spec Kit concept *and* produces a real artifact toward the final application.

---

# 2. Target Architecture

## Event-Driven Model

```
React SPA (Portal)
        │
        ▼
Operation APIs (HTTP)
  POST /api/files/move
  POST /api/files/create
  POST /api/files/upload
  POST /api/files/delete
        │
        ├── Validate request
        ├── Jobs Service → Create job in Redis
        └── Publish JobCreated event
        │
        ▼
Azure Event Grid Topic
        │
        ▼
Worker Functions (EventGrid / Durable)
        │
        ├── Execute file operation
        ├── Persist result to SQL
        └── Update job state in Redis
        │
        ▼
Status API  GET /api/jobs/{id}/status
        │
        ▼
Portal (polling)
```

---

## Architectural Principles

* Operation-specific endpoints (one API per file operation)
* Shared Jobs Service for transient state management
* Command/Processing separation
* Event-first design
* Loose coupling via Event Grid
* Idempotent processing
* Cheapest Azure SKUs possible
* Specs drive implementation

---

# 3. Technology Stack

| Layer       | Technology                            |
| ----------- | ------------------------------------- |
| Frontend    | React SPA                             |
| API         | ASP.NET Web API + FastEndpoints       |
| Messaging   | Azure Event Grid (Custom Topic)       |
| Worker      | Azure Functions (EventGrid / Durable) |
| Cache       | Azure Cache for Redis (Basic C0)      |
| Database    | Azure SQL Database (Serverless)       |
| Infra       | Bicep                                 |
| Language    | C# / .NET 10                          |
| Dev Tooling | VS Code + GitHub Copilot              |
| Methodology | GitHub Spec Kit                       |

---

# 4. Repository Structure

```
pubsub-learn/
│
├── .github/
│   ├── agents/               # Spec Kit agents + custom role agents
│   └── prompts/              # Spec Kit prompt stubs
│
├── .specify/
│   ├── memory/               # Agent-consumable constitution
│   ├── templates/            # Spec Kit templates
│   └── scripts/              # Spec Kit helper scripts
│
├── docs/
│   └── learning-plan.md      # This document
│
├── specs/
│   ├── constitution.md       # Engineering constitution (authoritative)
│   ├── system.md             # System specification
│   ├── infrastructure.md     # Infrastructure specification
│   ├── events/               # Event specifications
│   │   ├── job-created.md
│   │   ├── job-started.md
│   │   ├── job-completed.md
│   │   └── job-failed.md
│   ├── api/                  # API feature specifications
│   │   ├── file-operations.spec.md
│   │   ├── jobs-service.spec.md
│   │   └── job-status.spec.md
│   ├── worker/               # Worker feature specifications
│   │   └── file-workers.spec.md
│   └── portal/               # Portal feature specifications
│       └── portal-ui.spec.md
│
├── backend/
│   └── api/                  # ASP.NET Web API + FastEndpoints
│
├── worker/                   # Azure Functions — EventGrid triggers
│
├── portal/                   # React SPA
│
├── infra/                    # Bicep templates
│
└── tests/
    ├── contract/             # Contract validation tests
    ├── integration/          # Integration tests
    └── unit/                 # Unit tests
```

---

# 5. Learning Objectives

By completing this project you should be able to:

* Use the full Spec Kit pipeline to go from idea to working code
* Write constitutions, system specs, event specs, and feature specs
* Use `speckit.clarify` and `speckit.checklist` to validate spec quality
* Create and integrate custom Copilot agents with the Spec Kit pipeline
* Build event-driven Azure architectures with idempotent processing
* Generate infrastructure, application code, and tests from specifications
* Evolve a system through spec changes rather than manual code rewrites

---

# 6. Development Philosophy

### Core Rule

> Humans define intent.
> Specs define contracts.
> Agents implement code.
> Humans approve outcomes.

### Spec Kit Pipeline (the workflow you are learning)

```
constitution → specify → clarify → checklist → plan → tasks → analyze → implement
```

Each Spec Kit command feeds the next. The constitution governs all downstream
artifacts. Feature specs are validated for quality before planning begins.
Plans produce technical designs. Tasks break designs into executable steps.
Analysis catches inconsistencies. Implementation generates code.

---

# 7. Phased Learning Plan

---

## Phase 0 — Environment Setup

### Install

* VS Code
* GitHub Copilot + Chat
* Azure CLI
* Azure Functions Core Tools
* Node LTS
* .NET 10 SDK

### Verify Spec Kit Scaffold

Confirm the Spec Kit project structure exists and agents are discoverable:

* `.github/agents/` — contains `speckit.*.agent.md` files (9 agents)
* `.github/prompts/` — contains `speckit.*.prompt.md` stubs (9 prompts)
* `.specify/templates/` — contains constitution, spec, plan, checklist, tasks templates
* `.specify/memory/` — will hold the agent-consumable constitution
* `.specify/scripts/` — helper scripts for branch/feature management

### Outcome

- [x] Developer environment ready for spec-driven workflow
- [x] Spec Kit agents installed and callable from Copilot Chat

### What You Should Learn

Spec Kit requires a specific project scaffold (`.specify/`, `.github/agents/`,
`.github/prompts/`) — AI-assisted workflows need structured tooling, not just
an LLM. The agents, templates, and scripts form a pipeline where each step
feeds the next.

**Resource**: [GitHub Spec Kit](https://github.com/github/spec-kit) — project
setup and agent reference

---

## Phase 1 — Constitution

The constitution is the governance root of the entire project. It establishes
non-negotiable rules *before* any feature work begins. Every spec, plan, task,
and line of code traces back to principles declared here.

### Run

Use the `speckit.constitution` prompt to create or update the constitution
interactively. The agent reads the template at
`.specify/templates/constitution-template.md`, asks about your project's
principles, and produces two artifacts:

| Artifact | Location | Purpose |
| -------- | -------- | ------- |
| Full constitution | `specs/constitution.md` | Authoritative governance document with all sections, tables, and detailed rules |
| Agent-consumable summary | `.specify/memory/constitution.md` | Condensed version optimized for agent context windows |

### Deliverables

- [x] `specs/constitution.md` — includes all required sections:
  - [x] Authority of Specifications
  - [x] Specification Types (system, event, feature, infrastructure, agent)
  - [x] Event-Driven Principles (past-tense naming, idempotency, schema versioning)
  - [x] Agent Governance (bounded responsibility, validation, human approval)
  - [x] Implementation Rules (async-first, DI, retry-safe, observability)
  - [x] Azure Cost Discipline (SKU baseline table, justification requirements)
  - [x] Change Management (spec-first workflow, breaking change policy)
  - [x] Repository Structure
  - [x] Testing Expectations (contract, event handler, API boundary)
  - [x] AI Collaboration Model
- [x] `.specify/memory/constitution.md` — condensed principles for agent consumption

### Key Decisions

The constitution uses RFC 2119 language (MUST, SHOULD, MAY) to make rules
testable and unambiguous. Every downstream checklist and analysis step
validates against these rules. If a principle is vague, agents cannot
enforce it — so precision here prevents ambiguity everywhere else.

### What You Should Learn

Governance documents establish testable rules *before* any code exists.
The MUST/SHOULD/MAY convention (from RFC 2119) transforms vague intentions
into enforceable constraints. The constitution is the root of the spec
tree — every checklist item, plan gate, and analysis finding traces back
to a principle declared here. Getting this right makes everything
downstream more reliable.

**Resource**: [RFC 2119 — Key words for use in RFCs](https://datatracker.ietf.org/doc/html/rfc2119) —
the standard for requirement-level language used in specifications

---

## Phase 2 — System Specification

The system spec defines the overall architecture: actors, data flow,
component boundaries, and constraints. It must conform to the constitution's
Section 2.1 requirements for what a system specification must contain.

### Create

```
specs/system.md
```

### Define

* System purpose and scope
* Actors (Portal User, Operation APIs, Jobs Service, Event Grid, Worker
  Functions, Status API, Redis Cache, SQL Database)
* High-level workflow (the numbered sequence from request to completion)
* State machine (Submitted → Processing → Completed/Failed)
* Supported operations (move, create, upload, delete)
* Architectural constraints (event-first, producer independence, idempotent
  processing, async-first, stateless functions, loose coupling, contract-first)
* Technology stack with justifications
* Component boundaries (what each component does and does NOT do)
* Cross-cutting concerns (observability, error handling, security, data
  retention, performance assumptions)
* Event catalog (which events exist, who produces them, who consumes them)
* API surface summary
* Out-of-scope declarations

### Deliverables

- [x] `specs/system.md` — human-authored architecture description
- [x] System checklist passed (`specs/checklists/system-requirements.md`)

> **Lesson from experience**: During the initial spec authoring for this
> project, the system spec originally described a generic "Job API"
> pattern. Reviewing the spec revealed the mismatch — the architecture
> should use operation-specific endpoints (one API per file operation)
> with a shared internal Jobs Service. This correction happened at the
> spec level in minutes. Had it been caught in code, it would have
> required restructuring multiple function apps, event schemas, and
> tests. This is the core value proposition of specs-first development.

### What You Should Learn

System specs define actor boundaries and data flow, not implementation
details. They answer "who does what" and "what talks to what" without
prescribing how each component is built internally. Catching architecture
errors at the spec level costs minutes; catching them in code costs hours.
The C4 model (Context, Containers, Components, Code) provides a useful
framework for thinking about system boundaries at different zoom levels.

**Resource**: [C4 Model for Software Architecture](https://c4model.com/) —
a framework for visualizing software architecture at multiple levels of
abstraction

---

## Phase 3 — Event Specifications

Events define the integration boundary between the API layer and the
worker layer. They are contracts — the only thing the producer and
consumer agree on is the event schema. This decoupling is what makes
the system independently deployable.

The constitution (Section 2.2 and 3.x) mandates what each event spec
must contain:

* Event name (past-tense verb)
* Source (which component publishes it)
* Payload schema (with field types and required/optional markers)
* Delivery guarantees (at-least-once)
* Idempotency key (how consumers deduplicate)
* Versioning strategy (`dataVersion` field, additive vs. breaking changes)

### Create

```
specs/events/job-created.md
specs/events/job-started.md
specs/events/job-completed.md
specs/events/job-failed.md
```

### Event Summary

| Event | Producer | Consumer(s) | Trigger |
| ----- | -------- | ----------- | ------- |
| `JobCreated` | Operation API handlers | Worker Functions | Job created in Redis with state `Submitted` |
| `JobStarted` | Worker Functions | (no active consumer) | Worker began executing job |
| `JobCompleted` | Worker Functions | (no active consumer) | File operation succeeded, result persisted to SQL |
| `JobFailed` | Worker Functions | (no active consumer) | File operation encountered unrecoverable error |

Each event uses the Azure Event Grid event schema with required metadata
fields: `id`, `eventType`, `subject`, `eventTime`, and `dataVersion`
(constitution Section 3.7).

### Deliverables

- [x] `specs/events/job-created.md`
- [x] `specs/events/job-started.md`
- [x] `specs/events/job-completed.md`
- [x] `specs/events/job-failed.md`

### What You Should Learn

Events as contracts enable producer/consumer independence — the API layer
can be deployed without the worker layer and vice versa, because their
only coupling point is the agreed-upon event schema. The `dataVersion`
field is what allows schemas to evolve without breaking consumers. The
CloudEvents specification is the industry standard for event metadata;
your Event Grid schema follows similar patterns with `id`,
`eventType` (CloudEvents: `type`), `eventTime` (CloudEvents: `time`),
`subject`, and `dataVersion` (CloudEvents: `dataschema`).

**Resource**: [CloudEvents Specification](https://cloudevents.io/) —
the industry standard for describing event data in a common way

---

## Phase 4 — Feature Specifications (Full Per-Feature Pipeline)

This is the most important phase. You will learn the full Spec Kit
pipeline by running it end-to-end for each feature specification.
Spec Kit is designed around **one branch per feature** — you create
a branch, run the full pipeline on it, merge to main, then branch
again for the next feature.

### The Pipeline

| Step | Agent | What It Does |
| ---- | ----- | ------------ |
| 1. Specify | `speckit.specify` | Reads the constitution and spec template, asks about your feature, produces a full spec following the template structure |
| 2. Clarify | `speckit.clarify` | Reviews the spec for ambiguity, asks up to 5 targeted questions, then updates the spec with your answers |
| 3. Checklist | `speckit.checklist` | Validates the spec against the constitution and checklist template — produces pass/fail items that act as "unit tests for English" |
| 4. Plan | `speckit.plan` | Reads the validated spec and generates a technical plan covering research, data model, API contracts, and ADRs |
| 5. Tasks | `speckit.tasks` | Reads the plan and produces an ordered list of implementation tasks with prerequisites and complexity estimates |

> **Key concepts**:
> - Checklists are *unit tests for English* — they test whether your
>   requirements are complete, consistent, and unambiguous.
> - Plans separate *what* (the spec) from *how* (the approach).
> - Tasks force you to think about implementation order — which pieces
>   must exist before others can be built.

### Branching Workflow

Spec Kit expects each feature to live on its own numbered branch.
The `/speckit.specify` command calls `create-new-feature.sh`, which:

1. Scans existing branches and `specs/` directories for the highest
   feature number
2. Creates a new branch named `NNN-feature-name`
   (e.g., `001-file-operations`)
3. Creates `specs/NNN-feature-name/spec.md`
4. Sets the `SPECIFY_FEATURE` environment variable

After completing the full pipeline for a feature, merge the branch
to main so subsequent features inherit the updated constitution,
system spec, and prior feature artifacts.

```
main ──┬── 001-file-operations ──(specify→clarify→checklist→plan→tasks)──► merge
       │
       ├── 002-jobs-service ──(specify→clarify→checklist→plan→tasks)──► merge
       │
       ├── 003-job-status ──(specify→clarify→checklist→plan→tasks)──► merge
       │
       └── ...
```

> **Note on your current branch**: Your `features/file-operations-spec`
> branch does not follow the `NNN-name` convention. You can either
> continue with manual feature detection using `SPECIFY_FEATURE` or
> rename the branch. Either approach works — Spec Kit's `common.sh`
> falls back to `SPECIFY_FEATURE` when the branch name does not match
> the expected pattern.

### Specs to Create

Run the full pipeline in this order (each row is a branch):

| # | Branch | Spec File | Layer | Specify | Clarify | Checklist | Plan | Tasks | Merge |
| - | ------ | --------- | ----- | ------- | ------- | --------- | ---- | ----- | ----- |
| 1 | `001-file-operations` | `specs/api/file-operations.spec.md` | API | ✅ | ✅ | ✅ | ✅ | ✅ | ⬚ |
| 2 | `002-jobs-service` | `specs/api/jobs-service.spec.md` | API | ⬚ | ⬚ | ⬚ | ⬚ | ⬚ | ⬚ |
| 3 | `003-job-status` | `specs/api/job-status.spec.md` | API | ⬚ | ⬚ | ⬚ | ⬚ | ⬚ | ⬚ |
| 4 | `004-file-workers` | `specs/worker/file-workers.spec.md` | Worker | ⬚ | ⬚ | ⬚ | ⬚ | ⬚ | ⬚ |
| 5 | `005-portal-ui` | `specs/portal/portal-ui.spec.md` | Portal | ⬚ | ⬚ | ⬚ | ⬚ | ⬚ | ⬚ |

### Workflow for Each Feature

Repeat these steps for every spec in the table above:

**Step 1 — Branch and specify**: Create a new feature branch from
main using `/speckit.specify` or the `create-new-feature.sh` script.
The agent reads the constitution from `.specify/memory/constitution.md`
and the template from `.specify/templates/spec-template.md`, then
asks you targeted questions about the feature before producing the spec.

**Step 2 — Clarify**: `@speckit.clarify` — point it at the spec you
just created. It identifies up to 5 areas of ambiguity and asks
focused questions. Answer each question; the agent updates the spec
in place.

**Step 3 — Checklist**: `@speckit.checklist` — point it at the spec.
It reads the checklist template from
`.specify/templates/checklist-template.md` and produces a pass/fail
checklist. Fix any failing items, then re-run until the checklist
passes.

**Step 4 — Plan**: `@speckit.plan` — point it at the validated spec.
The agent reads the plan template from
`.specify/templates/plan-template.md` and produces a technical plan
containing:

| Artifact | Purpose |
| -------- | ------- |
| `research.md` | Open questions that need investigation before implementation |
| `data-model.md` | Entity definitions, relationships, storage decisions |
| `contracts/` | API request/response shapes, event schemas, interface definitions, and ADRs |

**Step 5 — Tasks**: `@speckit.tasks` — point it at the plan. The
agent reads the tasks template from
`.specify/templates/tasks-template.md` and produces an ordered list
of implementation tasks. Each task:

* Has a clear scope (one responsibility)
* Lists its prerequisites (which tasks must complete first)
* References the spec section it implements
* Estimates relative complexity

**Step 6 — Merge**: Commit all artifacts (spec, checklist, plan,
tasks) and merge the feature branch to main. The next feature branch
starts from an updated main that includes all prior work.

### Completing File Operations

Your `file-operations.spec.md` pipeline status:

- [x] Run `@speckit.specify` — spec created
- [x] Run `@speckit.clarify` — ambiguities resolved
- [x] Run `@speckit.checklist` — all items passing
- [x] Run `@speckit.plan` — plan, research, data-model, contracts generated
- [x] Run `@speckit.tasks` — 70 tasks across 5 user stories
- [ ] Commit and merge to main
- [ ] Branch for `jobs-service`

### Deliverables

- [x] Feature spec 1/5: `file-operations.spec.md` with passing checklist
- [ ] Feature spec 2/5: `jobs-service.spec.md` with passing checklist
- [ ] Feature spec 3/5: `job-status.spec.md` with passing checklist
- [ ] Feature spec 4/5: `file-workers.spec.md` with passing checklist
- [ ] Feature spec 5/5: `portal-ui.spec.md` with passing checklist
- [x] Technical plan 1/5: `file-operations` (research, data-model, contracts, ADR)
- [ ] Technical plan 2/5: `jobs-service`
- [ ] Technical plan 3/5: `job-status`
- [ ] Technical plan 4/5: `file-workers`
- [ ] Technical plan 5/5: `portal-ui`
- [x] Task list 1/5: `file-operations` (70 tasks)
- [ ] Task list 2/5: `jobs-service`
- [ ] Task list 3/5: `job-status`
- [ ] Task list 4/5: `file-workers`
- [ ] Task list 5/5: `portal-ui`
- [ ] All artifacts committed and merged to main

### What You Should Learn

The `specify → clarify → checklist → plan → tasks` pipeline is the
complete specification workflow. Specify produces a first draft. Clarify
catches what you forgot to say. Checklist validates that you said
enough. Plan translates requirements into technical approach. Tasks
decompose the approach into ordered work.

Running this loop teaches you three things:

1. **Requirements have bugs too** — finding them is cheaper than finding
   code bugs.
2. **Plans separate what from how** — you can change the approach
   (e.g., swap Redis for Memcached) without changing the spec.
3. **Task ordering reveals dependencies** — which pieces must exist
   before others can be built.

The branching workflow teaches a fourth lesson: **features are
independent units of specification** that can be validated in
isolation, then integrated through merge.

**Resource**: [Specification by Example](https://gojko.net/books/specification-by-example/) —
the foundational concept that requirements should be testable, concrete,
and validated before implementation begins

**Resource**: [Architectural Decision Records](https://adr.github.io/) —
a lightweight format for capturing significant architecture decisions
and their context

---

## Phase 5 — Cross-Artifact Analysis

With all five features specified, planned, and decomposed into tasks,
you now validate that everything fits together. The `speckit.analyze`
agent is **read-only** — it does not modify any files.

### Run

Run `@speckit.analyze` across all specs, plans, and task lists.
The agent catches:

* Contradictions between specs (e.g., two specs claiming ownership of
  the same responsibility)
* Missing coverage (a spec requirement that no task addresses)
* Boundary violations (a task that crosses architectural layers)
* Constitution violations (a plan that breaks a MUST rule)

Fix any findings by updating the relevant spec, plan, or task list,
then re-run the analysis until it passes clean.

### Deliverables

- [ ] Run `@speckit.analyze` across all artifacts
- [ ] Clean analysis report with no unresolved findings
- [ ] Any specs, plans, or tasks updated to resolve findings

### What You Should Learn

The analysis step is the "integration test" of your specification
suite — it validates that all the individual specs, plans, and tasks
are consistent with each other and with the constitution. Running
analysis before writing code is dramatically cheaper than discovering
inconsistencies during implementation.

**Resource**: [Vertical Slice Architecture](https://www.jimmybogard.com/vertical-slice-architecture/) —
an approach to organizing work by feature slices rather than
horizontal layers, which aligns well with task-per-feature decomposition

---

## Phase 6 — Custom Copilot Agents

You have been using the built-in Spec Kit agents. Now you create
project-specific agents that encode your architecture's domain
knowledge. These agents work *alongside* the Spec Kit agents — they
do not replace them.

### Agent Architecture

Spec Kit agents own the specification pipeline (specify, clarify,
checklist, plan, tasks, analyze, implement). Custom agents own
domain-specific implementation knowledge. They consume the artifacts
that Spec Kit agents produce.

### Agents to Create

Create executable agent files in `.github/agents/`:

```
.github/agents/principal-engineer.agent.md
.github/agents/api-engineer.agent.md
.github/agents/worker-engineer.agent.md
.github/agents/react-engineer.agent.md
.github/agents/quality-engineer.agent.md
```

| Agent | Role | Consumes | Produces |
| ----- | ---- | -------- | -------- |
| Principal Engineer | Validates architecture, enforces boundaries, reviews specs for cross-cutting consistency | All specs, constitution | Architecture decisions, spec approvals |
| API Engineer | Builds operation API endpoints, integrates Jobs Service, publishes events | `file-operations.spec.md`, `jobs-service.spec.md`, `job-status.spec.md`, event specs | ASP.NET FastEndpoints, Jobs Service class, Event Grid publisher |
| Worker Engineer | Processes events, executes file operations, persists to SQL, updates Redis state | `file-workers.spec.md`, event specs | C# Azure Function Event Grid triggers, SQL persistence, file operation handlers |
| React Engineer | Builds SPA operation forms and status views, implements polling | `portal-ui.spec.md`, `job-status.spec.md` | React components, API client, polling logic |
| Quality Engineer | Enforces async correctness, DI patterns, idempotency, test coverage | All implementation code, specs | Code reviews, test guidance, refactoring suggestions |

### What Each Agent File Contains

Use the agent file template at `.specify/templates/agent-file-template.md`
as a reference. Each agent file defines:

* **Role** — one-sentence bounded responsibility
* **Instructions** — what the agent must do (and must NOT do)
* **Context** — which specs and files the agent reads
* **Constraints** — technology stack, patterns, and rules from the constitution
* **Output expectations** — what the agent produces and in what format

### Integration Pattern

Custom agents are invoked by name in Copilot Chat:

```
@api-engineer implement the move endpoint per specs/api/file-operations.spec.md
```

The agent reads its instructions, loads the referenced spec, applies
the constitution's implementation rules, and produces code that
conforms to the spec.

### Deliverables

- [ ] `.github/agents/principal-engineer.agent.md`
- [ ] `.github/agents/api-engineer.agent.md`
- [ ] `.github/agents/worker-engineer.agent.md`
- [ ] `.github/agents/react-engineer.agent.md`
- [ ] `.github/agents/quality-engineer.agent.md`
- [ ] Each agent scoped to a single architectural layer
- [ ] Each agent references the specs it consumes

### What You Should Learn

Custom agents encode domain knowledge that would otherwise live only
in your head. By writing an agent file for each architectural role,
you make that knowledge executable — any team member (or AI) can pick
up where you left off. The key design principle is *bounded
responsibility*: each agent owns one layer and cannot reach into
another. This mirrors the architectural boundaries in your system spec.

**Resource**: [GitHub Copilot Custom Instructions](https://docs.github.com/en/copilot/customizing-copilot/adding-repository-custom-instructions-for-github-copilot) —
how to create repository-level instructions that shape Copilot's behavior

---

## Phase 7 — Infrastructure Specification and Build

Infrastructure is a specification too. You define what Azure resources
the system needs, what SKUs they use, and what constraints govern them.
Then you generate Bicep templates from the spec.

### Create

```
specs/infrastructure.md
```

### Define

| Service | SKU | Justification |
| ------- | --- | ------------- |
| Azure Functions | Consumption | Pay-per-execution, auto-scale to zero, sufficient for async job processing |
| Event Grid | Custom Topic | Native Azure eventing, at-least-once delivery, filtering by event type |
| Redis Cache | Basic C0 | Cheapest tier, sufficient for job state TTL (≤100 concurrent jobs) |
| SQL Database | Serverless | Auto-pause after idle, pay for actual compute, sufficient for completed job records |
| Storage Account | Standard LRS | File operation target, locally redundant is acceptable for learning project |

The spec must include:

* Resource inventory with SKU justifications (constitution Section 6)
* Networking constraints (all resources in same region, no VNet for learning scope)
* Identity and access (Managed Identity for Function-to-Redis, Function-to-SQL,
  Function-to-EventGrid, Function-to-Storage)
* Naming conventions
* Environment strategy (single environment for learning scope)

### Generate Bicep

Run `@speckit.implement` on `specs/infrastructure.md` with the
api-engineer or a dedicated infra agent. The agent produces:

```
infra/main.bicep
infra/modules/
```

### Deliverables

- [ ] `specs/infrastructure.md` — the authoritative resource definition
- [ ] `infra/main.bicep` + modules — generated from the spec

### What You Should Learn

Infrastructure-as-Code is most reliable when it derives from a spec.
The spec captures *intent* ("we need Redis for job state with a 1-hour
TTL"); the Bicep captures *implementation* ("deploy a `Microsoft.Cache/redis`
resource with SKU `C0`"). When requirements change, you update the spec
first, then regenerate or update the Bicep. This is the same
spec-first pattern applied to infrastructure instead of application code.

**Resource**: [Azure Bicep Documentation](https://learn.microsoft.com/en-us/azure/azure-resource-manager/bicep/overview?tabs=bicep) —
the declarative language for deploying Azure resources

---

## Phase 8 — Implementation

With validated specs, passing checklists, technical plans, ordered
tasks, a clean analysis, and infrastructure in place — you now write
code. The `speckit.implement` agent reads a spec and its associated
plan/tasks and generates implementation code.

### Build Order

Follow this strict sequence (each step depends on the ones before it):

| Order | Component | Agent | Spec |
| ----- | --------- | ----- | ---- |
| 1 | Infrastructure | `speckit.implement` | `specs/infrastructure.md` |
| 2 | Shared contracts | API Engineer | Event schemas, `IJobsService` interface |
| 3 | Jobs Service | API Engineer | `specs/api/jobs-service.spec.md` |
| 4 | Operation APIs | API Engineer | `specs/api/file-operations.spec.md` |
| 5 | Event Grid publishing | API Engineer | Event specs + `file-operations.spec.md` |
| 6 | Worker Functions | Worker Engineer | `specs/worker/file-workers.spec.md` |
| 7 | SQL persistence | Worker Engineer | `file-workers.spec.md` data model |
| 8 | Status API | API Engineer | `specs/api/job-status.spec.md` |
| 9 | React Portal | React Engineer | `specs/portal/portal-ui.spec.md` |

### Implementation Workflow

For each component:

1. `@speckit.implement` — generates code from the spec and plan
2. `@quality-engineer` — reviews the generated code against the spec
3. `@principal-engineer` — validates that boundaries are respected
4. Human review and commit

### Deliverables

- [ ] Infrastructure deployed via Bicep
- [ ] Shared contracts (event schemas, `IJobsService` interface)
- [ ] Jobs Service implementation
- [ ] Operation APIs (4 endpoints)
- [ ] Event Grid publishing
- [ ] Worker Functions (4 operation handlers)
- [ ] SQL persistence layer
- [ ] Status API
- [ ] React Portal
- [ ] Each component traceable to the spec that defines it

### What You Should Learn

Implementation is the *last* step, not the first. By the time you
write code, you have already validated the requirements (checklist),
planned the approach (plan), ordered the work (tasks), and verified
consistency (analysis). The code almost writes itself because the
decisions have already been made. When agents generate code from
specs, the spec becomes a *reproducible build input* — you can
regenerate the implementation if the spec changes.

**Resource**: [GitHub Copilot Chat Documentation](https://docs.github.com/en/copilot/using-github-copilot/copilot-chat/using-github-copilot-chat-in-your-ide) —
how to use Copilot Chat with agents and custom instructions

---

## Phase 9 — System Evolution Exercise

The real test of spec-driven development is evolution. You will modify
a system requirement and propagate the change through every layer
of the specification suite — without touching code first.

### Scenario

> Replace status polling with push notifications using Azure SignalR.

### Steps

1. **Update `specs/system.md`** — add SignalR as an actor, update the
   workflow sequence to include push notifications, add SignalR to
   the technology stack with SKU justification

2. **Update `specs/infrastructure.md`** — add Azure SignalR Service
   (Free tier), update Managed Identity assignments

3. **Create or update specs** — run the `specify → clarify → checklist`
   pipeline for any new or changed feature specs:
   * Update `specs/portal/portal-ui.spec.md` — replace polling with
     SignalR connection
   * Update `specs/api/job-status.spec.md` — add SignalR hub endpoint
   * Update `specs/worker/file-workers.spec.md` — add SignalR
     notification after job completion

4. **Re-run `speckit.plan`** — update technical plans for affected specs

5. **Re-run `speckit.tasks`** — regenerate task lists

6. **Re-run `speckit.analyze`** — validate cross-artifact consistency
   with the new requirement

7. **Re-run `speckit.implement`** — generate updated code from
   the changed specs

### Deliverables

- [ ] Updated `specs/system.md` with SignalR actor
- [ ] Updated `specs/infrastructure.md` with SignalR Service
- [ ] Updated feature specs through specify → clarify → checklist
- [ ] Re-run `speckit.plan` for affected specs
- [ ] Re-run `speckit.tasks` for affected specs
- [ ] Clean `speckit.analyze` report
- [ ] Updated implementation (if time permits)

### What You Should Learn

Spec-driven evolution means the change flows top-down: requirement →
spec → plan → tasks → code. At each level, you can validate that the
change is consistent before propagating further. Contrast this with
code-first evolution, where a requirement change triggers ad-hoc code
modifications with no systematic way to verify completeness. The ability
to re-run the entire `specify → clarify → checklist → plan → tasks →
analyze → implement` pipeline on changed specs is what makes the
system maintainable over time.

**Resource**: [Building Evolutionary Architectures](https://www.oreilly.com/library/view/building-evolutionary-architectures/9781492097532/) —
principles for designing systems that support guided, incremental change

---

# 8. Spec Kit Command Reference

| Command | Agent | Input | Output | When to Use |
| ------- | ----- | ----- | ------ | ----------- |
| `speckit.constitution` | `speckit.constitution.agent.md` | Project principles, constraints | `specs/constitution.md` + `.specify/memory/constitution.md` | Once at project start, or when governance rules change |
| `speckit.specify` | `speckit.specify.agent.md` | Feature name, context | Feature spec (`.spec.md`) | When defining a new feature or component |
| `speckit.clarify` | `speckit.clarify.agent.md` | A spec file | Updated spec with ambiguities resolved | After specify, before checklist |
| `speckit.checklist` | `speckit.checklist.agent.md` | A spec file | Pass/fail checklist (`.checklist.md`) | After clarify, to validate spec quality |
| `speckit.plan` | `speckit.plan.agent.md` | A validated spec | Technical plan (research, data model, contracts, ADRs) | After checklist passes |
| `speckit.tasks` | `speckit.tasks.agent.md` | A plan | Ordered implementation tasks | After plan, before implementation |
| `speckit.analyze` | `speckit.analyze.agent.md` | All specs, plans, tasks | Analysis report (read-only) | Before implementation, to catch cross-artifact issues |
| `speckit.implement` | `speckit.implement.agent.md` | Spec + plan + tasks | Implementation code | When ready to write code |
| `speckit.taskstoissues` | `speckit.taskstoissues.agent.md` | Tasks file | GitHub Issues | When ready to track work in GitHub |

### Pipeline Flow

```
constitution → specify → clarify → checklist → plan → tasks → analyze → implement
                                                                              ↓
                                                                       taskstoissues
```

---

# 9. Success Criteria

The project is successful when:

**Spec Kit Mastery**
* You can run the full `specify → clarify → checklist → plan → tasks →
  analyze → implement` pipeline without guidance
* Checklists catch requirement gaps before implementation begins
* Analysis catches cross-artifact inconsistencies before code is written
* You understand when to re-run which pipeline step after a change

**Application Completeness**
* All five feature specs have passing checklists
* Infrastructure is defined in spec and deployed via Bicep
* All nine components in the build order are implemented
* Custom agents successfully generate code from specs
* The system evolution exercise demonstrates top-down change propagation

**Process Quality**
* Every line of code traces to a spec requirement
* Architecture remains consistent across all layers
* Costs stay within the constitution's SKU baseline
* The system can evolve via spec updates rather than ad-hoc code changes

---

# 10. Expected Timeline

| Week | Phases | Focus |
| ---- | ------ | ----- |
| 1 | 0–1 | Environment setup, constitution |
| 2 | 2–3 | System specification, event specifications |
| 3–4 | 4 | Feature specifications — full pipeline per branch (5 specs × 5 stages) |
| 5 | 5–6 | Cross-artifact analysis, custom agents |
| 6 | 7–8 | Infrastructure, implementation |
| 7 | 9 | System evolution exercise |

---

# 11. Guiding Principle

> The specification is the source of truth.
> Code is a generated artifact.
> The pipeline validates both.

---

# End of Document

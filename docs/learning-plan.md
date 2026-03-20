# Spec-Driven Development Learning Plan

## Portal Job Processing System (GitHub Spec Kit + Copilot)

This plan teaches spec-driven development by building a real application
from scratch — a portal-based job processing system backed by Azure
services. You will work through the full GitHub Spec Kit pipeline
(constitution → specify → clarify → checklist → plan → tasks → analyze → implement)
using AI-assisted agents at every step. By the end, you will have both
mastered the methodology and shipped a functional system. The plan is
designed to be completed in **1–2 working days** with Copilot assistance.

Every phase produces a real artifact — a governance document, a spec, a
plan, working code — so there is no "theory-only" work. The phases are
ordered so that each one builds on the previous, and progress checkboxes
let you track your position at a glance. If you are onboarding a team,
each team member can work through this plan independently and arrive at
the same understanding of both the methodology and the system architecture.

### Pre-Reads
[Github repo (requires your non corp github account just to get access)](https://github.com/rguthriemsft/pubsub-learn)
If you want to pre-install the pre-reqs they are:

- [Vscode](https://code.visualstudio.com/download)
- [Copilot cli](https://github.com/github/copilot-cli)
- [Specify - must be installed in .github folder in repo root](https://github.com/github/spec-kit)
- Squad 
  - [docs](https://github.com/bradygaster/squad) 
  - [repo](https://bradygaster.github.io/squad/) 

### Youtube videos 

- https://www.youtube.com/watch?v=7tjmA_0pl2c - spec kit
- Spec kit playlist 
    - https://www.youtube.com/@DenDev/videos
- Squad 
    - https://www.youtube.com/live/nHZC-tl_ado?si=5IQhVUnc2H9R7fQA

### Installation

- Install speckit - https://github.com/github/spec-kit
- Install copilot - https://github.com/github/copilot-cli
- Install squad - https://bradygaster.github.io/squad/
- Install docker - https://docs.docker.com/engine/install/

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
| 2 | [Custom Copilot Agents](#phase-2--custom-copilot-agents) | Build or select domain agents before feature work | ✅ Done |
| 3 | [System Specification](#phase-3--system-specification) | Architecture, actors, data flow | ✅ Done |
| 4 | [Event Specifications](#phase-4--event-specifications) | Integration contracts between layers | ✅ Done |
| 5 | [Feature Specs + Implementation](#phase-5--feature-specifications-and-implementation) | Full pipeline per feature: specify → analyze → Squad implement → review | ✅ Done (8 features) |
| 6 | [Infrastructure](#phase-6--infrastructure-specification-and-build) | Azure resource specs + Bicep generation | ✅ Done |
| 7 | [Brownfield Evolution](#phase-7--brownfield-evolution) | Extend system with new features in existing codebase | 🔄 Partial |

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

[System archiecture](../specs/system.md)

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
| Frontend    | React SPA + Fluent UI React v9        |
| API         | ASP.NET Web API + FastEndpoints       |
| Messaging   | Azure Event Grid (Custom Topic)       |
| Worker      | Azure Functions (EventGrid trigger)   |
| Cache       | Azure Cache for Redis (Basic C0)      |
| Database    | Azure SQL Database (Serverless)       |
|             | Local dev: SQL Server container (Aspire-managed) |
| Storage     | Azure Storage Account (Standard LRS)  |
|             | Local dev: Azurite (Aspire-managed)   |
| Observability | OpenTelemetry → Aspire Dashboard (local) / Azure Monitor (prod) |
| Infra       | Bicep                                 |
| Language    | C# / .NET 10                          |
| Dev Tooling | VS Code + GitHub Copilot              |
| Orchestration | .NET Aspire AppHost (6 services: Redis, SQL, Azurite, API, Workers, Portal) |
| Testing     | xUnit, Testcontainers (Redis + SQL), Vitest, Playwright |
| CI/CD       | GitHub Actions (unit, integration, contract, pipeline-e2e, Playwright) |
| Methodology | GitHub Spec Kit + Squad                |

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
├── .squad/                   # Squad team state (dev branches only)
│   ├── team.md               # Roster of team members
│   ├── routing.md            # Who handles what
│   ├── decisions.md          # Shared decision log
│   └── agents/               # Agent charters and history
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
├── aspire/
│   ├── AppHost/              # .NET Aspire orchestration (Redis + API)
│   └── ServiceDefaults/      # OpenTelemetry + health checks
│
├── backend/
│   └── api/                  # ASP.NET Web API + FastEndpoints
│
├── shared/
│   └── JobsService/          # Shared Jobs Service library (Redis + SQL)
│
├── worker/                   # Azure Functions — EventGrid triggers
│
├── portal/                   # React SPA
│
├── infra/                    # Bicep templates
│
└── tests/
    ├── contract/             # Contract validation tests
    ├── integration/          # Integration tests (Docker required)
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
* Node LTS (20+)
* .NET 10 SDK
* GitHub CLI (`gh auth login`)

### Install Squad

Squad provides multi-agent implementation orchestration — parallel
agent execution, persistent decisions, cross-session learning, and
crash recovery. Install it alongside Spec Kit:

```bash
npm install --save-dev @bradygaster/squad-cli
npx squad init
```

This creates a `.squad/` directory with team state, routing rules,
and agent charters. Squad agents handle the *implementation* side
of the pipeline while Spec Kit agents handle the *specification*
side.

### Verify Spec Kit Scaffold

Confirm the Spec Kit project structure exists and agents are discoverable:

* `.github/agents/` — contains `speckit.*.agent.md` files (9 agents)
* `.github/prompts/` — contains `speckit.*.prompt.md` stubs (9 prompts)
* `.specify/templates/` — contains constitution, spec, plan, checklist, tasks templates
* `.specify/memory/` — will hold the agent-consumable constitution
* `.specify/scripts/` — helper scripts for branch/feature management

### Verify Squad Scaffold

Confirm the Squad structure was created by `squad init`:

* `.squad/team.md` — roster of team members
* `.squad/routing.md` — who handles what
* `.squad/decisions.md` — shared decision log
* `.squad/agents/` — agent charters and history

### Outcome

- [x] Developer environment ready for spec-driven workflow
- [x] Spec Kit agents installed and callable from Copilot Chat
- [x] Squad installed and initialized (`npx squad init`)
- [x] `gh auth login` completed for GitHub integration

### What You Should Learn

Spec Kit requires a specific project scaffold (`.specify/`, `.github/agents/`,
`.github/prompts/`) — AI-assisted workflows need structured tooling, not just
an LLM. The agents, templates, and scripts form a pipeline where each step
feeds the next.

**Self-check** — you understand this phase when you can:
- Explain what each `.specify/` subdirectory contains and why
- Explain what each `.squad/` file does (team.md, routing.md, decisions.md)
- Invoke a Spec Kit agent from Copilot Chat by name
- Run `squad status` and interpret the output
- Describe how Spec Kit (specification) and Squad (implementation) complement each other
- Describe the pipeline from memory (constitution → implement)

**Resource**: [GitHub Spec Kit](https://github.com/github/spec-kit) — project
setup and agent reference

**Resource**: [Squad](https://github.com/bradygaster/squad) —
multi-agent orchestration for implementation — parallel agents, persistent
decisions, crash recovery, and cross-session learning

**Resource**: [GitHub Copilot Agent Mode](https://code.visualstudio.com/docs/copilot/chat/chat-agent-mode) —
how agent mode works in VS Code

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

**Self-check** — you understand this phase when you can:
- Explain the difference between MUST, SHOULD, and MAY
- Point to the constitution section that governs any given design decision
- Describe how the agent-consumable summary differs from the full document

**Resource**: [RFC 2119 — Key words for use in RFCs](https://datatracker.ietf.org/doc/html/rfc2119) —
the standard for requirement-level language used in specifications

**Resource**: [Architecture Decision Records](https://adr.github.io/) —
capturing the *why* behind governance decisions

---

## Phase 2 — Custom Copilot Agents

Before diving into system specs or feature work, create the domain-specific
agents that will assist throughout the project. These agents encode your
architecture's knowledge and work *alongside* the built-in Spec Kit agents.

Building agents early ensures they are available from the first feature
implementation, and it teaches the team to think about bounded
responsibilities before writing any specs.

> **Team guidance**: You are encouraged to build your own agent prompts
> or select existing ones from the
> [Awesome Copilot repository](https://github.com/github/awesome-copilot).
> The agent files below are project-specific — adapt them to your
> team's conventions and working style.

### Agent Architecture

Spec Kit agents own the specification pipeline (specify, clarify,
checklist, plan, tasks, analyze, implement). Custom agents own
domain-specific implementation knowledge. They consume the artifacts
that Spec Kit agents produce.

### Initial Agents to Create (Phase 2)

Create these three core agents first — they cover the review workflow
used in feature implementation:

```
.github/agents/principal-engineer.agent.md
.github/agents/api-engineer.agent.md
.github/agents/quality-engineer.agent.md
```

| Agent | Role | Consumes | Produces |
| ----- | ---- | -------- | -------- |
| Principal Engineer | Validates architecture, enforces boundaries, reviews specs for cross-cutting consistency | All specs, constitution | Architecture decisions, spec approvals |
| API Engineer | Builds API endpoints, integrates Jobs Service, publishes events | API specs, event specs | ASP.NET FastEndpoints, Jobs Service class, Event Grid publisher |
| Quality Engineer | Enforces async correctness, DI patterns, idempotency, test coverage | All implementation code, specs | Code reviews, test guidance, refactoring suggestions |

### Agents to Add Later (When Needed)

Add these agents when their corresponding feature specs are reached:

| Agent | Add Before | Role |
| ----- | ---------- | ---- |
| Worker Engineer | `file-workers.spec.md` | Processes Event Grid events, updates SQL and Redis |
| React Engineer | `portal-ui.spec.md` | Builds SPA features, implements status polling |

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

- [x] `.github/agents/principal-engineer.agent.md`
- [x] `.github/agents/api-engineer.agent.md`
- [x] `.github/agents/quality-engineer.agent.md`
- [x] Each agent scoped to a single architectural layer
- [x] Each agent references the specs it consumes

### What You Should Learn

Custom agents encode domain knowledge that would otherwise live only
in your head. By writing an agent file for each architectural role,
you make that knowledge executable — any team member (or AI) can pick
up where you left off. The key design principle is *bounded
responsibility*: each agent owns one layer and cannot reach into
another. This mirrors the architectural boundaries in your system spec.

**Self-check** — you understand this phase when you can:
- Write an agent file from scratch with role, instructions, context, and constraints
- Explain why each agent has a bounded, non-overlapping responsibility
- Invoke `@api-engineer` or `@quality-engineer` and get useful output
- Describe how custom agents differ from Spec Kit’s built-in agents

**Resource**: [GitHub Copilot Custom Instructions](https://docs.github.com/en/copilot/customizing-copilot/adding-repository-custom-instructions-for-github-copilot) —
how to create repository-level instructions that shape Copilot's behavior

**Resource**: [Awesome Copilot](https://github.com/github/awesome-copilot) —
community-curated collection of agent prompts, custom instructions, and
best practices for GitHub Copilot

**Resource**: [Prompt Engineering for GitHub Copilot](https://docs.github.com/en/copilot/using-github-copilot/prompt-engineering-for-github-copilot) —
techniques for writing effective prompts and agent instructions

---

## Phase 3 — System Specification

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

**Self-check** — you understand this phase when you can:
- Name all 8 actors in the system and their responsibilities
- Draw the high-level workflow from portal request to status poll
- Explain the state machine transitions and which component triggers each
- Identify what is explicitly out of scope and why

**Resource**: [C4 Model for Software Architecture](https://c4model.com/) —
a framework for visualizing software architecture at multiple levels of
abstraction

**Resource**: [Event-Driven Architecture](https://learn.microsoft.com/en-us/azure/architecture/guide/architecture-styles/event-driven) —
Microsoft’s guide to event-driven patterns on Azure

---

## Phase 4 — Event Specifications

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

**Self-check** — you understand this phase when you can:
- Explain why events use past-tense names (facts, not commands)
- Describe how idempotency keys prevent duplicate processing
- Walk through a schema versioning scenario (additive vs breaking change)
- Explain why `JobStarted`/`JobCompleted`/`JobFailed` have no active consumer

**Resource**: [CloudEvents Specification](https://cloudevents.io/) —
the industry standard for describing event data in a common way

**Resource**: [Azure Event Grid Overview](https://learn.microsoft.com/en-us/azure/event-grid/overview) —
how Event Grid routes events between producers and consumers

**Resource**: [Async Request-Reply Pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/async-request-reply) —
the cloud design pattern this system implements

---

## Phase 5 — Feature Specifications and Implementation

This is the most important phase. You will learn the full Spec Kit
pipeline by running it end-to-end for each feature specification,
using **Squad for multi-agent implementation and review** before
moving to the next feature.

Each feature follows the complete pipeline on its own branch:
`specify → clarify → checklist → plan → tasks → scaffold → Squad implement → review → merge`

> **Fallback**: For simple features, you can use `@speckit.implement`
> instead of Squad. Squad adds parallel execution, decision logging,
> and crash recovery — use it for features with 10+ tasks.

### The Pipeline

| Step | Tool | What It Does |
| ---- | ---- | ------------ |
| 1. Specify | `speckit.specify` | Reads the constitution and spec template, asks about your feature, produces a full spec |
| 2. Clarify | `speckit.clarify` | Reviews the spec for ambiguity, asks up to 5 targeted questions, updates the spec |
| 3. Checklist | `speckit.checklist` | Validates the spec against the constitution — "unit tests for English" |
| 4. Plan | `speckit.plan` | Generates a technical plan: research, data model, API contracts, ADRs |
| 5. Tasks | `speckit.tasks` | Produces an ordered list of implementation tasks with prerequisites |
| 6. Scaffold | Manual | Create the project shell and install dependencies needed for this feature |
| 7. Implement | Squad | Hand the task list to your Squad team for parallel multi-agent implementation |
| 8. Review | Squad review agents | Quality Gate and API Reviewer validate against spec and architecture |
| 9. Merge | Manual | Commit all artifacts and merge to main |

> **Key concepts**:
> - Checklists are *unit tests for English* — they test whether your
>   requirements are complete, consistent, and unambiguous.
> - Plans separate *what* (the spec) from *how* (the approach).
> - Tasks force you to think about implementation order — which pieces
>   must exist before others can be built.
> - **Implementing immediately** after each feature ensures the spec
>   is validated against reality before moving to the next.
> - **Squad orchestration** splits tasks across specialists (backend,
>   tester, scribe) working in parallel with persistent decisions.

### Squad Team Setup

Before your first feature implementation, set up your Squad team.
Squad casts agents from a themed universe. Describe your project
and the roles you need:

```
Team, I'm building a portal job processing system with C#/.NET 10,
FastEndpoints, Redis, and Azure Event Grid. I need:
- Lead (architecture review, consensus decisions)
- Spec Writer (produces specs, plans, tasks using Spec Kit pipeline)
- API Reviewer (validates endpoint contracts, REST patterns)
- C# Expert (validates .NET patterns, async, DI)
- Quality Gate (brutal final review — Gilfoyle-style)
- Scribe (silent — logs decisions)
```

The coordinator routes tasks to specialists in parallel:

```
  🔧 Backend — building endpoints...           ⎤
  🧪 Tester — writing tests from spec...       ⎥ all launched
  📋 Scribe — logging decisions...              ⎦ in parallel
```

### Practical Tips (Lessons from Features 1–2)

These lessons were learned implementing the Jobs Service and File
Operations API through the full pipeline:

1. **Keep agent task scopes to 5–8 tasks max.** Combining 13+ tasks
   caused a 109-minute debugging spiral. Smaller scopes = more
   predictable completion.
2. **Error handling is the hardest phase.** Both features had their
   longest implementation phase on error handling — framework-specific
   behavior (FastEndpoints middleware ordering) is where agents
   struggle most.
3. **Docker is required for integration tests.** Testcontainers.Redis
   needs Docker. Ensure `docker` is installed and your user is in the
   `docker` group before running integration tests.
4. **Post-implementation review is acceptable.** When Squad coordinates
   the work, review after each feature (not each wave) balances
   throughput and quality.
5. **Run the full Spec Kit pipeline BEFORE implementation.** Skipping
   `clarify` or `checklist` bakes spec ambiguity into code.
6. **Pre-pull Docker images before first Aspire run.** Aspire's DCP
   has a 20-second timeout — `docker pull redis:7.4` and
   `docker pull mcr.microsoft.com/dotnet/aspire-dashboard:latest`
   avoids first-run failures.

### Branching Workflow

Spec Kit expects each feature to live on its own numbered branch.
Create branches manually following the `NNN-feature-name` convention:

```bash
git checkout main
git checkout -b NNN-feature-name
export SPECIFY_FEATURE=feature-name
```

After completing the full pipeline (including implementation and
review), merge the branch to main so subsequent features inherit
the updated codebase.

```
main ──┬── 001-file-operations ──(specify→...→implement→review)──► merge
       │
       ├── 002-jobs-service ──(specify→...→implement→review)──► merge
       │
       ├── 003-job-status ──(specify→...→implement→review)──► merge
       │
       └── ...
```

### Features to Build

Complete each row end-to-end before starting the next:

| # | Branch | Spec File | Layer | Scaffold | Specify | Clarify | Checklist | Plan | Tasks | Implement | Review | Merge |
| - | ------ | --------- | ----- | -------- | ------- | ------- | --------- | ---- | ----- | --------- | ------ | ----- |
| 1 | `features/file-operations-spec` | `specs/api/file-operations.spec.md` | API | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 2 | `features/file-operations-spec` | `specs/api/jobs-service.spec.md` | Shared | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 3 | `003-job-status` | `specs/api/job-status.spec.md` | API | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 4 | `004-file-workers` | `specs/worker/file-workers.spec.md` | Worker | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 5 | `005-portal-ui` | `specs/portal/spec.md` | Portal | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| 6 | `006-event-grid` | Event Grid integration | Infra | ✅ | — | — | — | — | — | ✅ | ✅ | ✅ |
| 7 | `007-job-history` | Job History Page | Portal | ✅ | — | — | — | — | — | ✅ | ✅ | ✅ |
| 8 | `008-integration-testing` | `specs/integration-testing/spec.md` | Testing | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |

### Workflow for Each Feature

Repeat these steps for every feature in the table above:

**Step 1 — Branch and specify**: Create a new feature branch from
main. Run `/speckit.specify` with the feature description.

**Step 1b — Spec Review (Parker)**: Run the Quality Gate agent
(`gilfoyle` or `code-review`) against the spec. Parker reviews for
completeness, contradictions, missing edge cases, and security gaps.
Fix findings before proceeding — catching issues here is 10× cheaper
than catching them in code.

**Step 2 — Clarify**: `@speckit.clarify` — point it at the spec.
It identifies ambiguities and asks focused questions. Answer each;
the agent updates the spec in place.

**Step 3 — Checklist**: `@speckit.checklist` — validates the spec
against the constitution. Fix failing items, re-run until clean.

**Step 4 — Plan**: `@speckit.plan` — generates the technical plan
with research, data model, contracts, and ADRs.

**Step 5 — Tasks**: `@speckit.tasks` — produces the ordered task
list with prerequisites and complexity estimates.

**Step 6 — Scaffold**: Create the project shell needed for this
feature. Only scaffold what this specific feature requires:

| Feature | Scaffold Action |
| ------- | --------------- |
| `file-operations` | `dotnet new web -o backend/api` + FastEndpoints + Event Grid SDK |
| `jobs-service` | `dotnet new classlib -o shared/JobsService` + StackExchange.Redis + Dapper |
| `job-status` | No new project — co-hosted in `backend/api/` |
| `file-workers` | `dotnet new func -o worker/` + Azure Functions SDK |
| `portal-ui` | `npx create-react-app portal` or Vite setup |

**Step 7 — Implement with Squad**: Hand the task list to your Squad
team for parallel multi-agent implementation:

```
Team, implement the [feature-name] feature.
Spec: specs/[layer]/[feature].spec.md
Plan: specs/[layer]/[feature]/plan.md
Tasks: specs/[layer]/[feature]/tasks.md
```

Squad's coordinator routes tasks to specialists (backend, tester,
scribe) in parallel. Monitor progress with `squad status` or the
interactive shell. Keep agent task scopes to **5–8 tasks max** per
wave to avoid debugging spirals.

**Step 8 — Review (Parker + Dallas)**: Two mandatory review gates
before any PR is created:

1. **Parker (Quality Gate)** — invoke the `gilfoyle` agent on the
   implementation. Reviews for async correctness, DI patterns,
   idempotency, error handling, test coverage, and security. Parker
   is brutal and will reject anything that smells wrong.
2. **Dallas (API Reviewer)** — invoke `code-review` agent to validate
   architecture boundaries, REST contract compliance, and no
   cross-layer violations.
3. Fix all findings and re-run until both reviewers pass.

> **Why this was missing**: Features 1–4 shipped without Parker or
> Dallas review because nobody explicitly invoked the agents. These
> steps are now **mandatory** — no PR without both reviews passing.

**Step 9 — Analyze and merge**: Run `@speckit.analyze` across all
specs, plans, and tasks to catch cross-artifact inconsistencies.
Then commit all artifacts (spec, checklist, plan, tasks, code) and
merge to main.

### Cross-Artifact Analysis

After each feature merge (and especially after the final feature),
run `@speckit.analyze` to validate consistency:

* Contradictions between specs
* Missing coverage (spec requirement with no task or test)
* Boundary violations (code crossing architectural layers)
* Constitution violations

Fix findings before proceeding to the next feature.

### Deliverables

- [x] Feature spec 1/5: `file-operations.spec.md` with passing checklist
- [x] Feature spec 2/5: `jobs-service.spec.md` with passing checklist
- [x] Feature spec 3/5: `job-status.spec.md` with passing checklist
- [x] Feature spec 4/5: `file-workers.spec.md` with passing checklist
- [x] Feature spec 5/5: `portal-ui.spec.md` with passing checklist
- [x] Technical plan 1/5: `file-operations`
- [x] Technical plan 2/5: `jobs-service`
- [x] Technical plan 3/5: `job-status`
- [x] Technical plan 4/5: `file-workers` (3 ADRs, 54 tasks, 8 phases)
- [x] Technical plan 5/5: `portal-ui`
- [x] Task list 1/5: `file-operations` (70 tasks)
- [x] Task list 2/5: `jobs-service` (58 tasks)
- [x] Task list 3/5: `job-status`
- [x] Task list 4/5: `file-workers` (54 tasks)
- [x] Task list 5/5: `portal-ui`
- [x] Implementation 1/5: `file-operations` — reviewed and merged (PR #3)
- [x] Implementation 2/5: `jobs-service` — reviewed and merged (PR #3)
- [x] Implementation 3/5: `job-status` — 11 contract tests, Parker reviewed, merged
- [x] Implementation 4/5: `file-workers` — 64 unit tests, Parker reviewed, merged (PR #4)
- [x] Implementation 5/5: `portal-ui` — 27 Vitest tests, Parker reviewed, merged
- [x] Implementation 6: Event Grid integration — real Event Grid for local dev, Azurite, webhook delivery, merged
- [x] Implementation 7: Job History Page — time filters, clear-all, merged
- [x] Implementation 8: Integration testing — Testcontainers (Redis + SQL), pipeline E2E, CI jobs, merged
- [x] Bug bash — 22 of 24 bugs fixed across two rounds
- [x] Security hardening pass
- [x] Observability deep-dive (OpenTelemetry, correlation IDs)
- [x] Playwright E2E tests — 27 tests across 6 spec files
- [x] Demo prep — live demo script, smoke tests, port pinning, Redis TLS fix
- [x] Clean cross-artifact analysis after all features merged
- [x] Squad team formed and exercised for multi-agent implementation
- [x] `.squad/decisions.md` populated with implementation choices

**Final test counts:** 331+ .NET tests (unit + integration + contract + pipeline-e2e), 27 Vitest tests, 27 Playwright E2E tests — **385+ total tests**.

### What You Should Learn

The `specify → clarify → checklist → plan → tasks → Squad implement → review`
pipeline is the complete spec-driven development workflow. By
implementing each feature immediately after specifying it, you:

1. **Validate specs against reality** — if the spec is ambiguous,
   implementation reveals it immediately, not 5 specs later.
2. **Build incrementally** — each merge delivers working code that
   the next feature can build on.
3. **Learn multi-agent orchestration** — Squad splits tasks across
   specialists, logs decisions, and recovers from crashes.
4. **Learn the review workflow** — Quality Gate and API Reviewer
   agents catch issues that raw implementation misses.
5. **Practice cross-artifact analysis** — running `@speckit.analyze`
   after each feature teaches you when specs need updating.

### Spec Kit + Squad: Two Systems, One Pipeline

```
Spec Kit Pipeline           Squad Orchestration
──────────────────           ─────────────────────
constitution                         ┌─ Backend agent
specify → clarify                ┌───┼─ Tester agent
checklist → plan → tasks ──────┼───┼─ Quality agent
                                  └───┼─ Scribe (logs decisions)
                                      └─ Lead (coordinates)
```

Spec Kit owns *specification*. Squad owns *implementation*. The
handoff point is the task list — Spec Kit produces it, Squad
consumes it.

**Self-check** — you understand this phase when you can:
- Run the full 9-step pipeline for a feature without prompting guidance
- Write a clarify prompt that surfaces real ambiguities (not cosmetic ones)
- Interpret a checklist failure and fix the underlying spec, not just the symptom
- Explain why the plan’s ADR document exists and what it prevents
- Use `@speckit.analyze` to catch a cross-spec contradiction
- Hand a task list to Squad and monitor parallel agent execution
- Read `.squad/decisions.md` and trace a decision back to its spec
- Resume a Squad session after a crash
- Explain the difference between Spec Kit agents (specification) and Squad agents (implementation)

**Resource**: [Specification by Example](https://gojko.net/books/specification-by-example/) —
the foundational concept that requirements should be testable, concrete,
and validated before implementation begins

**Resource**: [Architectural Decision Records](https://adr.github.io/) —
a lightweight format for capturing significant architecture decisions
and their context

**Resource**: [FastEndpoints Documentation](https://fast-endpoints.com/) —
the REPR pattern framework used for all API endpoints in this project

**Resource**: [StackExchange.Redis Documentation](https://stackexchange.github.io/StackExchange.Redis/) —
the Redis client used by the Jobs Service

**Resource**: [Squad](https://github.com/bradygaster/squad) —
multi-agent implementation orchestration with parallel execution,
persistent decisions, and crash recovery

**Resource**: [Squad Samples](https://github.com/bradygaster/squad/tree/main/samples) —
eight working examples from beginner to advanced — casting, governance,
streaming, Docker

---

## Phase 6 — Infrastructure Specification and Build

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

- [x] `specs/infra/spec.md` — infrastructure specification (Aspire-managed local dev topology)
- [x] `infra/main.bicep` + modules — Bicep templates for Azure deployment
- [x] .NET Aspire AppHost orchestrating 6 services (Redis, SQL Server, Azurite, API, Workers, Portal)
- [x] VS Code F5 debug configuration
- [x] VS Code devtunnel tasks for Event Grid webhook delivery
- [x] GitHub Actions CI with unit, integration, contract, pipeline-e2e, and Playwright test jobs
- [x] Pre-demo smoke test script

### What You Should Learn

Infrastructure-as-Code is most reliable when it derives from a spec.
The spec captures *intent* ("we need Redis for job state with a 1-hour
TTL"); the Bicep captures *implementation* ("deploy a `Microsoft.Cache/redis`
resource with SKU `C0`"). When requirements change, you update the spec
first, then regenerate or update the Bicep. This is the same
spec-first pattern applied to infrastructure instead of application code.

**Self-check** — you understand this phase when you can:
- Justify each Azure SKU choice against the constitution’s cost discipline rules
- Trace every Bicep resource back to the infrastructure spec section that authorizes it
- Explain the Managed Identity assignments and why connection strings are not in code

**Resource**: [Azure Bicep Documentation](https://learn.microsoft.com/en-us/azure/azure-resource-manager/bicep/overview?tabs=bicep) —
the declarative language for deploying Azure resources

**Resource**: [Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/) —
reference architectures and cloud design patterns

**Resource**: [Azure Pricing Calculator](https://azure.microsoft.com/en-us/pricing/calculator/) —
validate that your SKU selections meet the cost discipline requirements

---

## Phase 7 — Brownfield Evolution

The real test of spec-driven development is evolving an existing
system. In Phase 5 you built a greenfield application. Now you
extend it with new capabilities in a **brownfield** environment —
working with existing code, specs, and architectural decisions.

### Scenario

> The current API only supports write operations (move, create,
> upload, delete) via async jobs. The Portal team needs read
> operations: list files/folders, read file properties, and update
> file properties. The existing API design does not follow REST
> best practices — extend the API surface using proper RESTful
> conventions while preserving the existing async job pattern for
> mutations.

### What Makes This Brownfield

Unlike Phase 5 where you started from scratch, this phase requires:

- Working within an **existing codebase** with established patterns
- Maintaining **backward compatibility** with the 4 existing endpoints
- Updating **existing specs** (system.md, constitution) to accommodate
  new capabilities
- Resolving **design tensions** between the existing job-based pattern
  and new synchronous read operations

### New Operations to Add

| Operation | HTTP Method | Endpoint Pattern | Sync/Async |
| --------- | ----------- | ---------------- | ---------- |
| List files/folders | TBD | TBD | TBD |
| List files/folders in directory | TBD | TBD | TBD |
| Read file properties | TBD | TBD | TBD |
| Update file properties | TBD | TBD | TBD |

> **Note**: The HTTP methods, endpoint patterns, and sync/async
> decisions are intentionally left as TBD. These are design decisions
> that MUST be resolved through the Spec Kit pipeline — specify the
> new operations, clarify ambiguities, validate with checklists.
> The spec will determine whether reads should be synchronous GET
> endpoints or go through the async job pattern.

### Steps

1. **Assess the current system**: Run `@speckit.analyze` on the
   existing spec suite. Identify where the new operations fit in
   the architecture.

2. **Update `specs/system.md`**: Add the new operations to the
   supported operations list. Update the API surface summary. Decide
   whether new actors or component boundaries are needed.

3. **Update `specs/constitution.md`**: If the REST API design
   principles need to be formalized (e.g., resource-oriented URLs,
   proper HTTP verb usage), add them as constitution rules.

4. **Create or update feature specs**: Run the full Spec Kit pipeline
   (`specify → clarify → checklist → plan → tasks`) for each new
   operation or group of operations.

5. **Implement**: Generate code from the new specs. The implementation
   must coexist with the existing 4 operation endpoints.

6. **Review**: Run `@quality-engineer` and `@principal-engineer`
   to validate the new code against both new and existing specs.

7. **Cross-artifact analysis**: Run `@speckit.analyze` across the
   entire spec suite (old + new) to verify consistency.

### Design Questions to Resolve in Specs

These questions MUST be answered through the specification pipeline,
not ad hoc:

- Should read operations (list, get properties) be synchronous
  or go through the job pattern?
- Should the existing mutating endpoints be refactored to follow
  REST conventions (e.g., `DELETE /api/files/{path}` instead of
  `POST /api/files/delete`)?
- How should directory listing handle pagination?
- What properties does a file/folder have, and which are mutable?
- Should the update endpoint use `PUT` (full replace) or `PATCH`
  (partial update)?
- How do the new operations interact with the existing Jobs Service
  and event system?

### Deliverables

> **What actually happened**: The original Phase 7 scenario (adding REST
> read operations) was deferred. Instead, brownfield evolution was
> demonstrated through three features that extended the existing system:
> Event Grid integration (Feature 6), Job History Page (Feature 7), and
> Integration Testing (Feature 8). These required working within the
> established codebase, updating existing specs, and resolving design
> tensions — the core brownfield skills this phase was designed to teach.

- [x] Extended system with Event Grid integration for real local dev event delivery
- [x] Added Job History Page with time filters and clear-all to Portal SPA
- [x] Built full integration test suite (US1-US9) with Testcontainers
- [x] Updated specs and architecture docs to accommodate new capabilities
- [ ] REST read operations (list, get properties, update) — deferred
- [ ] Updated `specs/constitution.md` with REST design rules — deferred
- [x] All existing acceptance scenarios still passing (no regressions)

### What You Should Learn

Brownfield evolution is where spec-driven development proves its
value most clearly:

1. **Specs as change documentation** — updating a spec shows exactly
   what changed and why, without reading code diffs.
2. **Backward compatibility verification** — `@speckit.analyze`
   catches contradictions between old and new specs before code is
   written.
3. **Design debt surfaces in specs** — if the existing API doesn't
   follow REST best practices, the spec review process makes this
   visible and forces an explicit decision about whether to fix it.
4. **Team collaboration** — when multiple team members work on
   brownfield changes, specs prevent conflicting assumptions.

**Resource**: [RESTful Web APIs](https://www.oreilly.com/library/view/restful-web-apis/9781449359713/) —
principles for designing resource-oriented HTTP APIs

**Resource**: [Building Evolutionary Architectures](https://www.oreilly.com/library/view/building-evolutionary-architectures/9781492097532/) —
principles for designing systems that support guided, incremental change

**Self-check** — you understand this phase when you can:
- Identify a design tension in the existing API and articulate it as a spec change
- Update system.md without breaking existing feature specs
- Run `@speckit.analyze` across old + new specs and resolve all findings
- Explain the difference between greenfield and brownfield spec workflows
- Make a defensible REST design decision through the spec pipeline (not ad hoc)

**Resource**: [Microsoft REST API Guidelines](https://github.com/microsoft/api-guidelines) —
Microsoft's internal API design standards for resource naming, versioning, and error handling

**Resource**: [Azure Cloud Design Patterns](https://learn.microsoft.com/en-us/azure/architecture/patterns/) —
the full catalog of cloud patterns including async request-reply, CQRS, and event sourcing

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
  implement → review` pipeline without guidance
* Checklists catch requirement gaps before implementation begins
* Cross-artifact analysis catches inconsistencies between features
* You understand when to re-run which pipeline step after a change
* Custom agents provide meaningful review feedback on generated code

**Application Completeness**
* All eight features are implemented, reviewed, and merged (119 commits, 12 PRs)
* Infrastructure is orchestrated via .NET Aspire (local) with Bicep templates (Azure)
* Brownfield evolution demonstrated through Features 6–8 (existing codebase extensions)
* 385+ tests across all layers (331+ .NET, 27 Vitest, 27 Playwright)

**Process Quality**
* Every line of code traces to a spec requirement
* Architecture remains consistent across all layers
* Costs stay within the constitution's SKU baseline
* The system can evolve via spec updates rather than ad-hoc code changes

---

# 10. Expected Timeline

This plan is designed to be completed in **1–2 working days** with
AI assistance. The pace is fast by design — spec-driven development
with Copilot agents eliminates the manual bottlenecks that make
traditional specification work slow.

| Time Block | Phases | Focus |
| ---------- | ------ | ----- |
| Morning Day 1 | 0–2 | Environment setup, constitution, create core agents |
| Midday Day 1 | 3–4 | System specification, event specifications |
| Afternoon Day 1 | 5 (features 1–3) | File operations, jobs service, job status — full pipeline + implement per feature |
| Morning Day 2 | 5 (features 4–5) | File workers, portal UI — full pipeline + implement per feature |
| Midday Day 2 | 6 | Infrastructure spec + Bicep generation |
| Afternoon Day 2 | 7 | Brownfield evolution — extend APIs with REST operations |

> **Pacing tip**: Each feature pipeline (specify → clarify → checklist →
> plan → tasks → implement → review) takes roughly 30–60 minutes with
> Copilot assistance. The first feature takes longest as you learn the
> workflow; subsequent features accelerate as patterns become familiar.

---

# 11. Guiding Principle

> The specification is the source of truth.
> Code is a generated artifact.
> The pipeline validates both.

---

# End of Document

# Spec-Driven Development Learning Plan

## Portal Job Processing System (GitHub Spec Kit + Copilot)

---

# 1. Purpose

This document defines the learning and implementation plan for building a **portal-based job processing system** using:

* **GitHub Spec Kit**
* **GitHub Copilot (multi-agent workflow)**
* **C# 10**
* **Azure Functions**
* **React SPA**
* **Azure Event Grid**
* **Redis job state**
* **Azure SQL persistence**

The objective is to learn **spec-driven development** by building a real system end-to-end using AI-assisted engineering workflows.

---

# 2. Target Architecture

## Event-Driven Model

```
React SPA (Portal)
        │
        ▼
Web API (HTTP)
        │
        ▼
Azure Event Grid Topic
        │
        ▼
Azure Function (Event Trigger)
        │
        ├── Process Job
        ├── Persist to SQL
        └── Update Job Status (Redis)
        │
        ▼
Status API
        │
        ▼
Notifications UI
```

---

## Architectural Principles

* Command/Processing separation
* Event-first design
* Loose coupling
* Idempotent processing
* Cheapest Azure SKUs possible
* Specs drive implementation

---

# 3. Technology Stack

| Layer       | Technology                         |
| ----------- | ---------------------------------- |
| Frontend    | React SPA                          |
| API         | Azure Functions (HTTP)             |
| Messaging   | Azure Event Grid                   |
| Worker      | Azure Functions (EventGridTrigger) |
| Cache       | Azure Redis Basic C0               |
| Database    | Azure SQL Serverless               |
| Infra       | Bicep                              |
| Language    | C# 10                              |
| Dev Tooling | VS Code + Copilot                  |
| Methodology | Spec Kit                           |

---

# 4. Repository Structure

```
portal-app/
│
├── docs/
│   └── learning-plan.md
│
├── specs/
│   ├── system.md
│   ├── events/
│   ├── api/
│   ├── worker/
│   └── portal/
│
├── agents/
│
├── backend/
│   └── api-functions/
│
├── worker/
│
├── portal/
│
└── infra/
```

---

# 5. Learning Objectives

By completing this project you should be able to:

* Design systems using specifications first
* Use Copilot as coordinated engineering agents
* Build event-driven Azure architectures
* Implement idempotent serverless processing
* Evolve systems through spec changes rather than rewrites

---

# 6. Development Philosophy

### Core Rule

> Humans define intent.
> Specs define contracts.
> Agents implement code.
> Humans approve outcomes.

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
* .NET SDK (C#10 compatible)

### Outcome

Developer environment ready for spec-driven workflow.

---

## Phase 1 — System Specification

Create:

```
specs/system.md
```

Define:

* system purpose
* actors
* workflow
* architectural constraints
* event-driven flow

### Deliverable

A human-authored architecture description.

---

## Phase 2 — Event Specifications

Create event contracts.

```
specs/events/
```

Required events:

* `JobCreated`
* `JobCompleted`
* `JobFailed`

Example structure:

```
Event Name
Source
Payload
Delivery Guarantees
Versioning Strategy
```

### Outcome

Events become the primary integration boundary.

---

## Phase 3 — Feature Specifications

Create vertical feature specs.

```
specs/api/job-api.spec.md
specs/worker/job-processor.spec.md
specs/api/job-status.spec.md
specs/portal/notifications.spec.md
```

Each spec defines:

* responsibilities
* inputs/outputs
* constraints
* non-functional requirements

No implementation details allowed.

---

## Phase 4 — Copilot Agent Setup

Create agent definitions:

```
agents/
```

### Required Agents

#### Principal Engineer

* validates architecture
* enforces boundaries
* reviews specs

#### API Engineer

* builds HTTP endpoints
* publishes events

#### Worker Engineer

* processes Event Grid events
* updates SQL + Redis

#### React Engineer

* builds SPA features
* implements polling/notifications

#### C# Quality Engineer

* enforces async correctness
* DI patterns
* idempotency

---

## Phase 5 — Spec → Code Workflow

For each feature:

1. Principal Engineer reviews spec
2. Implementation agent generates code
3. Quality agent reviews output
4. Human approves and commits

### Workflow Loop

```
Spec → Review → Generate → Review → Commit
```

---

## Phase 6 — Infrastructure as Specification

Create:

```
infra/infra.spec.md
```

Define Azure resources:

| Service    | SKU          |
| ---------- | ------------ |
| Functions  | Consumption  |
| Event Grid | Custom Topic |
| Redis      | Basic C0     |
| SQL        | Serverless   |
| Storage    | Standard LRS |

Agents generate Bicep templates from infra spec.

---

## Phase 7 — Implementation Order

Build strictly in this sequence:

1. Event specs
2. Infrastructure
3. Job Creation API
4. Event Grid publishing
5. Worker Function
6. SQL persistence
7. Job Status API
8. React notifications component

---

## Phase 8 — System Evolution Exercise

Modify requirements:

Example:

> Replace polling with push notifications.

Update specs only.

Allow agents to refactor implementation.

Goal: experience spec-driven evolution.

---

# 8. Copilot Prompt Pattern

Always structure prompts as:

```
Context:
<spec content>

Task:
<what agent must do>

Constraints:
- C# 10
- Azure Functions
- Event Grid architecture
- cheapest Azure SKU
```

---

# 9. Success Criteria

The project is successful when:

* Features originate from specs
* Agents can regenerate components safely
* Architecture remains consistent
* Costs remain minimal
* System evolves via specification updates

---

# 10. Expected Timeline

| Week | Focus                     |
| ---- | ------------------------- |
| 1    | Specs + agents            |
| 2    | API + events              |
| 3    | Worker processing         |
| 4    | Portal UI                 |
| 5    | Refactor via spec changes |

---

# 11. Guiding Principle

> The specification is the source of truth.
> Code is a generated artifact.

---

# End of Document

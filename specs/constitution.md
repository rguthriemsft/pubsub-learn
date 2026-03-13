# Portal Job Processing System — Engineering Constitution

## 1. Authority of Specifications

1.1. Specifications are the single source of truth for system behavior,
contracts, and architectural decisions.

1.2. All implementation artifacts — code, infrastructure templates,
configuration — MUST conform to the governing specification.

1.3. No behavioral change to the system MAY be implemented without a
corresponding specification change approved first.

1.4. When a conflict exists between code and specification, the
specification is authoritative. Code MUST be corrected to match.

1.5. Specifications MUST be stored in the `specs/` directory tree and
MUST NOT be embedded in source code, comments, or external wikis.

## 2. Specification Types

The following specification categories are REQUIRED. Each category has a
defined purpose and storage location.

### 2.1. System Specification

- File: `specs/system.md`
- Defines: system purpose, actors, high-level workflow, architectural
  constraints, technology stack, and cross-cutting concerns.
- Exactly one system specification MUST exist at all times.

### 2.2. Event Specifications

- Directory: `specs/events/`
- One file per event type (e.g., `specs/events/job-created.md`).
- Each event specification MUST define: event name, source, payload
  schema, delivery guarantees, idempotency key, and versioning
  strategy.

### 2.3. Feature Specifications

- Directory: `specs/api/`, `specs/worker/`, `specs/portal/`
- Each feature specification MUST define: responsibilities,
  inputs/outputs, constraints, acceptance scenarios, and
  non-functional requirements.
- Feature specifications MUST NOT contain implementation details.

### 2.4. Infrastructure Specifications

- File: `specs/infra/spec.md` or directory `specs/infra/`
- MUST define: Azure resources, SKU selections with cost
  justification, scaling assumptions, and deployment topology.
- All Bicep templates MUST be derived from this specification.

### 2.5. Agent Definitions

- Directory: `.github/agents/`
- Each agent definition MUST declare: name, bounded responsibility,
  input specifications consumed, output artifacts produced, and
  constraints the agent MUST NOT violate.

## 3. Domain Terminology

3.1. **File**: Throughout all specifications, _file_ is a generic
term that refers to either a file or a folder unless explicitly
stated otherwise. Operations such as `move` and `delete` apply
equally to files and folders.

3.2. Specifications MUST use the canonical operation names defined
in the system specification. Operation names MUST NOT include
redundant type suffixes (e.g., use `move`, not `move-file` or
`move-folder`).

## 4. Event-Driven Principles

4.1. Events represent facts about state changes that have already
occurred. Events MUST NOT be used as commands or remote procedure
calls.

4.2. Event names MUST use past-tense verbs (e.g., `JobCreated`,
`JobStarted`, `JobCompleted`, `JobFailed`).

4.3. Event producers MUST NOT have knowledge of or dependencies on
event consumers. Producers publish; consumers subscribe independently.

4.4. Every event type MUST define a schema. Schema changes MUST follow
the versioning strategy defined in Section 8.3.

4.5. All event consumers MUST be idempotent. Processing the same event
more than once MUST produce the same observable outcome. The
idempotency key is defined by each feature specification — it MAY be
the Event Grid envelope `id` or a domain-specific key (e.g., `jobId`)
depending on the deduplication semantics required. The feature
specification MUST document which key is used and why.

4.6. Event payloads MUST be self-contained. Consumers MUST NOT require
out-of-band lookups to interpret an event's core meaning.

4.7. Events MUST include the following metadata fields: `id`
(globally unique), `eventType`, `subject`, `eventTime` (ISO 8601),
and `dataVersion`. The `id` field corresponds to the Event Grid
standard schema's top-level `id` property.

## 5. Agent Governance

5.1. Each agent MUST have a bounded, non-overlapping responsibility
declared in its agent definition file.

5.2. Agents MUST NOT redefine, extend, or contradict architectural
decisions established in the system specification or this
constitution.

5.3. The Principal Engineer agent MUST validate all agent outputs
against the governing specification before code is eligible for
human review.

5.4. No agent-generated code MAY be merged without explicit human
approval.

5.5. Agents MUST operate only within the scope of the specification
they are assigned. An agent MUST NOT modify files outside its
declared output boundaries.

5.6. Agent definitions MUST declare which specifications they consume
as input and which artifacts they produce as output.

### 5.7. Required Agents

The following agents MUST be defined:

| Agent                   | Responsibility                                     |
| ----------------------- | -------------------------------------------------- |
| Principal Engineer      | Validates architecture, enforces boundaries,        |
|                         | reviews specifications and agent outputs            |
| API Engineer            | Implements HTTP endpoints, publishes events          |
| Worker Engineer         | Processes Event Grid events, updates SQL and Redis   |
| React Engineer          | Builds SPA features, implements status polling       |
| C# Quality Engineer     | Enforces async correctness, DI patterns,            |
|                         | idempotency, and code quality standards              |

## 6. Implementation Rules

### 6.1. Async-First Design

All I/O-bound operations in C# MUST use `async`/`await`. Synchronous
blocking calls (`Task.Wait()`, `Task.Result`, `.GetAwaiter().GetResult()`)
are prohibited in production code.

### 6.2. Dependency Injection

All Azure Functions projects MUST use the built-in dependency injection
framework. Services MUST be registered with appropriate lifetimes
(Singleton, Scoped, Transient) and MUST NOT instantiate dependencies
directly.

### 6.3. Retry-Safe Handlers

All event handlers and HTTP endpoints MUST be designed to tolerate
retries safely. This requires:

- Idempotent write operations (use upsert patterns or idempotency keys).
- No side effects that cannot be repeated (e.g., duplicate
  notifications MUST be suppressed).

### 6.4. Observability

6.4.1. All components MUST use OpenTelemetry for logging, tracing, and
metrics. The Aspire ServiceDefaults project provides the standard
configuration via `AddServiceDefaults()`. All new projects MUST call
this method during host setup.

6.4.2. All Azure Functions MUST emit structured log entries using
`ILogger` with semantic message templates.

6.4.3. All cross-service operations MUST propagate correlation
identifiers.

6.4.4. Key business operations MUST record duration metrics.

6.4.5. Error conditions MUST be logged with sufficient context for
diagnosis without access to the runtime environment.

6.4.6. Local development MUST use the Aspire Dashboard for trace
visualization, log aggregation, and metrics. Production deployments
MUST export telemetry to Azure Monitor via OTLP.

### 6.5. Code Standards

- Target framework: .NET 10.
- Nullable reference types MUST be enabled.
- All public API surfaces MUST include XML documentation comments.
- Magic strings and numbers are prohibited; use constants or
  configuration.

### 6.6. Frontend Standards

6.6.1. The Portal SPA MUST use React as the UI framework and Microsoft
Fluent UI React v9 (`@fluentui/react-components`) as the component
library.

6.6.2. All UI elements MUST use Fluent UI components. Custom HTML
elements or third-party UI component libraries MUST NOT be used when
a Fluent UI equivalent exists.

6.6.3. Fluent UI Storybook (https://storybooks.fluentui.dev/react/)
is the authoritative reference for component APIs and usage patterns.

6.6.4. Theme tokens from `@fluentui/react-theme` MUST be used for
colors, spacing, and typography. Hardcoded CSS values for these
properties are prohibited.

6.6.5. The Portal UI MUST adopt the Azure Portal design system
aesthetic: dark sidebar navigation, breadcrumb headers, data grids
for tabular content, and neutral/cool color palettes. All visual
styling MUST use Fluent UI theme tokens — no custom CSS overrides
for colors, spacing, or typography.

## 7. Azure Cost Discipline

7.1. All Azure services MUST use consumption-based or serverless SKUs
unless a written justification exists in the infrastructure
specification.

7.2. The following SKU selections are the baseline and MUST NOT be
exceeded without documented justification:

| Service         | Required SKU       | Justification Required To Exceed |
| --------------- | ------------------ | -------------------------------- |
| Azure Functions | Consumption Plan   | Yes                              |
| Event Grid      | Custom Topic       | Yes                              |
| Redis Cache     | Basic C0           | Yes                              |
| Azure SQL       | Serverless         | Yes                              |
| Storage Account | Standard LRS       | Yes                              |

7.3. Always-on services (e.g., Premium Functions, Standard Redis) MUST
NOT be provisioned unless the infrastructure specification documents
the workload characteristics that require them.

### 7.6. Local Development Parity

7.6.1. Local development MUST use containerized equivalents of Azure
services managed by .NET Aspire. The Aspire AppHost is the single
entry point for local development and orchestrates all dependencies.

7.6.2. Local service substitutions:

| Azure Service       | Local Container                      |
| ------------------- | ------------------------------------ |
| Azure Cache for Redis | Redis container (Aspire-managed)   |
| Azure SQL Database  | SQL Server container (Aspire-managed)|

7.6.3. Connection strings for containerized services are injected by
Aspire via `WithReference()`. Application code MUST NOT contain
environment-specific connection strings.

7.4. All Bicep templates MUST include comments referencing the
infrastructure specification section that authorizes each resource and
SKU.

7.5. Scaling assumptions (expected throughput, concurrency, storage
growth) MUST be documented in the infrastructure specification.

## 8. Change Management

### 8.1. Specification-First Workflow

All changes MUST follow this sequence:

1. Specification is created or amended.
2. Specification change is reviewed and approved.
3. Implementation is generated or modified to conform.
4. Implementation is reviewed against the specification.
5. Human approves and merges.

No implementation change MAY precede its specification change.

### 8.4. YOLO Prohibition

8.4.1. The phrases "YOLO", "just build it", "skip the spec", or any
equivalent instruction — whether from a human or an agent — MUST NOT
override the spec-first mandate established in §8.1.

8.4.2. When an agent receives an instruction to implement without a
specification, the agent MUST halt and respond with: "Constitution §8.4
requires a specification before implementation. Please provide or
approve a spec first."

8.4.3. This rule exists because Feature 5 (Portal UI) was implemented
before its specification, resulting in 11 critical findings on first
review, a post-hoc spec that documented mistakes rather than preventing
them, and a 40% increase in total effort compared to spec-first
features. The cost of skipping the spec is always higher than writing
it.

8.4.4. If genuine urgency requires deviating from the spec-first
workflow, the human MUST explicitly document the justification in the
PR description AND acknowledge that a spec MUST be written and the
implementation reviewed against it before merge. This is a controlled
exception, not a blanket override.

### 8.2. Breaking Changes

A breaking change is any modification that alters:

- An event schema in a non-additive way.
- A public API contract (request/response shape, status codes).
- Infrastructure topology or resource dependencies.

Breaking changes MUST:

- Be documented in the specification with a migration path.
- Increment the major version of the affected specification.
- Provide a deprecation period for consumers where feasible.

### 8.3. Event Versioning Strategy

- Event schemas MUST carry a `dataVersion` field.
- Additive changes (new optional fields) increment the minor version.
- Non-backward-compatible changes increment the major version and
  MUST introduce a new event type name (e.g., `JobCreated.v2`).
- Consumers MUST tolerate unknown fields in event payloads.
- Producer and consumer MUST NOT be deployed simultaneously with
  incompatible schema expectations.

## 9. Repository Structure

The following directory layout is REQUIRED. Additional directories MAY
be added but MUST NOT conflict with this structure.

```
pubsub-learn/
├── specs/                          # Specifications (source of truth)
│   ├── constitution.md             # This document
│   ├── system.md                   # System specification
│   ├── infra/
│   │   └── spec.md                 # Infrastructure specification
│   ├── events/                     # Event specifications
│   │   ├── job-created.md
│   │   ├── job-started.md
│   │   ├── job-completed.md
│   │   └── job-failed.md
│   ├── api/                        # API feature specifications
│   │   ├── file-operations.spec.md
│   │   ├── jobs-service.spec.md
│   │   └── job-status.spec.md
│   ├── worker/                     # Worker feature specifications
│   │   └── file-workers.spec.md
│   └── portal/                     # Portal feature specifications
│       └── spec.md
├── aspire/                         # .NET Aspire orchestration
│   ├── AppHost/                    # Aspire AppHost project
│   └── ServiceDefaults/            # Shared service defaults
├── backend/
│   ├── api/                        # ASP.NET Web API + FastEndpoints
│   └── workers/                    # Event-triggered Azure Functions
├── shared/                         # Shared libraries (JobsService)
├── portal/                         # React SPA
├── infra/                          # Bicep templates and SQL scripts
├── scripts/                        # Development and demo scripts
├── tests/
│   ├── contract/                   # Contract validation tests
│   ├── e2e/                        # End-to-end Playwright tests
│   ├── integration/                # Integration tests
│   └── unit/                       # Unit tests
├── docs/                           # Documentation and guides
└── .squad/                         # Squad AI team configuration
```

9.1. Specifications and source code MUST remain in separate directory
trees. No specification file MAY reside inside `backend/`, `shared/`,
`portal/`, `infra/`, or `aspire/`.

9.2. Each Bicep template in `infra/` MUST reference the infrastructure
specification section that authorizes it.

## 10. Testing Expectations

### 10.1. Contract Validation

Every public API endpoint and event schema MUST have contract tests
that validate:

- Request/response shapes conform to the specification.
- Event payloads conform to the declared schema.
- HTTP status codes match documented behavior.

### 10.2. Event Handler Tests

Every event handler MUST have tests that verify:

- Correct processing of a valid event.
- Idempotent behavior when the same event is processed twice.
- Graceful handling of malformed or unknown event types.

### 10.3. API Boundary Tests

HTTP API boundary tests MUST cover:

- Input validation and error response shapes.
- Content negotiation (JSON required).

### 10.4. Infrastructure Tests

Bicep templates SHOULD be validated using `az bicep build` and
`what-if` deployments before merge.

### 10.5. Test Location

All tests MUST reside in the `tests/` directory tree, organized by
test type (`contract/`, `e2e/`, `integration/`, `unit/`).

## 11. AI Collaboration Model

11.1. Humans define intent by authoring and approving specifications.

11.2. Agents generate implementation artifacts (code, templates,
configuration) based on approved specifications.

11.3. Humans review, approve, and own all generated outcomes. Agent
output is a draft until human approval.

11.4. No agent MAY commit directly to a protected branch. All
agent-generated changes MUST go through the standard review workflow.

11.5. When an agent encounters ambiguity in a specification, it MUST
halt and request clarification rather than making assumptions.

11.6. The prompting pattern for agent interactions MUST follow this
structure:

```
Context:
  <specification content>

Task:
  <what the agent must produce>

Constraints:
  - C# / .NET 10
  - ASP.NET Web API + FastEndpoints (API layer)
  - Azure Functions (worker layer)
  - Event Grid architecture
  - Cheapest Azure SKU
  - Conform to constitution
```

### 11.7. Task Completion Discipline

11.7.1. Squad agents MUST NOT skip, defer, or partially complete tasks
from an approved task list without explicit human approval.

11.7.2. When a task cannot be completed as specified, the agent MUST
stop and ask the human for clarification or a scope decision. Silently
dropping tasks is prohibited.

11.7.3. If an agent determines a task is unnecessary or redundant, it
MUST document the reasoning and request human confirmation before
skipping it.

## 12. Governance

12.1. This constitution supersedes all other engineering practices,
conventions, and informal agreements within this repository.

12.2. All specification reviews and code reviews MUST verify compliance
with this constitution.

12.3. Amendments to this constitution MUST:

- Be proposed as a specification change.
- Document the rationale for the amendment.
- Include a migration plan for any existing artifacts affected.
- Be approved by a human principal engineer.

12.4. Version changes follow semantic versioning:

- MAJOR: Removal or redefinition of a principle or governance rule.
- MINOR: Addition of a new section or material expansion of existing
  guidance.
- PATCH: Clarifications, wording improvements, or non-semantic
  refinements.

12.5. Complexity MUST be justified. Any deviation from the defaults
established in this constitution (SKUs, patterns, structure) MUST
include a written justification in the relevant specification.

**Version**: 1.4.0 | **Ratified**: 2026-02-28 | **Last Amended**: 2026-03-13

### Amendment Log — 1.4.0

- **§9**: Updated directory tree to reflect actual repository structure.
  Added `aspire/`, `shared/`, `scripts/`, `.squad/` directories. Moved
  `worker/` to `backend/workers/`. Added `e2e/` to `tests/`.
- **§9.1**: Updated exclusion list to include `shared/` and `aspire/`.
- **§10.5**: Added `e2e/` as a recognized test directory type.
- **Rationale**: Directory tree was outdated since the introduction of
  Aspire orchestration, shared libraries, and E2E Playwright tests.
  These are structural corrections, not policy changes.

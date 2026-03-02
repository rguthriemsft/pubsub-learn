<!--
  Sync Impact Report
  ===================
  Version change: 0.0.0 (template) → 1.0.0
  Modified principles: N/A (initial creation)
  Added sections:
    - I. Specification Authority
    - II. Event-Driven Design
    - III. Contract-First Development
    - IV. Agent-Bounded Governance
    - V. Async-First & Observability
    - VI. Azure Cost Discipline
    - VII. Spec-First Change Management
    - Implementation Rules
    - Testing Expectations
    - AI Collaboration Model
    - Repository Structure
  Removed sections: None
  Templates requiring updates:
    - .specify/templates/plan-template.md — ✅ compatible (Constitution Check section present)
    - .specify/templates/spec-template.md — ✅ compatible (requirements/scenarios align)
    - .specify/templates/tasks-template.md — ✅ compatible (phase structure aligns)
  Follow-up TODOs: None
-->

# Portal Job Processing System Constitution

## Core Principles

### I. Specification Authority
Specifications are the single source of truth. All code, infrastructure, and
configuration MUST conform to governing specifications. No behavioral change
MAY be implemented without a corresponding spec change approved first. When
conflict exists between code and spec, the spec is authoritative.

### II. Event-Driven Design
Events represent facts (past-tense state changes), not commands. Producers
MUST NOT depend on consumers. All event consumers MUST be idempotent. Event
schemas MUST carry a `dataVersion` field and follow the versioning strategy
in the full constitution at `specs/constitution.md` Section 7.3.

### III. Contract-First Development
Feature specs define responsibilities, inputs/outputs, constraints, and
acceptance scenarios. Feature specs MUST NOT contain implementation details.
Event specs define schema, delivery guarantees, and idempotency keys. All
public APIs and event schemas MUST have contract tests.

### IV. Agent-Bounded Governance
Each agent has a bounded, non-overlapping responsibility. Agents MUST NOT
redefine architecture. The Principal Engineer agent validates all outputs.
No agent-generated code MAY be merged without human approval. Agents MUST
halt on ambiguity and request clarification.

### V. Async-First and Observability
All I/O-bound C# operations MUST use async/await. Synchronous blocking is
prohibited. All functions MUST emit structured logs via ILogger. Cross-service
operations MUST propagate correlation identifiers. Dependency injection is
required; direct instantiation is prohibited.

### VI. Azure Cost Discipline
All services MUST use consumption/serverless SKUs unless justified in the
infrastructure specification. Baseline: Functions Consumption, Event Grid
Custom Topic, Redis Basic C0, SQL Serverless, Storage Standard LRS. Always-on
services require documented workload justification.

### VII. Spec-First Change Management
All changes follow: Spec → Review → Implement → Review → Approve. Breaking
changes MUST document migration paths, increment major version, and provide
deprecation periods. No implementation change MAY precede its spec change.

## Implementation Rules

- Target: .NET 10. Nullable reference types MUST be enabled.
- Retry-safe handlers: upsert patterns, idempotency keys, no unrepeatable side effects.
- XML documentation on all public API surfaces.
- No magic strings or numbers; use constants or configuration.
- Bicep templates MUST reference the infrastructure spec section authorizing each resource.

## Testing Expectations

- Contract tests for all API endpoints and event schemas.
- Event handler tests: valid processing, idempotency, malformed input.
- API boundary tests: auth, input validation, error shapes.
- All tests reside in `tests/` (contract/, integration/, unit/).

## AI Collaboration Model

- Humans define intent (author and approve specs).
- Agents generate implementation from approved specs.
- Humans own all outcomes; agent output is draft until approved.
- No agent commits directly to protected branches.

## Repository Structure

Specifications in `specs/`, agents in `.github/agents/`, source in `backend/`,
`worker/`, `portal/`, `infra/`. No spec file MAY reside inside source
directories. Full layout defined in `specs/constitution.md` Section 8.

## Governance

This constitution supersedes all other practices in this repository. All reviews
MUST verify compliance. Amendments require proposal, rationale, migration plan,
and human principal engineer approval. Complexity MUST be justified.
See `specs/constitution.md` for the full authoritative document.

**Version**: 1.0.0 | **Ratified**: 2026-02-28 | **Last Amended**: 2026-02-28

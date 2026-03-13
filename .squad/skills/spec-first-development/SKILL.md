---
name: "spec-first-development"
description: "The spec-first development methodology enforced by this project's constitution"
domain: "process"
confidence: "high"
source: "earned"
---

## Context

This project enforces spec-first development via its constitution (§8.1).
No implementation change may precede its specification change. This skill
documents the pipeline, the enforcement mechanisms, and the consequences
of violating it (backed by real data from this project).

## Patterns

### The Spec Kit Pipeline

Every feature follows this ordered pipeline:

1. **specify** — Write the spec (`specs/{domain}/{feature}.spec.md`)
2. **clarify** — Ask targeted questions about underspecified areas
3. **checklist** — Generate a custom checklist for the feature
4. **plan** — Create design artifacts (ADRs, contracts, data models)
5. **tasks** — Generate dependency-ordered tasks
6. **implement** — Execute the tasks
7. **review** — Parker (quality gate agent) reviews against the spec

**⚠️ Routing rule:** All `speckit.*` tool invocations MUST go through the
Squad Coordinator (who has the `skill` tool). Spawned agents cannot invoke
speckit tools directly. See `.squad/skills/speckit-pipeline/SKILL.md` for
the full invocation workflow.

### Spec Structure

```markdown
# Feature Name

## Overview
What the feature does and why.

## Endpoints / Components / Modules
Detailed specification of each piece.

## Validation Rules
What inputs are accepted/rejected.

## Error Handling
How errors are communicated.

## Non-Functional Requirements
Performance, security, observability constraints.
```

### Enforcement Mechanisms

1. **CI Gate** (`.github/workflows/ci.yml` — Job 0): If files in `backend/` or `portal/`
   change, at least one file in `specs/` must also change. Fail the build otherwise.

2. **PR Template** (`.github/PULL_REQUEST_TEMPLATE.md`): Checklist requiring:
   - Spec exists and was written before implementation
   - Parker has reviewed
   - Constitution section cited

3. **Constitution §8.4** (YOLO Prohibition): Agents MUST refuse to implement
   without a specification. No exceptions. If a human says "YOLO", agents must
   push back and insist on a spec first.

### The Data

From this project's history:
- **Spec-first features** (1-4): ~2.5 hours each, ≤3 critical issues per review
- **YOLO feature** (5): ~6 hours, 11 critical issues on first review
- **Cost of skipping**: 2.4x longer, 3.7x more defects

## Examples

### Good: Feature 3 (Jobs Service)
```
specs/api/jobs-service/spec.md        ← Written first
specs/api/jobs-service/plan.md        ← Design decisions
specs/api/jobs-service/tasks.md       ← 70 ordered tasks
shared/JobsService/                   ← Built from tasks
tests/unit/Workers/                   ← Tests match spec
```

### Bad: Feature 5 (Portal UI)
```
portal/src/                           ← Built first (23:16)
specs/portal/spec.md                  ← Written AFTER (23:27)
                                      ← 11 criticals on review
```

## Anti-Patterns

- **YOLO mode** — Building before specifying. Constitution §8.4 explicitly prohibits this.
- **Post-hoc specs** — Writing a spec to document what was already built. The spec drives design; it doesn't describe implementation.
- **Spec-as-documentation** — Specs that just describe the code. Good specs define behavior, validation rules, and error handling independent of implementation.
- **Skipping Parker** — Every feature must be reviewed by the quality gate agent. Skipping it defeats the purpose of spec-first.

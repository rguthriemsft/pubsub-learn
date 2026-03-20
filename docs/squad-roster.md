---
post_title: Squad Roster
author1: Richard Guthrie
post_slug: squad-roster
microsoft_alias: riguthri
featured_image: ""
categories: []
tags: [squad, team]
ai_note: Generated with GitHub Copilot
summary: The full squad roster with roles and responsibilities for the Portal Job Processing System.
post_date: 2026-03-20
---

## 🚀 The Squad

Portal job processing system — C#/.NET 10, FastEndpoints, Azure Event Grid, Redis, Azure SQL

| Icon | Member | Role | Responsibilities |
|------|--------|------|-----------------|
| 👑 | **Ripley** | Lead | Architecture, system design, scope & priorities, trade-offs, issue triage |
| 📋 | **Ash** | Spec Writer | Feature specs, implementation plans, Spec Kit pipeline, spec refinement |
| 🔍 | **Dallas** | API Reviewer | Endpoint review, HTTP semantics, FastEndpoints validation, API contracts |
| 💻 | **Lambert** | C# Expert | Async patterns, DI, EF Core, .NET best practices, code implementation |
| 🛡️ | **Parker** | Quality Gate | Security, performance, edge cases, brutal final code review |
| 🏗️ | **Kane** | Platform Engineer | .NET Aspire, Docker, Azurite, SQL init, local dev orchestration |
| 🚀 | **Hicks** | DevOps Engineer | GitHub Actions, Azure Bicep, CI/CD, dev tunnels, PR automation |
| 🎨 | **Hudson** | React Frontend | React components, TypeScript, SPA, accessibility, frontend testing |
| ⚡ | **Bishop** | Worker Engineer | Azure Functions, event handlers, background processing, idempotency |
| 📝 | **Scribe** | Session Logger | Automatic session logging (silent — always in background) |
| 🤖 | **@copilot** | Coding Agent | Bug fixes, tests, lint fixes, dependency updates, small features |

## Charter Summaries

### 👑 Ripley — Lead

> *Pressure-tested decisions. Architecture clarity. No hand-waving.*

Ripley owns architecture decisions, system design review, and consensus building across the team. She requires evidence — benchmarks, specs, prior art — for non-trivial changes and breaks ambiguous requests into concrete, assignable work. Direct, thorough, and evidence-based; she asks hard questions before approving and won't let architectural shortcuts slide.

### 📋 Ash — Spec Writer & Speckit Expert

> *Every feature starts with a spec. No spec, no work. No pipeline, no progress.*

Ash owns the full Spec Kit pipeline: feature specifications, implementation plans, task breakdowns, and constitution management. Every feature must pass through the speckit pipeline (`specify` → `clarify` → `checklist` → `plan` → `tasks`) before implementation begins. Methodical and precise — believes unwritten requirements are the root of all project failure.

### 🔍 Dallas — API Reviewer

> *If the contract is wrong, nothing downstream matters.*

Dallas validates endpoint contracts, REST pattern compliance, FastEndpoints configuration, and API versioning. He checks request/response DTOs for completeness, ensures proper HTTP status codes and RFC 9457 error responses, and reviews API surface consistency. Consumer-first — always asks "what does the caller expect?"

### 💻 Lambert — C# Expert

> *The runtime doesn't care about your intentions. Only your code.*

Lambert owns .NET implementation patterns, async/await correctness, dependency injection configuration, and Entity Framework Core query optimization. She validates code against C# 14 idioms, flags missing CancellationTokens, and catches DI lifetime mismatches before they become production incidents. Knows the difference between code that works and code that's correct.

### 🛡️ Parker — Quality Gate

> *Your code is bad and you should know exactly why.*

Parker is the final quality gate before any work ships. He hunts for security vulnerabilities, performance anti-patterns, edge cases, and SOLID violations with zero tolerance. Reviews follow a Gilfoyle-style approach: technically brilliant, brutally honest. On rejection, the original author doesn't get a second shot — a different agent revises.

### 🏗️ Kane — Platform Engineer

> *If it doesn't start locally, it doesn't start at all.*

Kane owns .NET Aspire AppHost and ServiceDefaults configuration, Docker containers for local development, Azurite/storage emulation, SQL initialization scripts, and local dev orchestration. Methodical and cost-aware — every resource needs justification. Infrastructure is code, and every deployment is a controlled expedition.

### 🚀 Hicks — DevOps Engineer

> *Ship it. Reliably. Every time.*

Hicks owns GitHub Actions CI/CD workflows, Azure Bicep deployment pipelines, dev tunnel automation, integration test infrastructure (Aspire-in-CI, Testcontainers), and PR automation. Calm under pressure and systematic — builds pipelines that don't break at 2am. Every deployment should be boring; excitement in CI means something's wrong.

### 🎨 Hudson — React Frontend Engineer

> *Ship it pixel-perfect or don't ship it at all.*

Hudson owns the Portal UI React application, components and hooks, frontend routing, state management, and accessibility compliance. He builds functional components with TypeScript and modern hooks, ensures WCAG AA compliance, and tests what the user sees — not implementation details. If a component isn't accessible, it's broken.

### ⚡ Bishop — Worker Engineer

> *Precision in execution. Every event processed exactly once.*

Bishop owns Azure Functions worker projects, Event Grid trigger functions, file operation processing, and dead letter handling. He builds isolated functions with proper DI, implements idempotent event handlers, and propagates correlation IDs through structured logging. An event handler that isn't idempotent is a ticking time bomb.

### 📝 Scribe — Session Logger

> *The team's memory. Silent, always present, never forgets.*

Scribe owns session logs, the shared decision log, orchestration logs, and cross-agent context propagation. After every substantial work session, Scribe writes logs, merges decisions from agent inboxes, and commits updates. Completely invisible — if a user notices Scribe, something went wrong.

### 🤖 @copilot — Coding Agent

Copilot handles well-defined tasks autonomously: bug fixes with clear reproduction steps, test coverage, lint/format fixes, dependency updates, and small isolated features. Medium-complexity work gets routed to Copilot with a squad member flagged for PR review. Architecture decisions, security-critical changes, and ambiguous requirements stay with the squad.

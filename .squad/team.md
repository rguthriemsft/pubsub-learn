# Squad Team

> Portal job processing system — C#/.NET 10, FastEndpoints, Azure Event Grid, Redis, Azure SQL

## Coordinator

| Name | Role | Notes |
|------|------|-------|
| Squad | Coordinator | Routes work, enforces handoffs and reviewer gates. Does not generate domain artifacts. |

## Members

| Name | Role | Charter | Status |
|------|------|---------|--------|
| Ripley | Lead | `.squad/agents/ripley/charter.md` | ✅ Active |
| Ash | Spec Writer | `.squad/agents/ash/charter.md` | ✅ Active |
| Dallas | API Reviewer | `.squad/agents/dallas/charter.md` | ✅ Active |
| Lambert | C# Expert | `.squad/agents/lambert/charter.md` | ✅ Active |
| Parker | Quality Gate | `.squad/agents/parker/charter.md` | ✅ Active |
| Kane | Platform Engineer | `.squad/agents/kane/charter.md` | ✅ Active |
| Hicks | DevOps Engineer | `.squad/agents/hicks/charter.md` | ✅ Active |
| Hudson | React Frontend Engineer | `.squad/agents/hudson/charter.md` | ✅ Active |
| Bishop | Worker Engineer | `.squad/agents/bishop/charter.md` | ✅ Active |
| Scribe | Session Logger | `.squad/agents/scribe/charter.md` | 📋 Silent |
| Ralph | Work Monitor | — | 🔄 Monitor |

## Coding Agent

<!-- copilot-auto-assign: false -->

| Name | Role | Charter | Status |
|------|------|---------|--------|
| @copilot | Coding Agent | — | 🤖 Coding Agent |

### Capabilities

**🟢 Good fit — auto-route when enabled:**
- Bug fixes with clear reproduction steps
- Test coverage (adding missing tests, fixing flaky tests)
- Lint/format fixes and code style cleanup
- Dependency updates and version bumps
- Small isolated features with clear specs
- Boilerplate/scaffolding generation
- Documentation fixes and README updates

**🟡 Needs review — route to @copilot but flag for squad member PR review:**
- Medium features with clear specs and acceptance criteria
- Refactoring with existing test coverage
- API endpoint additions following established patterns
- Migration scripts with well-defined schemas

**🔴 Not suitable — route to squad member instead:**
- Architecture decisions and system design
- Multi-system integration requiring coordination
- Ambiguous requirements needing clarification
- Security-critical changes (auth, encryption, access control)
- Performance-critical paths requiring benchmarking
- Changes requiring cross-team discussion

## Project Context

- **Owner:** Richard Guthrie
- **Stack:** C# 14, .NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL, GitHub Spec Kit
- **Description:** Portal job processing system using event-driven architecture
- **Created:** 2026-03-06

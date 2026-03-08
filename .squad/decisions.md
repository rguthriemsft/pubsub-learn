# Squad Decisions

## Active Decisions

### Jobs Service Foundation DI Pattern

**Author**: Lambert (C# Expert)  
**Date**: 2026-03-07  
**Scope**: shared/JobsService/

RedisJobRepository and SqlJobFallbackReader use internal `sealed record Options(...)` for configuration injection rather than passing raw primitives through constructors. This keeps the DI registration in `ServiceCollectionExtensions` clean and makes dependencies explicit.

- Avoids constructor parameter ambiguity (two string connection strings would be indistinguishable)
- Options records are immutable and self-documenting
- Follows the .NET Options pattern spirit without requiring IOptions<T> (overkill for a library with 2 config values)
- Both repository classes are `internal` — Options records are also internal, keeping the public API surface clean

Impact: Other team members writing consuming services should call `services.AddJobsService(configuration)` and never instantiate repositories directly.

---

### User Directives — Post-Implementation Workflow

**By**: Richard Guthrie (via Copilot)  
**Date**: 2026-03-08T18:25

1. Review before merge — Parker + Dallas must review code before PR to main
2. Use Docker locally for integration test dependencies
3. PR to main once everything is working and done
4. Run Speckit checklist/analyze as part of review; fix top 5 issues
5. Add .NET Aspire dashboard for monitoring logs from all services; update specs accordingly
6. Add team members for skill gaps: Infrastructure (Bicep), React (Portal UI), Azure Functions (Workers)

## Governance

- All meaningful changes require team consensus
- Document architectural decisions here
- Keep history focused on work, decisions focused on direction

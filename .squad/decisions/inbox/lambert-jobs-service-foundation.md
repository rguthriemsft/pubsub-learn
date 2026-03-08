# Decision: Jobs Service Foundation DI Pattern

**Author**: Lambert (C# Expert)
**Date**: 2026-03-07
**Scope**: shared/JobsService/

## Decision

RedisJobRepository and SqlJobFallbackReader use internal `sealed record Options(...)` for configuration injection rather than passing raw primitives through constructors. This keeps the DI registration in `ServiceCollectionExtensions` clean and makes dependencies explicit.

## Rationale

- Avoids constructor parameter ambiguity (two string connection strings would be indistinguishable)
- Options records are immutable and self-documenting
- Follows the .NET Options pattern spirit without requiring IOptions<T> (overkill for a library with 2 config values)
- Both repository classes are `internal` — Options records are also internal, keeping the public API surface clean

## Impact

Other team members writing consuming services should call `services.AddJobsService(configuration)` and never instantiate repositories directly.

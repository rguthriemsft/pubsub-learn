# ADR-001: WATCH/MULTI/EXEC for Atomic State Transitions

**Status**: Accepted
**Date**: 2026-03-04
**Context**: Jobs Service `UpdateStateAsync` (spec §5.3)

---

## Decision

Use Redis WATCH/MULTI/EXEC (optimistic locking) via StackExchange.Redis'
`CreateTransaction()` + `AddCondition()` for atomic state transitions
in `UpdateStateAsync`. Retry up to 3 times on conflict before throwing
`ConcurrentStateTransitionException`.

## Context

`UpdateStateAsync` must read the current state, validate the transition
against the state machine (§6), then write the new state. Under
concurrency (e.g., Event Grid delivers the same `JobCreated` event to
two Worker instances), a naive read-then-write can result in both workers
reading `Submitted`, both validating `Submitted → Processing` as valid,
and both writing `Processing` — causing duplicated processing.

Three approaches were evaluated:

## Options Considered

### Option A: Redis Lua Scripting

Execute the read-validate-write atomically on the Redis server via
`EVALSHA`. The script checks the current state and writes the new
state in a single atomic operation.

**Pros**: Truly atomic — no race window. Simplest retry logic (none
needed for concurrency, only for Lua script load failures).

**Cons**: Harder to debug (script errors are opaque). Harder to test
(Lua logic is outside C# test harness). Requires loading scripts
into Redis on startup or lazy-loading with caching.

### Option B: WATCH/MULTI/EXEC (Chosen)

Use optimistic locking: WATCH the key, read state, validate in
application code, begin MULTI, write updates, EXEC. If another
client modified the key between WATCH and EXEC, EXEC returns null
and the operation retries.

**Pros**: All logic stays in C# (debuggable, testable). Standard
Redis pattern for optimistic concurrency. StackExchange.Redis provides
`CreateTransaction()` + `AddCondition()` abstraction.

**Cons**: Requires retry loop (up to 3 attempts). Slightly more
network round-trips than Lua. Can fail under very high contention
(unlikely at learning-project scale).

### Option C: No Concurrency Control

Rely on the worker's idempotency check (read state via `GetJobAsync`
before calling `UpdateStateAsync`) to prevent duplicate processing.

**Pros**: Simplest implementation. The idempotency check already
prevents most duplicate processing.

**Cons**: Race window still exists between the idempotency check
read and the `UpdateStateAsync` write. Two workers can both pass
the idempotency check and both transition to `Processing`. The spec
should be correct by design, not rely on accident avoidance.

## Rationale

Option B was chosen because:

1. **Correctness by design** — the state machine is enforced at the
   storage layer, not just the application layer.
2. **Debuggability** — all logic is in C#, testable with standard
   xUnit patterns.
3. **Learning value** — optimistic locking is a fundamental distributed
   systems concept worth implementing explicitly.
4. **Scale appropriateness** — at 10–99 jobs/min, conflicts are rare;
   3 retries is more than sufficient.

## Consequences

- `UpdateStateAsync` has an internal retry loop (max 3 attempts) that
  is separate from the caller's Polly retry for Redis unavailability.
- `ConcurrentStateTransitionException` is a new exception type that
  callers must handle (Workers treat it the same as any other failure —
  retry with Polly).
- The WATCH/MULTI/EXEC pattern requires a Redis connection that supports
  transactions — StackExchange.Redis `IDatabase` satisfies this.

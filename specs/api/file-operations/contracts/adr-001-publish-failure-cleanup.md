# ADR-001: Best-Effort Redis Cleanup on Event Grid Publish Failure

**Status**: Accepted  
**Date**: 2026-03-04  
**Context**: File Operations API handler workflow (spec §6.1)

---

## Decision

When the `JobCreated` event fails to publish to Event Grid after a job
has been created in Redis, the handler performs a **best-effort delete**
of the Redis job record, then returns 500 Internal Server Error.

## Context

The handler workflow creates a Redis record (step 3) before publishing
the event (step 4). If step 4 fails, an orphaned job record exists in
Redis with state `Submitted` and no corresponding event — meaning no
worker will ever process it.

Two strategies were considered:

1. **Best-effort cleanup** (chosen): Try to delete the Redis record.
   If delete succeeds, no observable side effect. If delete fails, the
   record expires via TTL (24 hours by default, system.md §7.4).

2. **No cleanup**: Leave the orphaned record. It expires via TTL. The
   Status API would return `Submitted` for 24 hours with no progress.

## Rationale

- **Zero observable side effect on 500** is the design goal. A caller
  receiving 500 should not find a "stuck" job in the status endpoint.
- Best-effort deletion is a single Redis operation — it adds minimal
  latency and is simple to implement.
- If deletion fails (Redis is also down), TTL provides the safety net.
- The alternative (no cleanup) was rejected because it creates a worse
  user experience — a 500 response followed by a phantom job that
  never progresses.

## Consequences

- Handler code has a `try/catch` around both the publish call and the
  cleanup call.
- Two separate Error-level log entries may be emitted for a single
  request (publish failure + delete failure).
- No distributed transaction or saga pattern is needed — the TTL
  provides eventual consistency.

## Alternatives Rejected

| Alternative | Why Rejected |
|-------------|-------------|
| Outbox pattern (write event to DB atomically) | Over-engineered for learning project; adds SQL dependency to API layer |
| Saga/compensation (explicit rollback orchestration) | Unnecessary complexity; TTL achieves the same result eventually |
| Transactional Event Grid (publish + Redis in one transaction) | Not supported by Azure services |
| No cleanup at all | Worse UX — phantom jobs visible via Status API for 24h |

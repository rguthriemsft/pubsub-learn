# Integration Testing Specification

**Status**: Draft v2 — Ready for Review
**Author**: Ash (Spec Writer)
**Date**: 2026-03-13

## Quick Links

- **[spec.md](spec.md)** — Full integration testing specification (~23 KB)
- **[analysis.md](analysis.md)** — Self-analysis and constitution compliance check (~6 KB)

## Summary

This specification defines the strategy for extending the existing integration
and E2E test coverage in the Portal Job System. The system already has **294
automated tests** across four test projects:

| Project | Tests | Files | Infrastructure |
| ------- | ----- | ----- | -------------- |
| `tests/integration/` | 40 | 6 | Testcontainers.Redis, WebApplicationFactory |
| `tests/contract/` | 85 | 12 | WebApplicationFactory |
| `tests/unit/` | 143 | 21 | In-memory mocks |
| `tests/e2e/` | 26 | 5 | Playwright + mocked API routes |

## Key Gaps Identified

The spec identifies 12 coverage gaps, prioritized by risk:

- **HIGH**: Worker-to-Redis integration, SQL persistence, SQL fallback reads,
  event schema contract tests (Constitution §10.1)
- **MEDIUM**: Full-pipeline E2E, Event Grid triggers, idempotency with real
  state, Worker error recovery
- **LOW**: Observability validation, health checks with real Redis, Playwright
  with real backend, malformed event handling clarification

## What Changed in v2.0

Spec v1.0 falsely claimed "zero integration or E2E tests." This was incorrect.
v2.0 corrects the record by inventorying all 294 existing tests and focusing
the spec on actual gaps rather than reimagining existing coverage.

Key changes:

- Honest inventory of all existing test projects (§1)
- Gap analysis references constitution and system spec sections (§2)
- Zero implementation code — WHAT and WHY only (Constitution §2.3)
- Concise: ~23 KB vs. 44 KB in v1.0
- Governing references table maps every requirement to its source (§9)

## Next Steps

1. **Review**: Richard reviews spec and provides feedback
2. **Approval**: Spec approved per Constitution §8.1 before implementation
3. **Implementation**: Build on existing Testcontainers and Playwright patterns

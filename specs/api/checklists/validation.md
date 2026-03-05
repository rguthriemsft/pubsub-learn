# Validation Checklist: File Operations API

**Purpose**: Post-fix validation pass over all 26 items from `remaining-issues.md`. Confirms each fix was applied correctly and identifies new issues introduced by the edits.
**Created**: 2026-03-02
**Feature**: [specs/api/file-operations.spec.md](../file-operations.spec.md)
**Depth**: Standard
**Audience**: Author (self-review)
**Source**: Re-evaluation of `remaining-issues.md` (26 items) against current document state

---

## Re-Verified Items (All 26 Original Fixes — PASS)

All 26 items from `remaining-issues.md` have been verified as correctly resolved in the current document state. No regressions found on previously fixed items.

| Original ID | Category | Summary | Status |
| ----------- | -------- | ------- | ------ |
| CHK001 | Cross-Doc | Delete endpoint POST in system.md §6.1, §9 | PASS |
| CHK002 | Cross-Doc | §9 references system.md §4.3 (not §4.5) | PASS |
| CHK003 | Cross-Doc | §8.5 broken system.md §6.6 reference removed | PASS |
| CHK004 | Cross-Doc | system.md §10 includes API-layer deduplication | PASS |
| CHK005 | Cross-Doc | §10.6 uses best-effort language matching §6.1 | PASS |
| CHK006 | Cross-Doc | All three broken cross-refs resolved | PASS |
| CHK007 | Cross-Doc | job-created.md §2 Producer corrected | PASS |
| CHK008 | Cross-Doc | §6 step 4 includes `submittedBy` | PASS |
| CHK009 | Within-Spec | §4.1–§4.4 path constraints cross-ref §7.1 | PASS |
| CHK010 | Within-Spec | §7.3 staging storage deferred to infra spec | PASS |
| CHK011 | Within-Spec | §7.3 blobReference has concrete constraints | PASS |
| CHK012 | Within-Spec | X-Correlation-ID GUID v4 format specified | PASS |
| CHK013 | Within-Spec | §5.10 and §6.2 consistent on empty/invalid | PASS |
| CHK014 | Within-Spec | §5.6 unknown fields silently ignored | PASS |
| CHK015 | Within-Spec | §5.2 all validation failures reported | PASS |
| CHK016 | Within-Spec | §7.4 covers null and omitted content | PASS |
| CHK017 | Within-Spec | §8.2 specifies Information level logging | PASS |
| CHK018 | Within-Spec | §8.3 CORS methods/headers/preflight defined | PASS |
| CHK019 | Within-Spec | §8.6 availability deferred for learning project | PASS |
| CHK020 | Within-Spec | §6.3 publisher contract deferred to infra spec | PASS |
| CHK021 | Within-Spec | §7.1 paths literal strings; % rejected | PASS |
| CHK022 | Acceptance | §10.13–10.17 cover all §7.1 path rules | PASS |
| CHK023 | Acceptance | §10.18 blobReference validation scenario | PASS |
| CHK024 | Acceptance | §10.19 content omitted defaults to empty | PASS |
| CHK025 | Acceptance | §10.1 clarifies single vs four-endpoint scope | PASS |
| CHK026 | Dependency | §11 jobs-service.spec.md annotated pending | PASS |

---

## New Issues Introduced by Fixes

### Acceptance Scenario Consistency

- [x] CHK001 - Does §10.14's character set listing (`a-z A-Z 0-9 / - _ .`) include the space character that §7.1 explicitly allows? §7.1 specifies "Alphanumeric, `/`, `-`, `_`, `.`, spaces" — the acceptance scenario omits space, which would cause an implementer to write a test that incorrectly rejects paths containing spaces. [Consistency, Spec §10.14 vs §7.1] — **Fixed**: Added `space` to the character set listing.

- [x] CHK002 - Does §10.18 cover all three blobReference validation rules from §7.3? §7.3 requires: (1) character set, (2) max length 1024, (3) no path traversal sequences (`..`). §10.18 covers rules 1 and 2 but omits path traversal. §10.3 covers path traversal for "path" fields but blobReference is not a path field — that scenario would not apply. [Completeness, Spec §10.18 vs §7.3] — **Fixed**: Added path traversal sequences (`..`) to the Given clause.

### Formatting Consistency

- [x] CHK003 - Is the number formatting for maximum lengths consistent across §7 and §10? §7.1 and §7.3 use "1024 characters" (no comma) while §10.13 and §10.18 use "1,024 characters" (with comma). [Consistency, Minor, Spec §7.1/§7.3 vs §10.13/§10.18] — **Fixed**: Normalized to "1024" (no comma) in §10.13 and §10.18.

## Notes

- Check items off as completed: `[x]`
- All 26 original fixes verified as correctly applied — no regressions
- CHK001 and CHK002 are substantive requirements quality issues that could lead to incorrect test implementations
- CHK003 is a minor formatting inconsistency with no functional impact
- All three new items are in `file-operations.spec.md` only — no cross-document changes needed

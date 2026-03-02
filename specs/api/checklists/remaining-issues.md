# Remaining Issues Checklist: File Operations API

**Purpose**: Consolidated checklist of all unresolved requirements quality issues from `api.md` (CHK001–CHK058) and `post-edit.md` (CHK001–CHK027) after the 2026-03-02 editing session. Items are deduplicated and traced to their original checklist source. Two new issues discovered during cross-reference verification are also included.
**Created**: 2026-03-02
**Feature**: [specs/api/file-operations.spec.md](../file-operations.spec.md)
**Depth**: Standard
**Audience**: Author (self-review)
**Source**: Validation pass over `api.md` (58 items) and `post-edit.md` (27 items)
**Assessment Summary**: api.md 32 PASS / 26 FAIL; post-edit.md 27 PASS / 0 FAIL; 2 NEW issues found
**Resolution**: All 26 items resolved — 2026-03-02

---

## Cross-Document Conflicts

These items require changes to documents outside `file-operations.spec.md` (system.md, job-created.md) or coordinated cascade fixes across multiple specs.

- [x] CHK001 - Does the Delete endpoint HTTP method (`POST` in §4.4) match system.md §6.1 and §9, which both show `DELETE /api/files/delete`? [Conflict, Spec §4.4 vs system.md §6.1, §9] *(api.md CHK018)* — **Fixed**: system.md §6.1 and §9 changed `DELETE` → `POST`.
- [x] CHK002 - Does the §9 last bullet correctly reference system.md §4.5 for idempotency keys? *system.md §4.5 is "Stateless Functions"; idempotent processing is at §4.3.* [Conflict, Spec §9 vs system.md §4.3] *(api.md CHK019)* — **Fixed**: §9 reference changed from §4.5 to §4.3.
- [x] CHK003 - Does §8.5 correctly reference system.md §6.6 for rate limiting? *system.md §6.6 is "Event Grid (Custom Topic)", not rate limiting. No rate-limiting section exists in system.md.* [Conflict, Spec §8.5 vs system.md §6.6] *(api.md CHK020, CHK048)* — **Fixed**: Removed broken `(system.md §6.6)` reference.
- [x] CHK004 - Does §8.4 correctly reference system.md §10 for duplicate detection being out of scope? *system.md §10 lists job cancellation, auth, push notifications, etc. but does not mention duplicate detection.* [Conflict, Spec §8.4 vs system.md §10] *(api.md CHK021)* — **Fixed**: Added "API-layer request deduplication" to system.md §10 Out of Scope.
- [x] CHK005 - Does §10.6 assertion "no observable side effect persists (job removed from Redis)" conflict with §6.1's acknowledgment that the Redis delete may fail, leaving a TTL-expiring orphan? *The acceptance scenario implies guaranteed cleanup; the handler workflow acknowledges best-effort.* [Conflict, Spec §6.1 vs §10.6] *(api.md CHK023, CHK057)* — **Fixed**: §10.6 now uses best-effort language aligned with §6.1 TTL fallback.
- [x] CHK006 - Are the three broken cross-references to system.md (§4.5 in §9, §6.6 in §8.5, §10 in §8.4) documented as known issues requiring cascade fixes? [Traceability, Spec §8.4, §8.5, §9] *(api.md CHK058)* — **Fixed**: All three cross-references resolved via CHK002, CHK003, CHK004.
- [x] CHK007 - Does job-created.md §2 Producer field ("Azure Functions — HTTP") accurately reflect the hosting model? *Operation APIs use ASP.NET Web API + FastEndpoints per system.md §5 and spec §3.* [Conflict, job-created.md §2 vs system.md §5] *(NEW — discovered during cross-reference verification)* — **Fixed**: job-created.md §2 Producer changed to "ASP.NET Web API + FastEndpoints".
- [x] CHK008 - Does §6 step 4 event payload include all MUST fields from job-created.md §4.2? *Step 4 lists jobId, jobType, source, submittedAt, parameters, correlationId but omits `submittedBy`, which job-created.md marks as MUST.* [Completeness, Spec §6 vs job-created.md §4.2] *(NEW — discovered during cross-reference verification; verifies api.md CHK055)* — **Fixed**: Added `submittedBy` to §6 step 4 field list.

## Within-Spec Requirement Gaps

These items can be resolved by editing `file-operations.spec.md` alone.

- [x] CHK009 - Are the §4.1–§4.4 constraint columns ("Valid path format") explicitly cross-referenced to §7.1 where the validation rules are defined? *Implementers must know where to find the rules without searching the spec.* [Clarity, Spec §4.1–§4.4 vs §7.1] *(api.md CHK012, CHK056)* — **Fixed**: All path constraint cells now include (§7.1) cross-reference.
- [x] CHK010 - Is "staging storage" (§7.3) defined with specific details — which Azure Storage account, container name convention, and access pattern? [Ambiguity, Spec §7.3] *(api.md CHK013, CHK053)* — **Fixed**: Deferred to infrastructure spec; concrete character/length constraints added to §7.3.
- [x] CHK011 - Is §7.3's "Match the format of a valid Azure Blob Storage path segment" quantified with a specific regex pattern, character set, or length constraint? [Clarity, Spec §7.3] *(api.md CHK014)* — **Fixed**: Replaced with concrete constraints (alphanumeric + `/`, `-`, `_`, `.`; max 1024 chars).
- [x] CHK012 - Is the `X-Correlation-ID` header format specified — max length, allowed characters, GUID-only, or free-form string? [Clarity, Spec §5.10, §6.2] *(api.md CHK016)* — **Fixed**: Constrained to GUID v4 lowercase dashed format (36 chars); invalid format treated as absent.
- [x] CHK013 - Are §5.10 and §6.2 consistent regarding the `X-Correlation-ID` empty-value case? *§5.10 says "present and non-empty" (excluding empty); §6.2 says "includes an X-Correlation-ID header" (no non-empty qualifier). Present-but-empty behavior is ambiguous.* [Consistency, Spec §5.10 vs §6.2] *(api.md CHK039 + newly identified inconsistency)* — **Fixed**: §6.2 rewritten to require non-empty + valid GUID v4; both sections now consistent.
- [x] CHK014 - Is the deserialization behavior for unknown/extra JSON fields in request bodies defined (strict rejection vs. lenient ignore)? [Gap, Spec §5.6] *(api.md CHK034)* — **Fixed**: Added to §5.6 — unknown fields silently ignored.
- [x] CHK015 - Is behavior defined when multiple validation rules fail simultaneously — are all failures reported or only the first? Is ordering across fields specified? [Gap, Spec §5.2] *(api.md CHK037, CHK038)* — **Fixed**: Added to §5.2 — all failures reported simultaneously.
- [x] CHK016 - Is the `create` operation's `content` field behavior defined when the value is explicitly `null` vs. absent from the JSON? *§7.4 only addresses "omitted".* [Edge Case, Spec §7.4] *(api.md CHK044)* — **Fixed**: §7.4 now covers "omitted or explicitly set to `null`".
- [x] CHK017 - Does §8.2 specify the log level for successful requests (Information? Debug?), or only levels for failures (Warning, Error)? [Completeness, Spec §8.2] *(api.md CHK046)* — **Fixed**: Added "at Information level" for successful request logging.
- [x] CHK018 - Does §8.3 define CORS allowed methods, allowed headers, and whether preflight caching (`Access-Control-Max-Age`) is required? *Only origin restriction is specified.* [Completeness, Spec §8.3] *(api.md CHK047)* — **Fixed**: Added POST, OPTIONS methods; Content-Type, X-Correlation-ID headers; 3600s preflight caching.
- [x] CHK019 - Are availability or uptime requirements defined, or explicitly deferred for this learning project? [Gap] *(api.md CHK049)* — **Fixed**: Added §8.6 Availability section — explicitly deferred for learning project.
- [x] CHK020 - Is the Event Grid publisher contract (interface/method signature, retry behavior, timeout) specified in this spec or explicitly deferred to another spec? [Dependency, Spec §6] *(api.md CHK052)* — **Fixed**: Added §6.3 deferring publisher contract to infrastructure specification.
- [x] CHK021 - Is behavior defined for paths containing URL-encoded characters (e.g., `%20` for space)? *§7.1 allowed characters list does not mention `%`.* [Edge Case, Spec §7.1] *(api.md CHK041)* — **Fixed**: Added note that paths are literal strings; `%` not in allowed charset and will be rejected.

## Missing Acceptance Scenarios

These items identify gaps in §10 where new requirements exist but no corresponding acceptance scenario validates them.

- [x] CHK022 - Are there acceptance scenarios for each individual path validation rule from §7.1 — maximum length exceeded, disallowed characters, missing leading slash, trailing slash, reserved names? *§10.3 only covers path traversal.* [Gap, Spec §10 vs §7.1] *(api.md CHK028, CHK029, CHK036)* — **Fixed**: Added §10.13–10.17 covering all five path validation rules.
- [x] CHK023 - Is there an acceptance scenario for the `upload` operation with an invalid `blobReference` format per §7.3? [Gap, Spec §10 vs §7.3] *(api.md CHK030)* — **Fixed**: Added §10.18 — invalid blobReference acceptance scenario.
- [x] CHK024 - Is there an acceptance scenario for the `create` operation with the `content` field omitted, verifying §7.4 default-to-empty-string behavior? [Gap, Spec §10 vs §7.4] *(api.md CHK031)* — **Fixed**: Added §10.19 — content omitted defaults to empty string.
- [x] CHK025 - Does §10.1 ("any operation endpoint") clearly indicate whether a single test or four per-operation tests are needed to satisfy the acceptance criterion? [Clarity, Spec §10.1] *(api.md CHK026)* — **Fixed**: Clarified as "at minimum one endpoint; full coverage requires all four".

## Dependencies

- [x] CHK026 - Does `specs/api/jobs-service.spec.md` exist? *Referenced in §11 cross-references but file does not exist in the repository. Its creation is not sequenced relative to this spec's implementation.* [Dependency, Spec §11] *(api.md CHK051)* — **Fixed**: §11 row annotated with "Status: pending creation."

## Notes

- Check items off as completed: `[x]`
- **CHK001–CHK008** (Cross-Document Conflicts) require changes to `system.md`, `job-created.md`, or coordinated multi-spec updates — they cannot be resolved by editing `file-operations.spec.md` alone
- **CHK009–CHK021** (Within-Spec Gaps) can be resolved by editing `file-operations.spec.md`
- **CHK022–CHK025** (Missing Acceptance Scenarios) require new §10 entries in `file-operations.spec.md`
- **CHK026** (Dependencies) requires creating a new spec file
- Original source checklist items are traced in parentheses at the end of each item (e.g., *(api.md CHK018)*)
- Items marked *(NEW)* were discovered during this validation pass and do not appear in either original checklist
- The `post-edit.md` checklist (27 items) is fully resolved — all items PASS against the current spec


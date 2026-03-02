# Post-Edit Validation Checklist: File Operations API

**Purpose**: Validate that session edits (§3, §5.1, §5.4–§5.11, §6 pre-validation gates, §8.1) did not introduce new gaps, inconsistencies, or ambiguities into the requirements.
**Created**: 2026-03-02
**Feature**: [specs/api/file-operations.spec.md](../file-operations.spec.md)
**Depth**: Standard
**Audience**: Author (self-review)
**Scope**: Only sections added or modified during the 2026-03-02 editing session

---

## Internal Consistency of New Sections

- [ ] CHK001 - Does the §5.5 prose ("MUST include an `Allow: POST` header") align with the §5.9 response headers table entry for 405, which lists `Allow: POST` as a required header? [Consistency, Spec §5.5 vs §5.9]
- [ ] CHK002 - Are all new error response sections (§5.4, §5.5, §5.6, §5.7) consistently using RFC 7807 Problem Details format with identical field sets (`type`, `title`, `status`) and consistent RFC 9110 `type` URI patterns? [Consistency, Spec §5.4–§5.7]
- [ ] CHK003 - Does §5.9's prose statement that error responses "SHOULD include `Cache-Control: no-store`" conflict with the Required Headers table that omits `Cache-Control` from all error rows (400, 405, 415, 500)? [Conflict, Spec §5.9]
- [ ] CHK004 - Are §6 handler workflow steps 1a–1d consistently mapped to the corresponding response sections (1a→§5.5, 1b→§5.4, 1c→§5.7, 1d→§5.6), and do the step descriptions match section titles? [Consistency, Spec §6 vs §5.4–§5.7]
- [ ] CHK005 - Is the §5.10 `Content-Length` entry ("MAY — Used implicitly to detect empty request bodies") consistent with §5.7's detection criteria ("zero-length body or missing `Content-Length` header")? [Consistency, Spec §5.10 vs §5.7]
- [ ] CHK006 - Does §5.8 content negotiation correctly cross-reference §5.4 (415) and §5.5 (405) after the section renumbering that occurred during this session? [Consistency, Spec §5.8]

## Completeness of New Requirements

- [ ] CHK007 - Does the §5.9 response headers table cover all HTTP status codes the spec can produce? *§5.11 implies Kestrel may return 413 Payload Too Large, but no 413 row exists in the table.* [Completeness, Spec §5.9 vs §5.11]
- [ ] CHK008 - Is a 413 Payload Too Large response body contract defined for when requests exceed the Kestrel ~28.6 MB limit (§5.11), or is the omission explicitly justified? [Gap, Spec §5.11]
- [ ] CHK009 - Does §5.10 (consumed request headers) include every request header referenced across all spec sections, or are any consumed headers missing from the table? [Completeness, Spec §5.10]
- [ ] CHK010 - Is the list of status codes in the §5.9 headers table consistent with the complete set of response sections (§5.1 202, §5.2 400, §5.3 500, §5.4 415, §5.5 405, §5.6 400, §5.7 400)? [Completeness, Spec §5.9]
- [ ] CHK011 - Does §3 Technology table (after removal of the Azure Functions hosting row) still contain all technologies actually used by the Operation API as described in the spec body? [Completeness, Spec §3]

## Clarity & Precision

- [ ] CHK012 - Is "approximately 28.6 MB" in §5.11 precise enough for implementation, or should the byte-level value (30,000,000 bytes) be the authoritative number with the MB figure as supplementary context? [Clarity, Spec §5.11]
- [ ] CHK013 - Is the boundary between §5.6 (malformed JSON) and §5.2 (field validation) clearly defined for edge cases such as valid JSON with wrong field types (e.g., `"sourcePath": 123` instead of `"sourcePath": "string"`)? [Clarity, Spec §5.6 vs §5.2]
- [ ] CHK014 - Is §5.7's detection criteria ("zero-length body or missing `Content-Length` header") technically precise for all transfer encodings? *Chunked transfer encoding can omit `Content-Length` while still carrying a body.* [Clarity, Spec §5.7]
- [ ] CHK015 - Is the §5.4 trigger condition ("Content-Type header is present and is not `application/json`") clear about whether media type parameters are permitted (e.g., `application/json; charset=utf-8`)? [Clarity, Spec §5.4]
- [ ] CHK016 - Is the §6 pre-validation gate order (1a method → 1b content-type → 1c empty body → 1d malformed JSON) specified as mandatory sequence or flexible? *Order determines which error a client sees when a request fails multiple pre-validation checks.* [Clarity, Spec §6]

## Cross-Reference Accuracy

- [ ] CHK017 - Does the corrected §8.1 ("ASP.NET/Kestrel hosting configuration") accurately reflect the hosting model defined in system.md §5 ("ASP.NET Web API + FastEndpoints")? [Consistency, Spec §8.1 vs system.md §5]
- [ ] CHK018 - Does §5.11's remediation guidance ("enforce via `KestrelServerOptions.Limits.MaxRequestBodySize`") reference the correct configuration surface, given FastEndpoints may expose its own body-size configuration? [Accuracy, Spec §5.11]
- [ ] CHK019 - Are the internal cross-references within §5.10 (referencing §5.4, §5.7, §5.8, §6.2) all pointing to the correct section numbers after renumbering? [Consistency, Spec §5.10]

## Coverage Gaps in Acceptance Scenarios

- [ ] CHK020 - Is there an acceptance scenario (§10) for 405 Method Not Allowed (§5.5)? *§10.7 covers 415 but no scenario tests HTTP method rejection.* [Gap, Spec §10 vs §5.5]
- [ ] CHK021 - Is there an acceptance scenario (§10) for malformed JSON request bodies (§5.6)? [Gap, Spec §10 vs §5.6]
- [ ] CHK022 - Is there an acceptance scenario (§10) for empty request bodies (§5.7)? [Gap, Spec §10 vs §5.7]
- [ ] CHK023 - Does the existing §10.7 (Unsupported Content Type) scenario align with the updated §5.4 response contract, including the RFC 9110 `type` URI? [Consistency, Spec §10.7 vs §5.4]
- [ ] CHK024 - Is there an acceptance scenario for when a request exceeds the Kestrel body-size limit (§5.11)? [Gap, Spec §10 vs §5.11]

## Edge Cases in New Requirements

- [ ] CHK025 - Is the behavior defined when the `Content-Type` header is absent entirely (vs present but not `application/json`)? *§5.4 specifies "Content-Type header is present and is not `application/json`" — the absent case is unaddressed.* [Edge Case, Spec §5.4]
- [ ] CHK026 - Is the behavior defined for `Content-Length: 0` with a zero-byte body vs a missing `Content-Length` header entirely? *§5.7 groups both under "empty" but they may produce different framework behavior.* [Edge Case, Spec §5.7]
- [ ] CHK027 - Is the `Allow` header value in §5.5 specified as static (`POST`) or dynamic? *If a future spec amendment adds methods to an endpoint, should the `Allow` header reflect all supported methods, or is hardcoding `POST` acceptable?* [Edge Case, Spec §5.5]

## Notes

- Check items off as completed: `[x]`
- This checklist targets **only** sections added or modified during the 2026-03-02 editing session
- Items marked `[Gap]` indicate acceptance scenarios or requirements missing for newly added sections
- Items marked `[Conflict]` indicate inconsistencies introduced between new and existing content
- The existing `api.md` checklist (CHK001–CHK058) covers the full spec; this checklist is supplementary

# Story 038: With no main file, reconcile promotes a complete `save.tmp` and deletes one that does not parse (AC 49)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcome 1, AC 49)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Reconcile step 2: with the main missing, a `save.tmp` that parses (D5 reader) and is consistent (`formatVersion` known, no duplicate keys) is moved to `save.json` (the newest complete snapshot is promoted); a `save.tmp` that does not parse is deleted.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Uses `StrictJsonReader`; which `formatVersion` values are known is `save-and-load`'s list (the reader here takes a "known version" predicate).

**Control Manifest Rules (this layer)**:
- Required: reconcile promotes a parseable, consistent `save.tmp` only when `save.json` is missing.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 49:*

- [ ] GIVEN a file fake that fails the replace of a run-start write after the temporary file is complete, leaving no main file, WHEN the store loads, THEN the temporary file is promoted, its marker is found and the run resolves as abandoned; AND GIVEN a temporary file that does not parse and no main file, THEN it is deleted and backup 1 loads.

---

## Implementation Notes

*Derived from ADR-0015 D4 step 2:*

This story proves promotion, deletion and that backup 1 is then the file that loads. "Its marker is found and the run resolves as abandoned" is `save-and-load` and Session & Authority behaviour; the test here checks that the loaded document is the tmp's (marker present) and leaves the resolution to those epics' tests.

---

## Out of Scope

- Resolving the abandoned run (`save-and-load`, `session-and-authority`).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveReconciler.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/ReconcilePromoteTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: With no main file, reconcile promotes a complete save.tmp (its run marker is found, the run resolves as abandoned) and deletes an unparseable save.tmp so backup 1 loads.
  Given: (a) a fake that failed the Replace of a run-start write after save.tmp was complete, leaving no save.json and bak1 = pre-launch save; (b) save.tmp holding truncated JSON, no save.json, bak1 valid
  When: the store loads (LoadAndWait)
  Then: (a) save.tmp is moved to save.json, the loaded snapshot contains the run marker and the load result reports the run as abandoned; (b) save.tmp is deleted and the load result is bak1's snapshot with source bak1
  Edge cases: save.tmp parses but is older than bak1 (deleted per R3); empty save.tmp; no backups and unparseable tmp gives "none"

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/ReconcilePromoteTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-037-reconcile-finish-pending-rotation.md`, `production/epics/persistence-store/story-018-savedocument-int64-int32-token-accessors.md`
- Unlocks: `production/epics/persistence-store/story-035-first-write-path.md`, `production/epics/persistence-store/story-040-reconcile-every-crash-row-and-idempotence.md`

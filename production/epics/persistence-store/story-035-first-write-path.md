# Story 035: The first write (no main file yet) lands by `File.Move` and no load ever finds nothing (AC 50, second part)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcome 3, AC 50)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: When the main file is absent (first write, or a reconcile left none), landing is `File.Move(save.tmp, save.json)`, because `File.Replace` throws when the destination does not exist.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: The throw-on-missing-destination behaviour is W1; `File.Move` is W3.

**Control Manifest Rules (this layer)**:
- Required: landing is `File.Move(tmp, main)` when no main exists.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 50 (second part):*

- [ ] GIVEN no main file and no backups (the first write), WHEN a save runs, THEN a readable main file exists afterwards and no load run between the write's steps (a load after the tmp is written, after the move) finds nothing.

---

## Implementation Notes

*Derived from ADR-0015 D2 step 4:*

Run a load (reconcile then read) after each step of the first write on the fake; before the Move it finds the complete tmp and promotes it (story 038), after it finds main.

---

## Out of Scope

- Story 038: the reconcile promotion itself.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveWriteOperation.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/FirstWriteTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The first write (no main, no backups) leaves a readable main file and no load between the write's steps finds nothing.
  Given: an empty save folder on the fake, with hooks that pause after WriteFlushed(save.tmp) and after Move(save.tmp, save.json)
  When: a save runs; at each pause a fresh store (or reconcile + load) reads the fake's file state
  Then: the write lands by Move (no Replace call); afterwards save.json parses; the load at each pause returns a snapshot (the promoted tmp or the main), never "none"
  Edge cases: pause before WriteFlushed (load correctly finds New, since no save existed); Move blocked within budget then succeeds

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/FirstWriteTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-032-write-sequence-temp-flush-land.md`, `production/epics/persistence-store/story-038-reconcile-promote-or-delete-temp-when-main-missing.md`
- Unlocks: None

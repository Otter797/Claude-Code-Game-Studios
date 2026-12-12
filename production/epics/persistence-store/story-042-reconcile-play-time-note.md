# Story 042: Reconcile repairs the play-time note's files the same way, without backups

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcome 4, R7)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Reconcile step 4: the same three steps for `playtime.*` without backups: with no `playtime.json`, a parseable `playtime.tmp` is promoted and an unparseable one deleted; with `playtime.json` present, a leftover `playtime.tmp` is deleted.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# on the fake.

**Control Manifest Rules (this layer)**:
- Required: a missing, unreadable, older or other-profile note is ignored without error.

---

## Acceptance Criteria

*From ADR-0015 D4 step 4:*

- [ ] On the fake, reconcile with `playtime.json` present deletes a stray `playtime.tmp`; with `playtime.json` missing it promotes a parseable `playtime.tmp` and deletes an unparseable one; it never creates or rotates a note backup, and a second `Run` changes nothing.

---

## Implementation Notes

*Derived from ADR-0015 D4:*

"Parseable" for the note uses the reader; whether the note is usable for this profile is `save-and-load`'s check at load (R7), not reconcile's.

---

## Out of Scope

- Story 041: writing the note.
- Note consistency checks (`save-and-load`).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveReconciler.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/ReconcileNoteTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Reconcile deletes a stray playtime.tmp when playtime.json exists, promotes a parseable one and deletes an unparseable one when it is missing, never touches note backups, and is idempotent.
  Given: fake states: (a) playtime.json + playtime.tmp; (b) only parseable playtime.tmp; (c) only unparseable playtime.tmp
  When: reconcile runs, then runs again
  Then: (a) playtime.tmp deleted, playtime.json unchanged; (b) playtime.tmp moved to playtime.json; (c) playtime.tmp deleted, no playtime.json; no call creates or renames a playtime backup; second run issues no mutating call
  Edge cases: neither file present (no calls beyond Exists); save files and note files in mixed crash states are repaired independently

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/ReconcileNoteTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-038-reconcile-promote-or-delete-temp-when-main-missing.md`, `production/epics/persistence-store/story-041-play-time-note-write-path.md`
- Unlocks: None

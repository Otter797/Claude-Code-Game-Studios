# Story 043: `LoadAndWait` runs on the writer: lock, reconcile, read `save.json` then `bak1` to `bak3`, with no time-out

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3, States and Transitions: Loading)
**Requirement**: `TR-save-008` (load order after reconcile also serves `TR-save-005`)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence (with ADR-0015 D4)
**ADR Decision Summary**: `LoadAndWait()` runs the load on the writer: reconcile, then the main file falling back to the newest readable backup in the order `save.json`, `bak1`, `bak2`, `bak3`; it has no time-out, and nothing else enters the queue until it completes. A main present but unreadable loads the newest readable backup.
**ADR Version**: 2026-11-27 (ADR-0003); ADR-0015 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# on the fake; the result handed back is the parsed `SaveDocument` plus which file it came from. Load results and notices (New, Loaded, from backup, Refused) are `save-and-load`'s R4.

**Control Manifest Rules (this layer)**:
- Required: loading goes through `ISaveQueue.LoadAndWait()` on the writer; no save is requested until it completes; `LoadAndWait` never times out.
- Required: `ISaveQueue.LoadAndWait()` is awaited behind `CatalogGuard`.

---

## Acceptance Criteria

*From ADR-0015 D4 (load order after reconcile) and ADR-0003 Decision 15:*

- [ ] `LoadAndWait` on the fake runs reconcile before reading, tries `save.json`, `bak1`, `bak2`, `bak3` in that order and hands back the first that parses with the file it came from (or "none" when all fail), never completes by time-out (with the fake's read held, the load is still pending at an injected 60 s and completes when the fake releases it), and refuses every `Request` and `NotePlayTime` made before it completes.

---

## Implementation Notes

*Derived from ADR-0003 Decision 15 and ADR-0015 D4:*

Classifying the outcome (newer `formatVersion`, locked, duplicate keys as inconsistent) and migrating belong to `save-and-load`; this story hands them a document or "none". The lock is taken first (story 044).


The 60 s (2026-12-12 revision) is an injected fake-clock value chosen to be well beyond every timeout in the design (`waited_write_timeout_s` 10 s default, 30 s maximum). Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc: any value above 30 s proves the same property.
---

## Out of Scope

- Load result classification, notices, migrations, ids check (`save-and-load` epic).
- Story 055: the speed measurement.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveStoreLoader.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/LoadAndWaitReadOrderTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: `LoadAndWait` on the fake runs reconcile before reading, tries `save.json`, `bak1`, `bak2`, `bak3` in order, returns the first that parses with its source file (or "none"), never times out (pending at injected 60 s, completes on release), and refuses every `Request` and `NotePlayTime` before it completes.
  Given: recording fake with configurable contents per file and a holdable read; fake clock
  When: LoadAndWait with: all valid; main corrupt; main and bak1 corrupt; only bak3 valid; all corrupt; read held while clock advanced to 60 s then released; Request/NotePlayTime during the load
  Then: recorded order is reconcile calls then reads in the order main, bak1, bak2, bak3 stopping at the first parse; result carries the document and source file, or "none"; at 60 s still pending, completes after release; pre-completion requests refused
  Edge cases: missing file counts as fail and moves on; empty file; lock taken first (story 044)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/LoadAndWaitReadOrderTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-018-savedocument-int64-int32-token-accessors.md`, `production/epics/persistence-store/story-028-save-root-captured-on-main-thread.md`, `production/epics/persistence-store/story-038-reconcile-promote-or-delete-temp-when-main-missing.md`, `production/epics/persistence-store/story-039-reconcile-delete-stray-temp-when-main-present.md`
- Unlocks: `production/epics/persistence-store/story-040-reconcile-every-crash-row-and-idempotence.md`, `production/epics/persistence-store/story-055-load-and-wait-median-under-1s-in-player.md`

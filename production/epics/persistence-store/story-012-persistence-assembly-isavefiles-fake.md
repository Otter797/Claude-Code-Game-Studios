# Story 012: `StarHaul.Persistence` assembly, the `ISaveFiles` seam and an in-memory fake that can inject blocked operations

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3, R9)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: `ISaveFiles` is the seam over the Windows file steps (exists, read, flushed write, replace, move, delete, directory move, open lock); the reconciler and writer are unit-tested on an in-memory fake.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; the assembly may reference `StarHaul.Simulation` and `StarHaul.Core` only (ADR-0001, ADR-0004 D4).

**Control Manifest Rules (this layer)**:
- Required: the file store, serializer and writer live in `StarHaul.Persistence`; `StarHaul.Simulation` never references it.
- Required: store and migration logic is unit-tested against the in-memory `ISaveFiles` fake.
- Required: every public API has a doc comment.

---

## Acceptance Criteria

*From ADR-0015 Key Interfaces and GDD AC 22 / AC 50 (fake that blocks operations):*

- [ ] `ISaveFiles` exposes `Exists`, `ReadAll`, `WriteFlushed`, `Replace(tmp, main, backupOrNull)`, `Move`, `Delete`, `MoveDirectory` and `OpenLock`, and an in-memory fake implements it with a way to make any named operation throw a sharing-violation for its first N attempts and to record every call and every requested delay, so later stories can script "blocks the replace on the first 2 attempts".

---

## Implementation Notes

*Derived from ADR-0015 Key Interfaces (names provisional, shapes are the contract):*

Create `StarHaul.Persistence` (asmdef references `StarHaul.Simulation`, `StarHaul.Core`; no engine reference needed for the seam). The fake keeps files as byte arrays by name and models `Replace` and `Move` faithfully (Replace throws when the main does not exist, as W1 records). It is a test helper; keep it under the test root. Delays are requested through an injected delay function, never `Thread.Sleep` inside the fake.

---

## Out of Scope

- Story 013: the real NTFS implementation.
- Story 029: the retry budget itself.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/StarHaul.Persistence.asmdef`
- `StarHaul/Assets/Scripts/Persistence/ISaveFiles.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/InMemorySaveFiles.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/InMemorySaveFilesTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: ISaveFiles exposes Exists, ReadAll, WriteFlushed, Replace(tmp, main, backupOrNull), Move, Delete, MoveDirectory and OpenLock; the in-memory fake can make a named operation throw a sharing violation for its first N attempts and records every call and requested delay.
  Given: an InMemorySaveFiles fake with a script BlockFirst("Replace", 2)
  When: Replace is called three times, then Exists/ReadAll/WriteFlushed/Move/Delete/MoveDirectory/OpenLock each once, and a delay of 0.2 s is requested twice through the fake's delay seam
  Then: the first two Replace calls throw IOException with the sharing-violation HResult and change no file; the third performs the swap; the call log lists every call in order with arguments; the delay log is [0.2, 0.2]; reflection shows ISaveFiles has exactly the eight members
  Edge cases: N = 0 never throws; blocking applies only to the named operation; Replace with backupOrNull = null leaves no backup; ReadAll of a missing file throws FileNotFoundException

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/InMemorySaveFilesTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`
- Unlocks: `production/epics/persistence-store/story-013-isavefiles-ntfs-implementation.md` and the write-path, reconcile and lock stories

# Story 032: A write serializes, writes `save.tmp`, flushes, closes and lands it by `File.Replace` into `bak0`

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: A write is reconcile, serialize into the writer's reused UTF-8 buffer, write `save.tmp` (`FileMode.Create`, `FileShare.None`, `Flush(true)`, close), then land: `File.Replace(save.tmp, save.json, save.bak0)` when main exists. The write has succeeded once `save.json` holds the new bytes; success is reported then.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Behaviour as recorded by stories 001 and 002. Tested on the in-memory fake; real files in story 013.

**Control Manifest Rules (this layer)**:
- Required: landing is `File.Replace(tmp, main, bak0)`; `save.tmp` is flushed and closed first.
- Forbidden: never write `save.json` in place.

---

## Acceptance Criteria

*From ADR-0015 D2 steps 1 to 5 and Implementation Guidelines:*

- [ ] With a main file present, a write calls, in this order on the fake, reconcile, one `WriteFlushed(save.tmp)` with the serialized bytes, one `Replace(save.tmp, save.json, save.bak0)`, and reports success only after the Replace returns; `save.json` is never written directly, and the new bytes are in `save.json` with the previous main in `save.bak0` before rotation.

---

## Implementation Notes

*Derived from ADR-0015 D2:*

One reused output buffer per writer. The part writers run on the writer thread from the snapshot only. Rotation is story 034; landing after a failed Replace is story 033.

---

## Out of Scope

- Story 033: a failing Replace.
- Story 034: rotation.
- Story 035: no main file yet.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveWriteOperation.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveWriteSequenceTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: With a main file present, a write calls reconcile, one WriteFlushed(save.tmp), one Replace(save.tmp, save.json, save.bak0) in order, and reports success only after Replace returns.
  Given: a fake holding save.json = M, recording calls
  When: a snapshot S is written, with Replace held until released to observe the success report timing
  Then: the call log is reconcile probes, WriteFlushed("save.tmp", bytes(S)), Replace("save.tmp","save.json","save.bak0"); no write call targets save.json directly; success is not reported while Replace is held; after it returns save.json = bytes(S) and save.bak0 = M before rotation
  Edge cases: serialization failure before WriteFlushed leaves files unchanged; WriteFlushed throwing leaves save.json = M

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveWriteSequenceTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-012-persistence-assembly-isavefiles-fake.md`, `production/epics/persistence-store/story-016-json-save-writer-utf8-strings-and-layout.md`, `production/epics/persistence-store/story-021-writer-thread-lifecycle.md`, `production/epics/persistence-store/story-028-save-root-captured-on-main-thread.md`
- Unlocks: `production/epics/persistence-store/story-033-landing-decided-from-files-after-failed-replace.md`, `production/epics/persistence-store/story-034-rotation-only-after-successful-landing.md`, `production/epics/persistence-store/story-035-first-write-path.md`

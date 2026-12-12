# Story 052: New game twice in the same second gives two distinct, complete archive folders (AC 40)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R8, Edge Cases: Starting over, AC 40)
**Requirement**: `TR-save-015`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Archive folders are `archive/<yyyy-MM-dd_HH-mm-ss>[-k]/`; a clash adds a number and none is overwritten.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: The clock for the folder name is injected (the wall clock is read only here, on the writer's side, and never in rules; this is file naming, not Simulation).

**Control Manifest Rules (this layer)**:
- Required: New game archives by one `Directory.Move`.
- Forbidden: Simulation never reads `DateTime`; the stamp is created in Persistence from an injected clock.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 40:*

- [ ] GIVEN a fixed clock, WHEN New game is confirmed twice within the same second, THEN two distinct, complete archive folders exist, the first named `archive/<yyyy-MM-dd_HH-mm-ss>` and the second `archive/<yyyy-MM-dd_HH-mm-ss>-1` (`k` is the first free integer, starting at 1), and neither was overwritten; a third confirmation in the same second gives `-2`.

---

## Implementation Notes

*Derived from ADR-0015 D1, D7:*

Run on the fake (`MoveDirectory` must throw or report a clash when the target exists, as the real one does). The numbering `-k` is the first free integer starting at 1: neither ADR-0015 D1/D7 nor the GDD (save-and-load.md AC 40) says where `k` starts, so this is a provisional choice, value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc. It parallels `save.recovered-<n>` in the same GDD, whose first copy is `-1`. The unsuffixed name is the first archive of that second.

---

## Out of Scope

- Story 050: the first archive.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveArchive.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/ArchiveNamingTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With a fixed clock, New game confirmed twice in the same second gives two complete archive folders `archive/<yyyy-MM-dd_HH-mm-ss>` and `...-1`, neither overwritten; a third in the same second gives `-2`.
  Given: fake files whose `MoveDirectory` throws/reports a clash when the target exists; fixed clock; a save present before each confirmation
  When: New game confirmed three times with the clock unchanged
  Then: folders `archive/2026-12-12_10-00-00`, `...-1`, `...-2` (for a fixed clock 2026-12-12 10:00:00) each hold the complete save set of their confirmation, content unchanged by later confirmations
  Edge cases: `-1` already taken by a stray folder -> next free is `-2` (first free integer); clock formatted with invariant culture and 24-hour time; `k` start at 1 provisional (2026-12-12)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/ArchiveNamingTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-050-new-game-archive-one-directory-move.md`
- Unlocks: None

## Open Questions

- ADR-0015 writes the suffix as `[-k]` without fixing where `k` starts or whether it is zero-padded. The test asserts distinctness and completeness, not the exact suffix.

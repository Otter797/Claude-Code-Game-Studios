# Story 017: The same snapshot always gives the same bytes: member order and ascending numeric keys

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R1: keys of keyed parts are invariant decimal strings)
**Requirement**: `TR-save-001`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Members are written in ADR-0013's table order; keyed parts (`home.pieces`, `containers`) in ascending numeric key order, the writer sorting the pooled buffer in place when it is not already ordered; the same snapshot gives the same bytes.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#. Never iterate a `Dictionary` or `HashSet` where order can change a result.

**Control Manifest Rules (this layer)**:
- Required: output has deterministic member and key order.
- Required: piece ids are invariant decimal strings.
- Forbidden: never iterate a `Dictionary` or `HashSet` where order can change a result.

---

## Acceptance Criteria

*From ADR-0015 D5 (Output form):*

- [ ] Writing the same snapshot twice, and writing a snapshot whose keyed buffer was filled in a shuffled order, produce byte-identical files with keys in ascending numeric order (for example 2, 10, 100, never 10, 100, 2), written by `Name(long)` as invariant decimal strings.

---

## Implementation Notes

*Derived from ADR-0015 D5:*

The keyed-part sort happens on the writer thread over the pooled buffer, in place, without allocation. Member order for the real parts is ADR-0013's table; this story proves the mechanism with a synthetic part, and the per-owner part writers keep their own table order.

---

## Out of Scope

- The real format-1 sample save byte-for-byte round trip (`save-and-load` epic, which owns `SaveModel` and the parts).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/JsonSaveWriter.cs`
- `StarHaul/Assets/Scripts/Persistence/KeyedBufferSorter.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/DeterministicOutputTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Writing the same snapshot twice, and a snapshot whose keyed buffer was filled in shuffled order, produce byte-identical files with keys in ascending numeric order written by Name(long).
  Given: a snapshot with keyed entries 2, 10, 100 and a second snapshot with the same entries inserted in the order 100, 2, 10 (fixed order, no random seed)
  When: the first is written twice and the second once
  Then: all three byte arrays are identical; keys appear as "2", "10", "100" in that order
  Edge cases: negative keys sort numerically before positive; a single key; long.MaxValue key; no entries

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/DeterministicOutputTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-015-json-save-writer-int64-digit-loop.md`
- Unlocks: `production/epics/persistence-store/story-054-save-size-under-budget.md`

# Story 012: Fnv1a64.Of matches the published FNV-1a 64 vectors over UTF-8 bytes

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (primitive; consumers are stream names and den ids, Storms seeding, Creature AI R11)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism primitives)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D6)
**ADR Decision Summary**: FNV-1a 64 is the one 64-bit hash of string ids, over the id's UTF-8 bytes (ordinal, no normalisation), offset basis `0xCBF29CE484222325`, prime `0x100000001B3`; never the engine's or .NET's `GetHashCode`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# arithmetic; no engine call. UTF-8 encoding of the id uses `System.Text.Encoding.UTF8`, which is available under both API compatibility levels.

**Control Manifest Rules (this layer)**:
- Required: FNV-1a 64 is the one 64-bit string-id hash — ADR-0005 D6
- Forbidden: `GetHashCode` (string or object) in rules — ADR-0005 D7

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria (no GDD AC):*

- [ ] `Fnv1a64.Of("")` equals `0xCBF29CE484222325`, and `Of("a")` and `Of("foobar")` match the published FNV-1a 64 test vectors, with the expected numbers copied from the reference source into the test fixture, never from the ADR; a non-ASCII id hashes its UTF-8 bytes (ordinal, no normalisation).

---

## Implementation Notes

*Derived from ADR-0005 D6 and Key Interfaces (`static ulong Of(string id)`):*

For each byte: `hash ^= b; hash *= 0x100000001B3` in `unchecked` arithmetic. Encode without allocating on the tick path where it is called per frame; the ids it hashes are fixed at setup (stream names, den ids), so a single allocation at seeding time is allowed but state it in a comment.

---

## Out of Scope

- Story 013: the 32-bit `spotjitter32/1` hash.
- Story 016: the IL2CPP release-player run.

---

## Files

- `StarHaul/Assets/Scripts/Core/Determinism/Fnv1a64.cs`
- `StarHaul/Assets/Tests/EditMode/Core/Fnv1a64Tests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Fnv1a64.Of("") equals 0xCBF29CE484222325, and Of("a") and Of("foobar") match the published FNV-1a 64 test vectors, with the expected numbers copied from the reference source into the test fixture, never from the ADR; a non-ASCII id hashes its UTF-8 bytes (ordinal, no normalisation).
  Given: a constant fixture with the published FNV-1a 64 vectors for "", "a" and "foobar", citing the reference source
  When: Fnv1a64.Of is called on each fixture input
  Then: each result equals its fixture value; Of("") == 0xCBF29CE484222325
  Edge cases: Of("\u00E9") (precomposed e-acute, bytes C3 A9) equals the FNV-1a 64 of that 2-byte sequence computed by a test-side byte loop; Of("e\u0301") (decomposed) differs from Of("\u00E9") (no normalisation); a non-BMP character (surrogate pair, 4 UTF-8 bytes) hashes its 4 bytes; "A" vs "a" differ (ordinal)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/Fnv1a64Tests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: `production/epics/tick-and-determinism/story-016-primitives-reference-vectors-il2cpp-release.md`

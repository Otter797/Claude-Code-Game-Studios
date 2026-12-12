# Story 053: New game draws a new `profileSeed` from the injected random source (AC 45, New game clause)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R8, R2 `profileSeed`, AC 45)
**Requirement**: `TR-save-015`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: New game archives `current/` and starts a New profile; ADR-0013 makes `profileSeed` a 64-bit integer drawn once when the profile is created and never changed, written as a plain JSON integer.
**ADR Version**: 2026-11-30 (ADR-0013, 2026-11-30)

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: The random source is injected; `System.Random` and `UnityEngine.Random` are never the generator (ADR-0013 guideline).

**Control Manifest Rules (this layer)**:
- Required: every 64-bit value is a `long`; unsigned words are written as `unchecked((long)u)`.
- Forbidden: never use `System.Random` or `UnityEngine.Random` in rules.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 45 (the New game clause; the first clause is `save-and-load`'s):*

- [ ] GIVEN an injected random source returning S = 0x8000000000000001, WHEN New game is confirmed, THEN the source is drawn again for the new profile and the new profile's `profileSeed` is S written as its `long` bit pattern, a plain JSON integer.

---

## Implementation Notes

*Derived from the GDD AC 45 and ADR-0013:*

The AC's first clause (create, save, migrate, load from backup keep `profileSeed` = S) exercises the profile and the migrations, which the `save-and-load` epic owns. This story covers only the draw on New game and the write path keeping the above-2^63 value exact.

---

## Out of Scope

- Creating the first profile at a fresh install and the migrate and backup-load clause (`save-and-load`).
- Run Flow and Storms deriving their seeds (their epics).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveArchive.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/NewGameProfileSeedTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: New game draws a new profileSeed from the injected random source and writes S = 0x8000000000000001 as its long bit pattern, a plain JSON integer.
  Given: an injected random source returning 0x8000000000000001 and recording draw count
  When: New game is confirmed and the new profile is saved
  Then: the source was drawn once more for the new profile; the profileSeed token is exactly -9223372036854775807 with no quotes; it reads back to the same ulong bit pattern
  Edge cases: source returning 0 and ulong.MaxValue (-1); old profile's seed absent from the new file

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/NewGameProfileSeedTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-050-new-game-archive-one-directory-move.md`, `production/epics/persistence-store/story-015-json-save-writer-int64-digit-loop.md`
- Unlocks: None

## Open Questions

- AC 45 is not in this epic's Definition of Done list (it lists 18, 19, 21 to 23, 25, 35, 36, 40, 44, 49 to 52), but TR-save-015 names the new `profileSeed`. Filed here for the New game clause only; the lead should confirm the split with `save-and-load`.

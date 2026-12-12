# Story 034: Backups rotate once per successful landing, never on a retry or a failed write (AC 50, first part)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcome 2, AC 50)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Rotation (only after a success): delete `bak3`; `bak2` to `bak3`; `bak1` to `bak2`; `bak0` to `bak1`, each a `File.Move`. A rotation error is logged and left for the next reconcile; it never fails the write or shows "Unsaved changes".
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# on the fake; `File.Move` behaviour per story 003.

**Control Manifest Rules (this layer)**:
- Required: backups rotate only after a successful landing (keep three).
- Forbidden: never shift a backup on a failed or retried write.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 50 (first part):*

- [ ] **GIVEN** a main file `A` with `bak1` = `B`, `bak2` = `C` and `bak3` = `D` (newest to oldest) and a file fake that blocks the replace on every attempt for three writes in a row, then lets the fourth write (`N`) through, **THEN** after the three failed writes the files are unchanged (main `A`, `bak1` `B`, `bak2` `C`, `bak3` `D`), and after the fourth the backups were rotated exactly once: main `N`, `bak1` = `A`, `bak2` = `B`, `bak3` = `C` (`D` deleted); and a rotation move that throws is logged, does not fail the write and is finished by the next reconcile.

---

## Implementation Notes

*Derived from ADR-0015 D2 step 6:*

The "rotation error left for reconcile" half is the ADR's text and is covered by the same test fixture with a throwing `Move`; the reconcile that finishes it is story 037.


Expected backups (2026-12-12 revision): one rotation per successful write, so `bak1` holds the save from before the first failure (the old main `A`) and `bak3` holds what was `bak2`. The earlier wording "backup 3 is the save from before the first failure" cannot hold under ADR-0015 D2 step 6 (it would need three rotations); this criterion follows the ADR.

**Open question for the GDD owner**: `design/gdd/save-and-load.md` AC 50 has the same contradiction ("backup 3 is the save from before the first failure" after one rotation). The GDD owner fixes it; this story does not edit the GDD.
---

## Out of Scope

- Story 035: the first write (AC 50, second part).
- Story 037: reconcile finishing a pending rotation.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/BackupRotation.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/BackupRotationTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With main `A`, `bak1` B, `bak2` C, `bak3` D and a fake blocking the replace for three writes then passing the fourth (`N`), files are unchanged after the three failures and rotated exactly once after the fourth (main N, bak1 A, bak2 B, bak3 C, D deleted); a throwing rotation move is logged, does not fail the write, and is left for reconcile.
  Given: file fake seeded with A, B, C, D; replace blocked on writes 1-3
  When: four writes, the fourth with content N; separately, a fixture whose rotation `Move` throws
  Then: after writes 1-3 every file byte-equal to before; after write 4 main N, bak1 A, bak2 B, bak3 C, D absent, exactly one rotation recorded; throwing Move: error logged (`LogAssert.Expect`), the write reports success, the half-rotated state remains for story 037
  Edge cases: fewer than three backups present (rotation shifts what exists); GDD AC 50 wording conflict ("backup 3 is before the first failure") is the GDD owner's to fix; spec follows ADR-0015 D2 step 6

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/BackupRotationTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-032-write-sequence-temp-flush-land.md`
- Unlocks: `production/epics/persistence-store/story-029-per-write-retry-budget.md` (its shared-budget case includes a blocked backup shift), `production/epics/persistence-store/story-037-reconcile-finish-pending-rotation.md`

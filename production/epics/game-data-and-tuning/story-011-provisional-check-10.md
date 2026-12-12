# Story 011: Provisional values fail check 10 in a release candidate only

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Release-candidate is a validator argument (`releaseCandidate`), never a scripting define; CI sets it from `STARHAUL_RELEASE_CANDIDATE=1` and `ReleaseBuild.Run` passes `true`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# in this story; the build-time wiring is story 050.

**Control Manifest Rules (this layer)**:
- Required: release-candidate reaches the validator only as its `releaseCandidate` argument
- Forbidden: reading release-candidate from a scripting define

---

## Acceptance Criteria

*From GDD AC 18:*

- [ ] **GIVEN** one value marked `provisional`, **WHEN** validated as a release-candidate build, **THEN** there is a check-10 record; **AND WHEN** validated as a development build, **THEN** it passes. *(Logic; R3, R9)*

---

## Implementation Notes

*Derived from ADR-0004 D5:*

Check 10 runs in the editor and CI only; start-up and keep run checks 1 to 9. The check reads `provisional: true` on the value and does not count `rationale`.

---

## Out of Scope

- Story 050 (AC54): failing the build before a player is produced.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/ProvisionalCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/ProvisionalCheckTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A provisional value gives a check-10 record when validated as release-candidate and passes as development.
  Given: a catalog fixture with one value provisional: true, otherwise valid
  When: validated with the release-candidate flag passed as a parameter (not a scripting define), then with the development flag
  Then: release-candidate gives exactly one check-10 record naming the value; development gives zero records
  Edge cases: zero provisional values in release-candidate gives zero records; check 10 does not depend on rationale text

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/ProvisionalCheckTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-008-tuning-record-missing-fields.md`
- Unlocks: `production/epics/game-data-and-tuning/story-050-release-gate-provisional-value.md`

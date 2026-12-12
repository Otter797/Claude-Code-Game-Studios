# Story 009: Tuning set keys match the owner's schema (check 6)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-001`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Each owner's schemas (tuning set, kinds, layout) live in `StarHaul.Simulation`; the validator checks sets against them in `StarHaul.Core` and reports missing, undeclared, duplicate and cross-set keys as check 6.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Required: a new record class or kind is a GD&T change first

---

## Acceptance Criteria

*From GDD AC 16:*

- [ ] **GIVEN** the Storms schema declares `interval_min_s` and the set lacks it, **WHEN** validated, **THEN** there is a check-6 record whose message is `tuning.storms is missing interval_min_s`; **AND GIVEN** the set holds an undeclared key `interval_mn_s`, **THEN** a check-6 record names it; **AND GIVEN** a key appearing twice in one set, **THEN** a check-6 record; **AND GIVEN** `full_pack_slow` in both `tuning.pack` and `tuning.player_controller`, **THEN** a check-6 record naming both sets. *(Logic; R4, R9)*

---

## Implementation Notes

*Derived from ADR-0004 D3/D4:*

Use test-local fixture schemas (a factory-built Storms schema), not the real owners' schemas, which belong to their epics. The one-owner rule (R4) means a key lives in exactly one set. A key duplicated within one object is already a check-4 record from the reader (D3); this criterion covers the set-level duplicate.

---

## Out of Scope

- Story 021 (AC55): an unreadable asset gives check 1 and no check 6.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/TuningSetKeyCheck.cs`, `Schema/TuningSetSchema.cs`
- `StarHaul/Assets/Tests/EditMode/Core/TuningSetKeyTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Set keys and duplicates (check 6).
  Given: a Storms schema declaring interval_min_s; fixture sets: (a) lacking interval_min_s, (b) holding undeclared key interval_mn_s, (c) a key written twice in one set, (d) full_pack_slow in both tuning.pack and tuning.player_controller
  When: each is validated
  Then: (a) one check-6 record with message exactly "tuning.storms is missing interval_min_s"; (b) one check-6 record naming interval_mn_s; (c) one check-6 record; (d) one check-6 record naming both set ids
  Edge cases: (c) gives one record, not two; a correctly complete set gives zero records

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/TuningSetKeyTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-008-tuning-record-missing-fields.md`
- Unlocks: stories 010, 021

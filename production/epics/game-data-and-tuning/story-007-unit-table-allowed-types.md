# Story 007: Unit table — every R5 unit accepted, `percent` and `ratio` refused

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: A new record class, kind or unit must be a GD&T change first; the ADR only encodes them. Units are validated in `StarHaul.Core`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Forbidden: adding a unit in code without the GDD R5 table changing first (ADR-0004 Implementation Guidelines)

---

## Acceptance Criteria

*From GDD AC 14:*

- [ ] **GIVEN** one value for every unit in the R5 table, each with an allowed type, **WHEN** validated, **THEN** all pass; **AND GIVEN** the units `percent` and `ratio`, **THEN** each gives a check-7 record. *(Logic; R5; parameterised over the table)*

---

## Implementation Notes

*Derived from ADR-0004 D1/D5:*

The unit list, each unit's allowed types and allowed ranges come from GDD R5 (read that table by heading when implementing); do not copy it from memory. The test is parameterised over the same table the validator uses, so a unit added to R5 without a case fails.

---

## Out of Scope

- Story 005: the unit-rule failure rows (`share` int, bool with unit `s`, ranges).

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/UnitTable.cs`
- `StarHaul/Assets/Tests/EditMode/Core/UnitTableTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Every R5 unit with an allowed type passes; units "percent" and "ratio" each give a check-7 record. (parameterised over the R5 table)
  Given: one factory-built value per R5 unit (s, m, m_per_s, m_per_s2, deg, deg_per_s, deg_per_px, share, multiplier, hp, hp_per_s, credits, count, per_s, level, hz, none) with an allowed type and a range inside the unit's allowed range; plus one value with unit percent and one with ratio
  When: validated
  Then: all R5 cases give zero records; percent and ratio each give exactly one check-7 record
  Edge cases: units allowing two types (hp, hp_per_s, level) are tested with both float and int; "m/s" (non-canonical spelling) gives a check-7 record

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/UnitTableTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-005-tuning-value-invalid-cases-table.md`
- Unlocks: story 008

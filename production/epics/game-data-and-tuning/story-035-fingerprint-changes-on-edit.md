# Story 035: Fingerprint changes for each rules edit (23b)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-013`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: D7 fixes the layout part of D4: layout fields become records by the definition rule, so the layout row of this criterion is no longer provisional.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every rule has an EditMode test using factory-built data

---

## Acceptance Criteria

*From GDD AC 23b (parameterised, one case per row):*

- [ ] **GIVEN** the golden fixture catalog and, one per case, a copy with one edit, **WHEN** each fingerprint is computed, **THEN** it differs from the golden literal for each of: one tuning value; one tuning min; one `apply` value; the order of a recipe's inputs; one definition field's value; one recipe input's count; one limits record's max; one limits record field's `apply`; one added or changed set constraint; one layout field (provisional on ADR-0004 for the layout's field list). *(Logic; D4; parameterised, one case per row)*

---

## Implementation Notes

*Derived from ADR-0004 D7:* extends the golden factory with edit hooks; one NUnit `TestCase` per row.

---

## Out of Scope

- Story 036: edits that must not change it.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Core/FingerprintSensitivityTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The fingerprint differs from the golden literal for each single rules edit. (parameterised, one case per row)
  Given: the golden catalog and a copy with exactly one edit: a tuning value; a tuning min; an apply value; a recipe's input order; a definition field value; a recipe input count; a limits max; a limits field apply; an added set constraint; a changed set constraint; a layout field
  When: each fingerprint is computed
  Then: each != golden literal
  Edge cases: the smallest representable change (one step) still changes the fingerprint

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/FingerprintSensitivityTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`
- Unlocks: None

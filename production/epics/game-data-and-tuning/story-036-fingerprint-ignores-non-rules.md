# Story 036: Fingerprint is unchanged by order, display and metadata edits (23c)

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
**ADR Decision Summary**: Excluded from the fingerprint: display data, `rationale`, `provisional`, `owner`, schema author defaults, `file_format`, a layout's `"bake"` header, development settings.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every rule has an EditMode test using factory-built data

---

## Acceptance Criteria

*From GDD AC 23c (parameterised, one case per row):*

- [ ] **GIVEN** the same, **WHEN** each fingerprint is computed, **THEN** it equals the golden literal for each of: the entries in shuffled order; one icon; one rationale; one owner; one provisional flag; an `apply` left at its default versus written as `live`; a float written as −0 versus +0; the same set constraints in another order; one schema author default; one in-definition constraint declared in a schema. *(Logic; D4; parameterised, one case per row)*

---

## Implementation Notes

*Derived from ADR-0004 D7:* canonical ordering sorts entries and constraints, and normalises −0 to +0. (A layout `"bake"` header change is also fingerprint-neutral by ADR-0004 D7; add it as an extra row only if the GDD's list is extended.)

---

## Out of Scope

- Story 035: edits that must change it.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Core/FingerprintStabilityTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The fingerprint equals the golden literal for each non-rules difference. (parameterised, one case per row)
  Given: the golden catalog and a copy with exactly one of: shuffled entry order; changed icon; changed rationale; changed owner; flipped provisional flag; apply omitted vs written "live"; float -0 vs +0; set constraints reordered; changed schema author default; changed in-definition schema constraint
  When: each fingerprint is computed
  Then: each == golden literal
  Edge cases: shuffled order uses a fixed permutation (no random seed)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/FingerprintStabilityTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`
- Unlocks: None

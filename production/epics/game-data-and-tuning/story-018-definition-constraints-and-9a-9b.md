# Story 018: In-definition constraints and 9a/9b skip rules

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-002`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Constraints may be declared on a kind schema (in-definition) as well as on a tuning set; both use checks 9a (form) and 9b (values), and a constraint over a key that failed check 6 is skipped.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 57:*

- [ ] **GIVEN** a creature schema with the constraint `see_m ≤ leash_m` and a creature with `see_m` 30 and `leash_m` 20, **WHEN** validated, **THEN** there is one check-9b record naming the definition and both fields; **AND GIVEN** set constraints naming an unknown key, using `=` between floats, and joining keys of different units, **THEN** each gives exactly one check-9a record and none reaches 9b; **AND GIVEN** a constraint naming a key that failed check 6, **THEN** no 9a or 9b record for it. *(Logic; R3, R9)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* reuse the story 010 evaluator; this adds definition-scope constraints. The creature schema is a test-local fixture.

---

## Out of Scope

- Story 010: the five operators and set-scope cases. Story 066 (AC38d): the same constraint on a live request.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/SetConstraintCheck.cs`, `DefinitionConstraintCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/DefinitionConstraintTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Definition constraints and 9a/9b (AC 57).
  Given: a creature schema constraint see_m <= leash_m and a creature with see_m 30, leash_m 20; set constraints naming an unknown key, using "=" between floats, and joining keys of different units; a constraint naming a key that failed check 6
  When: validated
  Then: one check-9b record naming the creature id, see_m and leash_m; each malformed set constraint gives exactly one 9a record and no 9b; the constraint on the check-6-failed key gives no 9a or 9b record (only the check-6 record exists)
  Edge cases: see_m = leash_m passes

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/DefinitionConstraintTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-010-set-constraints-9a-9b.md`, `production/epics/game-data-and-tuning/story-014-definition-schema-field-checks.md`
- Unlocks: story 066

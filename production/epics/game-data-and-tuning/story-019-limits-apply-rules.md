# Story 019: Limits fields' `apply` rules (check 4)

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
**ADR Decision Summary**: `storm` fields may not be `live`, and `set` records require every `limits.set` field to be `apply: restart`, both enforced at check 4.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 67:*

- [ ] **GIVEN** limits records whose fields have, one per case, `apply: next_run`, no `apply`, `apply: later`, and (in `limits.storm`) `apply: live`, **WHEN** validated, **THEN** the first passes and each of the others gives exactly one check-4 record naming the record and the field. *(Logic; R1, R9 check 4)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* every limits field requires an explicit `apply`. Also implement the `set` restart-only rule from ADR-0004 D5 where the test shape allows (not a separate AC).

---

## Out of Scope

- Story 069 (AC68): a `next_run` limits field changed live.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/LimitsCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/LimitsApplyTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Limits apply rules — apply next_run passes; no apply, apply later, and apply live in limits.storm each give exactly one check-4 record naming the record and field.
  Given: limits record fixtures, one per case
  When: validated
  Then: next_run: zero records; the other three: exactly one check-4 record each naming the limits record id and the field
  Edge cases: apply live in a limits record other than limits.storm also gives check 4

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/LimitsApplyTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-017-field-limits-records.md`
- Unlocks: story 069

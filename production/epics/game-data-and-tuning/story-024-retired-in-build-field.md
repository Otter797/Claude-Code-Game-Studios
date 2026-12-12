# Story 024: Check-3 record carries `retired_in`

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The retired list holds `<id> <build>` per line; the validator reports the build in the check-3 record.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 51:*

- [ ] **GIVEN** `ore.glint` on the retired list with the build `0.3.0`, **WHEN** a definition uses that id, **THEN** the check-3 record's `retired_in` field is `0.3.0`. *(Logic; R14)*

---

## Implementation Notes

*Derived from ADR-0004 D1:* extend the validation record with an optional `retired_in` field.

---

## Out of Scope

- Story 023: the check itself.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/RetiredIdCheck.cs`, `ValidationRecord.cs`
- `StarHaul/Assets/Tests/EditMode/Core/RetiredInTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The check-3 record for a definition using retired ore.glint (retired in 0.3.0) has retired_in = "0.3.0".
  Given: retired list entry ore.glint, build 0.3.0; a definition with id ore.glint
  When: validated
  Then: one check-3 record whose retired_in field equals "0.3.0"
  Edge cases: two retired entries with different builds report each one's own build

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/RetiredInTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-023-retired-ids-checks.md`
- Unlocks: None

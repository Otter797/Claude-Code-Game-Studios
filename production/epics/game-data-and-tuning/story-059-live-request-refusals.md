# Story 059: Live requests above max or breaking a constraint are refused, revision unchanged

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Each request is checked against the revision built from the requests accepted before it (D1, set or in-definition constraints); refusals carry check records for the panel and log; accepted ones become one new immutable revision.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# (`CatalogRevisionBuilder` in Core) with a fake Oxygen system and tick stub.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through `ILiveTuningSink.Submit` (development, solo only)

---

## Acceptance Criteria

*From GDD AC 35:*

- [ ] **GIVEN** the same, **WHEN** 5000 is typed for `oxygen_tank_s` (max 1200), **THEN** it is refused with the message `5000 is above max 1200` and the revision is unchanged; **AND WHEN** a change would break a constraint of the set, **THEN** it is refused with a check-9b record naming both keys, the panel message quoting the constraint, and the revision unchanged. *(Logic; R12, D1, R3)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* "the same" is AC34's setup (Oxygen set, `oxygen_tank_s` 420, max 1200, fake system). Uses a test-local Oxygen schema.

---

## Out of Scope

- Story 060: tick-boundary application. Story 061: batches.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Core/LiveRefusalTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the AC34 setup, WHEN 5000 is typed for oxygen_tank_s (max 1200), THEN it is refused with the message "5000 is above max 1200" and the revision is unchanged; AND WHEN a change would break a set constraint, THEN it is refused with a check-9b record naming both keys, the panel message quoting the constraint, and the revision unchanged.
  Given: test-local Oxygen schema, oxygen_tank_s 420 (max 1200), a test-local set constraint between two of its keys, fake Oxygen system, tick stub, catalog at revision 1
  When: (1) 5000 typed for oxygen_tank_s and the tick runs; (2) a value that violates the set constraint is requested and the tick runs
  Then: (1) refusal message equals "5000 is above max 1200"; revision number and fingerprint unchanged; fake system still holds 420; (2) a check-9b record naming both keys; panel message contains the constraint text; revision and fingerprint unchanged
  Edge cases: 1200 accepted (boundary); 1201 refused; each refusal writes exactly one structured log event

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/LiveRefusalTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-039-catalog-immutable-revisions.md`, `production/epics/game-data-and-tuning/story-010-set-constraints-9a-9b.md`
- Unlocks: stories 060, 061

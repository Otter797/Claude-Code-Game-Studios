# Story 042: `CatalogRegistry` hands values at Ready, at once after Ready, never after Failed

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `CatalogRegistry` is a static registration hub reset at `SubsystemRegistration`; scene objects register in `Awake` and unregister in `OnDestroy`; registrants get the current revision at Ready, or at once if Ready already; never after Failed.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` is HIGH risk; with domain reload off static initialisers do not rerun, so the reset is explicit (spike V1). The test calls the reset method directly.

**Control Manifest Rules (this layer)**:
- Required: every static is reset at `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`
- Required: scene objects register in `Awake` and unregister in `OnDestroy`
- Forbidden: reading tuning in `Awake`, `OnEnable` or `Start`

---

## Acceptance Criteria

*From GDD AC 73:*

- [ ] **GIVEN** the start-up registry with one registrant added before Ready, one added after Ready and one added after Failed, **WHEN** the catalog reaches Ready (or, in a second case, Failed), **THEN** the first is handed its values at Ready, the second at once on registering, the third never; **AND** a registrant destroyed before Ready is never handed values; **AND** the registry is empty after the `SubsystemRegistration` reset. *(Logic; R8)*

---

## Implementation Notes

*Derived from ADR-0004 D2:* `CatalogBootstrap.ResetStatics()` clears the bootstrap and the hub statics.

---

## Out of Scope

- Story 046: the PlayMode check that a scene object read nothing before Ready.

---

## Files

- `StarHaul/Assets/Scripts/Data/CatalogRegistry.cs`, `CatalogBootstrap.cs`
- `StarHaul/Assets/Tests/EditMode/Data/CatalogRegistryTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Start-up registry hands values to registrants at Ready / at once after Ready / never after Failed; destroyed registrants are never handed values; the registry is empty after the SubsystemRegistration reset.
  Given: a fake catalog driven to Ready (case 1) or Failed (case 2); registrants recording handed values
  When: R1 registers before Ready; the catalog reaches Ready; R2 registers after Ready; in case 2, R3 registers after Failed; R4 registers then is destroyed before Ready; CatalogBootstrap.ResetStatics() is called
  Then: R1 handed once at Ready; R2 handed once immediately on registering; R3 never; R4 never; registry count == 0 after ResetStatics
  Edge cases: no registrant handed values twice; registering the same registrant twice

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Data/CatalogRegistryTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`
- Unlocks: stories 046, 081

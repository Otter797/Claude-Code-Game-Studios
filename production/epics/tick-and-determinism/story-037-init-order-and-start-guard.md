# Story 037: The bootstrap runs initialisation steps 1 to 8 in order and holds StartSolo until the catalog is Ready

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R1, States: the start sequence)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the initialisation order; architecture.md §5 is its source)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D1: installs the PlayerLoop entry once); ADR-0014 D5 (bootstrap roots); ADR-0004 D2 (bootstrap scene, catalog path)
**ADR Decision Summary**: Start-up order (architecture.md §5): reset statics (domain reload off); additively load the bootstrap scene and move its roots to `DontDestroyOnLoad`; the catalog Loading → Validating → Ready; Input; the persistence store opens; the guarded `ISessionHost.StartSolo()`; the Simulation is built by constructor injection and `LoadAndWait`; Resolving then the home scene then At Home. This epic owns the order and the hook that installs the PlayerLoop entry once.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `RuntimeInitializeOnLoadMethod(SubsystemRegistration / BeforeSceneLoad)` fire on every Play Mode entry and static field initialisers do not rerun (spike S3/V1). The ordering is a plain-C# step list so it can be tested in EditMode with fakes for the steps other epics own.

**Control Manifest Rules (this layer)**:
- Required: every static is reset at `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` — ADR-0004 Status (spike V1), ADR-0005 D1, ADR-0014 D7
- Required: bootstrap roots (NetworkManager, catalog, session, Input) are `DontDestroyOnLoad` — ADR-0014 D5
- Required: `ISessionHost.StartSolo()` is guarded until catalog Ready; no Addressables on the catalog path — architecture.md §5, ADR-0004

---

## Acceptance Criteria

*From architecture.md §5 "Initialisation order" and the epic Overview (no GDD AC of its own; GDD AC 1 is story 039):*

- [ ] **GIVEN** recording fakes for every step, **WHEN** start-up runs, **THEN** the calls are exactly once each and in this order: reset statics, additive bootstrap scene load with roots to `DontDestroyOnLoad`, catalog (Loading, Validating, Ready), Input, persistence store open, `StartSolo()`, Simulation build then `LoadAndWait`, Resolving then home scene load; **GIVEN** the catalog reports a data error instead of Ready, **THEN** `StartSolo()` is never called and no later step runs.

---

## Implementation Notes

*Derived from architecture.md §5 and ADR-0005 D1:*

This epic owns the ordering and the hook that installs the PlayerLoop entry once (story 023); steps 3 and 4 belong to `game-data-and-tuning` and `input`, step 5 to `persistence-store`, and steps 6 to 8 are carried out by `network-session-and-physics` and `session-and-authority`. Here: the ordered step list (`BootSequence`), each step an interface the owning epic implements, the guard, and the install-once hook. Thread boundaries: only the Persistence writer thread is off the main thread.

**Open question**: architecture.md §5 step 5 carries a pointer to Save & Load OQ13c (whether the title screen reads without the store's lock). The order here follows §5 as written; revisit if OQ13c changes where step 5 sits.

---

## Out of Scope

- Stories 038 and 039: the bootstrap scene mechanics and GDD AC 1.
- The catalog, input, store, host and session steps themselves: their epics.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Bootstrap/BootSequence.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/BootSequenceTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN recording fakes for every step, WHEN start-up runs, THEN the calls are exactly once each and in this order: reset statics, additive bootstrap scene load with roots to DontDestroyOnLoad, catalog (Loading, Validating, Ready), Input, persistence store open, StartSolo(), Simulation build then LoadAndWait, Resolving then home scene load; GIVEN the catalog reports a data error instead of Ready, THEN StartSolo() is never called and no later step runs.
  Given: a BootSequence with a recording fake for each step interface writing to one call log; the catalog fake scripted to report Loading, Validating, Ready
  When: the sequence runs to completion
  Then: the log equals exactly [ResetStatics, LoadBootstrapAdditive, MoveRootsToDDOL, Catalog.Loading, Catalog.Validating, Catalog.Ready, Input, Store.Open, StartSolo, Simulation.Build, LoadAndWait, Resolving, HomeSceneLoad], each once
  Edge cases: catalog fake reports DataError after Validating: log stops at the catalog entries, StartSolo count == 0, Input/Store/Simulation/Load/Home counts == 0; catalog Ready reported late (after several pumps) still holds StartSolo until Ready; running the sequence twice in one domain (domain reload off) does not install the PlayerLoop entry twice

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/BootSequenceTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-023-installer-remove-then-insert-head-of-update.md`
- Unlocks: `production/epics/tick-and-determinism/story-038-bootstrap-scene-additive-ddol.md`, `production/epics/tick-and-determinism/story-039-fresh-install-start-to-home.md`

# Story 032: An EditMode scan finds no FixedUpdate method and no PlayerLoop write outside PlayerLoopInstaller

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6: the tick is not driven from FixedUpdate or Netcode's network tick)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (Implementation Guidelines); ADR-0014 D1
**ADR Decision Summary**: Game logic must run only from `FramePipeline` slots or MonoBehaviour `Update`/`LateUpdate` Presentation code that reads published state; it must never run from `FixedUpdate`, a coroutine that changes state, Netcode's network tick, or a second custom PlayerLoop entry.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Same IL-scan technique as story 015. Test fixtures and spike code under `StarHaul/Assets/Spikes/` are excluded from the scan; the scan covers the shipped game assemblies. ADR-0008's prefab scan for `FixedUpdate` and `OnCollision*` is a separate test in `network-session-and-physics`.

**Control Manifest Rules (this layer)**:
- Forbidden: never tick the Simulation from `FixedUpdate`, a state-changing coroutine, Netcode's network tick, or a second custom PlayerLoop entry; never read Netcode network time — ADR-0005, ADR-0014 D1
- Required: game logic runs only from `FramePipeline` slots or Presentation `Update`/`LateUpdate` reading published state — ADR-0005

---

## Acceptance Criteria

*From ADR-0005 Implementation Guidelines (no GDD AC):*

- [ ] An EditMode architecture test fails when a shipped game assembly declares a `FixedUpdate` method, calls `PlayerLoop.SetPlayerLoop` anywhere except `PlayerLoopInstaller`, or registers for Netcode's network tick, shown by running the scan against a deliberately offending fixture, and passes on the real assemblies.

---

## Implementation Notes

*Derived from ADR-0005 Implementation Guidelines:*

Match by method name and signature in IL, not source text. The "state-changing coroutine" rule is not mechanically scannable; it stays a code-review rule and is out of scope for the test.

---

## Out of Scope

- Story 015: forbidden time, random and hash APIs in Simulation.
- A coroutine that changes state (review rule, not scanned).

---

## Files

- `StarHaul/Assets/Tests/EditMode/Architecture/TickEntryRulesTests.cs`
- `StarHaul/Assets/Tests/EditMode/Architecture/Fixtures/` (offending fixture)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: An EditMode architecture test fails when a shipped game assembly declares a FixedUpdate method, calls PlayerLoop.SetPlayerLoop anywhere except PlayerLoopInstaller, or registers for Netcode's network tick, shown by running the scan against a deliberately offending fixture, and passes on the real assemblies.
  Given: an IL scanner; a test-only fixture assembly with (1) a MonoBehaviour declaring void FixedUpdate(), (2) a class other than PlayerLoopInstaller calling PlayerLoop.SetPlayerLoop, (3) a subscription to NetworkTickSystem.Tick and a NetworkUpdateLoop.RegisterNetworkUpdate call; the shipped StarHaul.* runtime assemblies (excluding Editor, Tests and Spikes)
  When: the scanner runs on the fixture, then on the shipped assemblies
  Then: the fixture yields one named violation per offending construct (4 total); the shipped assemblies yield zero
  Edge cases: a FixedUpdate with a non-standard signature (e.g. with a parameter) is not flagged; PlayerLoopInstaller's own SetPlayerLoop call is allowed; a private FixedUpdate is still flagged; "Netcode network tick" read as NetworkTickSystem.Tick and RegisterNetworkUpdate (confirm with author)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Architecture/TickEntryRulesTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: None

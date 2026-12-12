# Story 024: The installer logs an error naming NetworkEarlyUpdate when it is missing from EarlyUpdate

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6: the entry comes after network receive)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D1)
**ADR Decision Summary**: At `BeforeSceneLoad` the installer checks that `Unity.Netcode.NetworkUpdateLoop+NetworkEarlyUpdate` is present in `EarlyUpdate` and logs an error naming it if not, so "after network receive" can be trusted.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1), NGO 2.14.0 | **Risk**: HIGH
**Engine Notes**: NGO inserts its stages into the loop itself; the type name `Unity.Netcode.NetworkUpdateLoop+NetworkEarlyUpdate` is the NGO 2.14.0 name seen in S1 and S1-bis. A NGO upgrade can rename it, which is what the check exists to catch.

**Control Manifest Rules (this layer)**:
- Required: the installer checks `NetworkEarlyUpdate` is present — ADR-0005 D1
- Forbidden: reading Netcode network time in rules — ADR-0005, ADR-0014 D1

---

## Acceptance Criteria

*From ADR-0005 D1 (no GDD AC):*

- [ ] **GIVEN** a player loop tree whose `EarlyUpdate` lacks `NetworkEarlyUpdate`, **THEN** the installer logs exactly one error whose text names `Unity.Netcode.NetworkUpdateLoop+NetworkEarlyUpdate`, and carries on to insert the `StarHaulFrame` entry and set the loop; **GIVEN** a tree that has it, **THEN** nothing is logged.

---

## Implementation Notes

*Derived from ADR-0005 D1:*

Check by the subsystem's type name in the `EarlyUpdate` phase; assert the log with `LogAssert.Expect` in the test. ADR-0005 D1 gives the installer's steps in order: read the loop, remove every `StarHaulFrame`, insert one at the head of `Update`, check `NetworkEarlyUpdate` ("logs an error naming it if not"), then "sets the loop". It names no step that stops after the check, and the same ADR's pipeline rule is "logs and continues" (D2). So the criterion is log and carry on, not stop.

**Provisional choice for the technical director to confirm**: log an error and carry on (insert and set the loop anyway), so the game still ticks and the error is visible. Stopping instead would leave no tick at all after an NGO rename. Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc beyond the ADR's step order.

---

## Out of Scope

- Story 023: remove and insert. Story 004: the recorded phase order.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/PlayerLoopInstaller.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/PlayerLoopInstallerTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: Given a player loop tree whose `EarlyUpdate` lacks `NetworkEarlyUpdate`, the installer logs exactly one error naming `Unity.Netcode.NetworkUpdateLoop+NetworkEarlyUpdate` and still inserts `StarHaulFrame` and sets the loop; given a tree that has it, nothing is logged.
  Given: two hand-built `PlayerLoopSystem` trees (one without the `NetworkEarlyUpdate` subsystem in `EarlyUpdate`, one with it) and an installer whose loop read/set is injectable
  When: the installer runs on each tree
  Then: tree without: `LogAssert.Expect(LogType.Error, regex containing "Unity.Netcode.NetworkUpdateLoop+NetworkEarlyUpdate")` exactly once, and the set tree has exactly one `StarHaulFrame` at the head of `Update`; tree with: `LogAssert.NoUnexpectedReceived()` and the same single `StarHaulFrame` insertion
  Edge cases: `NetworkEarlyUpdate` present but in a phase other than `EarlyUpdate` counts as missing (one error); tree already containing one or more `StarHaulFrame` entries still ends with exactly one; the check matches by type full name, not by display string

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/PlayerLoopInstallerTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-023-installer-remove-then-insert-head-of-update.md`
- Unlocks: None

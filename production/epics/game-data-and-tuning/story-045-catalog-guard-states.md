# Story 045: `CatalogGuard` answers no outside Ready and names the caller

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC26b tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `CatalogGuard : ICatalogGuard` answers "may a session start / may a save load" (yes only in Ready).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: `ISessionHost.StartSolo()` and `ISaveQueue.LoadAndWait()` are awaited behind `CatalogGuard`

---

## Acceptance Criteria

*From GDD AC 26b:*

- [ ] **GIVEN** the catalog in each of Unloaded, Loading, Validating and Failed, **WHEN** the start-up code's catalog guard is asked whether a session may start or a save may load, **THEN** it answers no with an error naming the caller; in Ready it answers yes. The real refusal inside `StartSolo()` and `LoadAndWait()` is tested by Session & Authority. *(Logic; States ordering)*

---

## Implementation Notes

*Derived from ADR-0004 D2:* only the guard's own answer is tested here. The guard class can be built now; the Blocked mark follows the GDD's provisional list and the open question below.

---

## Out of Scope

- Session & Authority's refusal inside `StartSolo()` and `LoadAndWait()`.

---

## Files

- `StarHaul/Assets/Scripts/Data/CatalogGuard.cs`
- `StarHaul/Assets/Tests/EditMode/Data/CatalogGuardTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the catalog in each of Unloaded, Loading, Validating and Failed, WHEN the start-up code's catalog guard is asked whether a session may start or a save may load, THEN it answers no with an error naming the caller; in Ready it answers yes.
  Given: a CatalogGuard over a catalog state source set by the test to each of Unloaded, Loading, Validating, Failed, Ready ([TestCase] per state x caller)
  When: the guard is asked "may a session start" with caller "StartSolo" and "may a save load" with caller "LoadAndWait"
  Then: in Unloaded, Loading, Validating and Failed the answer is no and the error text contains the caller name ("StartSolo" / "LoadAndWait") and the current state; in Ready the answer is yes with no error
  Edge cases: 5 states x 2 questions = 10 cases, all enumerated; a state transition Ready -> (none allowed) / Failed is terminal so Failed always answers no; the guard holds no cached answer (ask in Loading, move to Ready, ask again -> yes)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Data/CatalogGuardTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Open Questions

- The GDD lists 26b as provisional on S&A although the criterion only tests the guard's answer. Producer may release this story from Blocked.

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-043-failed-state-terminal.md`
- Unlocks: story 046

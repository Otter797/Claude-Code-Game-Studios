# Story 060: A live change applies from the next tick and logs one structured event

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC34 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0001)
**ADR Decision Summary**: At the first tick in At Home or In Run, Authority hands queued requests to `CatalogRevisionBuilder`; accepted ones become one new revision; each Simulation system implements `ITunable<TTuning>.Retune(TTuning next)`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with a fake Oxygen system and a tick stub; the real queue is S&A's.

**Control Manifest Rules (this layer)**:
- Required: Simulation systems with tuning implement `ITunable<TTuning>.Retune(TTuning next)`; live tuning goes only through `ILiveTuningSink.Submit`

---

## Acceptance Criteria

*From GDD AC 34:*

- [ ] **GIVEN** the Authority layer's tuning-apply step with a fake Oxygen system and a tick stub, and `oxygen_tank_s` 420, **WHEN** a change to 600 is queued during tick 100, **THEN** the system still has 420 during tick 100 and has 600 from tick 101; the oxygen already used is unchanged; a structured event records `tuning.oxygen`, `oxygen_tank_s`, 420, 600, revision 2; and the fingerprint differs from revision 1's. *(Logic; R12)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* every accepted, held, applied and refused change is one structured log event (R12 step 5). Define `ITunable<TTuning>` and `ILiveTuningSink` in the contract ADR-0004 Key Interfaces shows if S&A has not.

---

## Out of Scope

- Story 061: batching. Story 062: apply modes.

---

## Files

- `StarHaul/Assets/Scripts/Authority/TuningApplyStep.cs`, `ILiveTuningSink.cs`, `Simulation/ITunable.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/TuningApplyTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the tuning-apply step with a fake Oxygen system, a tick stub and oxygen_tank_s 420, WHEN a change to 600 is queued during tick 100, THEN the system has 420 during tick 100 and 600 from tick 101; oxygen used is unchanged; a structured event records tuning.oxygen, oxygen_tank_s, 420, 600, revision 2; the fingerprint differs from revision 1's.
  Given: catalog revision 1 with oxygen_tank_s 420; fake Oxygen system implementing ITunable<OxygenTuning> recording the value seen each tick and holding an oxygen-used amount; tick stub; capturing log sink
  When: the tick stub advances to tick 100, a request for 600 is queued mid-tick, then tick 101 starts
  Then: value seen during tick 100 == 420; value at tick 101 == 600; oxygen-used amount after Retune equals the amount before; exactly one structured event with set tuning.oxygen, key oxygen_tank_s, old 420, new 600, revision 2; fingerprint(rev 2) != fingerprint(rev 1)
  Edge cases: no request queued -> revision stays 1 at tick 101; Retune called exactly once

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/TuningApplyTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-059-live-request-refusals.md`, `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`, and a story in the `session-and-authority` epic providing the tick and request queue (not yet written)
- Unlocks: stories 055, 061, 062, 063

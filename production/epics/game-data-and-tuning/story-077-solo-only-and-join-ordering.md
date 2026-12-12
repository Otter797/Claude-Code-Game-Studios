# Story 077: Live tuning is solo only; join and change ordering in one tick

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC39 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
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
**ADR Decision Summary**: Live tuning is development builds, solo only; a revision never crosses the network; the join check compares revision-1 fingerprints and refuses a modified host (full co-op wiring is Tier 2a).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with a fake session.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through the request queue, solo only

---

## Acceptance Criteria

*From GDD AC 39:*

- [ ] **GIVEN** a fake session with two players, **WHEN** a live change is requested, **THEN** it is refused; **AND GIVEN** a solo session at revision 2 whose fingerprint differs from revision 1's, **WHEN** a join is requested, **THEN** it is refused; **AND GIVEN** a session at revision 3 whose changes were all reset to the loaded values, **THEN** a join is accepted for checking; **AND GIVEN** a solo session at revision 1 where a join and a live change are queued in that order in one tick, **THEN** the join is handled first and the change is then refused. *(Logic; R12, Edge Cases)*

---

## Implementation Notes

*Derived from ADR-0004 D7/D8:* join refusal reason `catalog_mismatch`; the message and transport are the co-op ADR's. Only the gate logic is tested here.

---

## Out of Scope

- Story 082: no network messages. R13's join refusal against a peer's fingerprint (co-op design doc).

---

## Files

- `StarHaul/Assets/Scripts/Authority/LiveTuningGate.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/SoloOnlyTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a fake two-player session, a live change is refused; a solo session at revision 2 with a modified fingerprint refuses a join; a session at revision 3 reset to loaded values accepts a join for checking; a join and a live change queued in that order in one tick are handled join first, then the change is refused.
  Given: fake session (player count settable), catalog revision builder, join gate comparing Revision1Fingerprint / current Fingerprint, tick stub, capturing log sink
  When/Then (one test per case):
    (a) two players, live change requested -> refused (solo only); revision unchanged
    (b) solo, revision 2, Fingerprint != Revision1Fingerprint, join requested -> refused with reason catalog_mismatch
    (c) solo, revision 3, all changes reset so Fingerprint == Revision1Fingerprint, join requested -> accepted for checking
    (d) solo, revision 1, join then live change queued in one tick -> join handled first (session now two players), live change refused; revision stays 1
  Edge cases: (d) reversed order (change then join) -> change applies to revision 2, join then refused as catalog_mismatch; one log event per refusal

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/SoloOnlyTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-073-reset-fingerprint-not-modified.md`, `production/epics/game-data-and-tuning/story-062-apply-modes.md`
- Unlocks: story 082

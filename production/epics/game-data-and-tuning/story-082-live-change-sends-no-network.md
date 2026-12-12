# Story 082: A live change sends no network message in a solo session

> **Epic**: Game Data & Tuning
> **Status**: Blocked — BLOCKED: GDD marks AC66 provisional on the co-op ADR for the transport interface (no co-op ADR yet)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-011`, `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0001)
**ADR Decision Summary**: A revision never crosses the network; every build is a host-authoritative NGO session, solo included.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with a spy transport interface.

**Control Manifest Rules (this layer)**:
- Required: one process only; the catalog is not networked

---

## Acceptance Criteria

*From GDD AC 66:*

- [ ] **GIVEN** a solo session with a spy network transport, **WHEN** a live change makes a new revision, **THEN** the transport sends zero messages. *(Logic; R10; provisional on the co-op ADR for the transport interface)*

---

## Implementation Notes

*Derived from ADR-0004 D7/D8:* needs a transport seam from Session & Authority.

---

## Out of Scope

- Co-op join refusal (Tier 2a, own criterion in the co-op design doc).

---

## Files

- `StarHaul/Assets/Tests/EditMode/Authority/NoNetworkOnRevisionTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a solo session with a spy network transport, WHEN a live change makes a new revision, THEN the transport sends zero messages. (Sequencing: blocked until Session & Authority / co-op ADR provide the transport seam.)
  Given: solo session wired to a spy transport implementing the Session & Authority transport interface; catalog revision 1; tick stub
  When: a valid live change is queued and the tick produces revision 2
  Then: spy transport recorded send count == 0 (from queue through publish)
  Edge cases: a refused change also sends 0 messages; a reset producing revision 3 sends 0 messages

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/NoNetworkOnRevisionTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-077-solo-only-and-join-ordering.md`
- Unlocks: None

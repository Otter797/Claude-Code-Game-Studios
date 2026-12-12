# Story 039: A fresh-install start logs catalog Ready, Starting, Loading (new), At Home in order, median 2 s or less

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: L
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R1, States, Game Feel; Acceptance Criterion 1)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (AC 1 traces to R1 and the start-up states; the registry's TR-session-001 is `session-and-authority`'s)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0014: Amendment to ADR-0001 (D5, D7); ADR-0005 D1; ADR-0007 (reference machine and budgets); ADR-0001 Verification 1 (transport)
**ADR Decision Summary**: Solo is an NGO host on a single-player transport (no socket, no firewall prompt); start-up follows architecture.md §5 from the bootstrap scene to At Home; the 2 s median is measured on the ADR-0007 reference machine.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1), NGO 2.14.0 with `SinglePlayerTransport` | **Risk**: HIGH
**Engine Notes**: The GDD marks this criterion "provisional on ADR-0001 Verification 1 for the transport" (no socket, no firewall rule, no perceptible start-up cost). Run it in a non-development standalone Windows IL2CPP build as a user with no firewall rule for the game, the save directory deleted before each start. It cannot finish until the catalog, store, host, session and home scene exist; this epic owns the criterion and the order, the others supply the steps.

**Control Manifest Rules (this layer)**:
- Required: start-up in architecture.md §5 order; `StartSolo()` guarded until catalog Ready — architecture.md §5, ADR-0004
- Required: reference machine i9-10850K, RTX 5060 Ti, 64 GB, Windows 11 Pro; 1920x1080; VSync off, uncapped — ADR-0007
- Forbidden: no offline path (solo is always an NGO host) — ADR-0001, ADR-0014

---

## Acceptance Criteria

*From GDD `design/gdd/session-and-authority.md`, Acceptance Criterion 1 (Integration; [A]; R1, States, Game Feel; provisional on ADR-0001 Verification 1):*

- [ ] **GIVEN** a fresh install (the save directory deleted before each start), in a non-development standalone Windows build run by a user with no firewall rule for the game, **WHEN** the player presses Play, **THEN** the log shows catalog Ready → Starting → Loading (result: new) → At Home in that order, and the median of 5 starts from Play to At Home is at most 2 s on the reference machine (ADR-0007) (Game Feel).

---

## Implementation Notes

*Derived from architecture.md §5 and the GDD's Game Feel section:*

Each log line is emitted by the owning step (catalog, host start, load, session state); this story adds the test harness that parses the log for the order, measures Play-to-At-Home from process start or the Play press as the GDD's Game Feel section defines it, takes 5 starts and reports the median. A documented check (a dated record with the 5 timings and the log excerpt) is the evidence for a standalone build; an automated PlayMode test cannot run the "no firewall rule" condition.

**Open question**: GDD AC 1 is "provisional on ADR-0001 Verification 1 for the transport"; the status of that verification is `session-and-authority`'s open item (its epic says "run first"). Confirm it has passed before closing this story. Also: where "Play" starts the timer (button press vs process start) should be read from the GDD's Game Feel section when implementing.

---

## Out of Scope

- GDD AC 2 (the screenshot at At Home with no dialog): not assigned to this epic.
- The steps themselves: `game-data-and-tuning`, `persistence-store`, `session-and-authority`, `network-session-and-physics`, `home-valley`.

---

## Files

- `StarHaul/Assets/Tests/PlayMode/Tick/StartToHomeTests.cs`
- `production/qa/start-to-home-2026-12-XX.md` (5 timings and log excerpt; date set when run)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

1. Make a non-development standalone Windows build; on the ADR-0007 reference machine, remove any Windows Firewall rule for the game executable and run as a user with no rule. Confirm ADR-0001 Verification 1 has passed before recording a result.
2. Delete the save directory.
3. Launch the build and press Play on the title screen. The timer starts at the Play press (GDD Game Feel: "from pressing Play").
   Expected: no firewall or other dialog appears.
4. Wait for At Home; collect the log.
   Expected: log lines appear in this order: catalog Ready -> Starting -> Loading (result: new) -> At Home; the harness reports the Play-press-to-At-Home time.
5. Quit, and repeat steps 2-4 until 5 starts are recorded.
   Expected: median of the 5 times <= 2.0 s; all 5 logs show the order above.
6. Write the dated record with the build id, machine, the 5 timings, the median and a log excerpt.
   Retain: a screenshot of the At Home screen from one start with the log/timing overlay or console visible, saved as production/qa/evidence/tick-and-determinism-039-fresh-start.png.
Note: standalone build on the reference machine required; DEFERRED, not BLOCKED.

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/PlayMode/Tick/StartToHomeTests.cs` for the log order, OR the documented playtest record above with the 5 timings.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-031-entry-runs-once-per-frame-playmode.md`, `production/epics/tick-and-determinism/story-037-init-order-and-start-guard.md`, `production/epics/tick-and-determinism/story-038-bootstrap-scene-additive-ddol.md`; also the catalog, persistence store, session and host stories of `game-data-and-tuning`, `persistence-store`, `session-and-authority` and `network-session-and-physics` (none written yet; add their paths when they exist)
- Unlocks: None

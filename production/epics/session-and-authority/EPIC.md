# Epic: Session & Authority

> **Layer**: Foundation
> **GDD**: design/gdd/session-and-authority.md
> **Architecture Module**: Session & Authority (session state machine, request queue, published state, play-time clock, `IHomeSimulation`, run sequences, save orchestration)
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories session-and-authority`
> **Manifest Version**: 2026-12-05
> **Milestone**: A

## Overview

Session & Authority (S&A) is the referee every change to Star Haul's game state passes through. When the player presses Play it starts a session: a host with one player in solo play, the same host with friends in co-op later. It does four jobs. It takes requests: every action that changes the game arrives as a request, is checked by the rules and is applied or refused with a reason. It keeps time: it advances the play-time clock that storms are scheduled on, and stops everything when the game is paused. It decides when to save and when to wait: after each change at home it hands a snapshot to the save queue, and at run start, run end and an abandoned run found at start-up it holds the game in a short "saving" state until the write is confirmed. And it runs the session lifecycle: start-up, loading the save, home, runs and quitting. It owns no game rule; the rules live in the systems it calls. In solo play the player must not be able to tell a session was started.

The architecture module owns the session state machine, the frozen flag and reason, the on-a-run flag, the model revision, the request queue, the play-time clock and the `playerId` binding. It exposes `ISessionHost`, the request envelope and results, published state and change lists, the `IHomeSimulation` facade (it assembles it) and the run sequences. It consumes the catalog, every Simulation system and `ISaveQueue` (as sole caller).

This epic is the session and rules part of three epics split out of the Session & Authority module. The other two are `tick-and-determinism` (the PlayerLoop entry `StarHaulFrame`, the 30 Hz accumulator and tick orders, bootstrap order, `pcg32/1` and `spotjitter32/1`) and `network-session-and-physics` (the NGO session, `playerId` binding, `IWorldQuery` implementation, replication, physics mode). Here the rules are plain C# tested against fakes of the owning systems, `IHomeSimulation`, `ISaveQueue` and an injected clock, as the GDD's acceptance criteria require.

ADR rationale. ADR-0001 and its amendment ADR-0014 fix that handlers only enqueue, one drain runs per frame before ticks, each request gets exactly one result, and change lists are stamped with the model revision with a full state sent on request after a gap. ADR-0003 and ADR-0013 give the play-time storm clock (int64 ms, `AdvanceTo` after each home tick) and the save-at-safe-points rules, with ADR-0015 giving the write path and quit drain behind `ISaveQueue`. ADR-0005 supplies the tick-skipped-while-paused rule and the clock slots H5/T11. Pause is an explicit flag, never `timeScale`.

Engine risk is HIGH (ADR-0001, 0003, 0005, 0013, 0014 and 0015 all rate HIGH). Open items a story must run first: ADR-0001 Verification 1 (no socket, no firewall prompt, no perceptible start-up cost; GDD criterion 1 is provisional on it, and that criterion is assigned to `tick-and-determinism`), the ADR-0014 spike item on chunked full state (the chunking size is still marked TBD in TR-session-006), and ADR-0014 item 8 (`OnApplicationPause` on minimise in an exclusive-fullscreen IL2CPP player) for the focus auto-pause criterion. Spike S4 (`wantsToQuit`, PASS on 2026-11-30) covers the quit bridge, which `network-session-and-physics` builds.

Build order and dependencies. Build `game-data-and-tuning` (the catalog; the guard blocks `StartSolo` until Ready) and `tick-and-determinism` first, then `persistence-store` (the writer behind `ISaveQueue`, of which S&A is the sole caller; the interface stays where ADR-0002 and ADR-0015 put it), then this epic, then `network-session-and-physics`, whose RPC handlers enqueue into this epic's queue. Architecture.md section 5 puts the store at step 5, before the host start at step 6 and the Simulation build at step 7. `input` depends on this epic for the frozen flag and requests. Every Core, Feature and Presentation epic builds on it: each Simulation system is built and called by S&A, and each presentation reads its published state. The `StarHaul.Authority` assembly may reference Core, Simulation, Data, Persistence and NGO (ADR-0004 D4).

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Host-authoritative co-op on NGO; solo is a real one-player host; rules in plain C# apart from networking and presentation | HIGH |
| ADR-0014 | Amends ADR-0001: request handling, revision streams, scene flow under the host, quit bridge; single owner of `IWorldQuery` | HIGH |
| ADR-0005 | Fixed tick orders; ticks skipped while paused; clock slots H5 and T11 | HIGH |
| ADR-0003 | Home pieces and play-time storm clock in one save document; saves written by a single background writer; deterministic storm resolution; quit drain | HIGH |
| ADR-0013 | Save format 1 amended: every approved field, int64 clocks, named RNG, 64-bit values as plain JSON integers | HIGH |
| ADR-0015 | Windows save write path and serializer behind `ISaveQueue`; saves under `persistentDataPath/Saves/` | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-session-003 | Request envelope with u32 seq; reliable ordered; duplicate/unknown/malformed (R3, R5) | ADR-0001, ADR-0014 D3 ✅ |
| TR-session-004 | Handlers enqueue; one drain per frame before ticks; check order; one result per request (R4) | ADR-0014 D3, ADR-0005 P6 ✅ |
| TR-session-005 | Closed session state machine and intent×state matrix; frozen and on-a-run flags (R3, R5) | ADR-0001, ADR-0014 D3 ✅ |
| TR-session-006 | Model vs catalog revision; full resync on gap; chunking TBD (R4, R8) | ADR-0014 ✅ |
| TR-session-011 | Pause is an explicit flag, never timeScale; runInBackground; focus auto-pause (R9) | ADR-0003, ADR-0005 P7 (ticks skipped while paused) ✅ |
| TR-session-012 | Play-time clock int ms; `AdvanceTo` after each home tick; note every interval (R7, F2) | ADR-0003, ADR-0005 H5/T11, ADR-0013 ✅ |
| TR-session-013 | Sole `ISaveQueue` caller; ≤1 snapshot/frame; waited writes, retry F3, unsaved-changes block (R10) | ADR-0003 ✅ |
| TR-session-014 | Builds Simulation from catalog; `IHomeSimulation`; implements `IWorldQuery` (R11) | ADR-0001, ADR-0003, ADR-0014 D8 ✅ |
| TR-session-015 | Run start/end sequences; plain-C# testable; scene change under host deferred (R12) | ADR-0003, ADR-0014 ✅ |
| TR-session-016 | Quit: `wantsToQuit`, drain, `NetworkManager.Shutdown`, re-entry guard (R13) | ADR-0014, ADR-0015 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/session-and-authority.md assigned to this epic verified (72 ACs: 2, 2b, 3 to 7, 9 to 14, 15, 15b, 16 to 20, 22 to 24, 26 to 28, 30 to 60, 62 to 75, 77). The other 9 are split between `tick-and-determinism` and `network-session-and-physics`
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)

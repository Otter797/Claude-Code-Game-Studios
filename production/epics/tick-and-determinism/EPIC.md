# Epic: Tick & Determinism

> **Layer**: Foundation
> **GDD**: design/gdd/session-and-authority.md
> **Architecture Module**: Tick driver, bootstrap/initialisation order and determinism primitives (Foundation infrastructure, no GDD of its own)
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories tick-and-determinism`
> **Manifest Version**: 2026-12-05
> **Milestone**: A

## Overview

This epic makes Star Haul's simulation run at a fixed rate and in a fixed order, and gives every system the same exact random numbers. It is the first of three epics split out of the Session & Authority module; the other two are `session-and-authority` (the rules and the session) and `network-session-and-physics` (the NGO host and physics mode).

It implements four pieces that architecture.md assigns to the Session & Authority module but that have no GDD of their own:
1. **The tick driver.** The PlayerLoop entry `StarHaulFrame` at the head of `Update` (after NGO's receive in `EarlyUpdate`), the `FramePipeline` and `TickSequencer`. The accumulator runs the Simulation at a fixed 30 Hz on real unscaled time, with a per-frame cap and per-slot exception handling, not from `FixedUpdate` or NGO's network tick (ADR-0005 D1-D3, D5; ADR-0014). Pause is a flag that skips ticks, never `timeScale`. `StarHaul.Authority` holds `FramePipeline`/`StarHaulFrame`; `TickSequencer` lives in `StarHaul.Simulation`.
2. **The tick orders.** The fixed in-run order (T0 to T11) and home order (H2 to H5) of ADR-0005, with physics and `AdvanceTo` as slots in them.
3. **Bootstrap and initialisation order.** Architecture.md section 5: reset statics (domain reload off), additively load the bootstrap scene and move its roots to DontDestroyOnLoad, then the catalog and input steps, and at step 6 onward the guarded `ISessionHost.StartSolo()`, building the Simulation, `LoadAndWait`, Resolving, the home scene and At Home. This epic owns the ordering and the hooks that install the PlayerLoop entry once; steps 3 and 4 belong to `game-data-and-tuning` and `input`, step 5 to `persistence-store`, and steps 6 to 8 are carried out by `network-session-and-physics` and `session-and-authority`.
4. **Determinism primitives.** `pcg32/1` (PCG-XSH-RR 64/32, saved as two int64 words), `hash64/1` (two-round SplitMix64 mix), FNV-1a 64 and `spotjitter32/1` (ADR-0005 D6) in `StarHaul.Core`, plain C# in `unchecked` integer arithmetic only, with the tick determinism rules of D7.

Engine risk is HIGH: the PlayerLoop is after the model's cutoff. Spike S1 passed on 2026-11-30 (PlayerLoop tick after NGO receive; one caveat, install idempotently). Open verification items that stories must run first: ADR-0005 S1-bis (entry at the head of `Update`, once per frame, in the editor across two Play Mode entries and in an IL2CPP development and release player), exactly one `StarHaulFrame` entry after three Play Mode entries, pcg32/hash64/FNV reference-vector tests in Mono and IL2CPP before the first Storms or save story, and the allocation check (0 bytes per frame over 600 frames).

Build order: `game-data-and-tuning` first (the tick rate and cap are tuning values; the catalog gates the guarded start), then this epic, then `persistence-store`, `session-and-authority` and `network-session-and-physics`. It sits at the bottom of the three because the pipeline and the primitives need no session, store or NGO session, and the other two plug into its slots; the saved RNG words and the storm resolver also rely on the primitives. Tick-rate and cap acceptance (GDD ACs 25 and 78) test F1 against fakes, so this epic can finish before them. It depends only on `game-data-and-tuning`; every Core, Feature and Presentation epic with ticked systems builds on it. `StarHaul.Authority` may reference Core, Simulation, Data, Persistence and NGO (ADR-0004 D4).

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0005 | One `StarHaulFrame` PlayerLoop system at the head of `Update`; fixed in-run and home tick orders; 30 Hz; `pcg32/1`, `hash64/1`, FNV-1a 64, `spotjitter32/1` | HIGH |
| ADR-0014 | Amends ADR-0001: the tick is entered through ADR-0005's PlayerLoop entry, not FixedUpdate or the network tick | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-session-007 | Fixed tick on real unscaled time, 30 Hz, cap; not FixedUpdate/NGO tick (R6, F1) | ADR-0005, ADR-0014 ✅ |
| TR-session-008 | Tick order: in-run T0–T11 and home H2–H5 per ADR-0005 (R6) | ADR-0005 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/session-and-authority.md assigned to this epic verified (3 ACs: 1, 25, 78). The other 78 are split between `session-and-authority` and `network-session-and-physics`
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)

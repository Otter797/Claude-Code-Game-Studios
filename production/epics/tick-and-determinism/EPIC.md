# Epic: Tick & Determinism

> **Layer**: Foundation
> **GDD**: design/gdd/session-and-authority.md
> **Architecture Module**: Tick driver, bootstrap/initialisation order and determinism primitives (Foundation infrastructure, no GDD of its own)
> **Status**: Ready
> **Stories**: 39 stories (see Stories below)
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

## Stories

| # | Story | Type | Status | ADR |
|---|-------|------|--------|-----|
| 001 | Spike S1-bis (editor) — StarHaulFrame at the head of Update, once per frame, across two Play Mode entries | Integration | Complete | ADR-0005 |
| 002 | Spike S1-bis (players) — StarHaulFrame once per frame in an IL2CPP development and release player | Integration | Complete | ADR-0005 |
| 003 | Spike — remove-then-insert leaves exactly one StarHaulFrame entry after three Play Mode entries | Integration | Complete | ADR-0005 |
| 004 | Spike S1-bis — record the whole Update phase order and confirm nothing the pipeline needs runs after the entry | Integration | Complete | ADR-0005 |
| 005 | Spike — a key pressed in frame N is visible to the pipeline's input step in frame N | Integration | Ready | ADR-0005 |
| 006 | Pcg32 seeding and Next() reproduce the pcg-c-basic reference outputs | Logic | Ready | ADR-0005 |
| 007 | Pcg32.NextBelow(n) is floor(Next() x n / 2^32) with no floating-point draw | Logic | Ready | ADR-0005 |
| 008 | A Pcg32 saved with inc above 2^63 round-trips through its two int64 words and continues the same sequence | Logic | Ready | ADR-0005 |
| 009 | Pcg32.TryRestore rejects a wrong algorithm name, a wrong array length and an even inc | Logic | Ready | ADR-0005 |
| 010 | Hash64.Mix64 reproduces the reference splitmix64.c outputs | Logic | Ready | ADR-0005 |
| 011 | Hash64.Of(a, b) is Mix64(Mix64(a) ^ b) on bit patterns, and a fixed a gives distinct results for distinct b | Logic | Ready | ADR-0005 |
| 012 | Fnv1a64.Of matches the published FNV-1a 64 vectors over UTF-8 bytes | Logic | Ready | ADR-0005 |
| 013 | SpotJitter32 is murmur3 fmix32 of the 32-bit FNV-1a of the id, and its share is h / 2^32 | Logic | Ready | ADR-0005 |
| 014 | The primitives never throw on overflow, even when the caller compiles checked | Logic | Ready | ADR-0005 |
| 015 | An EditMode scan finds no forbidden time, random or hash API in StarHaul.Simulation | Logic | Ready | ADR-0005 |
| 016 | Primitives reproduce their reference vectors in an IL2CPP release player at Minimal stripping | Integration | Ready | ADR-0005 |
| 017 | F1 accumulator gives 1, 1, 2 ticks for the AC 25 frame sequence, 7 ticks for a 5 s stall and 0 ticks for a 0 s frame | Logic | Ready | ADR-0005 |
| 018 | F1's derived tick cap is 60 at 1 s and 60 Hz, and 2 when 0.1f is stored as a float at 20 Hz | Logic | Ready | ADR-0005 |
| 019 | F1's acc never exceeds below(tick_dt_s) under either API compatibility level | Logic | Ready | ADR-0005 |
| 020 | While the tick is stopped or held, F1 runs no ticks and holds acc at 0 | Logic | Ready | ADR-0005 |
| 021 | A session-state change in tick 1 of a 3-tick frame runs no tick 2 and sets acc to 0 | Logic | Ready | ADR-0005 |
| 022 | With timeScale 0.5 the tick count over 10 s of real time is 300 (±1) at 30 Hz | Integration | Ready | ADR-0005 |
| 023 | PlayerLoopInstaller removes every StarHaulFrame entry from every phase, then inserts one first in Update | Logic | Ready | ADR-0005 |
| 024 | The installer logs an error naming NetworkEarlyUpdate when it is missing from EarlyUpdate | Logic | Ready | ADR-0005 |
| 025 | After exiting Play Mode the editor's player loop holds no StarHaulFrame entry | Integration | Ready | ADR-0005 |
| 026 | FramePipeline runs slots P1 to P8 in order every frame and skips a slot with no participant | Logic | Ready | ADR-0005 |
| 027 | Presentation fills a slot by registering an IFrameStep and stops by unregistering it | Logic | Ready | ADR-0005 |
| 028 | An exception thrown by one pipeline step is caught and logged, and the remaining steps run that frame | Logic | Ready | ADR-0005 |
| 029 | P1 FrameClock reads Time.realtimeSinceStartupAsDouble once per frame to give frame_dt_s | Logic | Ready | ADR-0005 |
| 030 | P1 runs main-thread continuations queued from other threads, in order, once each | Logic | Ready | ADR-0005 |
| 031 | The production StarHaulFrame entry runs the pipeline once per frame, before every MonoBehaviour Update | Integration | Ready | ADR-0005 |
| 032 | An EditMode scan finds no FixedUpdate method and no PlayerLoop write outside PlayerLoopInstaller | Logic | Ready | ADR-0005 |
| 033 | TickContext and TickOutcome carry the tick index, rate and world-step seam, and RunTick takes no frame dt | Logic | Ready | ADR-0005 |
| 034 | An in-run tick calls T0 to T11 as direct calls in ADR-0005's order | Logic | Ready | ADR-0005 |
| 035 | A home tick calls T0, T1 and H2 to H5 in ADR-0005's order, and Storms.AdvanceTo follows the clock advance | Logic | Ready | ADR-0005 |
| 036 | The driver and tick allocate 0 bytes per frame over 600 frames in a development player | Integration | Ready | ADR-0005 |
| 037 | The bootstrap runs initialisation steps 1 to 8 in order and holds StartSolo until the catalog is Ready | Logic | Ready | ADR-0005 |
| 038 | Play loads the bootstrap scene additively and its roots survive in DontDestroyOnLoad | Integration | Ready | ADR-0014 |
| 039 | A fresh-install start logs catalog Ready, Starting, Loading (new), At Home in order, median 2 s or less | Integration | Ready | ADR-0014 |

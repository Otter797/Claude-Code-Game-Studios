# ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives

## Status
Accepted

> **Accepted 2026-11-30 by the designer** (`/architecture-decision accept ADR-0005`), after the technical director's review (APPROVE WITH CHANGES) and the S1-bis spike (Verification 1–3 PASS); D4's second bullet confirmed the same day.

> **Amended 2026-12-01 (designer approved, architecture review).** D6 adds a named determinism primitive, **`spotjitter32/1`** (32-bit FNV-1a of a string id, then murmur3's `fmix32`), which Home Valley F5 uses for the per-spot regrow jitter (TR-valley-007; `architecture-review-2026-12-01.md`, GDD Revision Flags). The FNV-1a 64 heading now says "the one 64-bit hash of string ids". No other clause changes; the ADR stays Accepted and Home Valley is unchanged.

> **S1-bis run 2026-11-30: Verification 1–3 PASS** (editor with domain reload off, Mono and IL2CPP players, dev and release; evidence `docs/architecture/spikes/2026-11-30-engine-spikes.md`, section S1-bis). The head of `Update` is confirmed: 301/301 frames once each; `Update` order is StarHaulFrame, `NetworkUpdateLoop+NetworkUpdate`, `ScriptRunBehaviourUpdate`, …; the Input System (`ProcessEventsInDynamicUpdate`) runs in `PreUpdate.NewInputUpdate`, so a key event queued in frame N−1 is seen at the entry in frame N (at the fallback spot, N+1); a stale entry is removed on re-entry. A real (non-virtual) key press was not tested. The fallback is not needed.

> Written 2026-11-30 under the designer's standing approval: at each design choice the recommended option was taken and is recorded under "Choices taken under standing approval". **Acceptance is the designer's** (`/architecture-decision accept ADR-0005`); nothing here is accepted automatically. Written together with ADR-0008 (physics mode and player controller) and ADR-0014 (ADR-0001 amendment) so the three describe one pipeline (TD-ARCHITECTURE condition 2).

## Date
2026-11-30

## Last Verified
2026-11-30

## Decision Makers
Designer (project owner): a lethal bite beats suffocation as cause of death (D4, first bullet) and the storm-passed note were decided on 2026-11-30 (architecture decision 4, cross-GDD S2-ADR and S5); D4's second bullet (a non-lethal bite followed by suffocation in the same tick shows the biting creature's death) was confirmed by the designer on 2026-11-30, with the wording in Health & Damage's Edge Cases; every other choice was taken under the designer's standing approval (recommended option each time). Drafted with Claude (`/architecture-decision`, normal authoring). Engine-specialist validation (step 5.5) and the technical-director gate TD-ADR (step 5.6): **NOT ASSESSED** — not run for this draft; the parent session runs them next. Engine facts are taken from the engine spike of 2026-11-30 (`docs/architecture/spikes/2026-11-30-engine-spikes.md`, S1–S5). TD review 2026-11-30: APPROVE WITH CHANGES; changes applied.

## Summary
Every Simulation rule in Star Haul advances in a fixed tick on the host, but where that tick is entered in Unity's frame, the order in which the systems run inside it, and the generator and hash that make runs and storms reproducible were left open (Session & Authority R6 and OQ1, Health & Damage OQ9, Oxygen OQ8, Storms OQ2, ADR-0013 freeze precondition (a)). This ADR decides that one custom PlayerLoop system at the head of `Update` (after Netcode's receive in `EarlyUpdate`) runs a fixed per-frame pipeline whose tick step runs 0..n 30 Hz ticks by Session & Authority F1, fixes the in-run and home tick orders (creature damage before the oxygen and damage-over-time steps, with a cause rule that names the bite), and names the determinism primitives: the generator **`pcg32/1`** (PCG-XSH-RR 64/32, saved as two int64 words), **`hash64/1`** (two-round SplitMix64 mix) and **FNV-1a 64** for string ids.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, Netcode for GameObjects 2.14.0 (installed), Windows x64 IL2CPP |
| **Domain** | Core (scripting runtime: PlayerLoop, frame time) |
| **Layer** | Foundation (architecture.md layer map: tick driver and determinism primitives are Foundation infrastructure of Session & Authority) |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md); `docs/engine-reference/unity/` has no page on the PlayerLoop, frame time or Netcode's update stages |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `modules/networking.md` (nothing on NGO 2.x stages), `modules/input.md`; `docs/architecture/spikes/2026-11-30-engine-spikes.md` (S1, S3/V1, S4, S5); `docs/architecture/architecture.md` (Data Flow 1, 2 and 5, Assemblies, API Boundaries, Required ADRs row 2, QQ-04, QQ-08); ADR-0001, ADR-0003, ADR-0004, ADR-0006, ADR-0007, ADR-0013 |
| **Post-Cutoff APIs Used** | **Verified by the spike on 6000.3.29f1 / NGO 2.14.0:** `UnityEngine.LowLevel.PlayerLoop` get/set and inserting a custom `PlayerLoopSystem` (S1: inserted after `Unity.Netcode.NetworkUpdateLoop+NetworkEarlyUpdate` in `EarlyUpdate`, ran exactly once per frame in editor ×2 and Mono dev/release players, 121 of 121 frames, before `Update`); NGO's receive (`NetworkTransport.EarlyUpdate`, `PollAndHandleNetworkEvents`, `ProcessIncomingMessageQueue`) is in `EarlyUpdate` (S1); a custom loop entry survives into the next Play Mode entry with domain reload off and must be removed before re-inserting (S1 caveat); `RuntimeInitializeOnLoadMethod(SubsystemRegistration / BeforeSceneLoad)` fire on every entry and static field initialisers do not rerun (S3/V1); `[Rpc(SendTo.Server)]` runs synchronously inside the call on the host (S5). **Unverified:** inserting at the **head of `Update`** rather than after `NetworkEarlyUpdate` (same API, different sub-list); that the Input System's dynamic update processes events before the head of `Update`; `Time.realtimeSinceStartupAsDouble` (S&A R6); removing the entry from `EditorApplication.playModeStateChanged`; whether an exception thrown from a custom `PlayerLoopSystem.updateDelegate` stops later systems that frame. The primitives (PCG32, SplitMix64, FNV-1a) are plain C# integer arithmetic with no engine call. |
| **Verification Required** | (1) **S1-bis**: re-run S1 with the entry at the head of `Update` (before `ScriptRunBehaviourUpdate`): once per frame, after `NetworkEarlyUpdate`, before every MonoBehaviour `Update`, in the editor (two Play Mode entries, domain reload off) and an IL2CPP development and release player. S1-bis also records the **whole `Update` phase order** as installed: NGO inserts its own `NetworkUpdate` stage before `ScriptRunBehaviourUpdate`, and `StarHaulFrame` at the head runs ahead of it, so S1-bis confirms that nothing the pipeline needs that frame (receive, NetworkTransform apply, RPC dispatch) runs in that later `Update` stage. (2) With the Input System's update mode set to dynamic update (ADR-0006 §2), a key pressed in frame N is visible to the pipeline's input step in frame N (ADR-0006 Verification item 1, run with this entry). (3) The installer's remove-then-insert leaves exactly one `StarHaulFrame` entry after three Play Mode entries, and none in Edit Mode after exiting. (4) `pcg32/1`, `hash64/1` and FNV-1a 64 reproduce their reference implementations' published outputs (Validation Criteria) in the editor (Mono) and an IL2CPP release player at the project's `Minimal` stripping. (5) An exception thrown by one pipeline step is caught by the driver and the remaining steps run that frame. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Accepted) — host-authoritative tiers; Simulation in plain C#. ADR-0003 (Accepted) — `AdvanceTo` call sites, quit drain. ADR-0004 (Accepted) — `StarHaul.Core` (engine-free) holds the determinism primitives; catalog scaled decimals. ADR-0006 (Accepted) — two ordering requirements this ADR places (Input's snapshot first; the arbiter after look). ADR-0007 (Accepted) — tick budgets measured on the reference machine. ADR-0013 (Accepted) — `clock.generator.algorithm`/`state`, the unsigned-as-long rule. |
| **Enables** | ADR-0008 (it fills the frame-sync, local-movement and tick physics slots defined here); ADR-0014 (it records this entry point as ADR-0001's deferred tick-source answer); ADR-0011 (path-request cadence is budgeted per tick against this order); the freeze of save format 1 (ADR-0013 precondition (a) is met once this ADR is Accepted) |
| **Blocks** | The Session & Authority tick-driver story; every story whose rule runs in the tick: Tools & Gear's per-tick order, Mining, Perception, Creature AI, Hunter Escalation, Oxygen, Health & Damage, Run Flow's outcome check, Storms (generator and `AdvanceTo` placement), Home Valley's `RegrowTo`; the first save story (format 1 freezes only after the generator is named) |
| **Ordering Note** | ADR-0008 and ADR-0014 depend on this ADR, not the reverse. Accepting this ADR before them is safe: it names their slots but none of their engine calls. S1-bis (Verification 1) should run before acceptance, as S1 did for TD-ARCHITECTURE condition 3. |

## Context

### Problem Statement
Session & Authority (S&A) fixes the tick's arithmetic (R6, F1, F2) but leaves its engine entry to "the ADR-0001 amendment" (OQ1), and leaves the order of most systems inside a tick to "the tick-order ADR" (R6). Four other GDDs wait on the same order (Health & Damage OQ9, Oxygen F1/OQ8, Tools & Gear R8.6, Perception R11, Creature AI R11). Storms R2 and Run Flow F1 need a named generator and a named hash, and ADR-0013 will not let save format 1 freeze until `clock.generator.algorithm` has a value (its Ordering Note, precondition (a)). The designer decided two results on 2026-11-30 that the order must produce: a bite beats suffocation as cause of death in the same tick, and a play-time note is requested on the tick a storm passes during a run. Architecture.md lists this ADR as "must have before MVP code starts" (Required ADRs row 2, Accepted Risk 4), and TD-ARCHITECTURE condition 2 asks for it to be written with ADR-0008 and the ADR-0001 amendment.

### Constraints
- **S&A R6/F1 (binding):** fixed steps of `1 / tick_rate_hz`; frame time from `Time.realtimeSinceStartupAsDouble` differences; double accumulator capped by `max_frame_dt_s`; ticks only in At Home and In Run, unpaused, no waited write pending; never `FixedUpdate`, never Netcode's network tick, never the engine's time scale.
- **S&A R4:** the request queue is drained once per frame **before** that frame's ticks, whether or not a tick runs; a request that changes the session state stops the frame's remaining ticks.
- **S&A R9 (frame order on every peer):** network receive → NetworkTransform applies → frame `Physics.SyncTransforms()` → Player Controller's `Move` → the tick (host: `SyncTransforms` → queries → rules → `Simulate`).
- **ADR-0006:** Input's snapshot is step 1 of the frame and runs before every listener; the Interact arbiter resolves after Player Controller applies look; Input's update mode is dynamic (frame) update.
- **Spike S1:** NGO 2.14.0 receives in `EarlyUpdate`; a custom loop entry must be removed before insertion when domain reload is off.
- **ADR-0004 D4:** `StarHaul.Core` and `StarHaul.Simulation` are `noEngineReferences: true`; no `UnityEngine` type may appear in the tick's rules.
- **ADR-0013:** a generator is saved as its name/version string plus its whole state as an array of int64; an unsigned 64-bit word is stored as `unchecked((long)u)`; `System.Random` and `UnityEngine.Random` are never used.
- **Storms R2:** every draw is a 32-bit unsigned integer; each storm takes two draws in a fixed order; schedule maths is integer only, identical in Mono and IL2CPP.

### Requirements
- One place in code states the frame order and one the tick order, both testable in EditMode without a scene.
- Results identical at any frame rate and between the editor (Mono) and an IL2CPP player for every rule the GDDs mark exact (Storms, run seed, den streams, clocks, health accumulator, oxygen).
- The bite-versus-suffocation result and the storm-passed note fall out of the order, not out of special cases scattered through systems.
- Zero managed allocation per tick in the driver (ADR-0007 budgets; Health AC17 < 0.01 ms per tick).

## Decision

### D1. The entry point: one PlayerLoop system, `StarHaulFrame`, at the head of `Update`
- A `PlayerLoopInstaller` (static, `StarHaul.Authority`) inserts **one** custom `PlayerLoopSystem` of type `StarHaulFrame` as the **first** subsystem of the `Update` phase, before `ScriptRunBehaviourUpdate`. Netcode's receive runs earlier in the same frame (`EarlyUpdate`, spike S1), and the Input System's dynamic update is expected to run before `Update` (Verification 2), so the entry is "after network receive" (S&A R6) and sees this frame's input.
- **Installation.** `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` resets the installer's statics (S3/V1: static initialisers do not rerun). `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` reads the current loop with `PlayerLoop.GetCurrentPlayerLoop()`, **removes every subsystem whose type is `StarHaulFrame` from every phase** (S1 caveat: an entry from the previous Play Mode entry is still there with domain reload off), inserts one at the head of `Update`, checks that `Unity.Netcode.NetworkUpdateLoop+NetworkEarlyUpdate` is present in `EarlyUpdate` (logs an error naming it if not), and sets the loop. In the editor it also removes the entry on `ExitingPlayMode`.
- **What it calls.** The entry's delegate calls `FramePipeline.Run()` (D2). Nothing else in the project runs game logic from a PlayerLoop entry, `FixedUpdate`, or Netcode's network tick. MonoBehaviour `Update`/`LateUpdate` remain for Presentation views and the HUD, which read published state only (ADR-0001) and so run after the pipeline has published.
- **Why not right after `NetworkEarlyUpdate` (the spot S1 verified).** The Input System's dynamic update is expected to process events after `EarlyUpdate`; a snapshot taken in `EarlyUpdate` would read the previous frame's input, adding a frame of look latency, and ADR-0006 (Accepted) fixes dynamic update. Alternative 1 records it; if Verification 2 shows the Input System updates before `NetworkEarlyUpdate`, both spots are valid and this ADR's order is unchanged.

### D2. The frame pipeline (every peer; host-only steps marked)
`FramePipeline` (`StarHaul.Authority`) runs a fixed list of slots, in this order, every frame. A slot with no participant (a client has no request queue; the main menu has no session) is skipped. Presentation code fills its slots by registering an `IFrameStep` for a named slot (Authority cannot reference Presentation, ADR-0004 D4). Each slot is wrapped in a `try/catch` that logs and continues, so one failing view cannot stop the session's tick.

| # | Slot | Who | What (owner) |
|---|---|---|---|
| P1 | `FrameClock` | every peer | Reads `Time.realtimeSinceStartupAsDouble` once → `frame_dt_s` (S&A R6); runs main-thread continuations queued by the save writer and real-time timers (waited-write time-outs, F3 retry delays, quit drain) (ADR-0003, S&A R10/R13) |
| P2 | `InputSnapshot` | every peer | `Input.Snapshot()` (ADR-0006 §2) — first reader of input in the frame |
| P3 | `FrameSync` | every peer | `Physics.SyncTransforms()` once, so this frame's movement sweeps against colliders as the last tick and the network left them (S&A R9; ADR-0008) |
| P4 | `LocalMovement` | owning client of each local player (solo: the host) | `PlayerController.Step()` (ADR-0008): look, `CharacterController.Move`, ground, placement, publish view ray, flags and position report |
| P5 | `Targeting` | every peer, local player | `IInteractRay.Cast`, owners' offers, `InteractArbiter.Resolve` (ADR-0006 4a–4c); a winning press becomes a request. On the host its own player's `[Rpc(SendTo.Server)]` runs synchronously (S5), so the request is in the queue before P6 |
| P6 | `Drain` | host | `Session.DrainRequests()` (S&A R4): checks, owners' `Try…`, change lists, model revision |
| P7 | `Ticks` | host | `Session.TickLoop()`: F1 gives `ticks` (0..`max_ticks_per_frame`); each runs `TickSequencer.RunTick()` (D3). Skipped, with `acc = 0`, outside At Home / In Run, while paused, with a waited write pending, or after P6 changed the session state (S&A R4) |
| P8 | `FrameEnd` | host | Home `Preview()` recompute if the home changed or a storm resolved this frame; `Session.Publish()` (change lists stamped with the model revision; continuous values stamped with the tick number); at most one home snapshot → `ISaveQueue.Request` (S&A R10) |

Gathering and Mining **client** targeting for prompts is part of P5. Presentation views and the HUD run afterwards in MonoBehaviour `Update`/`LateUpdate`. The order P3 → P4 → P7 is S&A R9's frame order; where Netcode's own NetworkTransform apply sits relative to it for co-op is determined by ADR-0014 Verification 7; deferred to the co-op ADR.

**Two clocks, on purpose.** P1's `Time.realtimeSinceStartupAsDouble` drives the tick accumulator, and ADR-0008 P4's `Time.deltaTime` drives the local player's `Move`. They differ deliberately: the tick needs real, unscaled, double-precision time with its own cap (`max_frame_dt_s`) and nothing the engine's time scale or Maximum Allowed Timestep can bend (S&A R6), while movement is owner-side feel, specified by Player Controller F6 against the engine's frame time (bounded by Maximum Allowed Timestep, then F6's own clamp) and never fed into the tick's arithmetic. Neither clock replaces the other.

### D3. The tick (`TickSequencer`, plain C#, `StarHaul.Simulation`)
One tick is one call to `TickSequencer.RunTick(in TickContext)`. `TickContext` carries the tick index (int64, counted from session start), `tick_dt_s` and `tick_rate_hz` (fixed for the session: `restart` apply), and the world-step seam `IWorldStep` (implemented in Authority by ADR-0008: `SyncForQueries()`, `Step(double dt)`). Systems are called directly in the order below; there is no registration list, no event bus and no C# `event` inside the tick (architecture.md, Event path).

**Every tick, both places (tick start):**
- **T0. Tick start.** Apply queued live tuning changes in arrival order (GD&T R12; S&A R3). `IWorldStep.SyncForQueries()` (`Physics.SyncTransforms`, ADR-0008), so the tick's queries see creatures moved last tick and players at this frame's position.
- **T1. Player inputs.** Read each player's latest report (position, yaw, pitch, sprinting and moving flags) and the canister-in-use flag into an immutable per-tick view (Perception R11, Tools & Gear R8.6 step 1). No system reads a live report later in the tick.

**In-run tick (In Run):**
- **T2. Tools & Gear.** Host stow reasons (ending a use and clearing `pendingBegin`), then promotion of a `pendingBegin` whose `ready_tick` has come (R8.6 steps 2–3).
- **T3. Mining.** Drilling progress, breaks, drop points, creature contact time; its `Emit` calls are queued (R8.6 step 4; Perception R11).
- **T4. Perception.** Sprint noise, the queued emits, due sight checks, aggro, stir steps, `Woke`/`Stirred` (Perception R11). An `Emit` raised after this step counts next tick.
- **T5. Creature AI.** Acts on this tick's `Woke`; steps creatures in ascending creature id; its `Damage` calls (bites, splashes) are applied in that order (H&D R4).
- **T6. Hunter Escalation.** Rises; a hunter raised now acts from the next tick.
- **T7. Oxygen.** Drain → canister refill → cap → Low/Empty judged on the result (Oxygen F1); sets or clears the damage rate (`SetDamageRate`) on Empty.
- **T8. Health & Damage rate step.** Accrues and applies each player's damage over time (H&D R4a, F3) — the last damage source in the tick.
- **T9. Run Flow outcome.** First of extraction or `Died` processed wins; one run-end event (Run Flow R8). An extraction accepted in P6 is processed before any tick of the frame, so it wins over a death in the same frame.
- **T10. World step.** `IWorldStep.Step(tick_dt_s)` (`Physics.Simulate`, ADR-0008); trigger callbacks only queue events for the next tick (S&A R9).
- **T11. Clocks.** Run clock advances; the play-time clock advances by S&A F2 (64-bit integer ms). **If this advance takes the clock to or past `nextStormAtMs` during a run (the storm enters Passed), a play-time note is requested now and `last_note_ms` is set** (designer 2026-11-30, S5; S&A R7, F4); otherwise F4's interval rule decides. No `AdvanceTo` during a run (ADR-0003).

**Home tick (At Home):**
- **H2. Home Valley.** `RegrowTo(clock)` (Home Valley R5: start of each home tick, after the frame's drain).
- **H3. Tools & Gear.** As T2, then the verb owner's step for a held home use (the hammer's repair).
- **H4. World step.** As T10.
- **H5. Clocks.** Play-time clock by F2; then `Storms.AdvanceTo(playTimeMs)` (S&A R7; at most one storm per call, ADR-0003). A resolved storm is a save point (P8) and its `StormReport` is published. Then F4's note rule.

**After a tick.** If the tick raised a session-state change (Run Flow's run end → Ending Run), the frame's remaining ticks are not run and `acc = 0` (S&A F1, held state). On entering At Home, S&A's single `AdvanceTo` (R7) runs in the state transition, before the first drain, not in a tick.

### D4. The cause of death when a bite and suffocation land in the same tick
- **By order (designer, 2026-11-30):** creature damage (T5) is applied before Oxygen (T7) and the rate step (T8), so a lethal bite is always the call that reaches 0 and its cause is the cause of death.
- **By rule — confirmed by the designer 2026-11-30; the wording lives in Health & Damage's Edge Cases.** Mechanism, for the case order alone does not cover (a bite that leaves 1 hp, then suffocation's rate step reaches 0 in the same tick): Health & Damage remembers, per player and per tick, the cause of the last **Applied** creature-sourced `Damage` call (`bite` or `splash`). When the rate step's call is Lethal and such a cause exists for that tick, `Died` carries that creature cause, not `suffocation`. The memory is cleared at T0 of every tick. It changes only the cause shown, never `hp`, the tick of death, or the order.

### D5. Fixed tick rate
`tick_rate_hz` = **30** (S&A's default; range 20–60 and `apply: restart` unchanged). It is no longer provisional on the tick source: this ADR fixes the source (D1). Changing it is a tuning change, not an architecture change, but every tick-counted timer is re-checked by the GDDs' own CI checks (S&A Tuning Knobs).

### D6. Determinism primitives (`StarHaul.Core`, plain C#, `unchecked` integer arithmetic only)

**`pcg32/1` — the one generator.** The value written to `clock.generator.algorithm` is the string **`"pcg32/1"`**.
- *Algorithm:* PCG-XSH-RR with 64-bit state and 32-bit output, exactly as the reference `pcg32_random_r` / `pcg32_srandom_r` (M. E. O'Neill, PCG, `pcg-c-basic`): `old = state; state = old × 6364136223846793005 + inc` (mod 2^64); `xorshifted = (uint)(((old >> 18) ^ old) >> 27)`; `rot = (int)(old >> 59)`; output `(xorshifted >> rot) | (xorshifted << ((-rot) & 31))`. Seeding `Seed(initState, initSeq)`: `state = 0; inc = (initSeq << 1) | 1; Next(); state += initState; Next()`.
- *State layout, version 1:* `clock.generator.state` is an array of exactly **two int64 words**: `[0]` = `state`, `[1]` = `inc`, each the two's-complement bit pattern of the unsigned word (`unchecked((long)u)`, read back with `unchecked((ulong)l)`; ADR-0013 number rules). `inc` is always odd. A loaded `clock.generator` whose algorithm is not `"pcg32/1"`, whose array length is not 2, or whose `inc` word is even, is inconsistent (Save & Load's handling of an inconsistent part). "/1" versions this layout; any change to the algorithm, its constants or the layout is a new name and a save-format change (ADR-0013).
- *Draws:* `uint Next()`; `uint NextBelow(uint n)` = `(uint)(((ulong)Next() × n) >> 32)` for `n ≥ 1` — exactly Storms F1's `floor(r × (span + 1) / 2^32)` and F2's `floor(r × W / 2^32)` (the small bias is the GDD's accepted form). No floating-point draw exists. Geometry from draws (Creature AI roam points, Hunter rise points) uses integer or correctly rounded operations only (`+ − × ÷`, `Math.Sqrt`; for example rejection sampling on a millimetre grid), never `Math.Sin`/`Cos`/`Atan2`, whose results can differ between Mono and IL2CPP (ADR-0004 D4).

**`hash64/1` — the one 64-bit hash of integers.** `Mix64(v)` is the output of the reference SplitMix64 step (S. Vigna, `splitmix64.c`) taken with state `v`: `z = v + 0x9E3779B97F4A7C15; z = (z ^ (z >> 30)) × 0xBF58476D1CE4E5B9; z = (z ^ (z >> 27)) × 0x94D049BB133111EB; return z ^ (z >> 31)`. **`Hash64(a, b) = Mix64(Mix64(a) ^ b)`** on the unsigned bit patterns of two int64 values. For a fixed `a`, distinct `b` give distinct results (`Mix64` is a bijection), so every run of a profile gets a different seed. This is Run Flow F1's `hash64`.

**FNV-1a 64 — the one 64-bit hash of string ids.** Over the id's UTF-8 bytes (ordinal, no normalisation), offset basis `0xCBF29CE484222325`, prime `0x100000001B3`. Used only to turn a stable string id or a fixed stream name into an int64; never the engine's or .NET's `GetHashCode`.

**`spotjitter32/1` — the one 32-bit hash of string ids to a share** *(added 2026-12-01, amendment)*. `SpotJitter32(id) = Fmix32(Fnv1a32(id))`, with:
- `Fnv1a32`: FNV-1a over the id's UTF-8 bytes (ordinal, no normalisation), 32-bit, offset basis `0x811C9DC5`, prime `0x01000193`, unsigned 32-bit arithmetic;
- `Fmix32`: murmur3's 32-bit finalizer, `h ^= h >> 16; h *= 0x85EBCA6B; h ^= h >> 13; h *= 0xC2B2AE35; h ^= h >> 16` (unsigned 32-bit, `unchecked`).

Its result `h` is a `uint`; the share is `u = h / 2^32` (a double in [0, 1), exact). Used only by Home Valley F5's per-spot regrow jitter `u(s)` (TR-valley-007); the finalizer exists because FNV-1a alone spreads ids that differ only in their last character over a narrow band (Home Valley F5, "Why the finalizer"). It draws nothing and has no state, so it is not a stream and nothing is saved. Any other use, or any change to the constants, is a new name by amendment.

**Who seeds what:**

| Stream | Seed | Saved? |
|---|---|---|
| Storms (new game) | `pcg32.Seed(initState: profileSeed, initSeq: Fnv1a64("storms"))` | Yes, `clock.generator` (ADR-0013) |
| Run seed | `run_seed = Hash64(profileSeed, runsStarted − 1)` (Run Flow F1) | No (derived) |
| Creature AI, one per den | `pcg32.Seed(initState: Hash64(run_seed, Fnv1a64(denId)), initSeq: Fnv1a64(denId))`, `denId` the den's stable layout id (Creature AI R11) | No (runs are not saved) |
| Hunter Escalation (if it draws) | `pcg32.Seed(initState: Hash64(run_seed, Fnv1a64("hunter")), initSeq: Fnv1a64("hunter"))` | No |

A new stream is added by naming it here (amendment), never by reusing another's.

### D7. Determinism rules for tick code
- Clocks, seeds, counters, ids and the health accumulator are `long`/`int`; S&A F2 and H&D F3 are already integer.
- **Oxygen `o` is an integer (QQ-08, Oxygen OQ8):** `long` count of **thousandths of a tick** (`o_mt`; one tick of base drain = 1,000). A full tank is `oxygen_tank_s × tick_rate_hz × 1000` (12,600,000 at 420 s and 30 Hz); a sprinting tick drains `round(sprint_oxygen_mult × 1000)` (2,400); a canister's refill total `round(canister_refill × tank)` is spread over its `canister_use_s × tick_rate_hz` ticks by integer division with the remainder carried (as S&A F2), so the total is exact; the Low line is `round(oxygen_low × tank)`; "Tank full" is space ≤ 1,000. Conversions are done once per run from the catalog's exact scaled decimals (ADR-0004 D1), half away from zero. Seconds shown to the player are `o_mt / (1000 × tick_rate_hz)`. `o` is never saved, and `tick_rate_hz` is `restart`, so the unit never changes under a live value.
- Iteration in rules is in ascending id order; a `Dictionary` or `HashSet` is never iterated where order can change a result.
- Rules never read `UnityEngine.Random`, `System.Random`, `DateTime`, `Stopwatch`, `Environment.TickCount`, `GetHashCode` of a string or object, `Time.*`, or Netcode time. The tick's only time is `TickContext`.
- `Vec3d` maths in rules may differ between Mono and IL2CPP in the last bit where transcendentals are used (ADR-0004 D4); rules that must replay exactly across runtimes (Storms, seeds, clocks, health, oxygen) use integers.

### Choices taken under standing approval (recommended option each time)
1. **Entry: one PlayerLoop system at the head of `Update`** (over an entry right after `NetworkEarlyUpdate`, Alternative 1, and over `[DefaultExecutionOrder]` MonoBehaviours, Alternative 2).
2. **One pipeline object calls Presentation steps through registered slots** (over each module running from its own `Update` with execution order).
3. **The proposed in-run order of architecture.md §2 is ratified as T2–T11**, with Tools & Gear before Mining (R8.6) and T0/T1 made explicit.
4. **The cause rule in D4 is added on top of the order** (the H&D Edge Case asks for both).
5. **Generator: PCG32 (`pcg32/1`)** (over xoshiro128\*\* and xoshiro256\*\*, Alternative 3).
6. **Run-seed hash: two-round SplitMix64 (`hash64/1`); string ids: FNV-1a 64** (Alternative 4).
7. **Oxygen in integer thousandths of a tick** (QQ-08; over doubles with test tolerances).
8. **`tick_rate_hz` stays 30.**

### Architecture Diagram
```
 Unity frame (6000.3.29f1)
 TimeUpdate → Initialization → EarlyUpdate[… NetworkEarlyUpdate (NGO receive, S1) …]
            → FixedUpdate (no game code; physics in Script mode, ADR-0008)
            → PreUpdate (Input System dynamic update — unverified)
            → Update[ ▶ StarHaulFrame ◀ , ScriptRunBehaviourUpdate (views, HUD) … ]
            → PreLateUpdate → PostLateUpdate (NGO send — unverified; render)

 StarHaulFrame → FramePipeline.Run()
   P1 FrameClock ─ P2 InputSnapshot ─ P3 FrameSync(SyncTransforms) ─ P4 LocalMovement(PC.Step)
   ─ P5 Targeting(arbiter → request; host RPC is synchronous) ─ P6 Drain [host]
   ─ P7 Ticks [host]: F1 → 0..n × TickSequencer.RunTick
   │     T0 tuning, SyncForQueries │ T1 player view
   │     In Run: T2 Tools → T3 Mining → T4 Perception → T5 Creature AI → T6 Hunter
   │             → T7 Oxygen → T8 H&D rate → T9 Run Flow → T10 Simulate → T11 clocks (+note on Passed)
   │     At Home: H2 RegrowTo → H3 Tools/hammer → H4 Simulate → H5 clock → AdvanceTo → note rule
   ─ P8 FrameEnd [host]: Preview, Publish(revision), ≤1 snapshot → ISaveQueue
```

### Key Interfaces
Names are provisional until the tick-driver story; the shapes are the contract.

```csharp
// StarHaul.Core — determinism primitives (no engine reference)
public struct Pcg32 {                       // "pcg32/1"
    public const string AlgorithmId = "pcg32/1";
    public static Pcg32 Seed(ulong initState, ulong initSeq);
    public static bool TryRestore(string algorithm, ReadOnlySpan<long> state, out Pcg32 g); // false = inconsistent
    public void WriteState(Span<long> into);        // [state, inc] as two's-complement longs
    public uint Next();
    public uint NextBelow(uint n);                  // (ulong)Next() * n >> 32, n >= 1
}
public static class Hash64 {                // "hash64/1"
    public static ulong Mix64(ulong v);             // reference SplitMix64 step at state v
    public static long Of(long a, long b);          // Mix64(Mix64(a) ^ b), bit pattern as long
}
public static class Fnv1a64 { public static ulong Of(string id); }   // UTF-8 bytes, ordinal

// StarHaul.Simulation
public readonly struct TickContext { public readonly long TickIndex; public readonly int TickRateHz;
                                     public readonly double TickDtS; public readonly IWorldStep World; }
public interface IWorldStep { void SyncForQueries(); void Step(double tickDtS); }   // impl: ADR-0008
public sealed class TickSequencer { public TickOutcome RunTick(in TickContext ctx); } // StateChanged flag

// StarHaul.Authority
public enum FrameSlot { FrameClock, InputSnapshot, FrameSync, LocalMovement, Targeting, Drain, Ticks, FrameEnd }
public interface IFrameStep { void Run(in FrameTime t); }      // FrameTime: realtime dt, Time.deltaTime
public interface IFramePipeline { void Register(FrameSlot slot, IFrameStep step); void Unregister(FrameSlot slot, IFrameStep step); }
```

### Implementation Guidelines
- Game logic **must** run only from `FramePipeline` slots or MonoBehaviour `Update`/`LateUpdate` Presentation code that reads published state; it **must never** run from `FixedUpdate`, a coroutine that changes state, Netcode's network tick, or a second custom PlayerLoop entry.
- `PlayerLoopInstaller` **must** remove every existing `StarHaulFrame` entry before inserting one, and **must** reset its statics at `SubsystemRegistration`.
- The tick order **must** live in `TickSequencer.RunTick` as direct calls in the D3 order; changing the order **must** amend this ADR. An EditMode test **must** assert the call order with recording fakes for both the in-run and the home tick.
- Systems **must never** read another system's state mid-tick except through the T1 view, a returned result, or the documented interface of a system earlier in the order.
- The H&D cause rule (D4) **must** be covered by an EditMode test: bite to 1 hp then suffocation to 0 in one tick gives `Died` with cause `bite`; suffocation alone gives `suffocation`; a bite in tick N and suffocation in tick N+1 gives `suffocation`.
- Every generator **must** be a `Pcg32` seeded as D6's table says; `System.Random`, `UnityEngine.Random`, `GetHashCode`, `DateTime` and `Time.*` **must never** appear in `StarHaul.Simulation` (an EditMode architecture test scans for them, as ADR-0004's IL scan does).
- Primitives **must** use `unchecked` arithmetic and **must** match their reference implementations' published outputs in the editor and an IL2CPP release player (Validation Criteria).
- The driver **must** allocate 0 bytes per frame and per tick (ProfilerRecorder "GC Allocated In Frame" or `GC.GetTotalMemory` deltas — the spike found `GC.GetAllocatedBytesForCurrentThread()` returns 0 on Unity's Mono and cannot be used).
- When a tick changes the session state, `TickLoop` **must** stop the frame's remaining ticks and set `acc = 0`.

## Alternatives Considered

### Alternative 1: Insert the entry right after `NetworkEarlyUpdate` in `EarlyUpdate`
- **Description**: The exact spot spike S1 verified.
- **Pros**: Fully verified on 6000.3.29f1; earliest point after receive.
- **Cons**: The Input System's dynamic update is expected after `EarlyUpdate`, so Input's snapshot would see last frame's events (one frame of look latency) unless Input switched to manual update, which contradicts ADR-0006 §2 (Accepted).
- **Rejection Reason**: Costs input latency or an Accepted ADR's decision. Kept as the fallback if S1-bis fails; the pipeline is unchanged by the move.

### Alternative 2: MonoBehaviours with `[DefaultExecutionOrder]`
- **Description**: Input, Player Controller, the arbiter and the session driver each run in their own `Update`, ordered by execution order values.
- **Pros**: No PlayerLoop code; familiar.
- **Cons**: The order is spread over attributes in four assemblies; a new MonoBehaviour can slot in silently; scene-object lifetime decides whether the tick runs; S&A OQ1 and TD-ARCHITECTURE condition 3 asked for the PlayerLoop route.
- **Rejection Reason**: The frame order is a rule (S&A R9), so it belongs in one object that a test can check.

### Alternative 3: xoshiro128\*\* or xoshiro256\*\* as the generator
- **Description**: Vigna's xoshiro family.
- **Pros**: Excellent statistical quality; fast.
- **Cons**: xoshiro256\*\* gives 64-bit draws (Storms draws 32), 4 words of state, and forbids the all-zero state (a guard a hand-edited save could trip); xoshiro128\*\* needs a seeding generator and jump functions for independent den streams.
- **Rejection Reason**: PCG32 gives Storms' 32-bit draw natively, has two words of state (ADR-0013's int64 array), independent streams through `inc` with no jump function, one 64-bit multiply, and the name ADR-0013 already uses as its example. Statistical quality is ample for two draws per hour of play and a few dozen roam points per run.

### Alternative 4: FNV-1a 64 over the 16 bytes of (profileSeed, runsStarted) for the run seed
- **Description**: One hash for everything.
- **Pros**: One primitive fewer.
- **Cons**: FNV-1a's avalanche on small integers is poor (consecutive run counters give closely related seeds).
- **Rejection Reason**: SplitMix64's mix is the standard seed scrambler, is a bijection (distinct runs always get distinct seeds), and costs four lines. FNV-1a is kept only for string ids, where it is the usual choice.

### Alternative 5: Keep oxygen as double seconds with test tolerances
- **Description**: Oxygen F1 as written (float `o`).
- **Pros**: No conversion; matches the GDD's text.
- **Cons**: 420 s at 30 Hz is 12,600 subtractions of 0.0333…; Low/Empty crossings and "Tank full" become tolerance questions; tests need epsilons.
- **Rejection Reason**: Health already uses integer thousandths (F3); the same pattern makes oxygen exact at every legal tick rate.

## Consequences

### Positive
- One object states the frame order and one the tick order; both are EditMode-testable with fakes.
- The bite/suffocation result and the storm-passed note are fixed by order plus one documented rule.
- `clock.generator.algorithm` has a value (`"pcg32/1"`), so ADR-0013's freeze precondition (a) is met on acceptance; with the snapshot spike already run, format 1 can freeze at the first save story.
- Runs, storms and roam points replay from a save and a seed, identically in the editor and IL2CPP.

### Negative
- A custom PlayerLoop entry is project infrastructure the engine reference does not cover; its placement at the head of `Update` needs S1-bis.
- Presentation modules give up their own `Update` for the steps in P2–P5 and register with the pipeline instead.
- Oxygen GDD F1 and its ACs are written in float seconds; they must be restated in `o_mt` (GDD sync below).
- Changing the generator later is a save-format change and a migration.

## Risks
- **S1-bis fails** (the head of `Update` is not after the Input System's event processing, or the entry is not called once per frame). Mitigation: Alternative 1's spot, with Input polling unchanged; this ADR's slots and tick order do not move.
- **An exception in a slot stops the frame.** Mitigation: per-slot `try/catch` (Verification 5); a tick rule that throws is handled by S&A's Edge Cases.
- **A remote client's NetworkTransform apply lands after P3** (co-op only). Mitigation: where it lands is determined by ADR-0014 Verification 7; deferred to the co-op ADR; solo has no remote transforms.
- **The D4 cause rule** (a bite that did not kill, followed by suffocation in the same 33 ms tick, is shown as the biting creature's death) was confirmed by the designer 2026-11-30; the wording lives in Health & Damage's Edge Cases. Mitigation: D4 keeps only the mechanism, so a wording change is a GDD edit, not an ADR change.
- **A primitive is mistyped** (a wrong constant reproduces nothing). Mitigation: reference-vector tests in Mono and IL2CPP before the first Storms or save story.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| session-and-authority.md | R6, F1: fixed tick on real unscaled time, 30 Hz, cap; not FixedUpdate or network tick; entry after network receive (TR-session-007) | D1 entry at the head of `Update` after NGO's `EarlyUpdate` receive; P7 runs F1; D5 30 Hz |
| session-and-authority.md | R6: in-run order partly fixed, rest to the tick-order ADR (TR-session-008) | D3 T0–T11 and H2–H5 |
| session-and-authority.md | R4: drain once per frame before the ticks; state change stops the frame's ticks | P6 before P7; D3 "After a tick" |
| session-and-authority.md | R7, F4: storm-passed note during a run (designer, S5) | T11 |
| health-and-damage.md | R4: applied in arrival order within the tick; one `Died` (TR-health-003) | T5 in creature-id order; T8 last; D4 |
| health-and-damage.md | R4a, F3: integer-thousandths accumulator (TR-health-004); OQ9 and Edge Cases: the bite is the cause of death | T8 after T5/T7; D4 order + cause rule |
| oxygen.md | F1: drain → refill → cap → judge (TR-oxygen-002); OQ8 integer or float | T7; D7 integer `o_mt` |
| perception.md | R1, R11: `Emit` queued and consumed in the same tick; late emits next tick (TR-perception-001) | T3 → T4 |
| creature-ai.md | R11: after Mining and Perception, acts on same-tick `Woke`, id order (TR-creature-007); R2/R11 one stream per den from run seed and den id (TR-creature-006) | T5; D6 den streams |
| tools-and-gear.md | R8.6: flags, stow, `pendingBegin`, verb owner (TR-tools-005) | T1 → T2 → T3; H3 |
| storms.md | R2, F1, F2: named, versioned generator, seeded from `profileSeed`, 32-bit integer draws (TR-storms-002/003) | D6 `pcg32/1`, `NextBelow` |
| run-flow.md | F1: `run_seed = hash64(profile_seed, runs_started)` with a fixed documented hash (TR-runflow-004); R8 one outcome, first processed wins (TR-runflow-006) | D6 `hash64/1`; T9 |
| home-valley.md | R5: `RegrowTo(clock)` at the start of each home tick, after the drain | H2 |
| home-valley.md | F5: per-spot regrow jitter `u(s)` from the 32-bit FNV-1a hash of the spot id then murmur3 `fmix32` (TR-valley-007) | D6 `spotjitter32/1` (amendment 2026-12-01) |

**GDD sync:** checked 9 referenced GDDs. ⚠️ **GDD SYNC REQUIRED** (not edited by this ADR; for the designer or the next GDD pass): **oxygen.md** F1/R3/R5 type `o` as float seconds — restate as integer thousandths of a tick (`o_mt`) per D7, with seconds as a display conversion; **storms.md** R2 still names the save field `generatorState` (ADR-0013 renamed it `clock.generator`) and says "the first Storms story picks" the algorithm — now `pcg32/1`; **session-and-authority.md** R6/OQ1 and `tick_rate_hz`'s "provisional until the ADR-0001 amendment fixes the tick source" — fixed by D1/D5; **player-controller.md** R3 "set with the engine's script execution order" — now the pipeline's `LocalMovement` slot. No interface name in any GDD is renamed.

## Performance Implications
- **CPU**: The pipeline adds one delegate call and eight slot calls per frame; the tick adds direct calls only. Per-system tick budgets are ADR-0007's (H&D < 0.01 ms per tick with four attackers). PCG32 is one multiply and a few shifts per draw.
- **Memory**: Fixed: a slot table, one `TickContext`, generator state of 16 bytes per stream (≤ ~10 dens per run). Zero per-frame allocation (Implementation Guidelines).
- **Load Time**: None.
- **Network**: None; the tick is host-only and the network is ADR-0014's.

## Migration Plan
No code exists. On acceptance: close S&A OQ1's tick-entry part (with ADR-0014), H&D OQ9 (already decided; ADR recorded), Oxygen OQ8, Storms OQ2 and architecture.md QQ-04/QQ-08; the first save story writes `"pcg32/1"` into the format-1 sample save (ADR-0013's `/story-readiness` check); update `docs/registry/architecture.yaml` with the user's approval (tick order, generator, hash, the forbidden APIs in D7); regenerate the control manifest.

## Validation Criteria
- S1-bis passes (Verification 1–3).
- EditMode: the recorded call order of one in-run and one home tick equals D3; a session-state change in tick 1 of a 3-tick frame runs no tick 2.
- EditMode, run in the editor and as an IL2CPP release player: `Pcg32.Seed(42, 54)` produces the first outputs listed in the reference `pcg-c-basic` demo's printed output for that seed and sequence; `Hash64.Mix64` reproduces the reference `splitmix64.c` outputs for state 0; `Fnv1a64.Of("")` = `0xCBF29CE484222325` and the published FNV-1a 64 test vectors for "a" and "foobar" match. The expected numbers are copied from the reference sources into the test fixture, never from this ADR.
- A storm generator saved with `inc` above 2^63 round-trips through its `long` pattern and continues the same sequence (ADR-0013 Verification 1).
- The D4 tests pass; the Oxygen `o_mt` tests give exactly 12,600 base ticks from full to Empty at 30 Hz and 5,250 sprinting ticks.
- Driver and tick allocate 0 bytes per frame over 600 frames in a development player (ADR-0007 machine).

## Related
- ADR-0001 (Accepted) — amended by ADR-0014, which records D1 as the answer to ADR-0001's deferred tick-source question
- ADR-0008 (Proposed, written with this ADR) — implements `IWorldStep` and the `FrameSync`/`LocalMovement` slots
- ADR-0014 (Proposed, written with this ADR) — tick entry as an ADR-0001 amendment, scene flow, replication, `IWorldQuery`; where NetworkTransform applies remote state relative to P3 is determined by its Verification 7; deferred to the co-op ADR
- ADR-0013 (Accepted) — stores `"pcg32/1"` and its two-word state
- ADR-0006 (Accepted) — Input's snapshot and the arbiter, placed in P2 and P5
- ADR-0004 (Accepted) — `StarHaul.Core` for the primitives; scaled decimals for the oxygen conversion
- `docs/architecture/spikes/2026-11-30-engine-spikes.md` — S1, S3/V1, S5
- `docs/architecture/architecture.md` — Data Flow 1/2/5, Required ADRs row 2, QQ-01, QQ-04, QQ-08
- `design/gdd/session-and-authority.md` R4, R6, R7, R9, F1, F2, F4; `health-and-damage.md` R4, R4a, F3, Edge Cases, OQ9; `oxygen.md` F1, OQ8; `storms.md` R2, F1, F2, OQ2; `run-flow.md` F1, R8; `creature-ai.md` R11; `perception.md` R11; `tools-and-gear.md` R8.6; `home-valley.md` R5

# Architecture Traceability Index
Last Updated: 2026-12-01
Engine: Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, Netcode for GameObjects 2.14.0, Windows x64 IL2CPP
Source: `/architecture-review full` (report: `docs/architecture/architecture-review-2026-12-01.md`)

Requirements are the 272 TR-IDs of `architecture.md` Appendix A, extracted from the 24 Approved MVP GDDs (systems-index rows 1–24) and registered in `tr-registry.yaml` on 2026-12-01 with their provisional IDs unchanged (the registry was empty, so no ID was renamed). ADR coverage is against the 11 Accepted ADRs: 0001–0008 and 0013–0015.

## Coverage Summary
- Total requirements: 272
- Covered (Accepted ADR): 187 (69%)
- No ADR needed (rule fully specified by its GDD): 32 (12%)
- Partial: 21 (8%)
- Gaps: 32 (12%)
- Covered (Proposed): 0 — every ADR is Accepted

| Layer | Total | ✅ Covered | ➖ No ADR needed | ⚠️ Partial | ❌ Gap |
|---|---|---|---|---|---|
| Foundation | 43 | 41 | 0 | 2 | 0 |
| Core | 91 | 67 | 12 | 4 | 8 |
| Feature | 118 | 77 | 19 | 11 | 11 |
| Presentation | 20 | 2 | 1 | 4 | 13 |

## Full Matrix


### Game Data & Tuning (data) — Foundation

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-data-001 | game-data-and-tuning.md | Four record classes: definitions, `tuning.<system>`, `limits.*`, `layout.*` (R1–R4) | Core | ADR-0004 | ✅ Covered |
| TR-data-002 | game-data-and-tuning.md | Tuning record schema; set constraints; floats are 64-bit everywhere (R3, R5) | Core | ADR-0004 | ✅ Covered |
| TR-data-003 | game-data-and-tuning.md | Immutable catalog; rules view (no engine types) vs display view (R7, R8) | Core | ADR-0001, ADR-0004 | ✅ Covered |
| TR-data-004 | game-data-and-tuning.md | Instance catalog; `BeforeSceneLoad` bootstrap scene; statics reset at `SubsystemRegistration` (R8, R11) | Core | ADR-0004 | ✅ Covered |
| TR-data-005 | game-data-and-tuning.md | Registration hub; nothing reads tuning in Awake/OnEnable/Start (R8) | Core | ADR-0004 | ✅ Covered |
| TR-data-006 | game-data-and-tuning.md | Catalog lifecycle; guard blocks `StartSolo` and `LoadAndWait` until Ready | Core | ADR-0004 | ✅ Covered |
| TR-data-007 | game-data-and-tuning.md | 10 ordered validation checks, structured failures, CI EditMode test, editor OnValidate (R9) | Core | ADR-0004 | ✅ Covered |
| TR-data-008 | game-data-and-tuning.md | Catalog and error screen load with no Addressables; CI data-asset list (R11) | Core | ADR-0004 | ✅ Covered |
| TR-data-009 | game-data-and-tuning.md | Release reads shipped content only; no rules in remote content (R11) | Core | ADR-0004 | ✅ Covered |
| TR-data-010 | game-data-and-tuning.md | Constructor injection; test factories; no asset loading in tests (R10) | Core | ADR-0001, ADR-0004 | ✅ Covered |
| TR-data-011 | game-data-and-tuning.md | Out-of-Simulation readers pick up a new revision next frame (R10) | Core | ADR-0004 | ✅ Covered |
| TR-data-012 | game-data-and-tuning.md | Live tuning: dev-gated assembly, change queue, revision n+1, solo only (R12) | Core | ADR-0004 | ✅ Covered |
| TR-data-013 | game-data-and-tuning.md | Fingerprint: SHA-256 of canonical bytes, IL2CPP-safe, golden test (R13) | Core/Networking | ADR-0004 | ✅ Covered |
| TR-data-014 | game-data-and-tuning.md | Save carries no tuning; retired/released id lists with CI checks (R12.6, R14) | Save | ADR-0002, ADR-0004 | ✅ Covered |
| TR-data-015 | game-data-and-tuning.md | Seconds→ms as double; catalog load ≤0.5 s median on reference machine (AC33) | Core | ADR-0004, ADR-0007 | ✅ Covered |

### Session & Authority (session) — Foundation

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-session-001 | session-and-authority.md | Solo = NGO host on single-player transport; no offline path (R1) | Networking | ADR-0001 | ✅ Covered |
| TR-session-002 | session-and-authority.md | Simulation-owned `playerId`, never NGO client id (R2, R3) | Networking | ADR-0001 | ✅ Covered |
| TR-session-003 | session-and-authority.md | Request envelope with u32 seq; reliable ordered; duplicate/unknown/malformed (R3, R5) | Networking | ADR-0001, ADR-0014 D3 | ✅ Covered |
| TR-session-004 | session-and-authority.md | Handlers enqueue; one drain per frame before ticks; check order; one result per request (R4) | Core | ADR-0014 D3, ADR-0005 P6 | ✅ Covered |
| TR-session-005 | session-and-authority.md | Closed session state machine and intent×state matrix; frozen and on-a-run flags (R3, R5) | Core | ADR-0001, ADR-0014 D3 | ✅ Covered |
| TR-session-006 | session-and-authority.md | Model vs catalog revision; full resync on gap; chunking TBD (R4, R8) | Networking | ADR-0014 | ✅ Covered |
| TR-session-007 | session-and-authority.md | Fixed tick on real unscaled time, 30 Hz, cap; not FixedUpdate/NGO tick (R6, F1) | Core | ADR-0005, ADR-0014 | ✅ Covered |
| TR-session-008 | session-and-authority.md | Tick order: in-run T0–T11 and home H2–H5 per ADR-0005 (R6) | Core | ADR-0005 | ✅ Covered |
| TR-session-009 | session-and-authority.md | `SimulationMode.Script`; SyncTransforms → queries → rules → Simulate; no Rigidbody dynamics (R9) | Physics | ADR-0008 | ✅ Covered |
| TR-session-010 | session-and-authority.md | NavMesh path/sample queries; agent never moves; root motion off (R9) | Navigation | ADR-0014 D8 (nav members, shape only); ADR-0011 (not written) | ⚠️ Partial |
| TR-session-011 | session-and-authority.md | Pause is an explicit flag, never timeScale; runInBackground; focus auto-pause (R9) | Core | ADR-0003, ADR-0005 P7 (ticks skipped while paused) | ✅ Covered |
| TR-session-012 | session-and-authority.md | Play-time clock int ms; `AdvanceTo` after each home tick; note every interval (R7, F2) | Core | ADR-0003, ADR-0005 H5/T11, ADR-0013 | ✅ Covered |
| TR-session-013 | session-and-authority.md | Sole `ISaveQueue` caller; ≤1 snapshot/frame; waited writes, retry F3, unsaved-changes block (R10) | Save | ADR-0003 | ✅ Covered |
| TR-session-014 | session-and-authority.md | Builds Simulation from catalog; `IHomeSimulation`; implements `IWorldQuery` (R11) | Core | ADR-0001, ADR-0003, ADR-0014 D8 | ✅ Covered |
| TR-session-015 | session-and-authority.md | Run start/end sequences; plain-C# testable; scene change under host deferred (R12) | Core | ADR-0003, ADR-0014 | ✅ Covered |
| TR-session-016 | session-and-authority.md | Quit: `wantsToQuit`, drain, `NetworkManager.Shutdown`, re-entry guard (R13) | Networking | ADR-0014, ADR-0015 | ✅ Covered |

### Input (input) — Foundation

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-input-001 | input.md | Named actions only; Input System; per-frame snapshot is the only read path (R1) | Input | ADR-0006 | ✅ Covered |
| TR-input-002 | input.md | UI actions via UI module only in Panel/Run Pack/Menu; custom UI map (R1, R2, R10) | Input/UI | ADR-0006 D3; UI-module half to ADR-0009 (not written) | ⚠️ Partial |
| TR-input-003 | input.md | Context stack recomputed per frame; Locomotion group stays live (R4) | Input | ADR-0006 | ✅ Covered |
| TR-input-004 | input.md | Release held buttons on context change/focus loss; busy cue throttle (R5) | Input | ADR-0006 | ✅ Covered |
| TR-input-005 | input.md | Processed in Update before listeners; press delivered once (R3) | Input | ADR-0005, ADR-0006 | ✅ Covered |
| TR-input-006 | input.md | Positional bindings with layout-localised names (R6) | Input | ADR-0006 | ✅ Covered |
| TR-input-007 | input.md | Rebinding with conflict check; overrides as player settings (prefs), never the save (R7) | Input/Save | ADR-0002, ADR-0006 | ✅ Covered |
| TR-input-008 | input.md | Settings applied pre-delivery; `ClearToggle`, `Disarm` (R8) | Input | ADR-0006 | ✅ Covered |
| TR-input-009 | input.md | Holds timed in real time with grace; arm-then-confirm (R9) | Input | ADR-0006 | ✅ Covered |
| TR-input-010 | input.md | KB+M only in MVP; gamepad ignored without error (R10) | Input | ADR-0006 | ✅ Covered |
| TR-input-011 | input.md | Cursor lock in On Foot/Build; first delta discarded (R11) | Input | ADR-0006 | ✅ Covered |
| TR-input-012 | input.md | Reads `tuning.input` every frame; raw mouse counts; scroll step cap (F4, F5) | Input | ADR-0004, ADR-0006 | ✅ Covered |

### Ore & Item Economy (economy) — Core

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-economy-001 | ore-and-item-economy.md | Holdable fields `stack_max`, `worth`, `family`, `tier`; slot = id + count (R1, R3, R5) | Core | ADR-0004 | ✅ Covered |
| TR-economy-002 | ore-and-item-economy.md | Container model: ids, owner, slots, stack scale, accepts, overflow (R4) | Core | ADR-0003 | ✅ Covered |
| TR-economy-003 | ore-and-item-economy.md | Closed op set with (count, reason) results and reason precedence (R6) | Core | ADR-0001 | ✅ Covered |
| TR-economy-004 | ore-and-item-economy.md | Ops only inside an accepted request; one step = one snapshot (R6) | Core/Save | ADR-0001, ADR-0003 | ✅ Covered |
| TR-economy-005 | ore-and-item-economy.md | Session conservation ledger, never saved (R7) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-economy-006 | ore-and-item-economy.md | Named faucet/sink table incl. death, storm, left-in-world, removed-at-load (R8, R10) | Core | ADR-0003 | ✅ Covered |
| TR-economy-007 | ore-and-item-economy.md | Request touches only own carried + shared containers (R4, OQ10) | Networking/Save | ADR-0001 | ✅ Covered |
| TR-economy-008 | ore-and-item-economy.md | Save slot shape by stable id; load order; salvage for overflow (R4, R6, R8) | Save | ADR-0002, ADR-0013 (salvage) | ✅ Covered |
| TR-economy-009 | ore-and-item-economy.md | 64-bit integer worth maths; at-risk worth computed at catalog load (R9) | Core | ADR-0004 | ✅ Covered |
| TR-economy-010 | ore-and-item-economy.md | Blocking EditMode catalog test + advisory ore pacing report (R13) | Core | ADR-0004 | ✅ Covered |
| TR-economy-011 | ore-and-item-economy.md | Zero allocation over 10,000 ops on a 200-slot container; <10 ms advisory (AC34–35) | Core | ADR-0007 (reference-machine rule only; this budget is missing from its table) | ⚠️ Partial |
| TR-economy-012 | ore-and-item-economy.md | Rules are plain C#, unit-testable without Unity | Core | ADR-0001 | ✅ Covered |
| TR-economy-013 | ore-and-item-economy.md | Container replication: absolute slot values, snapshot on join, no prediction (OQ11) | Networking | ADR-0014 D4 (containers, slot ops, full state) | ✅ Covered |

### Home Valley (valley) — Core

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-valley-001 | home-valley.md | Baked `layout.valley` record; host never reads the scene (R7) | Core | ADR-0004 | ✅ Covered |
| TR-valley-002 | home-valley.md | Authoring-time validator naming rule and id (R7, AC1–3, AC39) | Core | ADR-0004 | ✅ Covered |
| TR-valley-003 | home-valley.md | `CheckFootprint` from baked data: oriented box vs clearance cylinder (R2) | Core/Physics | ADR-0003, ADR-0004 | ✅ Covered |
| TR-valley-004 | home-valley.md | `PlacementFor(position, reason)` with fallback to nearest clear arrival point (R3) | Core | ADR-0004 | ✅ Covered |
| TR-valley-005 | home-valley.md | Gather-spot model and `TakeFromSpot` (R4, R5) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-valley-006 | home-valley.md | `RegrowTo(clock)` at tick start, on load and on return; no Storms dependency (R5) | Core | ADR-0005 | ✅ Covered |
| TR-valley-007 | home-valley.md | Deterministic regrow jitter: FNV-1a + murmur3 fmix32 (F5) | Core | ADR-0005 D6 names FNV-1a 64 and hash64/1 only; GDD F5 32-bit FNV-1a + murmur3 fmix32 not named | ⚠️ Partial |
| TR-valley-008 | home-valley.md | Lifecycle Not loaded / At home / Dormant; state kept in session during a run | Core | ADR-0003 | ✅ Covered |
| TR-valley-009 | home-valley.md | Save only non-Full spots in format v1 (R8) | Save | ADR-0013 | ✅ Covered |
| TR-valley-010 | home-valley.md | Bounds box, kill height, rim-wall collider, steep slopes (R6) | Physics | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-valley-011 | home-valley.md | Live menu view camera at 60° FOV, framing at 16:9 and 4:3 (R9) | Rendering/UI | ADR-0010 (not written) | ❌ Gap |
| TR-valley-012 | home-valley.md | `RegrowTo` (48 spots) and `CheckFootprint` (8 boxes) <0.05 ms median, min spec | Core | ADR-0007 | ✅ Covered |
| TR-valley-013 | home-valley.md | No day/night; storm look on one horizon; terrain vs meshes open (R1, OQ8) | Rendering | ADR-0010 (not written) | ❌ Gap |

### Player Controller (player) — Core

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-player-001 | player-controller.md | Owner-client CharacterController in Update after Input, before ray consumers (R1, R3) | Physics/Core | ADR-0001, ADR-0008 | ✅ Covered |
| TR-player-002 | player-controller.md | Fixed 12-step per-frame pipeline (R3) | Core | ADR-0008 | ✅ Covered |
| TR-player-003 | player-controller.md | Capsule/step/slope/skin values; custom SphereCast + Raycast ground check (R2) | Physics | ADR-0008 | ✅ Covered |
| TR-player-004 | player-controller.md | dt clamp 0.1 s; maximum timestep ≥0.2 s (F6, OQ27) | Core | ADR-0008 | ✅ Covered |
| TR-player-005 | player-controller.md | Tuning held as double, narrowed at the engine boundary; live reload next frame (R1) | Core | ADR-0004 D4 (double, narrowed at the engine boundary), D8 | ✅ Covered |
| TR-player-006 | player-controller.md | Publishes view ray, sprinting/moving (later sneaking) flags every frame (R4, R7) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-player-007 | player-controller.md | Reports feet, yaw, pitch, flags each tick; owner-authoritative (R8) | Networking | ADR-0001 | ✅ Covered |
| TR-player-008 | player-controller.md | Reads only frozen flag, on-a-run, pack load, canister flag, dead (R4, R5, R10) | Core/Input | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-player-009 | player-controller.md | Placement and unstuck rules; penetration query; fade (R9) | Physics/UI | ADR-0008 | ✅ Covered |
| TR-player-010 | player-controller.md | Controller states incl. Inactive across scene change (R10) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-player-011 | player-controller.md | First-person camera, FOV setting, separate hands layer, reduce motion (R11) | Rendering | ADR-0010 (not written) | ❌ Gap |
| TR-player-012 | player-controller.md | Input contexts; raw look; pitch ±77° (R1, R6) | Input | ADR-0006 D2/D4 (contexts, F4 look) | ✅ Covered |
| TR-player-013 | player-controller.md | Movement maths ≤0.05 ms avg, ≤0.2 ms worst over 600 frames (AC46) | Core | ADR-0007, ADR-0008 | ✅ Covered |

### Save & Load (save) — Core

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-save-001 | save-and-load.md | One JSON document; host's writer only; separate play-time note (R1) | Save | ADR-0002, ADR-0003 | ✅ Covered |
| TR-save-002 | save-and-load.md | Culture-invariant numbers; lossless int64 literals; int64 ms clocks (R1, OQ11, OQ17, AC44) | Save | ADR-0013, ADR-0015 | ✅ Covered |
| TR-save-003 | save-and-load.md | v1 top-level parts incl. profileSeed, previousStormAtMs, salvage, nextStructureId (R2) | Save | ADR-0013 | ✅ Covered |
| TR-save-004 | save-and-load.md | Each system maps its part to `SaveDocument`; Save & Load frames and versions (R2) | Core | ADR-0002 | ✅ Covered |
| TR-save-005 | save-and-load.md | Temp, flush, replace, 3 backups, lock; recovery outcomes 1–4 (R3) | Save | ADR-0015 | ✅ Covered |
| TR-save-006 | save-and-load.md | Writer thread calls no engine API; path/version/fingerprint captured at open (R3) | Core | ADR-0003, ADR-0015 | ✅ Covered |
| TR-save-007 | save-and-load.md | Lock held Loading→Closed; Play Mode exit release; static reset (R3, AC51) | Core | ADR-0015 | ✅ Covered |
| TR-save-008 | save-and-load.md | Store state machine; ≤1 snapshot + 1 note pending; retry with whole model | Save | ADR-0003 | ✅ Covered |
| TR-save-009 | save-and-load.md | Per-write retry budget; constraint vs waited-write timeout, CI-checked (R9, F4) | Save | ADR-0003 | ✅ Covered |
| TR-save-010 | save-and-load.md | `LoadAndWait` results and notice order (R4) | Save/UI | ADR-0002, ADR-0003 | ✅ Covered |
| TR-save-011 | save-and-load.md | Retired/unknown ids per field; recovered copy; nothing destroyed (R5) | Save | ADR-0002 | ✅ Covered |
| TR-save-012 | save-and-load.md | Pure N→N+1 migrations with sample saves; a throwing migration refuses (R6) | Save | ADR-0002 | ✅ Covered |
| TR-save-013 | save-and-load.md | Note fields incl. `onRun`, `launchClockMs`; later clock wins (R7) | Save | ADR-0013 | ✅ Covered |
| TR-save-014 | save-and-load.md | `LoadAndWait` <1 s and file <1,024 KB at 2,000 pieces (AC25, F3) | Save | ADR-0007, ADR-0015 | ✅ Covered |
| TR-save-015 | save-and-load.md | New game archives by one directory move of `current/` and draws a new profileSeed (R8) | Save | ADR-0015 | ✅ Covered |

### Pack (pack) — Core

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-pack-001 | pack.md | Pack is container `carried.<playerId>.pack`, 16 slots; saved at home only (R1) | Core/Save | ADR-0003 | ✅ Covered |
| TR-pack-002 | pack.md | Every change is an Economy op in an accepted request (R2–R4) | Core/Networking | ADR-0001 | ✅ Covered |
| TR-pack-003 | pack.md | `PickUp/Drop/Discard` with refusal order (R4, R5) | Networking | ADR-0001 | ✅ Covered |
| TR-pack-004 | pack.md | Loose world units with ids; left-in-world sink at scene end (R5) | Core/Physics | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-pack-005 | pack.md | Pick-up targeting nearest to crosshair ray, regrab grace (R4) | Physics/Input | ADR-0006 | ✅ Covered |
| TR-pack-006 | pack.md | Deterministic drop target shown before the press (R5) | Core/UI | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-pack-007 | pack.md | Injected pack-load interface; speed factor on a run only (R6, F1, F2) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-pack-008 | pack.md | Glow fraction, presentation only (F3) | Rendering | ADR-0010 (not written) | ❌ Gap |
| TR-pack-009 | pack.md | Pack published and replicated; client keeps a copy (R11) | Networking | ADR-0014 | ✅ Covered |
| TR-pack-010 | pack.md | Pack states and panel modality by session state (R9) | UI/Input | ADR-0009 (not written) | ❌ Gap |
| TR-pack-011 | pack.md | Overflow slots kept; lowered caps through salvage (Tuning) | Save | ADR-0013 (salvage) | ✅ Covered |
| TR-pack-012 | pack.md | CI tests for escape-check constraints (Tuning) | Core | ADR-0004 | ✅ Covered |

### Tools & Gear (tools) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-tools-001 | tools-and-gear.md | Tool definition fields; per-kind CI test; drill-ladder warning (R2, F2) | Core | ADR-0004 | ✅ Covered |
| TR-tools-002 | tools-and-gear.md | Tool container 3 slots; `gear` reserved (R3, R12) | Core | ADR-0003 | ✅ Covered |
| TR-tools-003 | tools-and-gear.md | Host owns equip/use state; client predicts hotbar only (R5) | Networking | ADR-0001 | ✅ Covered |
| TR-tools-004 | tools-and-gear.md | Equip timing in integer ticks (R6, R7, F3) | Core | ADR-0005 | ✅ Covered |
| TR-tools-005 | tools-and-gear.md | Fixed per-tick host order: flags, stow, pendingBegin, verb owner (R8.6) | Core | ADR-0005 | ✅ Covered |
| TR-tools-006 | tools-and-gear.md | Begin/end intents carry no tool data; end idempotent; one "use ended" (R8.2, R8.5) | Networking | ADR-0001 | ✅ Covered |
| TR-tools-007 | tools-and-gear.md | Stow reasons host vs client; `ClearToggle(UseTool)` (R9) | Input/Networking | ADR-0006 D4 ClearToggle | ✅ Covered |
| TR-tools-008 | tools-and-gear.md | Presentation never rolls back: generic raise, then follow-through (R8.1, R8.7) | Animation | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-tools-009 | tools-and-gear.md | Equip/use state not saved (R7) | Save | ADR-0003 | ✅ Covered |
| TR-tools-010 | tools-and-gear.md | Hammer rack one-slot container by piece id, cleared like a stash (R13) | Core/Save | ADR-0003 | ✅ Covered |
| TR-tools-011 | tools-and-gear.md | Re-make hints from the cheapest recipe, never hardcoded (R11) | UI | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-tools-012 | tools-and-gear.md | Zero GC per frame over 10,000 select/cycle ticks; `ProfilerRecorder` unverified (AC40) | Core | ADR-0007 (reference-machine rule only; this budget is missing from its table) | ⚠️ Partial |

### Gathering (gathering) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-gathering-001 | gathering.md | Client targeting: analytic spot test + one `InteractBlock` raycast behind an interface (R2) | Physics | ADR-0006 | ✅ Covered |
| TR-gathering-002 | gathering.md | Client-side Interact arbiter ranking offers; owner unassigned (R2, OQ7) | Input/Core | ADR-0006 | ✅ Covered |
| TR-gathering-003 | gathering.md | Host checks spot, range with slack; no line-of-sight re-check (R2) | Networking | ADR-0001 | ✅ Covered |
| TR-gathering-004 | gathering.md | `Gather(spotId)` / `TryGather` plain C#, check order (R4) | Core | ADR-0001 | ✅ Covered |
| TR-gathering-005 | gathering.md | `TakeFromSpot` and `Add` both apply or both roll back (R4) | Core/Save | ADR-0003 | ✅ Covered |
| TR-gathering-006 | gathering.md | Accepted reply carries a Gather result (R4) | Networking | ADR-0014 D4 Result | ✅ Covered |
| TR-gathering-007 | gathering.md | Busy lock in integer ticks, per player, not saved (R6, F4) | Core | ADR-0005 | ✅ Covered |
| TR-gathering-008 | gathering.md | Client lock on simulation time; in-flight ends on any reply (R6) | Networking | ADR-0005 | ✅ Covered |
| TR-gathering-009 | gathering.md | Reach horizontal + height from feet; host slack 0.6 m (F3) | Physics | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-gathering-010 | gathering.md | Client reads replicated pack copy for "Pack full" (R3) | Networking | ADR-0014 D4 (client pack copy) | ✅ Covered |
| TR-gathering-011 | gathering.md | Repeat-while-held latch; per-frame order lock→retarget→send (R6) | Input | ADR-0006 | ✅ Covered |
| TR-gathering-012 | gathering.md | Whole-line localised templates with plurals (R5) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-gathering-013 | gathering.md | Ray-reach check in catalog validation (F5) | Core | ADR-0004 | ✅ Covered |
| TR-gathering-014 | gathering.md | `Gathering.Apply` p95 <0.1 ms; targeting p95 <0.05 ms, min spec (AC21) | Core | ADR-0007 | ✅ Covered |

### Building (building) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-building-001 | building.md | Per-structure integer cell grid, 3 m cells, levels 0–2, sockets (R1) | Core | ADR-0003 | ✅ Covered |
| TR-building-002 | building.md | Anchors on a world 3 m lattice as ints with facing 0–3; one structure per column (R2) | Core/Save | ADR-0013 | ✅ Covered |
| TR-building-003 | building.md | Canonical edge key; monotonic `nextPieceId`/`nextStructureId` (R2, OQ16) | Save | ADR-0013 | ✅ Covered |
| TR-building-004 | building.md | `TryPlace` 11 ordered checks (R4) | Core | ADR-0003 | ✅ Covered |
| TR-building-005 | building.md | Placement from model + baked layout, never colliders; ghost reruns checks (R4) | Core/Physics | ADR-0003 | ✅ Covered |
| TR-building-006 | building.md | Local support and shelter cascade; order-independent (R5, R8) | Core | ADR-0003 | ✅ Covered |
| TR-building-007 | building.md | `SimulateStorm` pure on overlay; `ApplyStorm` = simulate + commit (R7) | Core | ADR-0003 | ✅ Covered |
| TR-building-008 | building.md | 2,000 pieces: place/remove p95 <1 ms, shelter sweep <5 ms, storm sim <10 ms; BLOCKING benchmark (AC45) | Core | ADR-0007 | ✅ Covered |
| TR-building-009 | building.md | Each change one step, one snapshot, change list; fault injection both-or-neither (R4, R13) | Save/Core | ADR-0003 | ✅ Covered |
| TR-building-010 | building.md | Pieces as data, never NetworkObjects; guests need replicated model (R13, OQ2) | Networking | ADR-0003, ADR-0014 | ✅ Covered |
| TR-building-011 | building.md | Per-session paid-cost record for refunds (R6) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-building-012 | building.md | Load-time repair pass before first frame (AC43) | Save | ADR-0002 | ✅ Covered |
| TR-building-013 | building.md | Deterministic partial repair order; cost sources pack then stashes ≤12 m (R10) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-building-014 | building.md | Piece appears on accepting tick ≤34 ms; rubble no collider; one ramp collider per flight | Physics/Rendering | ADR-0010 (not written) | ❌ Gap |
| TR-building-015 | building.md | `CoveredCells` for interior light/sound volumes (VS tier) | Rendering/Audio | ADR-0010 (not written) | ❌ Gap |

### Stash (stash) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-stash-001 | stash.md | Container keyed by piece id, created/removed with it; `AdvanceTo` exception (R1) | Core | ADR-0003 | ✅ Covered |
| TR-stash-002 | stash.md | 24 slots, stack scale 10, shared (R2) | Core/Save | ADR-0003 | ✅ Covered |
| TR-stash-003 | stash.md | Each move one Economy `Move`; re-check exists and reach (R3, R4) | Core/Networking | ADR-0001 | ✅ Covered |
| TR-stash-004 | stash.md | `Unpack` one request, one change list, one snapshot (R5) | Core/Save | ADR-0003 | ✅ Covered |
| TR-stash-005 | stash.md | Unpacking sequence presentation-only; never skipped (R5, F2) | UI/Input | ADR-0009 (not written) | ❌ Gap |
| TR-stash-006 | stash.md | Contents shown in world on the change tick (R8, AC49) | Rendering | ADR-0010 (not written) | ❌ Gap |
| TR-stash-007 | stash.md | Up to 4,800 instanced models at p95 ≤16.6 ms, 1080p, min spec (F3, AC50) | Rendering | ADR-0007, ADR-0010 (not written) | ⚠️ Partial |
| TR-stash-008 | stash.md | Panel drawn ≤0.15 s after Interact (AC51) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-stash-009 | stash.md | `ClearStash` called only by Storms; shelter from `shelteredAtStart` (R7) | Core | ADR-0003 | ✅ Covered |
| TR-stash-010 | stash.md | `salvage` crate: non-piece container, take-only, saved, never cleared (R11) | Save/Core | ADR-0013 | ✅ Covered |
| TR-stash-011 | stash.md | `ExposedStashes` count plus rack flag for Run Flow (R12) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-stash-012 | stash.md | Open panel redraws live; closes if piece removed | UI | ADR-0009 (not written) | ❌ Gap |

### Crafting (crafting) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-crafting-001 | crafting.md | Recipe definitions; CI catalog test rules (R1, R6) | Core | ADR-0004 | ✅ Covered |
| TR-crafting-002 | crafting.md | `Craft(recipeId, benchId, count)` host request; instant (R4) | Core/Networking | ADR-0001 | ✅ Covered |
| TR-crafting-003 | crafting.md | Batch up to 10; one atomic save point (R4, AC24) | Save | ADR-0003 | ✅ Covered |
| TR-crafting-004 | crafting.md | Output target order chosen before each exchange (R5) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-crafting-005 | crafting.md | Cost sources; range equals Building's (constraint) | Core | ADR-0004 | ✅ Covered |
| TR-crafting-006 | crafting.md | Recipes learned via ledger hook; saved in `recipes` (R3) | Core/Save | ADR-0002 | ✅ Covered |
| TR-crafting-007 | crafting.md | "New" marker session-only (OQ4) | UI | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-crafting-008 | crafting.md | Panel stays open, live states, closes on bench fall | UI | ADR-0009 (not written) | ❌ Gap |
| TR-crafting-009 | crafting.md | Item shown 0.8 s, never blocks next craft (AC26) | Animation/Rendering | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-crafting-010 | crafting.md | Second station type later; recipe station matched to bench type | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |

### Storms (storms) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-storms-001 | storms.md | `playTimeMs` int64, tick-driven only; no wall clock/timeScale/floats (R1) | Core | ADR-0003 | ✅ Covered |
| TR-storms-002 | storms.md | Named versioned PRNG with saved state, seeded from profileSeed (R2) | Core/Save | ADR-0005, ADR-0013 | ✅ Covered |
| TR-storms-003 | storms.md | Integer schedule maths; identical in Mono and IL2CPP (R2, F1, F2) | Core | ADR-0005 | ✅ Covered |
| TR-storms-004 | storms.md | `AdvanceTo` fixed internal order; ≤1 storm per call (R6) | Core | ADR-0003 | ✅ Covered |
| TR-storms-005 | storms.md | Call sites owned by Authority; never during a run (R5, R6) | Core/Networking | ADR-0003 | ✅ Covered |
| TR-storms-006 | storms.md | Crash replay gives identical report; `stormsWeathered` once (AC29) | Save | ADR-0003 | ✅ Covered |
| TR-storms-007 | storms.md | `Preview()` pure; recomputed after every home change (R5, AC27, AC32) | Core | ADR-0003 | ✅ Covered |
| TR-storms-008 | storms.md | Preview p95 <5 ms at 2,000 pieces / 40 chests, min spec (AC23) | Core | ADR-0007 | ✅ Covered |
| TR-storms-009 | storms.md | Two preview forms, severity-sorted (R5) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-storms-010 | storms.md | Saved `clock` part incl. `previousStormAtMs` (R2) | Save | ADR-0013 | ✅ Covered |
| TR-storms-011 | storms.md | Forecast and presentation state machines; cue once per storm | Core/Audio | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-storms-012 | storms.md | 60 s storm show; 1% low ≤16.7 ms incl. reduced weather (R7, AC21, AC24) | Rendering/Audio | ADR-0007, ADR-0010 (not written) | ⚠️ Partial |
| TR-storms-013 | storms.md | Catalog validation of storm definitions; `storm.*` never live-tunable (R3, F3) | Core | ADR-0004 | ✅ Covered |

### Home HUD & Panels (homehud) — Presentation

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-homehud-001 | home-hud-and-panels.md | All screen UI in UI Toolkit; world dim is one UI element | UI/Rendering | ADR-0009 (not written) | ❌ Gap |
| TR-homehud-002 | home-hud-and-panels.md | Pure view of published state; resync on revision gap (R2, R15.3) | UI/Networking | ADR-0001, ADR-0014 D4 mirror and resync; UI framework ADR-0009 (not written) | ⚠️ Partial |
| TR-homehud-003 | home-hud-and-panels.md | Zero per-frame GC from home UI, binding (R15.2, AC28) | UI | ADR-0007 (0 B GC, binding); UI framework ADR-0009 (not written) | ⚠️ Partial |
| TR-homehud-004 | home-hud-and-panels.md | ≤0.5 ms/frame with panel open, ≤2 ms first frame (advisory) | UI | ADR-0007 | ✅ Covered |
| TR-homehud-005 | home-hud-and-panels.md | One HUD clock on unscaled real time; countdown on play time (R15.1) | Core/UI | ADR-0009 (not written) | ❌ Gap |
| TR-homehud-006 | home-hud-and-panels.md | Shared panel frame; custom focus graph; one Navigate handler (R10) | UI/Input | ADR-0009 (not written) | ❌ Gap |
| TR-homehud-007 | home-hud-and-panels.md | UI scale via PanelSettings; safe area; 16 px floor (R1, F1) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-homehud-008 | home-hud-and-panels.md | Localisation tables, plurals, +30% room, pseudo-loc CI (AC27, AC29) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-homehud-009 | home-hud-and-panels.md | Notice and statement queues (R7, R8) | UI | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-homehud-010 | home-hud-and-panels.md | Unpacking overlay records held controls; consumes presses (R11) | UI/Input | ADR-0006 D4 latch; overlay to ADR-0009 (not written) | ⚠️ Partial |
| TR-homehud-011 | home-hud-and-panels.md | Live redraw on storm-resolve change list; close on piece removal (R12) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-homehud-012 | home-hud-and-panels.md | Component set shared with Run HUD and launch prompt | UI | ADR-0009 (not written) | ❌ Gap |
| TR-homehud-013 | home-hud-and-panels.md | Busy cue and save status from S&A; failed-save dialog in Menu; reduce motion (R13) | UI | ADR-0009 (not written) | ❌ Gap |

### Asteroid World (asteroid) — Core

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-asteroid-001 | asteroid-world.md | Baked layout record with zones, seams, dens, ship, recovery points, route graph (R9) | Core | ADR-0004 | ✅ Covered |
| TR-asteroid-002 | asteroid-world.md | Route graph with baked walk distance to exit (R6, R9) | Navigation | ADR-0011 (not written) | ❌ Gap |
| TR-asteroid-003 | asteroid-world.md | NavMesh baked per creature body; safe ground non-walkable (R2, R9) | Navigation | ADR-0011 (not written) | ❌ Gap |
| TR-asteroid-004 | asteroid-world.md | Two-part validator: scene checks at bake, record checks in plain C# (R9) | Physics/Core | ADR-0004 | ✅ Covered |
| TR-asteroid-005 | asteroid-world.md | `IsSafe` and zone lookup <0.05 ms per player per frame (AC17) | Core | ADR-0007 | ✅ Covered |
| TR-asteroid-006 | asteroid-world.md | Recovery-point choice from walk distance and chasing set (R7) | Core | ADR-0011 (not written) | ❌ Gap |
| TR-asteroid-007 | asteroid-world.md | Fresh load each run; nothing saved; no own randomness (R8) | Save | ADR-0002 | ✅ Covered |
| TR-asteroid-008 | asteroid-world.md | Deep at 60 fps on dev PC, all creatures awake; rendering ≤4 ms (AC17) | Rendering | ADR-0007, ADR-0012 (not written) | ⚠️ Partial |

### Health & Damage (health) — Core

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-health-001 | health-and-damage.md | Integer `hp` per player, host state, run-only, never saved (R1, R2) | Core | ADR-0001 | ✅ Covered |
| TR-health-002 | health-and-damage.md | Single death path `Damage(...)` with synchronous outcomes (R3) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-health-003 | health-and-damage.md | Applied in arrival order within the tick; one `Died`; a same-tick bite names the cause of death (R4, R5, Edge Cases) | Core | ADR-0005 T5/T8, D4 | ✅ Covered |
| TR-health-004 | health-and-damage.md | `SetDamageRate` integer-thousandths accumulator (R4a, F3) | Core | ADR-0005 | ✅ Covered |
| TR-health-005 | health-and-damage.md | CI checks of max single hit and low threshold (R6, R7) | Core | ADR-0004 | ✅ Covered |
| TR-health-006 | health-and-damage.md | Published signals and death strings table (R7) | UI/Networking | ADR-0014 D4 (Damaged/Died published); death strings and UI to ADR-0009 (not written) | ⚠️ Partial |
| TR-health-007 | health-and-damage.md | <0.01 ms per tick with 4 attackers, min spec (AC17) | Core | ADR-0007 | ✅ Covered |
| TR-health-008 | health-and-damage.md | Dev-only warning for damage on safe ground (R9) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |

### Perception (perception) — Core

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-perception-001 | perception.md | `Emit` queued and consumed in the same tick; late emits next tick (R1, R11) | Core | ADR-0005 | ✅ Covered |
| TR-perception-002 | perception.md | Hearing by distance from den anchor through rock; no physics (R2, F1) | Core | ADR-0014 D8 (HeardNoise retired) | ✅ Covered |
| TR-perception-003 | perception.md | Sight: one static-geometry ray via `IWorldQuery` every 3 ticks (R3, R4) | Physics | ADR-0014 D8 HasLineOfSight, ADR-0008 D4 Static mask, ADR-0005 T4 | ✅ Covered |
| TR-perception-004 | perception.md | Per-sleeper alert/seen/stir; `stir_step` replicated (R6, R8) | Networking/Core | ADR-0014 D4 (stir_step continuous) | ✅ Covered |
| TR-perception-005 | perception.md | `CanSee` ray-only, cached per pair (R9) | Physics | ADR-0014 D8, ADR-0008 D4 | ✅ Covered |
| TR-perception-006 | perception.md | Deterministic, host only (R10) | Networking | ADR-0001 | ✅ Covered |
| TR-perception-007 | perception.md | Safe-ground silence (R7) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-perception-008 | perception.md | `Perception.Tick` p95 <0.1 ms, 26 sleepers, IL2CPP, min spec (AC21) | Core | ADR-0007 | ✅ Covered |
| TR-perception-009 | perception.md | Owns `senses` block via listener view (R5) | Core | ADR-0004 | ✅ Covered |

### Oxygen (oxygen) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-oxygen-001 | oxygen.md | Per-player `o` as int64 thousandths of a tick (`o_mt`), host state, run-only, never saved (R1) | Core | ADR-0001 | ✅ Covered |
| TR-oxygen-002 | oxygen.md | Intra-tick order drain → refill → cap → judge on integer `o_mt` (F1) | Core | ADR-0005 | ✅ Covered |
| TR-oxygen-003 | oxygen.md | At o=0 set damage rate; death only via H&D (R4) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-oxygen-004 | oxygen.md | Canister request with refusals; refill over integer ticks (R5) | Core | ADR-0001, ADR-0005 | ✅ Covered |
| TR-oxygen-005 | oxygen.md | Low event every entry; published share and state (R3) | UI | ADR-0014 D4 (continuous oxygen, run events); HUD to ADR-0009 (not written) | ⚠️ Partial |
| TR-oxygen-006 | oxygen.md | No drain/refill while paused or Frozen (AC19) | Core | ADR-0005 | ✅ Covered |
| TR-oxygen-007 | oxygen.md | <0.01 ms per tick; CI pacing checks (F2, F4) | Core | ADR-0004 D5 (CI pacing checks); ADR-0007 (reference-machine rule only; this budget is missing from its table) | ⚠️ Partial |

### Creature AI (creature) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-creature-001 | creature-ai.md | Data-driven creature definitions with load checks (R1) | Core | ADR-0004 | ✅ Covered |
| TR-creature-002 | creature-ai.md | Per-kind state machines; globs independent (States) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-creature-003 | creature-ai.md | Kinematic path stepping inside the tick; no NavMeshAgent movement; repath rules (R8) | Navigation | ADR-0014 D8 TryPath (shape); ADR-0011 (not written) | ⚠️ Partial |
| TR-creature-004 | creature-ai.md | `HasPathTo` with safe ground excluded (R8) | Navigation | ADR-0014 D8 HasPathTo (shape); ADR-0011 (not written) | ⚠️ Partial |
| TR-creature-005 | creature-ai.md | Spitter line of fire via `IWorldQuery` ray (R6, R8) | Physics | ADR-0001 | ✅ Covered |
| TR-creature-006 | creature-ai.md | One RNG stream per den from run seed + den id; id order (R2, R11) | Core | ADR-0005 | ✅ Covered |
| TR-creature-007 | creature-ai.md | Runs after Mining and Perception; acts on same-tick `Woke` (R11) | Core | ADR-0005 | ✅ Covered |
| TR-creature-008 | creature-ai.md | Replicate positions, yaw, state, stir cue (R11) | Networking/Animation | ADR-0014 D4 (continuous creature state) | ✅ Covered |
| TR-creature-009 | creature-ai.md | 26 creatures; logic p95 <0.5 ms per tick on min spec (AC15) | Core/Navigation | ADR-0007 (budget); path-request cadence to ADR-0011 (not written) | ⚠️ Partial |
| TR-creature-010 | creature-ai.md | Calls `Damage`; receives contact time; handles hunter raises | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |

### Mining (mining) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-mining-001 | mining.md | Client prompt ray per frame; host ray per tick from reported eye, +0.5 m grace (R1) | Physics/Networking | ADR-0001 | ✅ Covered |
| TR-mining-002 | mining.md | Target classes; sleeping creature counts as rock (R3.3) | Physics | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-mining-003 | mining.md | Progress `drill_power×tick_dt` with tolerance; one break per tick (F1, R4) | Core | ADR-0005 | ✅ Covered |
| TR-mining-004 | mining.md | Break same tick: pieces−1, `Emit(break)`, `Add` or drop via down-ray (R4, R7) | Core/Physics | ADR-0014 D8 CastDown, ADR-0005 T3 | ✅ Covered |
| TR-mining-005 | mining.md | Seam state host-owned, run-only, replicated (R5) | Networking | ADR-0014 D4 (seams one replicated collection) | ✅ Covered |
| TR-mining-006 | mining.md | Per-tick `Emit(drill)` and contact time to Creature AI (R3) | Core | ADR-0005 | ✅ Covered |
| TR-mining-007 | mining.md | Sends "use ended"; refusal once per press (R3) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-mining-008 | mining.md | One ray per drilling player per tick, <0.02 ms | Physics | ADR-0007 (reference-machine rule only; this budget is missing from its table) | ⚠️ Partial |

### Run Flow (runflow) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-runflow-001 | run-flow.md | Run state machine nested in session states | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-runflow-002 | run-flow.md | `BeginRun` marker + runsStarted in one waited snapshot (R4) | Save | ADR-0002, ADR-0003 | ✅ Covered |
| TR-runflow-003 | run-flow.md | Ordered start step in one Simulation step before first In Run tick (R4) | Core | ADR-0003 D9, ADR-0014 D5, ADR-0005 | ✅ Covered |
| TR-runflow-004 | run-flow.md | `run_seed = hash64(profile_seed, runsStarted−1)`; profileSeed saved (F1) | Core/Save | ADR-0005, ADR-0013 | ✅ Covered |
| TR-runflow-005 | run-flow.md | Run clock in ticks; stops while paused (R5) | Core | ADR-0005 | ✅ Covered |
| TR-runflow-006 | run-flow.md | One outcome per run; first processed wins (R8) | Core | ADR-0005 | ✅ Covered |
| TR-runflow-007 | run-flow.md | Raises run end only; S&A Ending Run order; no result before write (R9) | Save/Core | ADR-0003 | ✅ Covered |
| TR-runflow-008 | run-flow.md | Death screen 3–12 s in ticks; fresh press; quit raises outcome (R7) | UI/Input | ADR-0009 (not written) | ❌ Gap |
| TR-runflow-009 | run-flow.md | Abandoned run resolved at next start (R10) | Save | ADR-0002, ADR-0003 | ✅ Covered |
| TR-runflow-010 | run-flow.md | Recovery refusal: awake creature ≤20 m with `HasPathTo` (R11) | Navigation | ADR-0014 D8 HasPathTo (shape); ADR-0011 (not written) | ⚠️ Partial |

### Hunter Escalation (hunter) — Feature

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-hunter-001 | hunter-escalation.md | Schedule on the run clock: 90 s, then 45 s, retry 6 s (R1) | Core | ADR-0005 T6/T11 | ✅ Covered |
| TR-hunter-002 | hunter-escalation.md | Threat level; speed and bite share the H&D cap function (R2, R6) | Core | ADR-0004 | ✅ Covered |
| TR-hunter-003 | hunter-escalation.md | Seeded rise point; on nav, outside safe ground; ≤14 candidates per tick (R3) | Navigation/Physics | ADR-0014 D8 SampleNav (shape); ADR-0011 (not written) | ⚠️ Partial |
| TR-hunter-004 | hunter-escalation.md | Pool cap 8; no rise while safe or dead (R4) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-hunter-005 | hunter-escalation.md | Raises via Creature AI; receives Gone (R5, R6) | Core | — (rule fully specified by the GDD) | ➖ No ADR needed |
| TR-hunter-006 | hunter-escalation.md | Deterministic for same seed and path (R8) | Core | ADR-0005 D6 hunter stream | ✅ Covered |
| TR-hunter-007 | hunter-escalation.md | Each rise dims the fill light one step; notice event | Rendering/UI | ADR-0012 (not written) | ❌ Gap |

### Run HUD (runhud) — Presentation

| Requirement ID | GDD | Requirement | Domain | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-runhud-001 | run-hud.md | Views only; redraw on change (R10) | UI | ADR-0001, ADR-0009 (not written) | ⚠️ Partial |
| TR-runhud-002 | run-hud.md | Reuses Home HUD components | UI | ADR-0009 (not written) | ❌ Gap |
| TR-runhud-003 | run-hud.md | One ranked notice line; same-tick events keep publish order (R4, F4) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-runhud-004 | run-hud.md | Timers on HUD clock; stop in Menu (R4) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-runhud-005 | run-hud.md | Hit chevron from Damaged direction; low-health post weight; death drain sync (R6, R8, F3) | Rendering/UI | ADR-0012 (not written) | ❌ Gap |
| TR-runhud-006 | run-hud.md | Safe area; UI scale 2.0 at 1280×720; reduce motion (AC12–13) | UI | ADR-0009 (not written) | ❌ Gap |
| TR-runhud-007 | run-hud.md | All run UI ≤0.5 ms/frame on dev PC, Deep, pack open (AC14) | UI | ADR-0007 | ✅ Covered |

## Known Gaps

### Foundation layer
- ⚠️ Partial TR-session-010 (session-and-authority.md): NavMesh path/sample queries; agent never moves; root motion off (R9) — ADR-0014 D8 (nav members, shape only); ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ⚠️ Partial TR-input-002 (input.md): UI actions via UI module only in Panel/Run Pack/Menu; custom UI map (R1, R2, R10) — ADR-0006 D3; UI-module half to ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`

### Core layer
- ⚠️ Partial TR-economy-011 (ore-and-item-economy.md): Zero allocation over 10,000 ops on a 200-slot container; <10 ms advisory (AC34–35) — ADR-0007 (reference-machine rule only; this budget is missing from its table). Suggested: `amend ADR-0007 budget table / ADR-0005 D6 (see report)`
- ⚠️ Partial TR-valley-007 (home-valley.md): Deterministic regrow jitter: FNV-1a + murmur3 fmix32 (F5) — ADR-0005 D6 names FNV-1a 64 and hash64/1 only; GDD F5 32-bit FNV-1a + murmur3 fmix32 not named. Suggested: `amend ADR-0007 budget table / ADR-0005 D6 (see report)`
- ❌ Gap TR-valley-011 (home-valley.md): Live menu view camera at 60° FOV, framing at 16:9 and 4:3 (R9) — ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ❌ Gap TR-valley-013 (home-valley.md): No day/night; storm look on one horizon; terrain vs meshes open (R1, OQ8) — ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ❌ Gap TR-player-011 (player-controller.md): First-person camera, FOV setting, separate hands layer, reduce motion (R11) — ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ❌ Gap TR-pack-008 (pack.md): Glow fraction, presentation only (F3) — ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ❌ Gap TR-pack-010 (pack.md): Pack states and panel modality by session state (R9) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-asteroid-002 (asteroid-world.md): Route graph with baked walk distance to exit (R6, R9) — ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ❌ Gap TR-asteroid-003 (asteroid-world.md): NavMesh baked per creature body; safe ground non-walkable (R2, R9) — ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ❌ Gap TR-asteroid-006 (asteroid-world.md): Recovery-point choice from walk distance and chasing set (R7) — ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ⚠️ Partial TR-asteroid-008 (asteroid-world.md): Deep at 60 fps on dev PC, all creatures awake; rendering ≤4 ms (AC17) — ADR-0007, ADR-0012 (not written). Suggested: `/architecture-decision run-scene-presentation (ADR-0012)`
- ⚠️ Partial TR-health-006 (health-and-damage.md): Published signals and death strings table (R7) — ADR-0014 D4 (Damaged/Died published); death strings and UI to ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`

### Feature layer
- ⚠️ Partial TR-tools-012 (tools-and-gear.md): Zero GC per frame over 10,000 select/cycle ticks; `ProfilerRecorder` unverified (AC40) — ADR-0007 (reference-machine rule only; this budget is missing from its table). Suggested: `amend ADR-0007 budget table / ADR-0005 D6 (see report)`
- ❌ Gap TR-gathering-012 (gathering.md): Whole-line localised templates with plurals (R5) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-building-014 (building.md): Piece appears on accepting tick ≤34 ms; rubble no collider; one ramp collider per flight — ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ❌ Gap TR-building-015 (building.md): `CoveredCells` for interior light/sound volumes (VS tier) — ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ❌ Gap TR-stash-005 (stash.md): Unpacking sequence presentation-only; never skipped (R5, F2) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-stash-006 (stash.md): Contents shown in world on the change tick (R8, AC49) — ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ⚠️ Partial TR-stash-007 (stash.md): Up to 4,800 instanced models at p95 ≤16.6 ms, 1080p, min spec (F3, AC50) — ADR-0007, ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ❌ Gap TR-stash-008 (stash.md): Panel drawn ≤0.15 s after Interact (AC51) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-stash-012 (stash.md): Open panel redraws live; closes if piece removed — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-crafting-008 (crafting.md): Panel stays open, live states, closes on bench fall — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-storms-009 (storms.md): Two preview forms, severity-sorted (R5) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ⚠️ Partial TR-storms-012 (storms.md): 60 s storm show; 1% low ≤16.7 ms incl. reduced weather (R7, AC21, AC24) — ADR-0007, ADR-0010 (not written). Suggested: `/architecture-decision home-rendering-and-urp-feature-set (ADR-0010)`
- ⚠️ Partial TR-oxygen-005 (oxygen.md): Low event every entry; published share and state (R3) — ADR-0014 D4 (continuous oxygen, run events); HUD to ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ⚠️ Partial TR-oxygen-007 (oxygen.md): <0.01 ms per tick; CI pacing checks (F2, F4) — ADR-0004 D5 (CI pacing checks); ADR-0007 (reference-machine rule only; this budget is missing from its table). Suggested: `amend ADR-0007 budget table / ADR-0005 D6 (see report)`
- ⚠️ Partial TR-creature-003 (creature-ai.md): Kinematic path stepping inside the tick; no NavMeshAgent movement; repath rules (R8) — ADR-0014 D8 TryPath (shape); ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ⚠️ Partial TR-creature-004 (creature-ai.md): `HasPathTo` with safe ground excluded (R8) — ADR-0014 D8 HasPathTo (shape); ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ⚠️ Partial TR-creature-009 (creature-ai.md): 26 creatures; logic p95 <0.5 ms per tick on min spec (AC15) — ADR-0007 (budget); path-request cadence to ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ⚠️ Partial TR-mining-008 (mining.md): One ray per drilling player per tick, <0.02 ms — ADR-0007 (reference-machine rule only; this budget is missing from its table). Suggested: `amend ADR-0007 budget table / ADR-0005 D6 (see report)`
- ❌ Gap TR-runflow-008 (run-flow.md): Death screen 3–12 s in ticks; fresh press; quit raises outcome (R7) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ⚠️ Partial TR-runflow-010 (run-flow.md): Recovery refusal: awake creature ≤20 m with `HasPathTo` (R11) — ADR-0014 D8 HasPathTo (shape); ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ⚠️ Partial TR-hunter-003 (hunter-escalation.md): Seeded rise point; on nav, outside safe ground; ≤14 candidates per tick (R3) — ADR-0014 D8 SampleNav (shape); ADR-0011 (not written). Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries (ADR-0011)`
- ❌ Gap TR-hunter-007 (hunter-escalation.md): Each rise dims the fill light one step; notice event — ADR-0012 (not written). Suggested: `/architecture-decision run-scene-presentation (ADR-0012)`

### Presentation layer
- ❌ Gap TR-homehud-001 (home-hud-and-panels.md): All screen UI in UI Toolkit; world dim is one UI element — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ⚠️ Partial TR-homehud-002 (home-hud-and-panels.md): Pure view of published state; resync on revision gap (R2, R15.3) — ADR-0001, ADR-0014 D4 mirror and resync; UI framework ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ⚠️ Partial TR-homehud-003 (home-hud-and-panels.md): Zero per-frame GC from home UI, binding (R15.2, AC28) — ADR-0007 (0 B GC, binding); UI framework ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-homehud-005 (home-hud-and-panels.md): One HUD clock on unscaled real time; countdown on play time (R15.1) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-homehud-006 (home-hud-and-panels.md): Shared panel frame; custom focus graph; one Navigate handler (R10) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-homehud-007 (home-hud-and-panels.md): UI scale via PanelSettings; safe area; 16 px floor (R1, F1) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-homehud-008 (home-hud-and-panels.md): Localisation tables, plurals, +30% room, pseudo-loc CI (AC27, AC29) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ⚠️ Partial TR-homehud-010 (home-hud-and-panels.md): Unpacking overlay records held controls; consumes presses (R11) — ADR-0006 D4 latch; overlay to ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-homehud-011 (home-hud-and-panels.md): Live redraw on storm-resolve change list; close on piece removal (R12) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-homehud-012 (home-hud-and-panels.md): Component set shared with Run HUD and launch prompt — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-homehud-013 (home-hud-and-panels.md): Busy cue and save status from S&A; failed-save dialog in Menu; reduce motion (R13) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ⚠️ Partial TR-runhud-001 (run-hud.md): Views only; redraw on change (R10) — ADR-0001, ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-runhud-002 (run-hud.md): Reuses Home HUD components — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-runhud-003 (run-hud.md): One ranked notice line; same-tick events keep publish order (R4, F4) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-runhud-004 (run-hud.md): Timers on HUD clock; stop in Menu (R4) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`
- ❌ Gap TR-runhud-005 (run-hud.md): Hit chevron from Damaged direction; low-health post weight; death drain sync (R6, R8, F3) — ADR-0012 (not written). Suggested: `/architecture-decision run-scene-presentation (ADR-0012)`
- ❌ Gap TR-runhud-006 (run-hud.md): Safe area; UI scale 2.0 at 1280×720; reduce motion (AC12–13) — ADR-0009 (not written). Suggested: `/architecture-decision ui-toolkit-hud-framework (ADR-0009)`

## Superseded Requirements

None superseded. Requirement text registered at the GDDs' current wording where an ADR sync changed it after the baseline: TR-oxygen-001/002 (integer `o_mt`, ADR-0005 D7), TR-session-008 (T0–T11 / H2–H5), TR-save-015 (archive by one directory move, ADR-0015 D7), TR-health-003 (same-tick bite cause, ADR-0005 D4).

## History

| Date | Covered + No-ADR | Partial | Gaps | Notes |
|---|---|---|---|---|
| 2026-12-01 | 219 (81%) | 21 | 32 | First index; 272 TR-IDs registered |

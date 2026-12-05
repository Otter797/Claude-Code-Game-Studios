# ADR-0007: Reference Machine and Performance Budgets

## Status
Accepted

> **Accepted 2026-11-30 by the designer** (`/architecture-decision accept ADR-0007`), after the technical director's review (APPROVE WITH CHANGES; required changes applied in `d1c4978`). **None of the budgets below has been measured yet;** they are the GDDs' targets, to be measured on this machine by the stories named under Validation Criteria.

> **Amended 2026-12-01 (designer approved, architecture review).** Budgets added from their GDDs (no number changed): TR-economy-011 (Ore & Item Economy AC 34–35), TR-tools-012 (Tools & Gear AC 40), TR-mining-008 (Mining Game Feel) and TR-oxygen-007 (Oxygen Game Feel). The tick heading no longer calls `tick_rate_hz` provisional (ADR-0005 D5 fixed 30 Hz). The storm show 1% low read 16.7 ms against the 16.6 ms frame budget everywhere else; it is aligned to **16.6 ms** here and in Storms AC 24. The ADR stays Accepted.

> **Note 2026-12-01 (technical director's review of ADR-0011).** One row added to the tick table: the Run Flow recovery refusal's **worst tick ≤ 0.35 ms** (ADR-0011 D7 caps it at 4 `HasPathTo` calls per tick, round-robin, reusing Creature AI's fresh paths), beside its p95 < 0.05 ms. ADR-0011 is still Proposed; the row is marked so and its other navigation rows are added when it is accepted. No existing budget changed. The ADR stays Accepted.

> **Note 2026-12-01 (ADR-0009 U3 spike, designer's standing approval).** The UI rows' "0 bytes GC per frame" is reworded to **0 B on any frame where no displayed text changes; a frame that changes text may allocate only through UI Toolkit's text regeneration; number and text updates are throttled to when the displayed value changes** (no per-frame changing labels; timers at their displayed resolution). The spike (`docs/architecture/spikes/2026-12-01-ui-nav-spikes.md`) measured idle and same-string frames at 0 B, a realistic HUD at 0 B in Mono and 384 B on 1 of 299 frames in IL2CPP, and all labels changing every frame up to 21,024 B, inside the engine. Matching wording applied in Home HUD & Panels (R15.2, Game Feel, AC 28) and Run HUD (Game Feel Budget, AC 14). No time budget changed. The ADR stays Accepted.

> **Amended 2026-12-03 (designer approved, architecture review r2).** ADR-0011 is Accepted (2026-12-01), so the navigation rows its Migration Plan promised are added to the tick table, with values from ADR-0011 D4/D6/D7 and the N2 spike's IL2CPP p95s (`docs/architecture/spikes/2026-12-01-ui-nav-spikes.md`) for reference: Creature AI's `TryPath` share, the Hunter rise check, and the recovery choice; the Run Flow refusal row loses its "Proposed" mark (its p95 < 0.05 ms was already in it). The `Nav.*` markers are named under Key Interfaces. No existing budget changed. The ADR stays Accepted.

> **Amended 2026-12-03, designer approved, pre-production gate fix** (gate concern 1, review A3). The Creature AI navigation row's grounding `SampleNav` ceiling is lowered from ≤ 0.01 ms to ≤ 0.005 ms each, matching ADR-0011 D4: 6 × 0.05 + 26 × 0.005 = 0.43 ms now fits inside the 0.5 ms p95 (it summed to 0.56 ms). N2's IL2CPP `SamplePosition` p95 was 0.0005 ms. No other budget changed. The ADR stays Accepted.

> **Note 2026-12-05 (designer approved, control-manifest follow-up).** The Migration Plan names the `project.yaml` keys `target_fps` and `reference_machine`. The project uses `performance.target_framerate: 60` and `performance.frame_budget_ms: 16.6`, and has no `reference_machine` block: this ADR's Reference Machine table is the record (`project.yaml` quotes it in a comment). No budget changed.

## Date
2026-11-30

## Last Verified
2026-11-30

## Decision Makers
Designer (project owner), architecture decision 3 of 2026-11-30; drafted with Claude. Engine-specialist validation (step 5.5) and TD-ADR (step 5.6): **NOT ASSESSED** — not run for this draft; both should run before acceptance. The Layer row was set to Foundation without asking (the architecture layer map has no row for a cross-cutting budget ADR; Required ADRs lists it under "Must have before MVP code starts").

## Summary
Fifteen performance acceptance criteria across fourteen GDDs measure against a machine that is never named, and they disagree on what to call it ("dev PC", "development PC", "target PC", "min-spec", "minimum-spec PC", "reference machine"). This ADR names one reference machine, the designer's PC, makes it the single machine every performance AC is measured on, and collects the frame and tick budgets the GDDs and `architecture.md` already set into one table.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0 |
| **Domain** | Core |
| **Layer** | Foundation |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md) |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`; `.claude/docs/technical-preferences.md` (Target Framerate 60 fps, Frame Budget 16.6 ms); `docs/architecture/architecture.md` (Engine Knowledge Gap Summary, Required ADRs row 7, Appendix A) |
| **Post-Cutoff APIs Used** | None mandated. Measurement uses Profiler markers and `ProfilerRecorder`, which `architecture.md` lists as unverified for 6.3 (HIGH risk, Core / scripting runtime). |
| **Verification Required** | (1) `ProfilerRecorder`, custom `ProfilerMarker`s and `FrameTimingManager` (including GPU frame time on the RTX 5060 Ti with URP 17.3) read correctly in an IL2CPP Windows development player on 6000.3.29f1. (2) A first measurement of every budget below on the reference machine, recorded with the machine's details and drive. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None |
| **Enables** | Every performance AC becoming BLOCKING where its GDD says it is advisory "until a reference machine / minimum spec is named"; ADR-0010 (home rendering) and ADR-0011 (navigation) budgets |
| **Blocks** | The stories that own the ACs listed below (they cannot close a performance AC without a named machine) |
| **Ordering Note** | A lower minimum spec is a later decision (designer, 2026-11-30); when it is made, a new ADR amends this one. |

## Context

### Problem Statement
`architecture.md` (Required ADRs row 7, QQ-02; TD-ARCHITECTURE condition 6) found twelve or more ACs citing an unnamed machine with three different names. Save & Load OQ14 and Home HUD & Panels OQ8 asked for it by name. A performance AC with no machine cannot pass or fail.

### Constraints
- One hobby developer with one PC; no hardware lab.
- Budgets already written into Approved GDDs; this ADR does not change any number.
- Target framerate 60 fps, frame budget 16.6 ms (technical preferences).

### Requirements
- One machine, named exactly, for every performance AC.
- Every GDD performance budget listed once, with its source.

## Decision

### The reference machine
**The designer's PC is the single reference machine:**

| Part | Value |
|---|---|
| CPU | Intel Core i9-10850K (10 cores / 20 threads, 3.6 GHz base) |
| GPU | NVIDIA GeForce RTX 5060 Ti |
| RAM | 64 GB |
| OS | Windows 11 Pro |
| Drive | Not specified by the decision; recorded with each evidence run (Game Data & Tuning AC 33 asks for it) |

Every performance AC is measured on this machine, at 1920×1080 where an AC concerns rendering, in the build type the AC names (Release, IL2CPP development player, and so on). Every frame-time measurement runs with **VSync off and `Application.targetFrameRate` uncapped (-1)**, or frame time locks to the display's 16.6 ms and every frame budget looks met; each evidence record states the VSync and frame-rate settings it ran with. "Dev PC", "development PC", "target PC", "min-spec", "minimum-spec PC/hardware/target/machine" and "reference machine" in the GDDs all mean this machine until a minimum spec is decided. A lower minimum spec is not decided; until it is, no AC is measured on any other machine.

This machine is well above a typical player's PC. Passing a budget here does not prove the game runs at 60 fps on lower hardware; that is the later minimum-spec decision's job.

### Budgets (taken from the GDDs and architecture.md; none measured)

**Frame (60 fps, 16.6 ms per frame; technical preferences):**

| Budget | Source |
|---|---|
| Whole frame p95 ≤ 16.6 ms with up to 4,800 stash display models, 2,000-piece home, 1080p | Stash AC 50 (TR-stash-007) |
| Storm show at home: 1% low frame time ≤ 16.6 ms over 60 s, also with reduced weather (was 16.7 ms; aligned to the 16.6 ms frame budget 2026-12-01) | Storms AC 24 (TR-storms-012) |
| The Deep holds 60 fps with every creature awake; rendering ≤ 4 ms of the frame | Asteroid World AC 17, Performance budget (TR-asteroid-008) |
| Zone and `IsSafe` queries < 0.05 ms per player per frame (maximum) | Asteroid World AC 17 (TR-asteroid-005) |
| Home UI ≤ 0.5 ms per frame with a panel open, ≤ 2 ms on a panel's first frame; 0 bytes GC on any frame where no displayed text changes, a text change allocates only through UI Toolkit's text regeneration, text written only when its displayed value changes (binding; reworded 2026-12-01, see the Status note) | Home HUD & Panels Game Feel, R15.2, AC 28 (TR-homehud-003/004) |
| Run UI ≤ 0.5 ms per frame, Deep, pack panel open; GC rule as the Home UI row | Run HUD AC 14 (TR-runhud-007) |
| Movement maths average < 0.05 ms, worst < 0.2 ms over 600 frames | Player Controller AC 46 (TR-player-013) |
| Gather targeting p95 < 0.05 ms per frame | Gathering AC 21 (TR-gathering-014) |
| Tool select/cycle: 0 bytes GC on every measured frame over 10,000 ticks after 100 warm-up ticks, Development player (`ProfilerRecorder` "GC Allocated In Frame" or the Performance Testing package; API unverified, Verification 1) | Tools & Gear AC 40 (TR-tools-012) |

**Simulation tick (30 Hz, about 33.3 ms per tick; Session & Authority `tick_rate_hz`, fixed by ADR-0005 D5):**

| Budget | Source |
|---|---|
| Creature logic p95 < 0.5 ms per tick, 26 creatures awake | Creature AI AC 15 (TR-creature-009) |
| `Perception.Tick` p95 < 0.1 ms per tick, 26 sleepers, IL2CPP release | Perception AC 21 (TR-perception-008) |
| Health and damage < 0.01 ms every tick (maximum), four attackers | Health & Damage AC 17 (TR-health-007) |
| Mining: one drill ray per drilling player per tick, < 0.02 ms per tick | Mining, Game Feel "Budget" (TR-mining-008) |
| Oxygen < 0.01 ms per tick on the host | Oxygen, Game Feel "Budget" (TR-oxygen-007; its CI pacing checks, F2 and F4, are build checks, not timings) |
| Run Flow recovery refusal, worst tick ≤ 0.35 ms on the host (≤ 4 `HasPathTo` calls, cold cache, 26 candidate creatures, nothing reusable from Creature AI); p95 < 0.05 ms per tick | ADR-0011 D7, Run Flow R11 (TR-runflow-010); N2 worst refusal tick 0.009–0.134 ms |
| Creature AI navigation share, inside its 0.5 ms p95: ≤ `path_requests_per_tick_max` (6) `TryPath` calls per tick ≤ 0.3 ms (≤ 0.05 ms each); ≤ 26 grounding `SampleNav` ≤ 0.13 ms (≤ 0.005 ms each); together ≤ 0.43 ms (added 2026-12-03; grounding ceiling lowered 2026-12-03) | ADR-0011 D4, Creature AI AC 15 (TR-creature-009); N2 IL2CPP p95: `TryPath` 0.0024 ms chase / 0.034 ms longest; 6 per tick 0.016 ms chase, 0.196 ms all-longest; `SamplePosition` 0.0005 ms |
| Hunter rise check: ≤ `rise_tries` (14) `SampleNav` in one due tick < 0.1 ms on the host (added 2026-12-03) | ADR-0011 D4/D8, Hunter Escalation Game Feel (TR-hunter-003); N2: 14 samples 0.0048 ms |
| Recovery choice (`ChooseRecoveryPoint`, F4) < 1 ms per call (rare: stuck placement, Run Flow R11 request) (added 2026-12-03) | ADR-0011 D6, Asteroid World F4 (TR-asteroid-006); measured at the first bake |

**Per action at home:**

| Budget | Source |
|---|---|
| Save snapshot < 1 ms on the main thread at 2,000 pieces | ADR-0003 Decision 10, Verification 1 |
| Place/remove checks p95 < 1 ms; `IsSheltered` sweep p95 < 5 ms; `SimulateStorm(2)` p95 < 10 ms, 2,000 pieces | Building AC 45 (TR-building-008) |
| `Storms.Preview` p95 < 5 ms, `home_2000` | Storms AC 23 (TR-storms-008) |
| `Gathering.Apply` p95 < 0.1 ms | Gathering AC 21 (TR-gathering-014) |
| `RegrowTo` (48 spots) and `CheckFootprint` (8 boxes) median < 0.05 ms | Home Valley, Performance criterion after AC 39 (TR-valley-012) |
| Containers: 10,000 mixed `Add`/`Take`/`Move` on a 200-slot container after 1,000 warm-up calls allocate 0 bytes (EditMode, `Is.Not.AllocatingGCMemory()`, blocking); < 10 ms in total (advisory) | Ore & Item Economy AC 34–35 (TR-economy-011) |

**Loading:**

| Budget | Source |
|---|---|
| Catalog load median ≤ 0.5 s, no start > 1 s, 5 cold starts | Game Data & Tuning AC 33 (TR-data-015) |
| `LoadAndWait` median < 1,000 ms, 2,000-piece save, previous format | Save & Load AC 25 (TR-save-014) |

The rest of the 16.6 ms frame (gameplay views, VFX, audio, physics) is not allocated by any GDD. It is left unallocated here and set by ADR-0010/0012 and the first profiling pass, not guessed.

### ACs whose wording this ADR replaces

When accepted, the machine wording in each of these reads "the reference machine (ADR-0007)". The numbers and build types stay as written.

| GDD | AC / place | Current wording |
|---|---|---|
| building.md | AC 45 | "the project's minimum-spec target"; "the min-spec device named in `project.yaml`" |
| storms.md | AC 23 | "the minimum-spec PC (Technical Preferences)" |
| storms.md | AC 24 | "the target PC" |
| stash.md | AC 50 | "minimum-spec hardware" |
| creature-ai.md | AC 15 | "the minimum-spec PC" |
| perception.md | AC 21 | "the minimum-spec PC" |
| health-and-damage.md | AC 17 | "the minimum-spec PC" |
| gathering.md | AC 21 | "the min-spec machine"; "ADVISORY until the min-spec machine is pinned" |
| home-valley.md | Performance criterion after AC 39 | "on the minimum spec"; "pending until the minimum spec is written down" |
| home-hud-and-panels.md | AC 28; Game Feel, Performance budget; OQ 8 | "advisory until a reference machine is named" |
| run-hud.md | AC 14; Game Feel, Budget | "development PC" |
| asteroid-world.md | AC 17; Performance budget | "the development PC" |
| game-data-and-tuning.md | AC 33 | "the reference machine (the development PC until a performance budget names a minimum spec)"; "advisory until a minimum spec exists" |
| save-and-load.md | AC 25; OQ 14 | "the reference machine (Open Questions 14)" |
| player-controller.md | AC 46; Game Feel | "the target PC" |

Whether each AC that calls itself advisory "until the machine is named" becomes BLOCKING is the owning GDD's call, made when its wording is updated; this ADR only removes the reason it was advisory.

### Key Interfaces
- `project.yaml` gains a `performance` block on acceptance: `reference_machine` (the table above), `target_fps: 60`, `frame_budget_ms: 16.6`. Skills read it through `resolve_config`.
- Every budget above has a named `ProfilerMarker` in the code that owns it (the marker names the GDDs already give, such as `Storms.Preview`, `Gathering.Apply`, `Perception.Tick`). Navigation (ADR-0011 D4, added 2026-12-03): `Nav.TryPath`, `Nav.HasPathTo`, `Nav.SampleNav`, `CreatureAI.Tick`, `RunFlow.RecoveryCheck`, `AsteroidWorld.ChooseRecovery`.

### Implementation Guidelines
- Every performance AC **must** be measured on the reference machine and the evidence **must** record CPU, GPU, RAM, OS, drive, build type and resolution.
- A budget **must never** be judged in the Editor; only in the build type the AC names.
- A budget **must** be measured with the tool that fits it (TD-ADR review, 2026-11-30): a named `ProfilerMarker` for a per-system budget; `FrameTimingManager` or `ProfilerRecorder` for a frame budget (p95, 1% low); `Stopwatch` timestamps inside the player for a load or cold-start budget (Game Data & Tuning AC 33, Save & Load AC 25). Never wall-clock timing around a call from outside the player.
- No story **may** close a performance AC by measuring on another machine.

## Alternatives Considered

### Alternative 1: Name a lower minimum-spec machine now
- **Description**: Pick a typical-player PC and measure there.
- **Pros**: Budgets would speak for players.
- **Cons**: The developer does not own one; ACs could not be run.
- **Rejection Reason**: The designer deferred a minimum spec to a later decision.

### Alternative 2: Keep each GDD's own wording
- **Description**: Leave "dev PC", "target PC", "min-spec" as they are.
- **Pros**: No GDD edits.
- **Cons**: Three names for one undefined machine; ACs cannot pass or fail.
- **Rejection Reason**: The reason this ADR exists (TD-ARCHITECTURE condition 6).

## Consequences

### Positive
- Every performance AC can now be run and pass or fail.
- One table of budgets, each traceable to its GDD.

### Negative
- A high-end reference hides problems on lower hardware until a minimum spec is set.
- Fifteen AC wordings change on acceptance.

## Risks
- **Budgets pass here and fail on players' PCs.** Mitigation: the later minimum-spec decision; until then, treat any budget whose p95 measurement uses over half its value here as a warning.
- **Budgets are unmeasured.** Some may be unreachable (the 2,000-piece / 1 ms snapshot, LP-FEASIBILITY concern 3). Mitigation: the snapshot and tick spikes run before the save format and ADR-0005/0008 are accepted.
- **Profiler APIs on 6.3 are unverified.** Mitigation: Verification 1 before the first performance story.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| save-and-load.md | OQ 14: name the reference machine for AC 25 | Names it |
| home-hud-and-panels.md | OQ 8: 0.5 ms advisory until a reference machine is named | Names it; measurement still pending |
| All fourteen GDDs in the replacement table | Performance ACs on an unnamed machine (TR-building-008, TR-storms-008, TR-stash-007, TR-creature-009, TR-perception-008, TR-health-007, TR-valley-012, TR-gathering-014, TR-homehud-004, TR-runhud-007, TR-data-015, TR-save-014, TR-player-013, TR-asteroid-008) | One machine, one budget table |
| ore-and-item-economy.md, tools-and-gear.md, mining.md, oxygen.md | Budgets missing from the table (TR-economy-011, TR-tools-012, TR-mining-008, TR-oxygen-007; architecture review 2026-12-01) | Added to the budget table by the 2026-12-01 amendment |

GDD sync: checked the 14 GDDs in the table; no interface names are renamed by this ADR. The machine wording is listed above for update on acceptance.

## Performance Implications
- **CPU / Memory / Load Time / Network**: This ADR adds no runtime cost; it fixes where costs are measured.

## Migration Plan
On acceptance: add the `performance` block to `project.yaml` (a config change: asked separately at that time); update the wording in the fifteen places above (each GDD's owner decides whether an advisory AC becomes BLOCKING); close Home HUD & Panels OQ 8 and mark Save & Load OQ 14 measured at the first save story; add the budgets to `docs/registry/architecture.yaml` with the user's approval.

## Validation Criteria
- First measurement of every budget above on the reference machine, retained as evidence with the machine's details (first story that owns each AC).
- The 2,000-piece / 1 ms snapshot spike and the tick/physics spike are run as stories before format 1 freezes (ADR-0013) and before ADR-0005/0008 are accepted (`architecture.md`, LP-FEASIBILITY 2 and 3).

## Related
- ADR-0003 (Accepted) — snapshot budget (Decision 10)
- ADR-0013 (Accepted) — save format; its freeze waits on the snapshot spike measured here
- `docs/architecture/architecture.md` — Required ADRs row 7, QQ-02, Architecture Principle 6
- `.claude/docs/technical-preferences.md` — 60 fps, 16.6 ms

# Cross-GDD Review Report — Star Haul (third run, 2026-11-30)

## Cross-GDD Review Report
Date: 2026-11-30 (third run on this date; earlier runs are `gdd-cross-review-2026-11-30.md` and `gdd-cross-review-2026-11-30-r2.md`)
Skill: `/review-all-gdds since-last-review`, run in autonomous mode at the caller's instruction (the designer's standing approval). Findings only: no GDD, the systems index or the registry was edited. Decisions are logged in `production/session-logs/decision-log.md`.
Baseline: `gdd-cross-review-2026-11-30-r2.md` (verdict CONCERNS, 17 warnings, no blockers). The fixes landed in commits `e865321` (N1), `cd1c5d4` (gate concerns: dependencies both ways, index, the other r2 warnings) and `515dfe4` (index marked Approved for MVP). Diff reviewed: `2ff6322..515dfe4`, 33 GDDs and the systems index, +426/−305 lines outside the r2 report.
Scope note: `review-scope.sh` picks the first report as `PRIOR_REVIEW` (`-` sorts before `.`, so the `-r2` report ranks below the plain one), so its CHANGED list (33 GDDs) and DEPS lines were used as an upper bound; the diff above is the actual change set.
GDDs Reviewed: 24 of 24 MVP GDDs present (systems-index rows 1–24). 34 system GDDs are present in all; the 10 later-tier docs were read only where the diff touched them (report-only keys, N2 reasons, the death-screen note).
Not read: none. All were readable and none is empty. Reading was by section and targeted grep, plus a parser over every MVP Dependencies table (see Coverage and Limits).
Focus: since-last-review. The consistency pass, a design-theory pass over the changed rules and decisions, and the scenario walkthrough all ran on the changed set.
Systems Covered: Game Data & Tuning, Session & Authority, Input, Ore & Item Economy, Home Valley, Player Controller, Save & Load, Pack, Tools & Gear, Gathering, Building, Stash, Crafting, Storms, Home HUD & Panels, Asteroid World, Health & Damage, Perception, Oxygen, Creature AI, Mining, Run Flow, Hunter Escalation, Run HUD.

Pillars and anti-pillars are unchanged (from `game-concept.md`; there is no `game-pillars.md`).
Entity registry: `design/registry/entities.yaml`. The values the diff touches agree with it: `interval_max_s` 4,200 (only its minimum changed, from a key name to 600), the stash's 4 rock and 8 stick (registry F6 note), `max_health` 100. No registry value is stale.

---

### Status of r2's 17 warnings

| # | Warning | Status | Evidence |
|---|---|---|---|
| N1 | Death-screen quit: Run Flow R7 vs R10 and S&A R13 | **Resolved** | `run-flow.md` R10 (L253–254) exempts the death screen; S&A R13's In Run row (L597) says Run Flow raises died first and the quit is handled as Ending Run after a death; `menus-and-settings.md` R2 (L136–140) names the exception; Run Flow AC 22 (L680–683) holds "once the run-end write lands" and Edge Cases (L451–454) accept the abandoned-run fallback (the r2 designer question, answered). |
| N2 | `restart` with no reason on keys the game reads | **Resolved** | Reasons added: `max_health` (`health-and-damage.md` L442), `safe_radius` (`run-flow.md` L520; Asteroid World R5's `safe_radius` + `den_clear_m` check exists at its L210), `scale_cap_level` (`hunter-escalation.md` L352), `dim_cap_level` (`visual-feedback-and-lighting.md` L402), `drone_cap_level` (`audio.md` L397), `fov_min_deg`/`fov_max_deg` (`menus-and-settings.md` L391). See Info for the cap-level equality. |
| C4 | Input's Discard leaves out surplus canisters | **Resolved** | `input.md` L124 names surplus canisters (Pack R5a, L175); Economy decision 49 marked superseded in part. |
| C5 | Pack reports two contract gaps already closed | **Resolved** | `pack.md` L812–815 records both as reconciled; S&A L278 lists "discard" among home actions; Input L124 uses the cheapest-slot drop. |
| C6 | S&A `tick_rate_hz` rationale cites retired timings | **Resolved** | S&A L1183 cites `windup_s` 0.8, `stun_drill_s` 0.4 and `equip_time_s` 0.3 (all current: Creature AI L111/L121, Tools & Gear L956) and their tick counts at 30 and 20 Hz. |
| C7 | Building R12 allows several storms per run or load | **Resolved** | `building.md` L627–634: at most one storm per run or load, citing Storms R6/R9/F1; matches Storms L276, L304–306, L474. `save-and-load.md` OQ 15 (L1214) corrected the same way. |
| C8 | Gathering F2 worst case on stale inputs | **Resolved** | `gathering.md` L480–486: 21 × (3.5 + 3.95) + 39.5 ≈ 196 s, matching Home Valley F4's example (L692–697: 21 pickups, `d_home` 75, 39.47 s). Recomputed here: 195.9 s; the slow-layout figure 463.5 s ≈ 464 s also checks. |
| C9 | A sleeping burrower can be drilled | **Resolved (option a)**, one gap left | Creature AI R7 (L210–216), its Asleep state (L296) and decision 16; Mining R3.2/R3.3 (L152–160) and decision 16: a sleeping creature is drilled like rock (no contact, no stun, no noise). Perception's hearing and aggro stay on the den anchor (its R2, R4, L129–162) and its edge case (L494–498) already accepts a player behind a sleeping roamer, so the rule closes the case with no contradiction in Perception. Mining's own Edge Cases and Visual/Audio rows were not updated: see **R3-W1**. |
| C10 | Save & Load and Storms disagree with the index | **Resolved** | Save & Load upstream adds Economy and Home Valley (L739–740), its Home Valley downstream row removed; Storms upstream adds Run Flow and Economy as Soft (L628–629); the index row 14 lists only Storms' Hard rows. Parser check below. |
| C11 | Index Depends On has a Perception–Creature AI–Mining cycle | **Resolved** | "A call is not a dependency" (index L64–69, L405–411; Mining L407–410; Perception L759–765; Hunter Escalation L338–341). Parser cycle check on rows 1–24: no cycle. |
| C12 | Crafting and Home Valley each list the other downstream | **Resolved** | Home Valley lists Crafting upstream (Soft, L948); Crafting lists Home Valley downstream (Soft, L553). |
| C13 | Pack and Run Flow omit Game Data & Tuning upstream | **Resolved** | `pack.md` L789, `run-flow.md` L492, both Hard; index rows 8 and 22 list it. |
| D2 | Oxygen F4's margin and a hunter chase | **Resolved (decided)** | `oxygen.md` F4 (L341–348) states the margin covers terrain, not hunters; decision 4 (L658–663) makes the full-pack, level-3-hunter walk home a first Milestone B playtest criterion. The 15 s it cites matches Hunter Escalation F3 (L281). Remaining work is the playtest itself. |
| D4 | Storms Player Fantasy 2 sells the storm as a reason to leave | **Resolved** | `storms.md` L66–76 and decision 13 match the concept anti-pillar ("a deadline for preparing the home, not for leaving it", `game-concept.md` L248). |
| D6 | Seven systems active at "one more seam" | **Open (carried, out of scope by the fix brief)** | Unchanged; mitigated by the four-element Run HUD. |
| S5 | Play-time note can lag "Storm hit home" after a crash | **Open (carried, out of scope)** | Unchanged. |
| S2-ADR | Cause of death when a bite and a suffocation step share a tick | **Open (carried, out of scope)** | Waits on the tick-order ADR; `docs/architecture/` still holds only ADR-0001 to ADR-0003. |

14 of 17 resolved; 3 carried on purpose. The first run's Info item on the two stash-radius knobs (`cost_stash_range_m` from the player, `craft_stash_range_m` from the bench) is also carried out of scope.

---

### Dependency tables against the index

A parser read the Upstream and Downstream tables of all 24 MVP GDDs and compared them with the index's Depends On column (rows 1–24), using the index's own rule (index L64–69: Depends On = the MVP systems in the doc's Hard upstream rows; each one lists the system back in its Downstream table).

- **Index = Hard upstream rows:** exact match for all 24 rows. No extra and no missing name.
- **Every index edge listed back downstream:** yes, all edges are present in the provider's Downstream table. In 9 edges the provider calls the link Soft while the dependent calls it Hard: see **R3-W2**.
- **No downstream Hard row is missing from the index.**
- **No doc lists the same system Hard both upstream and downstream.**
- **Cycles:** none among Hard links in rows 1–24. The index's "None among Hard dependencies" (L391) is true.
- **Layer order:** one backward edge in the Dependency Map: see **R3-W3**.
- **Soft one-way links:** 15, allowed by the index rule (Soft links are kept in the docs only). Listed under Info.

---

### Consistency Issues

#### Blocking (must resolve before architecture begins)
None.

#### Warnings (should resolve, but won't block)

⚠️ **R3-W1. C9 is not carried through Mining's Edge Cases, Visual/Audio table or any acceptance criterion**
- **The rule:** Mining R3.2 (L152) applies contact time only to an **awake** creature; R3.3 (L158–160) treats a sleeping creature like rock: no contact, no noise, a short scrape. Creature AI R7 (L210–216) and its Asleep state (L296) agree.
- **What still disagrees:**
  - `mining.md` Edge Cases L352–353: "If a burrower walks between the player and the seam: the ray hits the creature: contact time starts (stun at 0.4 s); seam progress pauses." A sleeping roamer can do exactly this (Perception L494–498 describes a roaming burrower walking close to a drilling player), and under R3.3 no contact starts and the drill falls silent.
  - `mining.md` Visual/Audio L450, "Drilling a creature: sparks on its hide; it flinches … grind with a pained sound", has no sleeping case, while R3.3 says the drill gives rock's scrape. Two different presentations for the same press.
  - No acceptance criterion in Mining (AC 9 is the stun) or Creature AI tests that a sleeping creature gives no contact, no stun and no noise.
- **Why a warning:** the owning rules agree; the edge case and presentation row are stale text an implementer would read.
- **Fix:** Mining L352 reads "an awake burrower"; add "a sleeping roamer is rock (R3.3): seam progress pauses, no contact, no noise until it wakes". Add a sleeping row to the Visual/Audio table (rock scrape on its hide, no flinch). Add one Logic AC: GIVEN a sleeping burrower away from its den in the drill ray for 1 s, THEN no contact time, no stun and no `Emit`.

⚠️ **R3-W2. Nine index edges are Hard on the dependent's side and Soft on the provider's**
- **The rule:** the index (L64–69) takes Depends On from Hard upstream rows and says each provider lists the dependent back. Presence holds; strength does not in these 9 edges (dependent upstream Hard → provider downstream Soft):
  - Crafting → Pack (`pack.md` L806) and Crafting → Stash (`stash.md` L619);
  - Home HUD & Panels → Game Data & Tuning (`game-data-and-tuning.md` L1493), → Input (`input.md` L805), → Ore & Item Economy (`ore-and-item-economy.md` L1298);
  - Run HUD → Input (`input.md` L805), → Player Controller (`player-controller.md` L1171);
  - Asteroid World → Ore & Item Economy (`ore-and-item-economy.md` L1293, "Soft (report only)", while Asteroid World L652 needs ore ids, worth, tier and family);
  - Perception → Player Controller (`player-controller.md` L1168, which itself says "Its index row lists Player Controller (Hard), matching").
- **Why it matters:** the commit message and the index both say the tables agree both ways. A programmer reading the provider's doc sees a Soft link and may stub what the dependent cannot run without. Build order is unaffected, since the index is derived from the upstream side.
- **Fix:** set each provider's downstream row to Hard (or the dependent's upstream row to Soft where the read really is check-only). Nine one-word edits in five docs.

⚠️ **R3-W3. The index's Dependency Map puts Player Controller in the Core layer, but it Hard-depends on Pack, a Feature-layer system**
- **Where:** `systems-index.md` Core Layer item 4 ("Player Controller — depends on: … Pack, Asteroid World") against Feature Layer item 1 (Pack). It is the only backward edge in the map. It predates this commit, but the index now states that Hard dependencies order the design and the build (L391–395).
- **Mitigation already written:** Player Controller's Pack row (L1152) says a stub supplies fill 0 and both slows until Pack is built. The same cell still says Pack is "Not in this row's Depends On in the systems index (Open Questions, 3)", which is stale: index row 6 lists Pack.
- **Fix:** either move Pack into the Core layer (its own dependencies, Game Data & Tuning, Session & Authority, Input, Economy and Save & Load, are all Foundation or Core), or make Player Controller's Pack row Soft (an interface with a stub) and drop Pack from index row 6.

#### Carried (out of scope by the fix brief)
- ⚠️ **S5**, ⚠️ **S2-ADR**: see the status table and the Cross-System section.

---

### Game Design Issues

#### Blocking
None. The decisions in the diff add no mechanic and contradict no anti-pillar:
- C9 option a (a sleeping creature is rock) keeps the den rules learnable (Pillar 2): waking still comes only from noise, sight and the den's aggro circle, and drilling a sleeper gives no benefit, so it opens no exploit.
- D4's reword now matches the anti-pillar "NOT timers that force a run" (`game-concept.md` L248).
- D2's playtest criterion and the "terrain, not hunters" statement change no value.

#### Warnings
- ⚠️ **D6 (carried, out of scope).** Unchanged.

No new design-theory warning. The holistic checks 3a–3g were run only over the changed rules (as in r2).

---

### Cross-System Scenario Issues

Scenarios walked: 3, chosen from the rules this diff changed.
- **S8 (new): a sleeping roamer walks into a drilling player's ray.**
- **S2 (re-walked): death on the asteroid, then Pause and Quit from the death screen.**
- **S9 (new): load after a corrupt or long clock gap** (Save & Load OQ 15 corrected; Building R12 and Storms R6 now say one storm per `AdvanceTo`).

**S8 walkthrough.**
1. The player holds the drill on a seam; Mining R3.1 emits drill noise each tick; Perception R2 adds it to the den anchor's alert.
2. A sleeping burrower, roaming up to `roam_m` 9 m from its den (Creature AI R2, L134), crosses the ray. Mining R3.3: it is rock. Seam progress pauses (progress is kept, R5) and no `Emit` is raised, so the den's alert decays (Perception F2).
3. The burrower's own sight moves with it (Perception R3); if it sees the player it wakes (Noticing). From the next tick it is an awake creature in the ray: R3.2 builds contact from 0 and the stun lands 0.4 s later.
4. The player sees rock feedback on a creature's hide in step 2, while Mining L450 describes sparks and a flinch: this is R3-W1.
No race or broken state. The one gap is the stale edge case and presentation row (R3-W1).

**S2 walkthrough.** Quit on the death screen → Run Flow R7 raises the end as died → S&A R13 handles it as Ending Run after a death (no confirmation, waits up to `waited_write_timeout_s`) → write lands: `deaths` + 1, no abandoned-run notice (AC 22) → write fails: the marker resolves as an abandoned run (Run Flow Edge Cases, accepted). Menus & Settings R2 agrees. N1 is closed; no new failure mode.

**S9 walkthrough.** A note with a huge clock loads → one `AdvanceTo` resolves at most one storm (Storms L276) → the next storm counts from when the last was due, with at least `warning_lead_s` of warning (registry, Storms F1 note) → Building R12, Storms R9 and Save & Load OQ 15 now give the same answer (a clock jump, not a chain of storms). Consistent.

#### Blockers
None.

#### Warnings
⚠️ **S8 — Mining, Creature AI, Perception.** R3-W1 above.

⚠️ **S5 — Storms, Save & Load, Session & Authority, Run HUD (carried, out of scope).** Unchanged.

⚠️ **S2-ADR — Health & Damage, Oxygen, Session & Authority (carried, out of scope).** The cause of death when a bite and a suffocation step land on the same tick waits on the tick-order ADR.

#### Info
ℹ️ **S8, the wake tick.** Mining says contact resets when "the target changes"; whether a creature that wakes in the ray counts as a new target is not said. With contact at 0 while asleep, both readings give the same result, so no rule is needed.

---

### Other Info-level findings (documentation hygiene; no rule changes)
- **r2 Info items closed:** Home HUD R8 words a cleared rack (L248–250, decision 9); Building's stale Economy status and the "ready" line (L627–630, L1102–1117); report-only keys now `restart (report only)` in Farming, Market & Trading, Melee Combat & Bosses and Ship & Destination Map; every tuning column is headed Apply (no "Reload" header and no `live (report` cell remains in any GDD); Run HUD F1 notes the 0.8 s canister drain (≈ 0.002 of a tank, which checks against `canister_use_s` 0.8 and a seven-minute tank).
- **Cap levels:** `dim_cap_level` and `drone_cap_level` now say they "must equal `scale_cap_level`" (N2 reasons), but no load check enforces it and Audio's edge case (L350) says "should". Either add a set constraint in Game Data & Tuning or say "should match".
- **Asteroid World F1 (L444–445)** still says the low warning means "turn back now and you will make it". Oxygen F4 now says that can fail with a level-3 hunter chasing. A pointer from Asteroid World F1 to Oxygen F4's caveat would keep the two docs saying the same thing.
- **Perception R1's noise table (L114)** says drilling "a seam or a creature (stun contact, Mining R3.2)". Correct by reference, since R3.2 is awake-only; "an awake creature" would make it explicit.
- **Soft one-way links (allowed by the index rule):** Player Controller→Run Flow, Pack→Player Controller, Pack→Creature AI, Tools & Gear→Player Controller/Building/Storms, Gathering→Home HUD & Panels/Tools & Gear, Stash→Asteroid World/Home HUD & Panels, Home HUD & Panels→Save & Load, Asteroid World→Player Controller/Mining/Creature AI, Oxygen→Asteroid World (each upstream Soft row has no matching downstream row), and Mining's downstream Hunter Escalation row (Soft, "if it reads drilling") with no upstream row in Hunter Escalation. No action needed unless `/consistency-check` is asked to enforce Soft reciprocity.
- **`review-scope.sh` baseline:** it chose `gdd-cross-review-2026-11-30.md` over `-r2` as the prior review (`-` sorts before `.`, so `sort | tail -1` ranks `...-30-r2.md` below `...-30.md`). Same-day reruns get the wrong baseline. Tooling, not design: reported for whoever maintains the script.
- **Carried from the first run:** the stash-radius knobs Info item (out of scope by the fix brief).

---

### GDDs Flagged for Revision

| GDD | Reason | Type | Priority |
|-----|--------|------|----------|
| mining.md | Edge Case L352–353 and Visual/Audio L450 not updated for a sleeping creature; no AC for R3.3 (R3-W1) | Consistency | Warning |
| creature-ai.md | No AC for "cannot be drilled asleep" (R3-W1; one AC in either doc is enough) | Consistency | Warning |
| pack.md, stash.md, game-data-and-tuning.md, input.md, ore-and-item-economy.md, player-controller.md | Downstream rows Soft where the dependent's upstream row is Hard (R3-W2) | Consistency | Warning |
| systems-index.md | Player Controller (Core) depends on Pack (Feature) in the Dependency Map (R3-W3) | Consistency | Warning |

No GDD is flagged Blocking. S5, S2-ADR and D6 remain with Technical Setup (tick-order ADR) as the fix brief decided.

---

### Verdict: CONCERNS

No blocking issue. Of r2's 17 warnings, 14 are resolved by `e865321`, `cd1c5d4` and `515dfe4`, and 3 (D6, S5, S2-ADR) are carried on purpose. The dependency tables match the index exactly on the upstream side, every edge is listed back, and the Hard graph has no cycle. Three new warnings, all short edits:
- R3-W1: C9's rule is not carried into Mining's Edge Cases, Visual/Audio row or any acceptance criterion;
- R3-W2: nine index edges are Soft on the provider's side;
- R3-W3: one backward layer edge in the index's Dependency Map (Player Controller on Pack).

Every phase ran on the changed set.

### Designer questions
None blocking. For R3-W3, the recommended default is to move Pack into the Core layer of the Dependency Map (no doc changes needed); the alternative is to make Player Controller's Pack link Soft, since a stub already covers it.

### Coverage and Limits
- **Read in full:** the diff `2ff6322..515dfe4` for all 33 changed GDDs and the systems index, and the fix brief.
- **Dependencies:** a parser read the Upstream and Downstream tables of all 24 MVP GDDs and compared them with index rows 1–24 (Hard set, back-listing, strength, cycles, layer order).
- **C9:** traced through Mining (R1–R3, Edge Cases, Interactions, Visual/Audio, ACs, decisions), Creature AI (R2, R7, States, F3, Dependencies, decisions) and Perception (R1–R4, Edge Cases, Interactions); grep over every GDD for the drill-asleep rule.
- **Fix claims spot-checked against their sources:** Asteroid World's den check, Pack R5a, S&A's home-action row, current wind-up, stun and equip timings, Storms' one-storm rule, Home Valley F4's inputs, Building F5's −0.15/+0.20 m band and stash cost, Oxygen's `canister_use_s`, Hunter Escalation F3's 15 s, the concept anti-pillar, the registry values.
- **Not re-run:** whole-corpus design theory (3a–3g) and 2f were run only over the changed rules. Later-tier docs (rows 25–35) were checked only where the diff touched them.
- **Systems index:** per the caller's findings-only instruction, the Phase 6 option to mark flagged GDDs "Needs Revision" was not applied (logged).
- **Next step:** apply R3-W1 to R3-W3 (short edits in Mining, five providers' downstream rows and the index's layer list), then `/create-architecture`. The verdict is CONCERNS on a review whose phases all ran, so architecture can begin now if the designer prefers to fold these edits into it.

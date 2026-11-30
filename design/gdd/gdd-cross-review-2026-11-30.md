# Cross-GDD Review Report — Star Haul

Date: 2026-11-30
Skill: `/review-all-gdds` (focus: full), run in autonomous mode at the caller's instruction (the designer's standing approval). Decisions are logged in `production/session-logs/decision-log.md`.
GDDs Reviewed: 24 of 24 MVP GDDs in scope (systems-index rows 1–24, all Approved). The ten later-tier GDDs present (rows 25+) were not reviewed; they were used for context only.
Not read: none. All 24 were readable and none is empty. Coverage was by section, not whole documents (see Coverage and Limits).
Focus: full. Both the consistency pass and the design-theory pass ran, and the scenario walkthrough ran.
Systems Covered: Game Data & Tuning, Session & Authority, Input, Ore & Item Economy, Home Valley, Player Controller, Save & Load, Pack, Tools & Gear, Gathering, Building, Stash, Crafting, Storms, Home HUD & Panels, Asteroid World, Health & Damage, Perception, Oxygen, Creature AI, Mining, Run Flow, Hunter Escalation, Run HUD.

Pillars: the haul is the heartbeat; risk is a choice; bright world, real stakes; three trades, one fortune; home is the scoreboard. They are taken from `game-concept.md`, because there is no `game-pillars.md`.
Anti-pillars: no PvP; no busywork upkeep; no story campaign; no gear granted outside play; no timers that force a run.
Entity registry: present (`design/registry/entities.yaml`, 2026-11-29) and used as the value baseline. Every registry value the reviewers checked matched its owning GDD.

Method: the corpus is about 2.4 MB, so it was split across six parallel sub-agents, which read by section:
- consistency × 3 (foundation/economy, valley home, asteroid run);
- dependency and cross-reference tables;
- design theory;
- scenarios.

The three blocking findings were re-verified by direct reads before this report was written.

---

### Consistency Issues

#### Blocking (must resolve before architecture begins)

🔴 **C1. `apply` values that Game Data & Tuning's catalog check rejects**
- **The rule:** `game-data-and-tuning.md` R1 L133–134 requires "a **required `apply`** (`live`, `next_run` or `restart`, as R3)". Check L465–467 requires "an `apply` that is one of the three (no default)".
- **Keys that break it:**
  - `health-and-damage.md` Tuning Knobs L442–445 (`max_health`, `one_hit_max_share`, `suffocate_grace_min_s`) say "build", and the column is headed "Reload".
  - `run-flow.md` L502–503 (`safe_radius`, `max_run_s`): "build".
  - `asteroid-world.md` L689–700: 11 keys, "build".
  - `creature-ai.md` L564–572: "build".
  - `hunter-escalation.md` L348 and L351: "build".
  - `oxygen.md` L429 (`low_margin_s`): "build".
  - `perception.md` L587: "build".
  - `home-hud-and-panels.md` L832: "build".
  - `storms.md` L649–650 (`interval_min_s`/`interval_max_s`): "next storm"; L654: "live (report only)".
- **The contradiction:** `ore-and-item-economy.md` Tuning Knobs L1318–1320 handles the same case (keys that only CI checks) with `restart`. As written, every key listed above fails the load check once data exists.
- **Fix needed:** Game Data & Tuning decides one of:
  - (a) CI-threshold keys are tuning with `restart`, as Economy does;
  - (b) they are test constants outside the catalog, under R1 L109–112;
  - (c) a fourth `apply` value is added to R3 and check 4.

  Each owner then restates its column. Storms should use `live` or `next_run`, noting that the scheduled storm keeps its values. Health & Damage renames its "Reload" column to "Apply".

🔴 **C2. Building depends on Stash directly, which makes a cycle the systems index forbids**
- `building.md` Dependencies L1108: "| Stash (12) | Hard | Stashes within `cost_stash_range_m` as cost sources and refund targets (R4, R6); "N from stash" |".
- `stash.md` Dependencies L594 lists Building as a hard upstream.
- `systems-index.md` L385–388: "Building takes materials from containers through that contract and never refers to Stash."
- **Fix needed:** replace the L1108 row with Ore & Item Economy's item-container contract ("any container in range"). Move the "N from stash" wording into Ore & Item Economy's container terms or Home HUD's display. Keep Stash only in Building's downstream table (L1117).

🔴 **C3. The storm preview and warnings leave out the hammer rack, which the storm empties**
This was also found as a scenario blocker in S1/S3 below.
- **The rack is cleared:**
  - `storms.md` R6 L247–249: "For each standing container piece (stashes and the hammer rack, Tools & Gear R13) whose `shelteredAtStart` is false: `ClearStash(pieceId, remove: false)`".
  - `tools-and-gear.md` R13 L465–467: "a rack on open ground loses its hammer every storm".
- **The player is never told:**
  - `storms.md` R5 L202–204 and L209–216: the preview names only "stashes that would be emptied (with their worth) or lost" and can read **"Nothing will be lost"**.
  - `storms.md` L226–228 promises that "the storm does exactly what the last preview said".
  - `stash.md` R12 L317–319: `ExposedStashes` counts only "stash pieces that hold anything".
  - `home-hud-and-panels.md` R11 L376–377: "which stashes would be emptied".
- **Docs disagree on readiness:** Storms R9 L295 counts the rack as part of a prepared home.
- **The effect:** a player who sees "Nothing will be lost" and "Home ready" can lose the hammer. That breaks Pillar 2 and the creative director's rule that the preview equals the result.
- **Fix needed (designer picks one):**
  - (a) The preview, the Home HUD detail and `ExposedStashes` count every container piece, with rack wording added (e.g. "the hammer will be lost").
  - (b) Storms do not clear the rack. Change Tools & Gear R13, Storms R6 step 3 and R9, and Economy's rack row (L317).
  - (c) The rack becomes an explicit exception shown on the launch prompt.

#### Warnings (should resolve, but won't block)

⚠️ **C4. Input's action table has an older Discard rule**
- `input.md` L124: "Pack's home **Discard** (rock and sticks only, Pack R5a…)".
- The other docs allow surplus canisters too:
  - `pack.md` R5a L254: "Discarded at home (rock, stick and surplus canisters)".
  - `home-hud-and-panels.md` L374–375.
  - `ore-and-item-economy.md` R10 L535.
- **Fix:** update Input L124. Optionally mark Economy's decision log at L1983/L2134 as superseded by L2180.

⚠️ **C5. Pack reports two contract gaps that are already closed**
- `pack.md` Dependencies L810 says Session & Authority's home-action row lacks Discard, and that Input still drops the last slot.
- In fact `session-and-authority.md` L278 lists "discard", and `input.md` L124 uses the cheapest-slot drop target.
- **Fix:** mark the note reconciled.

⚠️ **C6. Session & Authority's `tick_rate_hz` rationale uses retired timings**
- `session-and-authority.md` L1184 cites "a 0.55 s creature wind-up … (0.45 s stun drill)".
- `creature-ai.md` L111 now has `windup_s` 0.8 and `stun_drill_s` 0.4. Other short timings exist too: Tools & Gear `equip_time_s` 0.3, Input `hold_release_grace_s` 0.1.
- **Fix:** restate the rationale against the current shortest tick-counted timing, and confirm the 20 Hz minimum still resolves it.

⚠️ **C7. Building R12 still allows several storms per run or load**
- `building.md` R12 L628–633: "A run longer than the minimum interval, or a load after an abandoned run that resolves several storms (Storms, R6), can meet more than one".
- Storms now says otherwise:
  - `storms.md` R6 L260–262: "one call resolves at most one storm".
  - `storms.md` R9 L289–292 and F1 L416–419: "a run of any length meets at most one storm".
- **Fix:** align Building R12 with Storms F1/R9, or reopen Storms F1.

⚠️ **C8. Gathering F2's worst case uses stale rebuild inputs**
- `gathering.md` F2 L481–483 uses "18 pickups, `d_hop` 15, `d_home` 50 … ≈ 160 s".
- `home-valley.md` F4 L693–697 now uses 21 pickups and `d_home` 75 m, and `gathering.md` itself says 21 at L93.
- Recomputed: ≈ 196 s. That is still under 300 s, so the conclusion holds.
- **Fix:** recompute, or point to Home Valley F4.

⚠️ **C9. A sleeping burrower can be drilled, though Creature AI says it cannot**
- `creature-ai.md` R7 L210–213: "It cannot be drilled asleep: every creature's `aggro_m` exceeds the drill's horizontal reach".
- But `perception.md` R4 L155–161 centres aggro on the den anchor, and Edge Cases L494–498 accept that a player behind a roaming burrower does not wake it. `creature-ai.md` L118 has `roam_m` 9.
- So a player can be inside the drill's 4.03 m reach of a sleeping burrower while outside the 6 m den aggro.
- `mining.md` R3.2 L152–157 and L351–352 then applies contact time and drill noise, and no doc says what a sleeping creature does with them.
- **Fix (pick one):**
  - (a) Mining treats a sleeping creature like rock.
  - (b) Contact wakes it, defined in Perception and Creature AI.
  - (c) Change the load check to `aggro_m > drill_reach_m + roam_m`. This fails at current values (6 < 13.03), so it also needs a tuning change.

⚠️ **C10. Save & Load and Storms disagree with the index on dependency direction**
- **Save & Load:**
  - `save-and-load.md` L734–738 has no upstream row for Ore & Item Economy or Home Valley, and L748 lists Home Valley as *downstream*.
  - Index row 7 (L72) says Save & Load depends on both, and `home-valley.md` L952 agrees with the index.
- **Storms:** `storms.md` L620 and L627 list Run Flow and Ore & Item Economy as downstream only, though Storms reads `max_run_s` (L674). Index row 14 and `run-flow.md` L489 have it the other way.
- **Fix:** add the missing upstream rows and remove the inverted downstream row.

⚠️ **C11. The index's Depends On table has cycles that its Dependency Map does not show**
- Index rows 18, 20 and 21 (L83–86) make Perception↔Mining, Perception↔Creature AI and Creature AI↔Mining two-way.
- The Map at L233 lists Perception depending only on Game Data & Tuning, Asteroid World and Player Controller.
- `perception.md` L548–549/L559–560 and `creature-ai.md` L543/L553 list each other both ways.
- **Fix:** choose one direction per link ("a call is not a dependency": Mining calls `Emit`, so Mining depends on Perception) and apply it in the index table, the Map and all three docs.

⚠️ **C12. Crafting and Home Valley each list the other as downstream**
- `crafting.md` L549 and `home-valley.md` L955 each name the other as downstream, so neither has the other upstream.
- **Fix:** Home Valley F3 reads recipe costs, so Home Valley should list Crafting (soft) upstream.

⚠️ **C13. Pack and Run Flow do not list Game Data & Tuning upstream, though both own a tuning set**
- `game-data-and-tuning.md` L1479, L1485 and L1499–1503 require every Simulation doc to list it upstream.
- `pack.md` L782–788 and `run-flow.md` L465–479 have no such row.
- **Fix:** add a hard upstream row to each.

---

### Game Design Issues

#### Blocking
None. No anti-pillar violation, and no contradiction of a recorded creative-director decision, was found.

#### Warnings

⚠️ **D1. (3d) The haul stops paying into anything after about 11 to 14 runs**
- **The numbers:**
  - In the MVP, ore buys only amber pieces, the better drill and canisters. Repair never costs ore (`building.md` F3 L835).
  - Economy's own surplus estimate once the home is built (`ore-and-item-economy.md` F4 L1015–1030) is +186 amber and +155 teal per run.
  - A 3×3 amber hall is about 180 tier-1 units, against 18 units per run: about 10 runs, 11–14 with the better drill.
  - `ceiling_runs` is still `not_computed`: Economy OQ 20 and Building OQ 3 are waiting on a reference home.
- **Accepted, but weak:** the designer accepted the ceiling in Economy R10 (L571–590). It still weakens "the haul must pay into the home" late in Milestone B, which is the very test of the core hypothesis.
- **Recommendation:**
  - (a) Building publishes the reference home now.
  - (b) Bring forward Economy OQ 1's lasting sink (an ore trophy or inlay piece with a rising cost).
  - (c) Accept the ceiling and size the playtest under it.

⚠️ **D2. (3e) Hunter pacing may cut real runs well short of the concept's 10 to 15 minutes**
- **The pressure:**
  - `hunter-escalation.md` R1 and F1–F2 (L108–113, L220–264): a hunter rises at 90 s and every 45 s after. Hunters never give up and reach level 3 (5.72 m/s) at 3:00.
  - A full pack walks at 2.66 m/s and sprints at 3.1, so stuns are the only answer: about 15 s per level-3 hunter (F3 L279–282).
  - 8 hunters have risen by 420 s and 16 by 806 s (oxygen F2's two-canister maximum).
- **Effect:** runs may settle at about 4–6 minutes, which makes the second canister dead weight.
- **Related (from the run-cluster review):** Oxygen F4's 28 s low-line margin (L333–337) is sized for walking. It does not model a walk home with a level-3 hunter in pursuit, so Asteroid World F1's "turn back now and you will make it" (L444–445) can fail in the worst case.
- **Recommendation:**
  - Add a median run length acceptance target in Run Flow and Hunter Escalation.
  - Consider tying the hunter interval to depth or pack fill.
  - Add a playtest criterion for a full-pack walk home from the furthest seam with one level-3 hunter chasing, or state in Oxygen F4 that the margin covers terrain, not hunters.

⚠️ **D3. (3f) Storms stop mattering once the home is amber**
- `building.md` F1–F2 (L770–801) and `storm_resist` (L1176): normal storms (75% of draws) do nothing to amber. Strong storms do 1 damage of the 3 needed to fell a piece, and repair costs only rock and stick.
- After that, the forecast matters only for where stashes stand (`storms.md` R9 L289–309).
- **Recommendation:** accept it as the upgrade payoff and playtest it, add a storm strength above amber's resist, or let strength affect something amber does not cover.

⚠️ **D4. (3f) Storms' Player Fantasy 2 sells the storm as a reason to leave a run**
- `storms.md` L67–71: the player "weighs the tidestone seam against a stash left outside".
- That conflicts with the anti-pillar wording at `game-concept.md` L248: "a deadline for preparing the home, not for leaving it". R9 keeps the promise for a ready home.
- **Recommendation:** reword the fantasy so the stake is the one the player chose at launch.

⚠️ **D5. (3c) Diving straight to the Deep may be the dominant route**
- Worth per slot rises 12× from tier 1 to tier 3, and refining lets tier 3 pay any cost (`ore-and-item-economy.md` F1 L815–826, L77–79).
- A pack filled in the Deep is worth about 2.5× the reference haul (`asteroid-world.md` F2 L479–484, OQ 9). The time-only hunter clock (D2) pushes the same way.
- **Recommendation:** log per-zone pack composition in playtests, or raise the Deep's den density or noise exposure.

⚠️ **D6. (3b) Seven active systems compete for attention at the "one more seam" moment on a run**
- The active systems are Oxygen, Health, Pack, Mining, Perception/Creature AI, Hunter Escalation and Player Controller (sprint versus oxygen). The storm line is passive. The limit is 4.
- This is mitigated: the Run HUD has four fixed elements, and the threats are signalled by cues in the world rather than counters.
- **Recommendation:** playtest whether oxygen, health and hunter rises can be read together while drilling. Consider muting the run's storm line until a storm is on its way.

Attention at home during storm prep is 5–6 systems, paced by the player over a 10-minute warning with an exact preview. This is INFO only.

**Sources and sinks (3d):**

| Resource | Sources | Sinks | Flag |
|---|---|---|---|
| Rock, stick | Valley regrowth (7.2 rocks, 12 sticks per minute) | Stick pieces, repair, basic tools, discard | OK (guarantees the rebuild) |
| Amber ore (ochre, gild) | Runs; refining sunstone | Amber pieces (one-off), canister, drill share, death | Source ≫ sink after the home is built (D1) |
| Teal ore (seaglass, verdite) | Runs | Canisters, better drill, death | +155 surplus per run (D1) |
| Tier-3 ore (sunstone, tidestone) | Runs (the Deep, better drill only) | Refining only | No direct use in the MVP (INFO) |
| Canisters, tools | Crafting | Runs and death | Balanced; canisters may go unused if runs stay short (D2) |
| Building condition | Repair (valley materials) | Storms | Trivial once amber (D3) |
| Stash contents | Unpacking | Unsheltered storm loss | One stash fills in about 27 runs |

Info:
- **3a.** The two progression tracks (the amber home and the teal better drill) complement each other and do not compete. The better drill is the only run-side progression step.
- **3c.** The better drill is close to always carried. This was accepted and is watched (Tools & Gear L884–888, OQ 8).
- **3f.** The stay-home upkeep is consistent with the creative director's rulings. No reviewed doc claims a player who stays home can progress.
- **3g.** The 24 fantasies form one identity: a scavenger-homesteader who prices risk on sight. The calm valley against the tense run is a deliberate Pillar 3 contrast.

---

### Cross-System Scenario Issues

Scenarios walked: 5.
- S1: launching a run with a storm forecast.
- S2: death on the asteroid from a bite and suffocation on the same tick, then quitting.
- S3: extracting with a full pack after a storm came due during the run.
- S4: drilling the last piece with a full pack while a creature notices.
- S5: crashing or quitting mid-run, then reloading.

The home-side recovery path after a total loss was not walked as a scenario. Its arithmetic (about 143 s with Home Valley's current inputs, ≈ 196 s at the largest pickup time) was checked in the consistency pass; see C8. S3 and S4 were found consistent end to end.

#### Blockers
🔴 **S1/S3 — Storms, Stash, Tools & Gear, Run Flow, Building.** This is the same issue as **C3**. At launch, the prompt can show "Nothing will be lost" and "Home ready" with no exposed-stash warning, and `AdvanceTo` at run end then empties an unroofed hammer rack. The resolution is listed under C3.

#### Warnings
⚠️ **S5 — Storms, Save & Load, Session & Authority, Run HUD**
- **What goes wrong:** the play-time note can lag the clock by up to one note interval (about 30 s), per `adr-0003` D8 L89, `save-and-load.md` R7 L362–367 and `session-and-authority.md` R7 L368–371. After the run HUD has shown "Storm hit home" (`storms.md` R4 L194–197), a crash and reload can arrive at a home with the storm still pending.
- **Why it matters:** the player sees contradictory messages, and a deliberate quit buys time to move stash contents.
- **Must resolve (pick one):**
  - (a) Write a note when a storm enters Passed on a run.
  - (b) Store the Passed clock in the note.
  - (c) Accept it and reword the message.

⚠️ **S2 — Health & Damage, Oxygen, Creature AI, Hunter Escalation, Session & Authority**
- **What is undefined:** when a lethal bite and the suffocation rate step land in the same tick, the cause of death, and so the death-screen line, is undefined.
  - `health-and-damage.md` OQ 9 L632 and `session-and-authority.md` R6 L357–360 defer it to a tick-order ADR.
  - That ADR does not exist: `docs/architecture/` holds only ADR-0001 to ADR-0003.
- **Must resolve:** write the tick-order ADR before the first Health & Damage story. H&D recommends placing the rate step last.

#### Info
ℹ️ **S2 — Run Flow, Session & Authority, Save & Load.**
- **What happens:** quitting from the death screen, or during Ending Run before its write lands, resolves the run as *abandoned*. That raises `stats.abandonedRuns` instead of the death count and shows the crash notice at the next start (`run-flow.md` R7 L216–218; `session-and-authority.md` L598; `save-and-load.md` UI 4 L1254).
- **Decision needed:** accept this, or record that Died was reached so the run is counted and worded as a death.

---

### Other Info-level findings (documentation hygiene; no rule changes)

**Stale notes and figures inside docs**
- **Stale "the index does not list X" notes:** the index has since been updated. Affected: `input.md` L814–815; `player-controller.md` L1152–1153 and L1183–1184; `save-and-load.md` L768–769; `crafting.md` L562–564; `storms.md` L639–641; `home-hud-and-panels.md` L786–789; `perception.md` L551–553; `run-flow.md` L481–483; `oxygen.md` L405–406; `hunter-escalation.md` L329–330; `run-hud.md` L405–406; `asteroid-world.md` L661 and L680–681.
- **Stale dependency statuses:** many Dependencies tables still say "In Review" or "Needs Revision" for docs that are Approved, e.g. `building.md` L1101–1110, `game-data-and-tuning.md` L1473–1477, `tools-and-gear.md` L903–913 and `stash.md` L595–604.
- **Home HUD and Run Flow:** `home-hud-and-panels.md` L784 marks Run Flow "Not Started", but `run-flow.md` exists.
- **Save & Load OQ 15** (L1210) assumes one load can resolve "thousands of storms". Under Storms F1, one `AdvanceTo` resolves at most one.
- **Gathering's stash cost:** `gathering.md` R7 L331–332 gives the stash cost as "4 rock". `building.md` L267 says 4 rock and 8 stick.
- **Home Valley's height budget:** `home-valley.md` L163 calls Building F5's budget "±0.20 m". It is −0.15/+0.20 m (`building.md` L899–900).
- **Asteroid World's run length:** `asteroid-world.md` L771–773 implies every run lasts 10–15 minutes. That length needs canisters; the designer kept this in Oxygen OQ 6.

**Ownership, formula and dependency details**
- **Two stash-radius knobs:** `cost_stash_range_m` (Building, measured from the player, L368–371) and `craft_stash_range_m` (Crafting, measured from the bench, L183–184) must be equal per the registry (L2664). Nothing enforces that, and their origins differ by up to 2.5 m.
- **Undefined combined "ready" line:** `building.md` R12 L626–628 says "Storms composes its own 'ready' line". No doc defines a combined line; Run Flow shows `IsHomeReady` alone (`storms.md` R9 L297–299).
- **`interval_max_s` minimum:** `storms.md` L650 uses another key (`interval_min_s`) as the minimum of `interval_max_s`. Game Data & Tuning expects a number; the constraint row already covers the relation.
- **Canister preview:** Run HUD F1 (L265) leaves out the drain during the 0.8 s canister use. The effect is about 0.002 of a tank.
- **Missing reciprocal dependency rows:**
  - Crafting lacks Player Controller.
  - Run Flow lacks Player Controller, Input, Crafting, Oxygen and Mining.
  - Oxygen lacks Storms.
  - Creature AI lacks Pack and Asteroid World.
  - Asteroid World lacks Stash.
  - Home HUD lacks Stash and Gathering.
  - Building's Cross-References table leaves out Pack, Stash, Storms and Gathering.
  - Tools & Gear lists Building and Storms as soft upstreams, which makes soft cycles.
- **Cross-References tables:** all 24 are present and filled in, none holds template text, and every target spot-checked exists. They use local column layouts with no `Nature` column, so Nature could not be checked.

---

### GDDs Flagged for Revision

| GDD | Reason | Type | Priority |
|-----|--------|------|----------|
| game-data-and-tuning.md | Decide how check-only / CI-threshold keys get `apply` (C1) | Consistency | Blocking |
| health-and-damage.md | "build" apply values; "Reload" column (C1); same-tick cause depends on the tick-order ADR (S2) | Consistency | Blocking |
| run-flow.md | "build" apply values (C1); missing GD&T upstream (C13) | Consistency | Blocking |
| asteroid-world.md | 11 "build" apply values (C1) | Consistency | Blocking |
| creature-ai.md | "build" apply values (C1); sleeping-burrower drill claim (C9) | Consistency | Blocking |
| hunter-escalation.md | "build" apply values (C1); pacing versus run length (D2) | Consistency | Blocking |
| oxygen.md | "build" apply value (C1); margin ignores hunters (D2) | Consistency | Blocking |
| perception.md | "build" apply value (C1); dependency direction (C11) | Consistency | Blocking |
| home-hud-and-panels.md | "build" apply value (C1); preview omits rack (C3) | Consistency | Blocking |
| storms.md | `apply` values (C1); preview omits rack (C3); fantasy 2 wording (D4); upstream rows (C10) | Consistency | Blocking |
| building.md | Hard dependency on Stash (C2); R12 several storms (C7) | Consistency | Blocking |
| stash.md | `ExposedStashes` omits rack (C3) | Consistency | Blocking |
| tools-and-gear.md | Rack cleared by storms without disclosure (C3) | Consistency | Blocking |
| input.md | Discard rule out of date (C4) | Consistency | Warning |
| pack.md | Stale gap note (C5); missing GD&T upstream (C13) | Consistency | Warning |
| session-and-authority.md | Stale tick-rate rationale (C6) | Consistency | Warning |
| gathering.md | Stale F2 inputs (C8) | Consistency | Warning |
| mining.md | Contact on a sleeping creature undefined (C9) | Consistency | Warning |
| save-and-load.md | Dependency direction (C10); note lag versus "hit home" (S5) | Consistency | Warning |
| crafting.md / home-valley.md | Dependency direction (C12) | Consistency | Warning |
| ore-and-item-economy.md | Haul ceiling; `ceiling_runs` not computed (D1) | Design Theory | Warning |
| systems-index.md | Table cycles not in the Map (C11) | Consistency | Warning |

---

### Verdict: FAIL

Three blocking consistency issues (C1, C2, C3) must be resolved before architecture begins. There are 18 warnings: 10 consistency, 6 design theory and 2 scenario. Every phase ran.

### If FAIL — required actions before re-running:
1. **Game Data & Tuning:** decide the `apply` treatment for check-only and CI-threshold keys (C1). Then restate the Tuning Knobs columns in Health & Damage, Run Flow, Asteroid World, Creature AI, Hunter Escalation, Oxygen, Perception, Home HUD & Panels and Storms.
2. **Building:** replace the Stash hard-dependency row (L1108) with the item-container contract (C2).
3. **Hammer rack (C3):** the designer picks an option. Then align Storms R5/R6/R9, Stash R12 (`ExposedStashes`), Home HUD R11, Tools & Gear R13 and Economy's rack row.

### Designer questions (raised by the design-theory and scenario passes)
1. Is an MVP that runs past its ceiling acceptable for Milestone B's test of the core hypothesis? After about 11–30 runs, ore piles up with nothing to spend it on. Or should Economy OQ 1's lasting sink come into the MVP? (D1)
2. Is the intended median run 10–15 minutes, or is about 5 minutes acceptable? (D2)
3. Should storms stay meaningful after an all-amber home, or is "amber makes storms harmless" the reward? (D3)
4. Is "always dive to the Deep" an acceptable skill route? (D5)
5. Which rack option, (a), (b) or (c)? (C3)
6. Should quitting from the death screen count as a death or an abandoned run? (S2 info)

### Coverage and Limits
- **Read by section, not in full:**
  - Dependencies and Cross-References were read for all 24 docs.
  - Formulas, Tuning Knobs and Detailed Design were read for most docs.
  - Acceptance Criteria were read only in part, so check 2f (criteria that cannot both pass) is only partly covered.
- **Edge Cases** were read for the asteroid-run docs only.
- **Design theory** did not read Game Data & Tuning, Session & Authority, Input, Perception, Creature AI, Home HUD & Panels or Stash's rules. Those docs are mostly infrastructure and were covered by the consistency passes.
- **Systems index:** under the caller's findings-only instruction, the Phase 6 option to mark flagged GDDs "Needs Revision" was not applied. The skip is logged in the decision log.
- **Next step:** after the fixes, re-run with `/review-all-gdds since-last-review`.

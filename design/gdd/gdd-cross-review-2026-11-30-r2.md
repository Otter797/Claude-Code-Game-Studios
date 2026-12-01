# Cross-GDD Review Report — Star Haul (second run, 2026-11-30)

## Cross-GDD Review Report
Date: 2026-11-30 (second run on this date; the first is `gdd-cross-review-2026-11-30.md`)
Skill: `/review-all-gdds since-last-review`, run in autonomous mode at the caller's instruction (the designer's standing approval). Findings only: no GDD, the systems index or the registry was edited. Decisions are logged in `production/session-logs/decision-log.md`.
Baseline: `gdd-cross-review-2026-11-30.md` (verdict FAIL: C1, C2, C3). The fixes and the designer's answers landed in commit `2ff6322` (diff `65a9cf6..2ff6322`, 19 GDDs, +214/−100 lines).
GDDs Reviewed: 24 of 24 MVP GDDs present (systems-index rows 1–24). Scope from `review-scope.sh`: 19 changed GDDs (15 MVP, plus Audio, First-Run Guidance, Menus & Settings and Visual Feedback & Lighting, whose only change was C1) and their declared dependencies, which cover the rest of the MVP set. The C1 sweep ran over all 35 GDDs present.
Not read: none. All were readable and none is empty. Reading was by section and targeted grep, not whole documents (see Coverage and Limits).
Focus: since-last-review. The consistency pass, a design-theory pass over the changed rules and decisions, and the scenario walkthrough all ran on the changed set. Earlier warnings were not re-hunted. They carry forward unless the diff fixed them.
Systems Covered: Game Data & Tuning, Session & Authority, Input, Ore & Item Economy, Home Valley, Player Controller, Save & Load, Pack, Tools & Gear, Gathering, Building, Stash, Crafting, Storms, Home HUD & Panels, Asteroid World, Health & Damage, Perception, Oxygen, Creature AI, Mining, Run Flow, Hunter Escalation, Run HUD.

Pillars and anti-pillars are unchanged from the first run (taken from `game-concept.md`; there is no `game-pillars.md`).
Entity registry: `design/registry/entities.yaml`. Nothing in it carries an `apply` value, `ExposedStashes` or the death-screen quit, so the commit leaves no registry value stale.

---

### Status of the first run's blockers

| # | Blocker | Status | Evidence |
|---|---|---|---|
| C1 | `apply` values outside `live` / `next_run` / `restart` | **Resolved** | `game-data-and-tuning.md` L113–117 adds the rule: a key read only by a CI or load check is `restart`, and "build" is not a value. A parser read the Apply/Reload column of every tuning table in all 35 GDDs, and no cell is outside the three values. A few cells carry a note after the value, e.g. `restart (report only)` and `next_run (the storm already scheduled keeps its time and strength)`, and these are legal. Health & Damage's column now reads "Apply". Storms' interval keys are `next_run`, which fits GDT L77/L145 (storm *definition* fields are never `live`) and ADR-0003 as quoted at GDT L1385. See N2 for a side effect. |
| C2 | Building hard-depends on Stash (a cycle) | **Resolved** | `building.md` L1108 now depends on Ore & Item Economy's item-container contract, "found through the contract and never through Stash". Stash appears only in Building's downstream table (L1117) and its interactions (L735, Out). R4 check 11 (L368–371) draws from "every stash piece" as a Building piece kind through `TakeCost`, with no Stash call. Building's header (L44) says it "never refers to Storms or Stash". `stash.md` L600 keeps Building upstream, which matches the index. |
| C3 | The storm preview and warnings leave out the hammer rack | **Resolved (option a)** | The same rule now holds in every doc that reads or shows it. `storms.md` R5 (L203–225, the HUD form at L230, AC L797–801, decision 10) counts container pieces "stash or rack"; "Nothing will be lost" shows only when no non-empty container would be emptied or lost. Storms R9 (L304) already counted the rack as part of a ready home. `stash.md` R12 (L317–328), Edge Cases (L545), UI (L748), AC 53 (L976–985) and decision 20: `ExposedStashes` returns N and whether the rack is exposed. `run-flow.md` R2 (L148–153) and its AC (L660–662) show the three launch strings. `home-hud-and-panels.md` R11 (L377–379) and its UX note (L973–977). `tools-and-gear.md` R13 (L469–473) and decision 46. `ore-and-item-economy.md` rack row (L317). No MVP doc still says the preview or warning names only stashes. |

---

### Consistency Issues

#### Blocking (must resolve before architecture begins)
None.

#### Warnings (should resolve, but won't block)

**New in this run**

⚠️ **N1. Quitting from the death screen: Run Flow R7 counts it as a death, but Run Flow R10 and Session & Authority R13 still describe the same quit as an abandoned run**
- **The decision:** S2 (designer, 2026-11-30) is written into `run-flow.md` R7 (L218–224): from the death screen's pause menu, Quit "first raises the end of the run with outcome **died** … and then quits", and Session & Authority "handles it as a quit in Ending Run after a death (no confirmation…)". Edge Cases (L450–454) and AC 22 (L671–673) match.
- **What still disagrees:**
  - **Run Flow R10 (L253–260).** It still reads: "Quitting during a run asks Session & Authority's confirmation ('Quitting now ends the run…'). A quit or crash leaves the marker … `stats.abandonedRuns` += 1 … there is no other way to end a run early". It makes no exception for the death screen.
  - **Session & Authority R13 (L597).** The death screen shows in the In Run scene (Run Flow R7.1), and S&A's quit table gives In Run "the quit-during-run confirmation, then a normal drain; the marker stays". S&A owns quitting, but no row or rule says that Run Flow raises the end before the quit is handled. So an implementer reading S&A shows the confirmation and leaves the marker, which counts the run as abandoned.
  - **Menus & Settings R2 (L126–135, Vertical Slice).** It shows the same "Quit during a run" confirmation and defers to S&A R13 "in every state".
- **Why it matters:** two docs give different outcomes for one press (a death against an abandoned run, with or without a confirmation). The intended path is stated in the owning doc, and S&A's existing "Ending Run, after a death" row (L598, L701) already gives the right result once the end has been raised. That is why this is a warning, not a blocker.
- **Fix:**
  - Run Flow R10 adds "except from the death screen (R7)".
  - S&A R13 adds to the In Run row: "with Died raised (death screen): Run Flow raises the end with outcome died first, so the quit is handled as Ending Run after a death".
  - Menus & Settings notes the same exception when it is next revised.
  - Also state the failure path: if the run-end write fails and the quit's wait times out, S&A L1035 says "the marker decides the next start (an abandoned run)". Either AC 22's "no abandoned-run notice" should say "once the run-end write lands", or that case should be accepted in Run Flow's Edge Cases.

⚠️ **N2. Keys that the running game reads were changed from "build" to `restart` without the reason Game Data & Tuning R3 requires**
- **The rule:** `game-data-and-tuning.md` R3 (L262) says: "`restart` always needs that reason: … the owning design doc … gives the reason in the rationale". The new R1 rule (L113–117) supplies that reason only for keys "read by no rule of the running game".
- **Keys outside that rule:** the C1 pass turned these cells to `restart` with an unchanged rationale and no reason given. Each is read by a rule of the running game:
  - `health-and-damage.md` `max_health` (L442), the player's health pool;
  - `run-flow.md` `safe_radius` (L511), read through `IsSafe` by Perception and Creature AI;
  - `hunter-escalation.md` `scale_cap_level` (L348), the hunter level cap.
  - The same applies at Vertical Slice tier to `visual-feedback-and-lighting.md` `dim_cap_level`, `audio.md` `drone_cap_level` and `menus-and-settings.md` `fov_min_deg`/`fov_max_deg`.
- **Not affected:** `max_run_s` is check-only ("does not end a run", Run Flow R13 L405), so the R1 rule covers it.
- **Fix:** each owner either adds the reason for `restart` (what is built from the value and why a live change would contradict it), or sets `live`/`next_run` where the owner can rebuild. This is a short edit per row.

**Carried from the first run (not touched by `2ff6322`)**
These are unchanged. The first report has the full text and line references.
- ⚠️ **C4.** Input L124's Discard rule is out of date (it leaves out surplus canisters).
- ⚠️ **C5.** Pack L810 reports two contract gaps that are already closed.
- ⚠️ **C6.** Session & Authority's `tick_rate_hz` rationale cites retired timings.
- ⚠️ **C7.** Building R12 still allows several storms per run or load, against Storms R6/R9/F1.
- ⚠️ **C8.** Gathering F2's worst case uses stale rebuild inputs (≈196 s recomputed; the conclusion holds).
- ⚠️ **C9.** A sleeping burrower can be drilled, though Creature AI R7 says it cannot.
- ⚠️ **C10.** Save & Load and Storms disagree with the index on dependency direction. Storms' upstream table (L616–623) still has no Run Flow or Ore & Item Economy row.
- ⚠️ **C11.** The index's Depends On table has cycles (Perception, Creature AI, Mining) that its Dependency Map does not show.
- ⚠️ **C12.** Crafting and Home Valley each list the other as downstream.
- ⚠️ **C13.** Pack and Run Flow do not list Game Data & Tuning upstream.

---

### Game Design Issues

#### Blocking
None. The decisions recorded in `2ff6322` add no mechanic and contradict no anti-pillar or creative-director ruling. "Harmless storms are the reward for upgrading" (Storms decision 11) agrees with Storms R9's "Where loss is meant to come from" (L310–318). Retargeting Economy's lasting sink past Milestone B (OQ 1, decision 62) agrees with Market & Trading R7, where decor (Full Vision) is the lasting sink.

#### Warnings

**Closed by the designer's decisions**
These are recorded in the owner docs and the decision log:
- **D1** (ore piles up after ~11–30 runs): accepted for Milestone B (`ore-and-item-economy.md` OQ 1 retargeted, decision 62). Building OQ 3's hard gate on the reference home (L1631) still stands and is unaffected.
- **D3** (storms do not matter once the home is amber): accepted as the upgrade reward (`storms.md` decision 11).
- **D5** (diving to the Deep): accepted for the MVP as a playtest signal (`asteroid-world.md` OQ 9 Done, decision 12; Economy decision 63).

**Carried**
- ⚠️ **D2 (narrowed).** The run-length half is now a first-playtest item (`hunter-escalation.md` decision 12; `run-flow.md` decision 13). Still open: Oxygen F4's 28 s low-line margin is sized for walking, and no doc says whether it covers a full-pack walk home with a level-3 hunter chasing. That leaves Asteroid World F1's "turn back now and you will make it" unguarded in the worst case. **Fix:** add that case as a playtest criterion, or state in Oxygen F4 that the margin covers terrain, not hunters.
- ⚠️ **D4.** Storms' Player Fantasy 2 (L67–71) still sells the storm as a reason to leave a run. The diff did not touch it.
- ⚠️ **D6.** Seven systems are active at the "one more seam" moment on a run. This is unchanged and mitigated by the four-element Run HUD.

---

### Cross-System Scenario Issues

Scenarios walked: 3. These are the scenarios the commit changed:
- **S1/S3:** launching with a storm forecast while an unroofed hammer rack holds the hammer, then the storm comes due during the run.
- **S2:** death on the asteroid, then Pause and Quit from the death screen.
- **S6 (new):** a developer changes `interval_min_s` live while a storm is on the way.

S4 and S5 are not affected by the diff and were not re-walked.

**S1/S3 walkthrough.**
1. Storms `Preview()` → Building `SimulateStorm`. The rack is unsheltered and holds the hammer, so the line adds "the hammer will be lost" and cannot read "Nothing will be lost".
2. Stash `ExposedStashes` returns (0, rack). The launch prompt shows "The hammer rack is exposed and holds the hammer".
3. `IsHomeReady` can still read "Home ready", but the two lines above now tell the player about the risk.
4. At run end, `AdvanceTo` runs R6 step 3 and clears the rack, matching the preview.

The first run's blocker is closed. No new failure mode was found.

**S6 walkthrough.** A live change to `interval_min_s` is held, as `next_run`, until the next launch or return home (GDT R12 step 4). The storm already scheduled keeps its time and strength (Storms L658, ADR-0003). The forecast cannot change under the player. Consistent.

#### Blockers
None.

#### Warnings
⚠️ **S2 — Run Flow, Session & Authority, Menus & Settings.** This is N1 above. The walk stops at the Quit press: S&A R13 treats it as an In Run quit (confirmation, marker kept), while Run Flow R7 raises Died first (no confirmation, a death).

⚠️ **S5 — Storms, Save & Load, Session & Authority, Run HUD (carried).** The play-time note can lag behind "Storm hit home" after a crash. This is unchanged.

⚠️ **S2-ADR — Health & Damage, Oxygen, Session & Authority (carried).** The cause of death when a bite and a suffocation step land on the same tick waits on a tick-order ADR. `docs/architecture/` still holds only ADR-0001 to ADR-0003.

#### Info
ℹ️ **The first run's S2 Info item (quit from the death screen counted as abandoned) is decided:** it counts as a death. What is left is N1.

ℹ️ **Storm aftermath statement.** The statement after a storm (Home HUD R8, L246–248: "the list of what was damaged, destroyed or lost") does not give wording for a cleared rack. The preview says "the hammer will be lost", but the statement wording after the storm is left to Home HUD's UX spec. Worth fixing so the before and after wording match.

---

### Other Info-level findings (documentation hygiene; no rule changes)
- **Stale statuses in Building:**
  - Building's new container-contract row (L1108) gives Ore & Item Economy's status as "Designed (Needs Revision)", but the index has it Approved.
  - The Downstream Storms row (L1116) says Storms' "'ready' line names every container piece", but Storms defines no "ready" line; it is the preview. This is the first run's "undefined combined ready line" Info, now with rack wording added.
- **Rack dependency rows:** Storms R5 and Stash R12 now both read the hammer rack's container, citing Tools & Gear R13. Neither lists Tools & Gear upstream; the rack is reached through Economy's container contract, so this is acceptable. Tools & Gear's soft upstream on Storms (L918) stays, as the first run noted.
- **Report-only keys, two conventions:**
  - MVP docs now mark report-only keys `restart (report only)` (Stash L649, Storms L663).
  - Later-tier docs still use `live (report only)` / `live (report)` (`farming.md` L466–467, `market-and-trading.md` L394–395, `melee-combat-and-bosses.md` L504–505, `ship-and-destination-map.md` L532–533).
  - Both are legal values. Under GDT R1's new rule, report-only keys read by no game rule should be `restart`.
- **Column header:** `mining.md`, `run-hud.md` and `accessibility-and-options.md` still head the column "Reload". Their values are all legal.
- **Carried from the first run's Info list:** every item is still open.

---

### GDDs Flagged for Revision

| GDD | Reason | Type | Priority |
|-----|--------|------|----------|
| run-flow.md | R10 does not exempt the death-screen quit (N1); `safe_radius` `restart` with no reason (N2); missing GD&T upstream (C13) | Consistency | Warning |
| session-and-authority.md | R13 In Run row does not cover a quit with Died raised (N1); stale tick-rate rationale (C6) | Consistency | Warning |
| menus-and-settings.md | Quit-during-run confirmation does not exempt the death screen (N1, Vertical Slice); `fov_*` restart reason (N2) | Consistency | Warning |
| health-and-damage.md | `max_health` `restart` with no reason (N2) | Consistency | Warning |
| hunter-escalation.md | `scale_cap_level` `restart` with no reason (N2) | Consistency | Warning |
| oxygen.md | F4 margin does not model a hunter chase (D2, narrowed) | Design Theory | Warning |
| storms.md | Fantasy 2 wording (D4); upstream rows (C10) | Consistency / Design Theory | Warning |
| building.md | R12 several storms (C7); stale Economy status at L1108 (Info) | Consistency | Warning |
| input.md, pack.md, gathering.md, mining.md / creature-ai.md, save-and-load.md, crafting.md / home-valley.md, systems-index.md | Carried C4, C5/C13, C8, C9, C10/S5, C12, C11 | Consistency | Warning |

No GDD is flagged Blocking.

---

### Verdict: CONCERNS

C1, C2 and C3 are resolved across all 24 MVP GDDs, and no blocking issue remains. There are 17 warnings:
- 2 new from the fix commit: N1 (the death-screen quit across Run Flow R10 and Session & Authority R13) and N2 (`restart` with no reason for keys the running game reads);
- 15 carried from the first run: C4–C13, D2 (narrowed), D4, D6, S5 and S2-ADR.

The designer's decisions closed D1, D3 and D5. Every phase ran on the changed set.

### Designer questions
None are blocking. One check on N1: if the run-end write fails after a quit from the death screen, should the next start still count a death, or is the abandoned-run fallback (Session & Authority L1035) acceptable in that rare case? The recommended default is to accept the fallback and say so in Run Flow's Edge Cases.

### Coverage and Limits
- **Read in full:** the diff `65a9cf6..2ff6322` for all 19 changed GDDs.
- **C1:** checked by parsing every tuning table's Apply/Reload column in all 35 GDDs, plus a prose grep for "build", "next storm" and "report only".
- **C2:** checked against Building's Dependencies, Interactions and R4, and Stash's and Economy's Dependencies.
- **C3:** checked by grepping every GDD for `ExposedStashes`, "Nothing will be lost", "exposed and hold", "hammer will be lost" and "rack". The matching rules were read in Storms (R5, R9, Dependencies, tuning), Stash, Run Flow, Home HUD and Tools & Gear.
- **New contradictions:** the S2 change was traced through Session & Authority R13, Save & Load and Menus & Settings. The `next_run` change was traced through GDT R3/R12 and ADR-0003's constraint as quoted in GDT.
- **Not re-run:** whole-corpus design theory (3a–3g) and 2f (criteria that cannot both pass) were run only over the changed rules. The 15 carried warnings were not re-verified line by line, beyond confirming the diff did not touch their lines.
- **Systems index:** per the caller's findings-only instruction, the Phase 6 option to mark flagged GDDs "Needs Revision" was not applied (logged).
- **Next step:** fix N1 and N2, which are short edits in Run Flow, Session & Authority, Health & Damage and Hunter Escalation. Then `/create-architecture` can begin, since the verdict is CONCERNS on a review whose phases all ran. Alternatively, run `/gate-check` after the warnings are cleared.

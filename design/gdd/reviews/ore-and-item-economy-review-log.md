# Review Log: Ore & Item Economy

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: economy-designer, game-designer, systems-designer, qa-lead, network-programmer, creative-director (senior)
Blocking items: 13 | Recommended: 9
Summary: The core model is sound and serves the pillars: one container rule, whole interchangeable items, all-or-nothing operations, conservation, the per-container stack scale that keeps one ore piece per pack slot, and a closed faucet and sink table. What blocks is spec gaps that would become real bugs (F3's room can go negative, Move and Clear are under-specified, containers have no owner in co-op) and one design contradiction: the player prices slots by worth, but costs are paid in exact ores, so the readout tells the player to drop tier-1 ore that recipes need. Rulings: haul worth is crew-wide (extraction minus launch summed over the crew, floored at 0); the worth-versus-exact-ore decision is blocking, with a refine-down recipe at a workbench recommended; the amber sink is recommended, not blocking; container identity and the death sink's scope belong here (blocking), while disconnect handling goes to Session & Authority and the replication model to a co-op ADR.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Formulas F3 / Core Rules R6 / Edge Cases: a slot above a patched-down cap makes `cap − count` negative, so `room` and `p` can go negative and Add removes units; clamp with `max(0, cap − count)`, Add skips slots at or over cap, rewrite AC24
- [BLOCKING] Core Rules R6: Move has no expected id although its refusal assumes one, no destination rule, `from == to` undefined, an `accepts` failure could read No room; the "sort or split built from Move" claim cannot hold
- [BLOCKING] Core Rules R6 / Edge Cases: Clear returns removed units to nowhere; the stash-into-carried edge case (Clear then Add) can destroy units outside a sink; Clear empties only into a named sink, relocation is always Move
- [BLOCKING] Core Rules R4 / R8: containers have no id or owner; "the pack" is singular; requests are not limited to the requester's own containers (TakeCost could spend another player's pack); death must clear only the dying player's carried containers; ADR-0003's singular `carried` needs an amendment
- [BLOCKING] Edge Cases (degenerate strategies): haul worth must be crew-wide extraction minus launch, floored at 0, so handing ore to a partner cannot inflate it
- [BLOCKING] Core Rules R2 / R9 / Formulas F4: worth that only drives the glow and best haul contradicts exact-ore costs; decide how worth relates to costs (refine-down recipe recommended) and record it
- [BLOCKING] Formulas F4: `H` = 600 came from the prototype's four-tier worths, not 10/35/120; make it stage-dependent or recompute it; state whether the home is per crew or per player; account for crew size and success rate
- [BLOCKING] Core Rules R10 / AC19: "main family" undefined (use largest worth share, ties refused); costs need a recurring or one-off tag; exempt the Milestone A catalog
- [BLOCKING] Core Rules R7 / R10 / AC15: no faucet or sink row for ore dropped or left in the world; no ledger for AC15 to count against; Take and TakeCost do not say what they return
- [BLOCKING] Core Rules R6 / AC12: TakeCost plus AddAll as one step is not an operation R6 defines; add Exchange and give AC12 fixture values
- [BLOCKING] Core Rules R1 / R3 / Tuning Knobs: align with Game Data & Tuning's revision: `family` typed and limited to ore, per-kind worth limits (ore 1 to 100,000; non-ore 0) instead of 0 to 100,000 and 1 to 100,000, `toughness` unit `s` (or a work unit) instead of `level`; re-check when that revision lands
- [BLOCKING] Core Rules R3 / Formulas F1 / AC17: tier 3 cannot be mined with the basic drill, so the "6-second cost at the basic drill's power" and worth per second are stated at a drill power the player never has; restate each tier at the weakest drill able to mine it
- [BLOCKING] Acceptance Criteria: AC17 to 20 and AC26 test validator code and should be Logic, not Config (advisory); AC28 needs a committed request fixture and is Integration; split AC31 into a blocking allocation check and an advisory timing on a named machine
- [RECOMMENDED] Formulas F1: bounds let tier-1 worth floor to 0 and tiers tie; narrow `W1` to 10 to 100 and `R` to 2.5 to 6, round to nearest
- [RECOMMENDED] Core Rules R10: coverage should need a recurring sink with expected frequency above 0 on a successful run (amber's repair-only use piles up); recipe tracking on the Run HUD; zone family weighting to Asteroid World
- [RECOMMENDED] Formulas F4 / Tuning Knobs: recurring and one-off bands belong in tuning knobs; their rationale is wrong (death loses up to 1,920 worth); the GDD's own drill example sits outside its band
- [RECOMMENDED] Visual/Audio / Game Feel: make cluster size and glint the primary tier cue, with a measurable AC; saturation alone washes out under the lamp
- [RECOMMENDED] Edge Cases: overflow slots contradict R4's fixed slot list, `empty(c)`, Take order and the save format
- [RECOMMENDED] Core Rules R6 / R7: replication by absolute slot values with a full snapshot on join, no client prediction for containers, atomic world pick-up as an R7 invariant
- [RECOMMENDED] Acceptance Criteria: test the Logic parts of AC22, 25, 26 and 30 now and defer the rest; AC23 as a formula test; assert reason codes not display text; cover storm sink, Move refusals, `n` = int max, range validation
- [RECOMMENDED] Game Feel / Core Rules R9: "higher tiers last" contradicts stable slot order; say whether the at-risk readout includes tools
- [RECOMMENDED] Housekeeping: unit `credits` to `worth`; registry category `consumable` for the canister versus kind `item`; systems index row 4 omits Session & Authority; warn when canister `stack_max` differs from `canister_carry`
Note: Game Data & Tuning and Session & Authority were read at their committed versions (HEAD 2905cf6), because both had uncommitted revisions in progress in another session; their stamps below are those committed blobs.
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md b0a3d3490bad7892071a78cd9aa307382ace6c4a
Reviewed-Content-Hash: design/registry/entities.yaml b5a525057786c8368c6935448e7676191646fde3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 0a88e110b40895b7451b2759c0c26cf7e215dc3b
Reviewed-Content-Hash: design/gdd/session-and-authority.md 56052cdb82245100a8deb59e2984580acc240911
Reviewed-Content-Hash: design/gdd/home-valley.md 5c961ce5cd566ede00ea37f3a102576775aebcbe
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Reviewed-Content-Hash: prototypes/star-haul/REPORT.md b037c022c36f2e2eceecc23d22e0e9fbcbaf8f06

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: economy-designer, systems-designer, game-designer, qa-lead, creative-director (senior)
Blocking items: 7 | Recommended: 12
Summary: A second, parallel first review run by the `/design-review` side session (the entry above ran at the same time from another session; both reached NEEDS REVISION with overlapping findings). The structure is sound, but the doc did not yet hold Pillar 4: amber had nothing recurring to spend on once the home is built, and worth-0 gear made losses read as free (Pillar 3). F4 rested on a death cost and a haul size nobody measured, and the operations and acceptance criteria were imprecise. Rulings: amber keeps a recurring use through an amber share in canister and better-drill recipes (storm-repair upkeep rejected); an at-risk readout; the ceiling stays accepted with a visible pile in the stash and a rising-cost trophy sink queued; per-id yield pricing written now; split bands; H labelled unmeasured; ids that carry family and tier recommended (left for the designer, since it changes registry ids).
Prior verdict resolved: First review
Findings:
- [BLOCKING] Core Rules R2 / R10: amber has no recurring sink once the home is built; coverage counts existence, not frequency
- [BLOCKING] Core Rules R9: tools and canisters at worth 0 make losing them read as free
- [BLOCKING] Formulas F4: fungible-worth pricing although ore cannot be converted; recurring band rests on a false premise; H = 600 from the prototype's old worths
- [BLOCKING] Core Rules R6 / F3: Move without an id and with `from == to` undefined, negative room for over-cap slots, overflow slots against stable order, duplicate TakeCost sources, no refusal precedence, "Add refused" against F3
- [BLOCKING] Core Rules R7 / R10: craft output creates units with no faucet row; craft step not an operation; no ledger for conservation tests
- [BLOCKING] Core Rules R10: "main family" and recurring versus one-off undefined
- [BLOCKING] Acceptance Criteria: AC24 over-cap case, AC28 not deterministic, AC31 mixed blocking and advisory, Move refusals and Exchange uncovered
- [RECOMMENDED] Core Rules R2: ids as names force a migration on rename (designer decides)
- [RECOMMENDED] Formulas F1: bounds let tier 1 floor to 0; justify by worth per slot, not drilling seconds
- [RECOMMENDED] Edge Cases: retired-id migration check belongs to Save & Load
- [RECOMMENDED] Interactions: tool and gear common fields against Game Data & Tuning R2 (settled there)
- [RECOMMENDED] Edge Cases: co-op haul inflation (crew-wide haul)
- [RECOMMENDED] Edge Cases: stash removal into carried must not overflow
- [RECOMMENDED] Core Rules R10: quantify the post-ceiling surplus; require the stash pile to be visible in the world
- [RECOMMENDED] Core Rules R11: canister stack tied to Oxygen's carry limit
- [RECOMMENDED] Edge Cases: storm-proof pack only while stack scale is 1
- [RECOMMENDED] Core Rules R10: rebuild guarantee assumes a run on the tank alone
- [RECOMMENDED] Visual/Audio: teal tiers share one brightness; tier distinction under the lamp
- [RECOMMENDED] Acceptance Criteria: Logic cores for Run Flow and Save & Load criteria; validation ranges; list Milestone A deferrals
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md b0a3d3490bad7892071a78cd9aa307382ace6c4a
Reviewed-Content-Hash: design/registry/entities.yaml 91b6aada4b259dfb9ce48d8a77908f108897d523
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 22b2414d61b302121046b75b87f54d25e342a7ba
Reviewed-Content-Hash: design/gdd/session-and-authority.md f37a68281a0fd4afd3cb7fba25e689512daff35a
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Reviewed-Content-Hash: prototypes/star-haul/REPORT.md b037c022c36f2e2eceecc23d22e0e9fbcbaf8f06
Note: the target and registry hashes stamp them as reviewed (before revision 1).

### Revision 1 — 2026-11-28 (not a review)
Every blocking item from both 2026-11-28 reviews revised in the same side session, at the designer's standing approval: amber share in canister and better-drill recipes with frequency-aware coverage and `recurrence` tags; refine-down so worth and exact costs agree (the other review's worth-versus-exact-ore blocker); at risk; crew-wide haul worth; container ids and owners, per-player death clears (ADR-0003 amendment raised); `Move` with an id, `Exchange`, `Clear` into a named sink, refusal precedence, F3 clamped, overflow slots after the last index; the ledger; main family and recurrence defined; F4 rebuilt (worth per attempt, yield price, split bands as tuning values, surplus line); typed `family`, per-kind worth limits, toughness in seconds, tier 3 restated at the better drill; F1 bounds narrowed; acceptance criteria rewritten (35); registry `price_in_runs` and `container_worth` notes updated. Ids carrying family and tier left for the designer (Open Questions 2). The CD rulings are decisions 15 to 25. Status In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: economy-designer, systems-designer, qa-lead, game-designer, creative-director (senior)
Blocking items: 9 | Recommended: 14
Summary: Re-review of revision 1. The design holds and no pillar decision reopens; every blocker is a local fix. The worked better-drill recipe failed the doc's own amber coverage rule (8% against a fifth), refine-down passed coverage by default and had no floor on its rate, and units left in the world or removed at load left the economy outside any sink. F4 divided by zero for valley materials, Pack's slot-targeted drop had no operation, and the per-kind ranges and "validation refuses/warns" no longer fit Game Data & Tuning revision 3. Several ACs had wrong values. Rulings:
- `limits.holdable` and `limits.ore`, with the per-kind rules in a blocking Ore CI test.
- Validations split into that CI test and an advisory pacing report.
- Coverage example of 6 seaglass, 3 verdite and 2 gild: worth 235, amber 29.8%, 0.560 runs.
- Refine-down at floor(worth(t)/worth(t−1)), excluded from coverage and not a ceiling sink.
- "Left in the world" and "removed at load" sink rows.
- A new `TakeSlot` operation.
- F4 over ore ids only, with an "unreachable" flag and the first craft counted as one-off.
- Band knobs on `level`.
- Reason-code ids.
- A traceability table.
Prior verdict resolved: Partly (worth-0 at risk, haul inflation, main family and recurrence, ledger resolved; amber recurring use and F4 pricing partly)
Findings:
- [BLOCKING] Formulas F4 / Core Rules R2, R10 / AC22: the worked better-drill recipe's amber share (20/240 = 8%) fails the coverage rule that relies on it
- [BLOCKING] Core Rules R2 / R10: refine-down passes coverage by default and has no lower bound on its rate
- [BLOCKING] Core Rules R7 / R10: units left in the world at scene end, and stacks removed at load, leave outside any sink
- [BLOCKING] Formulas F4: `yield_price` divides by zero for valley materials and unplaced ores; `ceiling_runs` over-counts
- [BLOCKING] Core Rules R6 / Interactions: Pack's slot-targeted drop has no operation (`Take` draws from the last matching slot)
- [BLOCKING] Core Rules R1 / Tuning Knobs / AC2: per-kind `tuning.ore_limits` cannot be expressed in Game Data & Tuning's `limits.holdable` / `limits.<kind>` records
- [BLOCKING] Core Rules R10, R11 / F1 / Edge Cases: "data validation refuses / warns" has no home under Game Data & Tuning's pass-or-fail catalog and owner CI tests
- [BLOCKING] Acceptance Criteria 6, 9, 11, 12, 13, 21, 29, 34: wrong expected value (AC6), a tool into the pack (AC13), a growing ledger that allocates (AC34), no passing set (AC21), display strings asserted instead of reason codes
- [BLOCKING] Acceptance Criteria: no traceability table; the Malformed set, atomic pick-up, Exchange ledger rows, the refine-down check, at risk with a canister, gear acceptance and others uncovered
- [RECOMMENDED] Core Rules R6: `Exchange` refuses cant_go_there; a recipe whose output id is also a cost id is refused; the Malformed list gains a removed container, another player's pack and an out-of-range slot
- [RECOMMENDED] Formulas F4 / F5: multiplies done in 64 bits
- [RECOMMENDED] Core Rules R6 / States: overflow slots excluded from top-up, drawn last-slot-first, removed once empty, movable into their own container's indexed slots
- [RECOMMENDED] Formulas F4: per-family surplus formula (`storm_rate` owned by Storms)
- [RECOMMENDED] Core Rules R9: replacement worth defined (cheapest recipe, recursive, divided by `out_n`, cycles refused)
- [RECOMMENDED] Tuning Knobs: band knobs misused `multiplier`; moved to `level` (a `runs` unit is an open question for Game Data & Tuning)
- [RECOMMENDED] Core Rules R1: `tier` unit `count` → `level`
- [RECOMMENDED] Dependencies / Interactions: Pack and Save & Load written; Home Valley missing; Crafting uses `Exchange`; slot shape vs file format; stale AC references; decision 9 wording
- [RECOMMENDED] Acceptance Criteria 10, 17, 19, 20, 23, 31, 32: observable forms, faucet-posted fixture, provisional marks, a Config split
- [RECOMMENDED] Core Rules R10: coverage counts the existence of a recurring cost, not how often it is paid; accepted as part of the MVP ceiling
- [RECOMMENDED] Core Rules R9: best haul recorded per profile, tagged solo or crew
- [RECOMMENDED] Visual/Audio: pickup pitch by piece tier conflicts with Pack's worth-band pitch (Pack to align)
- [RECOMMENDED] Open Questions: equal worth misprices families after the home is built; "home needs" cue; at-risk readout at launch; tier-legibility playtest with new players; tier on the visible pile; haul when every stash is full; CI-only keys in the runtime catalog
- [RECOMMENDED] Formulas F4: `ceiling_runs` still sums a maximum per cost (taking maximums over totals was proposed); left as ruled, for the next review
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md b7bdd4cbc713caad156e0a73eb06f80b0687dec2
Reviewed-Content-Hash: design/registry/entities.yaml dba2667d949f768cd92c4d8899f79aae6e9e338c
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 1dbffb25455b07310fb8e7e303b9eb08977ddc1d
Reviewed-Content-Hash: design/gdd/session-and-authority.md db413ee6b2babe3ac9300429bc1bfce4920f726a
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/pack.md 17efe87b9d5bf2e236506c4e61a72b36cf6c49d5
Reviewed-Content-Hash: design/gdd/home-valley.md 5c961ce5cd566ede00ea37f3a102576775aebcbe
Reviewed-Content-Hash: design/gdd/save-and-load.md 3692fa336df5d234fba17d801f70aeaceb2d4827
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Note: the ore-and-item-economy.md hash stamps the version that was reviewed (revision 1, before revision 2); Game Data & Tuning is stamped at its committed revision 3. This review ran in the claude/trusting-euler-6drhcf side session; the parallel session took Game Data & Tuning and Session & Authority.

### Revision 2 — 2026-11-28 (not a review)
Every blocking item revised in the same side session, at the designer's standing approval:
- `limits.holdable` and `limits.ore`, with the per-kind rules moved into a new R13: a blocking Ore CI test with 7 rules and an advisory Ore pacing report (Game Data & Tuning's owner CI tests).
- Coverage example rebuilt (235, 29.8%, 0.560 runs).
- Refine-down rate floor(worth(t)/worth(t−1)), excluded from coverage, not a ceiling sink.
- "Left in the world" and "removed at load" sink rows; Gathering posts only what was placed.
- `TakeSlot`.
- F4 over ore ids only, with unreachable costs flagged, the first craft counted as one-off, and a per-family surplus.
- Reason-code ids; overflow-slot rules; 64-bit multiplies; band knobs and `tier` on `level`.
- Stale rows fixed; ACs corrected; criteria 36 to 48 added; a traceability table.

The CD rulings are decisions 26 to 39. For designer review: the limits alignment (26), `TakeSlot` (31), and no explicit `conversion` tag (38). Status In Review; a fresh-session `/design-review` decides Approved.


## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: economy-designer, systems-designer, game-designer, qa-lead, creative-director (senior)
Blocking items: 11 | Recommended: 19
Summary: Third review, of revision 2 plus the later-tier additions, run in a fresh side session. The core design holds (pillars, families, F1 to F5, the slot and stack rules, every worked number), but the checks no longer fitted the docs written since: teal failed its own coverage rule because no MVP one-off cost is teal-main, F4's yield price ignored refine-down and priced every real recipe far outside its band, `ceiling_runs` summed one of each piece type (about 1.6 runs against 15 to 30), the later-tier goods and item worth broke R1 and R13, and R6's operations named no container or destination. Rulings: a recipe's first craft counts as a first build for coverage; removal refund becomes a faucet; F4 yields through refine-down with H 622 from Asteroid World; `ceiling_runs` over Building's reference home and the one-off band per structure; later tiers tier-gated; refine-down dominance accepted and framing 3 restated as depth against risk; best haul solo or crew deferred (save schema); at risk at launch and death only, the "home needs" cue and tier-3 re-costing reported, not applied.
Prior verdict resolved: Yes for every revision-2 blocker; the new blockers come from the docs written since and the later-tier additions
Findings:
- [BLOCKING] Core Rules R10: teal has no MVP `one_off` main cost, so the coverage CI test fails the MVP build
- [BLOCKING] Core Rules R10: Building's removal refund is a faucet missing from the closed table
- [BLOCKING] Formulas F4: `yield_price` ignores refine-down (canister 2.72 runs, drill 5.44 against their bands); F4 still says Asteroid World and Storms are not designed
- [BLOCKING] Formulas F4 / Tuning Knobs: `ceiling_runs` and the one-off band priced per piece type; needs a reference home and a per-structure band
- [BLOCKING] Core Rules R1 / R9 / R13 / Later-tier additions: goods, item worth and goods refining break rule 1 and rule 5; "changes no MVP rule" was false; the sale row missed ore, crops and meals
- [BLOCKING] Core Rules R6: `Add`, `AddAll` and `Take` name no container; takes have no destination, so the ledger cannot tell sinks apart
- [BLOCKING] Core Rules R6: a refused `Move`'s result and requests made of several operations (Stash's unpack) undefined
- [BLOCKING] Edge Cases / AC45: stash removal auto-move contradicts Stash R9 (refused while not empty)
- [BLOCKING] Acceptance Criteria 22: expects a surplus line F4 does not produce and asserts display text
- [BLOCKING] Acceptance Criteria 21, 27, 34: teal fixtures missing, AC27's slot order ambiguous, AC34's ledger capacity overrun and allocation measurement unpinned
- [BLOCKING] Acceptance Criteria 2, 37: fail on the later-tier catalog (item worth, goods, goods refining)
- [RECOMMENDED] Dependencies: nine downstream docs listed as "Not written"; bidirectional note stale
- [RECOMMENDED] Player Fantasy / R2: refine-down makes the highest tier always best per slot (accepted, framing 3 restated); two-step loss is 25%
- [RECOMMENDED] Core Rules R2: no MVP cost names tier 3 (Building and Crafting re-cost; pacing report flags unused tiers)
- [RECOMMENDED] Core Rules R10: both families pile up after build-out (186 amber, 102 teal per attempt); Open Question 1 moved before Milestone B
- [RECOMMENDED] Core Rules R9 / UI: at risk on screen all run works against Pillar 5 (Pack and Run HUD decide; Open Question 16)
- [RECOMMENDED] Core Rules R9: valley-made tools read as free; label "re-make at home"; replacement-worth rounding
- [RECOMMENDED] Player Fantasy: chits from Full Vision need a note
- [RECOMMENDED] Core Rules R10: canister share exactly a fifth needs an integer test; "a fifth" duplicated Crafting's knob
- [RECOMMENDED] Core Rules R10 / F4: refine recipes tagged `one_off` would count in the ceiling
- [RECOMMENDED] Formulas F4: the surplus counts every `per_death` cost per death; `per_run` weighted by uses; reference repair
- [RECOMMENDED] Formulas F5: overflow slots not clearly counted
- [RECOMMENDED] Core Rules R7: ledger lifetime and row granularity; load-time placement outside R6
- [RECOMMENDED] Core Rules R8: an abandoned run is resolved by Session & Authority at the next start
- [RECOMMENDED] Core Rules R9: best haul solo or crew not stored by Run Flow or Save & Load (deferred to the co-op ADR: save schema)
- [RECOMMENDED] Acceptance Criteria: provisional marks on 20, 31, 36 dropped; 30, 33, 35, 40, 46, 47 rewritten; traceability gaps
- [RECOMMENDED] Cross-doc: Run Flow haul worth from extraction only; Pack's dropped units and pickup pitch; Save & Load's sink and carried gear; "credits" unit in Run Flow and Stash; Crafting's amber blade and over-band recipes
- [RECOMMENDED] Goods are ore under another name (Crafting: give each a unique use)
- [RECOMMENDED] Refining at home is a chore (Crafting: one-action refine)
Note: the target is stamped at the reviewed version (HEAD blob, revision 2 plus later-tier additions), before revision 3; the other files are stamped as read.
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 508dc0265ecceefc6852efac1d9d29986550465a
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/crafting.md 6955747dd182c29dd8b8b33ec2b7fa40bd1b0c70
Reviewed-Content-Hash: design/gdd/building.md 70732ad6557a0fd58b5af8e9666413580ba21298
Reviewed-Content-Hash: design/gdd/asteroid-world.md 6cc2c86269342fa637b64add2b07b8ab19642174
Reviewed-Content-Hash: design/gdd/storms.md cd6a047cefb4a3b73048012a4eaabc654f21afe5
Reviewed-Content-Hash: design/gdd/oxygen.md f4f03a67dfbe5260599e664821be26c00bcb3e6f
Reviewed-Content-Hash: design/gdd/market-and-trading.md cbcca13c0898a44ed58b7a4ba9a50f4d4ba9d7fc
Reviewed-Content-Hash: design/gdd/mining.md a07f8b5322f1eec8848e0470d4fa479d11e88391
Reviewed-Content-Hash: design/gdd/stash.md 52c3ea4b6da5f0a3be82253312b5a40108e06db2
Reviewed-Content-Hash: design/gdd/run-flow.md 7844b6e031bd5275fc28d17434d83eee93f31e6b
Reviewed-Content-Hash: design/gdd/tools-and-gear.md ee731d0830a49d67bf7f40795b66671d0971bab2
Reviewed-Content-Hash: design/gdd/pack.md 8ee2e24194f02e0bff80ff7dcf83fb9c2bd8020a
Reviewed-Content-Hash: design/gdd/save-and-load.md 0f6f2eaa59e48d227fa19a1294e865cdd2b68f40
Reviewed-Content-Hash: design/gdd/run-hud.md 0e80ff8c561259a366a7e8a1619e4736a74c75a1

### Revision 3 — 2026-11-29 (not a review)
Every blocking item revised in the same side session, at the designer's standing approval (decisions 40 to 48):
- R10: a recipe's first craft counts as a first build for coverage (teal's is the better drill); the share tested in integers against Crafting's `min_amber_share`; removal refund added as a faucet; Session & Authority owns the abandoned-run clear.
- F4: yield price through refine-down (supply from the top of each family down), `H` 622 from Asteroid World's `H_ref`, real yields, shares and `storm_rate`, statuses (`computed`, `not_computed`, `unreachable`), `ceiling_runs` over Building's reference home with refine recipes left out, the one-off band per structure; worked example 0.832 runs; surplus 186.3 amber and 101.6 teal per attempt.
- R1, R2, R9, R13: later tiers tier-gated (goods follow ore's rule from Tier 2b, items may have worth from Full Vision, rule 5b for goods refining); the sale row covers every sellable.
- R6, R7: every operation names its container; takes need a world or sink destination and post their own ledger rows; results, requests of several operations and load placement defined; the ledger is per session, opening with loaded rows.
- Edge Cases: stash removal refused while not empty (Stash R9); abandoned run; highest-tier dominance accepted; place-and-remove laundering closed.
- Player Fantasy framing 3 restated as depth against risk; a Full Vision note on chits.
- Dependencies and Interactions brought up to date with the written docs; F5 counts overflow slots.
- Acceptance Criteria 2, 20, 21, 22, 27, 30, 31, 33 to 37, 40, 45 to 47 corrected; 49 to 54 added; traceability updated.
- Reported, not applied: at risk at launch and death only (Open Questions 16), tier-3 re-costing (19), Building's reference home (20), the cross-doc contract fixes (21), the "home needs" cue (22, scope), the best haul solo or crew tag (10, save schema).

Status In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: economy-designer, systems-designer, game-designer, qa-lead, creative-director (senior)
Blocking items: 7 | Recommended: 9
Summary: Fourth review, of revision 3 plus the cross-doc fixes and the twelve designer decisions, run in a fresh side session. The core design holds and every recomputed number is correct; nearly every blocker comes from the 2026-11-29 decision pass applying the salvage rule in R6 only (R7, R10, Edge Cases, Interactions and AC44/AC53 still destroyed unplaceable stacks, and salvage had no id, owner, refusal or cap rule). The one formula fault: F4 priced the better drill's re-make at better-drill yields, which a player who just lost it does not have (1.085 runs at basic-drill yields, above its band). Rulings: one load rule (salvage; removed-at-load for retired or unknown ids only); salvage a full container (id `salvage`, always Live, accepts nothing, Malformed as a cost source, split by `stack_max`); overflow slots only on carried containers; F4 yield sets `better` and `basic`; criteria for salvage and the home discard. Tier 3 with no home use stays report-only (game-designer's blocker overruled).
Prior verdict resolved: Yes for every revision-3 blocker; the new blockers come from the partial application of the 2026-11-29 decisions and the drill-state yields
Findings:
- [BLOCKING] Core Rules R7 / R10 / Edge Cases / Interactions: unplaceable stacks at load sent to the removed-at-load sink, against R6 and Save & Load R5 (salvage)
- [BLOCKING] Core Rules R4 / R6: salvage `accepts` "every kind but only by Save & Load" leaves `cant_go_there` undefined; no refusal for salvage as a cost source
- [BLOCKING] Core Rules R4 / States: salvage has no id, owner or life cycle; scale 1 breaks the cap rule for relocated stash stacks
- [BLOCKING] Edge Cases: the slots-lowered case contradicts itself (stashes are relocated; carried containers keep overflow slots)
- [BLOCKING] Formulas F4: yields assume the better drill; first builds and `per_death` re-makes are paid with the basic drill (better drill 1.085 runs, outside 0.5 to 1.0)
- [BLOCKING] Formulas F4 band table: an amber wall "about 0.15 runs" contradicts F4's max() (0.33 by yield)
- [BLOCKING] Acceptance Criteria 44, 53: assert the removed-at-load sink for unplaceable stacks; no criterion for salvage or the "Discarded at home" row
- [RECOMMENDED] Stale lines: R10 canister share "10 of 50", UI at-risk line (Open Questions 16 decided), bidirectional note, Open Questions 1 (102 teal), Open Questions 21 (Crafting's single target), header
- [RECOMMENDED] Core Rules R6 / R7: load placement order matches Save & Load ("first slot that takes it"); removed-at-load rows posted in the ledger's opening step
- [RECOMMENDED] Core Rules R2: amber "for repairing" is false (repair spends only valley materials)
- [RECOMMENDED] Formulas F4: surplus also as a share of each family's haul; an upper bound (home always repaired); one stash fills in about 28 runs
- [RECOMMENDED] Formulas F4 / Tuning Knobs: ceiling hours 2.5 to 7.5, not 4 to 8
- [RECOMMENDED] Core Rules R10 / Later-tier additions: Tier 1a gear tiers are first builds, not the lasting sink (decor at Full Vision); market purchase faucet row and a spread rule
- [RECOMMENDED] Acceptance Criteria 4, 19, 21, 22, 32, 33, 34, 37, 41, 51, 54: entries not printed text, injected `min_amber_share`, yield sets and a pinned `ceiling_runs`, at risk visible all run, fixed sequence, pinned goods, refund posts `p`
- [RECOMMENDED] Open Questions 20: Building's reference home a hard gate before Milestone B stories
- [RECOMMENDED] Report-only: tier 3 has no home use (Open Questions 19); at-risk worth versus price (Open Questions 23); "N in salvage" on cost displays; registry `container_worth` note; Asteroid World's 600
Note: the target is stamped at the reviewed version (before revision 4); the other files are stamped as read.
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 931cd72647354d81952dfd5a46ef4d683d9bbb3c
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/save-and-load.md c59223899868fca25982948d9f0c7989b31f6a15
Reviewed-Content-Hash: design/gdd/stash.md f792abfdd3ea568c45e5366be760c5c3aa98beb7
Reviewed-Content-Hash: design/gdd/pack.md bb9e23502ab5fdaae484b2cd3d74c95821d50b7e
Reviewed-Content-Hash: design/gdd/crafting.md 02b5585f29d47b4ad172dd108ea4a5ca26d7dc8e
Reviewed-Content-Hash: design/gdd/building.md 62361c5e2582f8abd94e18c4dfac756baa4e4650
Reviewed-Content-Hash: design/gdd/asteroid-world.md 34be58e2d0c0b75c058d3c7c308fb2d853df054d
Reviewed-Content-Hash: design/gdd/storms.md 7455822f41b6a2ef0c6e8cbb7fb4ee9c48aa78b7
Reviewed-Content-Hash: design/gdd/run-flow.md 409820afad4301bd05b04406a1bdb794569bfeff
Reviewed-Content-Hash: design/gdd/systems-index.md 86121883ae03e483277576a6e736adf874a14832

### Revision 4 — 2026-11-29 (not a review)
Every blocking item revised in the same side session, at the designer's standing approval (decisions 53 to 59):
- R4, R6, R7, R8, R10, States, Edge Cases, Interactions: one load rule (salvage for what cannot be placed, removed-at-load for retired or unknown ids, posted in the opening step); salvage a full container (fixed id, always Live, accepts nothing, Malformed as a cost source or in `Remove`, split by `stack_max`, slots close up, never cleared by storms); overflow slots only on carried containers.
- F4: `better` and `basic` yield sets; first builds and `per_death` costs at `basic`; the better drill 1.085 runs (reported to Crafting, Open Questions 24); amber wall 0.33 to 0.43 by yield; surplus as a share and an upper bound; ceiling hours; the pacing report prints the yield set, `H_ref` and Σ yield × worth.
- R2, R10, later tiers: amber repair claim removed; canister share corrected; lasting sink timing; market purchase faucet and spread rule; refund posts `p`.
- Stale lines and Open Questions 1, 18, 20, 21 updated; Open Questions 24 added.
- Acceptance Criteria 4, 19, 21, 22, 32, 33, 34, 37, 41, 44, 51, 53, 54 corrected; 55 (salvage) and 56 (home discard) added; traceability updated.
- Reported, not applied: Crafting re-costs the better drill and updates its tables; Stash R11's open question answered by R4; Save & Load R5 splits salvaged stacks by `stack_max` and uses the fixed id; registry notes; Asteroid World's 600; tier 3 with no home use (Open Questions 19).

Status In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review chosen by the designer to end the loop of full reviews; the freshness check reported the doc changed (revision 4), and the narrow scope was applied anyway. Only two questions decided the verdict: are the seven blockers of the fourth review resolved, and do the MVP rules contradict another doc or fail to build as written. All seven are resolved (one load rule with salvage, salvage a full container with fixed id, refusals and Malformed cases, overflow slots only on carried containers, `better` and `basic` yield sets with the amber wall at 0.33 to 0.43, criteria 44, 53, 55 and 56); the load and salvage rules match Save & Load R5 and Stash R11, and the better-drill cost matches Crafting.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Formulas F4 / Open Questions 1, 18: surplus example still used the old better-drill teal worth 165; fixed in this session to 145 (teal surplus 154.6, 71%; about 27 runs to fill a stash)
- [RECOMMENDED] Core Rules R4: the carried-tools row sat below the salvage paragraph, outside the containers table; moved into the table in this session
- [RECOMMENDED] Report-only, unchanged: tier 3 with no home use (Open Questions 19); Building's reference home a hard gate before Milestone B stories (Open Questions 20); registry `price_in_runs` note follows Crafting's re-cost
Note: the target is stamped after this session's fixes and status change.
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/save-and-load.md 540a9959201c6b877591c8ae32cdc49c7ab02baa
Reviewed-Content-Hash: design/gdd/stash.md 0005c5eb9bb8b71772b791b0e30a9fb5601f0b64
Reviewed-Content-Hash: design/gdd/crafting.md 2177b99f929f5b4bc6650c9668b4ddef2c1dda95
Reviewed-Content-Hash: design/gdd/building.md 65636a731fba0b4297b6b69f156834da3113c713

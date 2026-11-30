# Pack — Design Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, economy-designer, ux-designer, qa-lead, general-purpose (cross-doc audit), creative-director (senior)
Blocking items: 8 | Recommended: 14
Summary: The fantasy ("My fortune, on my back") and the core loop are sound and every number checks arithmetically. The doc had fallen behind its siblings: G's drop target contradicted Input, the escape check measured the wrong crossover and ignored Player Controller's gait-split and mid-fill requests, the glow had three definitions, several cited facts were stale (sink, close action, box fade, pickup pitch), overflow handling was inconsistent and many ACs were not testable as written. None of this needs a rethink. The home soft-lock and the at-risk readout are designer decisions.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Core Rules R5/R9: G target contradicted Input (selected slot in Run Pack); "last thing picked up" was false; the next-drop outline clashed with the selection.
- [BLOCKING] Formulas F4/F5: F4 ignored chase_time (real catch fill 0.70 to 0.78, not 0.58); F5's "0.49" should be 0.492; "Constraint: none" despite a 0.492 to 0.581 window; Player Controller's gait split and mid-fill target were unanswered.
- [BLOCKING] R7/F3: glow defined three ways (Pack slots with worth > 0, Economy worth, art bible); later-tier meals and chits would glow.
- [BLOCKING] R5/Edge Cases/R8/R9/Audio: stale facts: "not a sink" (Economy R10 row "Left in the world" is a sink); close is Pause / Back; the box fades when idle; pickup pitch is Economy's; drop should name TakeSlot; burrower key is Creature AI's move_speed_mps.
- [BLOCKING] F1/F3/Edge Cases: overflow slots inconsistent ("not counted" vs "capped"; G with overflow undefined; AC15 had no contents).
- [BLOCKING] Acceptance Criteria: no refusal codes (too_far, cant_drop_here); AC1 tested Add, which is never refused; no no_room pick-up AC; no range edges; AC6 ledger order wrong; no Frozen or R10 AC.
- [BLOCKING] Edge Cases: home soft-lock (full pack, no stash) undocumented.
- [BLOCKING] UI/Game Feel: drops unnamed while the pack box is faded.
- [RECOMMENDED] R5: G with the panel closed drops the lowest-worth slot (creative director's adjudication; game-designer).
- [RECOMMENDED] R4: pick-up targeting in clutter and a regrab grace for accidental drops (ux-designer).
- [RECOMMENDED] Visual/Audio: solid vs hollow segments so worth-0 reads by shape (ux-designer).
- [RECOMMENDED] R2/R3: missing Stash Unpack, Building refund, Save & Load removed-at-load, Farming.
- [RECOMMENDED] R11: full cue, canister launch check, published state, dead-pack visual pointed to their owners.
- [RECOMMENDED] Dependencies: table stale (all downstream docs exist); OQ2 resolved; OQ7 half resolved.
- [RECOMMENDED] F5: state its ideal-sprint scope (ramp, dodge, Hunter Escalation); name who runs F4 to F6 and when.
- [RECOMMENDED] F4: boundary order; the registry's [0, 1] range is wrong.
- [RECOMMENDED] Edge Cases: panel open while chased; quit during extraction; launch with last run's haul still in the pack.
- [RECOMMENDED] OQ: weight vs oxygen not modelled (game-designer).
- [RECOMMENDED] OQ: at risk all run vs launch prompt and death screen (Economy OQ16).
- [RECOMMENDED] OQ: worth-based glow for co-op (game-designer, deferred by the creative director).
- [RECOMMENDED] Decisions: numbering out of order.
- [RECOMMENDED] ACs: tolerances, measurement methods, warning paths, the save round-trip, the Eat AC (qa-lead).
Specialist disagreements and adjudication (creative director):
- G target: lowest-worth (game-designer) vs last filled (doc, Input's summary) → lowest-worth with the panel closed; selected slot with it open.
- Glow: ore-slot count (economy-designer) vs worth (game-designer) → ore-slot count for the MVP; worth deferred to co-op (OQ5).
- Danger mark on the box (game-designer) vs Game Feel "weight in the legs" → declined; revisit at the first playtest (OQ11).
- Home soft-lock: starter stash recommended over build-from-spot or a home discard; designer decision (OQ1).
Reviewed-Content-Hash: design/gdd/pack.md 8ee2e24194f02e0bff80ff7dcf83fb9c2bd8020a
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 413a800616c081d8bfab12e5e03521b896c003a3
Reviewed-Content-Hash: design/gdd/input.md c248bb4725be3ec34eda9bfa11cfa1cebe99b495
Reviewed-Content-Hash: design/gdd/player-controller.md dcb8b6eff049d9e5ccaeb0fe1b730a8b9441c6cc
Reviewed-Content-Hash: design/gdd/creature-ai.md d4d36f1271cab701f2bd736de3c66dac0ca84240
Reviewed-Content-Hash: design/gdd/run-flow.md 92ee59d5f3c9a28125fbbf903f18e91defa6212d
Reviewed-Content-Hash: design/gdd/stash.md c27886ab9f8e4337b512c4f610e38627087d225e
Reviewed-Content-Hash: design/gdd/run-hud.md 0e80ff8c561259a366a7e8a1619e4736a74c75a1
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md 08531e2c8175021401b5468060182876b1c39337
Reviewed-Content-Hash: design/gdd/save-and-load.md 7e367877143053a5c5a562f9837fe4ec27b52dc0
Reviewed-Content-Hash: design/gdd/building.md 69e5c5bca60528b9e4e0b07a40052d5bdd75bba7
Reviewed-Content-Hash: design/gdd/oxygen.md f4f03a67dfbe5260599e664821be26c00bcb3e6f
Reviewed-Content-Hash: design/gdd/farming.md e0f6d8ec03567ac75bbae4a8d0b1582e5c1d8846
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 117b1fd0a0193a758df0479c8cf512c1c7fd900d
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md 926d67e97e5d1428fc834cb5f75a79a09673d1aa
Reviewed-Content-Hash: design/gdd/session-and-authority.md c3093ff8cf716fd43d743301def4d1f12fc0220f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 2a5b17e69d05a6cedfbcdd3c3a5e22d11249bc5a
Reviewed-Content-Hash: design/gdd/mining.md a07f8b5322f1eec8848e0470d4fa479d11e88391
Reviewed-Content-Hash: design/gdd/gathering.md 225eb84fdc21de8de66ef1d8e37b68bf09c4923e
Reviewed-Content-Hash: design/gdd/crafting.md 6955747dd182c29dd8b8b33ec2b7fa40bd1b0c70
Reviewed-Content-Hash: design/gdd/asteroid-world.md 6cc2c86269342fa637b64add2b07b8ab19642174
Reviewed-Content-Hash: design/gdd/home-valley.md 311d6647b0d28c792061af43e544a600ac6db5b7
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Reviewed-Content-Hash: design/art/art-bible.md fef7cdd5f6ef0b5d0600d2913c5435ce46cb89b2
Note: the pack.md hash is the committed version that was reviewed (HEAD), not the revision below. The sibling docs are stamped at their working copies on 2026-11-29; other review sessions were running in the same folder at the time.

### Revision 1 — 2026-11-29 (not a review)
Under the designer's standing approval, the same side session revised every blocking item that could be fixed inside pack.md, taking the creative director's adjudications:
- **R5/R9:** G with the panel closed drops the drop target: overflow first, then the lowest worth per unit, with items last and ties going to the highest index. With the panel open, G drops the selected slot, and the selection opens on the drop target. There is a single highlight. Drop uses TakeSlot. Every drop is named on Run HUD's feedback line. Units still loose at scene end go to the left-in-the-world sink. Closing uses Pause / Back.
- **R4:** pick-up targets the unit nearest the crosshair ray, and for `drop_regrab_s` (3 s, new knob) the unit just dropped is targeted first. Refusals use the codes `too_far` (new) and `no_room`, and the range is inclusive. `cant_drop_here` is a new code.
- **R6/F2:** the slow is split by gait. `full_pack_slow` 0.5 stays as the sprint slow and `full_pack_walk_slow` 0.3 is new. The pack-load interface returns both.
- **R7/F3:** the glow counts ore slots, and overflow slots are excluded from F1 and F3.
- **R8:** the box shows its values while it is visible (it fades when idle). At risk is marked provisional (Economy OQ16). At home the box shows worth and fill only.
- **R2/R3:** added Unpack, the Building refund, items Save & Load removes at load, and the note that extraction adds nothing. R11 (new) points to the full cue, the canister launch check, published state, the dodge-at-full rule and the dead-pack visual.
- **Formulas:**
  - F4a is the long-race crossover.
  - F4b, the catch fill at `aggro_m` and at 10 m, is new; warnings are ordered and the boundaries are stated.
  - F5 uses 0.492, covers the mid-fill target (11.4 s) and states its scope.
  - F6, gait order, is new.
  - Ownership of the validation runs is stated.
  - The mapping from Creature AI key names is stated.
- **Edge Cases:** added the soft-lock, overflow with G, accidental G, chased with the panel open, Tab while a stash is open, crash during extraction, launching with last run's haul, meals, and two degenerate strategies.
- **Other sections:**
  - The Dependencies, Tuning Knobs and Cross-References sections were refreshed (new knobs and constraints).
  - The Visual/Audio and UI sections were reworked: solid and hollow segments, the per-piece pitch is now Economy's and Pack owns a fullness layer, and the box is defined per context.
- **Acceptance Criteria:** rewritten as 40 criteria, using reason codes, tolerances, edges and warning paths.
- **Open Questions and decisions:** OQ1 is rewritten with options, OQ2 is closed, OQ5 to OQ12 are new or updated, and the decisions are renumbered 1 to 14.

The header Status reads In Review. A fresh-session `/design-review` decides Approved. Fixes in other docs and designer decisions are reported to the orchestrating session, not applied here.

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, economy-designer, ux-designer, qa-lead, creative-director (senior)
Blocking items: 12 | Recommended: 12
Summary: Re-review after Revision 1. The design holds and "Sixteen choices" comes through; what remained was a doc that disagreed with itself and some wrong numbers. The designer's home Discard was only half integrated (Summary, R3, States, Interactions, an Edge Case still calling the soft-lock unresolved), drop at home could never reach `cant_drop_here` (Session & Authority refuses it Wrong place first), the regrab grace broke the core swap, F4's "always caught" was false and its first-warning-only rule hid failures, F6 capped the sprint slow at 0.571 (not 0.581), F5's ramp sign was reversed, and the removed-at-load rule contradicted Save & Load's salvage crate. None needs a redesign.
Prior verdict resolved: Partly. All eight prior blockers were addressed by Revision 1; the new blockers came from the designer decisions applied since (Discard) and from a deeper formula and AC pass.
Findings:
- [BLOCKING] Summary, Tensions, Decision 4, R3, States, Interactions, Cross-Refs: Discard (R5a) missing; at home the pack "empties only into a stash or by spending".
- [BLOCKING] Edge Cases: "comes home with a full pack and owns no stash (review)" said the soft-lock was unresolved, contradicting R5a and Open Question 1 (Done).
- [BLOCKING] R5, AC14: drop at home is a run action refused Wrong place by Session & Authority R5, so `cant_drop_here` could never fire; Discard is not in its home-action row (cross-doc).
- [BLOCKING] R4: the regrab grace targeted the just-dropped unit over the rich piece under the crosshair, breaking the swap.
- [BLOCKING] R2: removed-at-load items "lost if the pack is full" contradicted Save & Load R5 (salvage crate, never destroyed); salvage → pack missing as a way in.
- [BLOCKING] F4: warning 1 "always caught" false when the chase times out first (6.5 vs 6.2: 33 s > 16 s); "first that applies is reported" hid second failures.
- [BLOCKING] Tuning Knobs, Constraints: F6 caps `full_pack_slow` below 0.571 at walk slow 0.3; the window is 0.492 to 0.571, not 0.581.
- [BLOCKING] R5a, UI: no feedback for Discard at home (Run HUD's line is run-only); Discard focus and mis-click safety undefined.
- [BLOCKING] AC37: expected warning sets incomplete (0.45, 0.6, 0, burrower 6.5).
- [BLOCKING] AC31: no reason codes; panel close mixed in.
- [BLOCKING] AC12, AC16, AC30: no fixture, no measurable pass, untestable "never reorders".
- [BLOCKING] Acceptance Criteria: no AC for the box's drop-target line or R4's height limit.
- [RECOMMENDED] F5: ramp sign reversed (starting from rest shortens `t_caught`, about 7.5 s; `t_gain` about 5.8 s).
- [RECOMMENDED] F4/F5: rule 4 is F5's mid-fill test; state the pairing and the 0.468 bound.
- [RECOMMENDED] R6: slow for Sneak, Block and off-axis sprint unnamed.
- [RECOMMENDED] R5, R5a: drop-target key order (items last before worth) and goods; duplicate stacks interchangeable; refusal order for Pack's codes.
- [RECOMMENDED] R8: at risk equal to worth is noise; the re-make label crowds the box.
- [RECOMMENDED] R9: a resting cursor could retarget G; the overflow row needs a non-colour mark.
- [RECOMMENDED] Edge Cases: canister soft-lock (more than `canister_carry` canisters, full pack, no stash).
- [RECOMMENDED] Tuning Knobs: walk-slow thresholds (0.184; glob dodge above 0.536).
- [RECOMMENDED] Dependencies: downstream table stale (Building, Tools & Gear, Farming and Game Data & Tuning are now current).
- [RECOMMENDED] Open Question 7: the F5 and F6 margins are thin.
- [RECOMMENDED] ACs: R11 publish, re-make label, AC35 split, AC8 injected clock, AC32 summed count, panel close, last-run haul, Use Canister in AC28, greyscale in AC38, UI story types.
- [RECOMMENDED] Registry (cross-doc): `escape_crossover_fill` notes warn "outside 0.5 to 0.95"; `move_target_speed`, `asteroid_walk_back` and `glob_dodge` still use `full_pack_slow` for walking.
Specialist disagreements and adjudication (creative director):
- Regrab grace: keep it, but the crosshair wins (5° cone, new knob), rather than drop it.
- Discard: own button, no confirmation, with the UX conditions (focus, message line, G and Alternate Click never trigger it).
- At risk: shown only while it differs from worth (presentation only; the designer's "all run" stands).
- Canister soft-lock: must be fixed, preferably by Oxygen or Crafting capping canisters at home; that is another doc, so it is Open Question 13 here.
- F4: report every warning, not the first.
Reviewed-Content-Hash: design/gdd/pack.md bb9e23502ab5fdaae484b2cd3d74c95821d50b7e
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 8664f4f4dbdbd727b4352c77dae3bbba2c14239e
Reviewed-Content-Hash: design/gdd/input.md 82f87971d6c90c60a050e5f510633edd1019c4c3
Reviewed-Content-Hash: design/gdd/player-controller.md 4f794d8069cd024f38d670e6b862a40b5823e113
Reviewed-Content-Hash: design/gdd/creature-ai.md 5acc6753e075d983506018f32681238c6a37716d
Reviewed-Content-Hash: design/gdd/run-flow.md 409820afad4301bd05b04406a1bdb794569bfeff
Reviewed-Content-Hash: design/gdd/stash.md f792abfdd3ea568c45e5366be760c5c3aa98beb7
Reviewed-Content-Hash: design/gdd/run-hud.md d3de389a6cf0f0b50c1679bcfdb12ee9ccdf4103
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md f073a861d32476783d3e5897064dd54227ea7afd
Reviewed-Content-Hash: design/gdd/save-and-load.md fa35404162336568123f4dc346ff9332a5914a26
Reviewed-Content-Hash: design/gdd/building.md 62361c5e2582f8abd94e18c4dfac756baa4e4650
Reviewed-Content-Hash: design/gdd/oxygen.md f4f03a67dfbe5260599e664821be26c00bcb3e6f
Reviewed-Content-Hash: design/gdd/farming.md f5e36fb976c39bd72619b4e91ad6cad5196c91ab
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 7e1f18a92e1f2fbd4055e75b3129695edb3bcdac
Reviewed-Content-Hash: design/gdd/session-and-authority.md bbada129d122c4c6b118afba79b2dd75655b4a0d
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md fdd1c85fdd6b18be2d8d71dc8045dec81a61d55d
Reviewed-Content-Hash: design/gdd/crafting.md 02b5585f29d47b4ad172dd108ea4a5ca26d7dc8e
Reviewed-Content-Hash: design/gdd/first-run-guidance.md 7e2108a7b499bebfa9f4ed79d86dfda79c39b5e8
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Note: the pack.md hash is the committed version that was reviewed (HEAD a4297a9), not the revision below. Sibling docs are stamped at their working copies on 2026-11-29; other review sessions were running in the same folder.

### Revision 2 — 2026-11-29 (not a review)
Under the designer's standing approval, this session applied every fix that lives inside pack.md, taking the creative director's adjudications:
- **Discard integrated:** the Summary, Tensions row, R3, States, Interactions, Upstream, Cross-References and Decision 4 now include it. R5a now covers the session (a home action; Wrong place on a run), `not_enough` on an empty slot, the refusal order, message-line feedback, and button focus and safety. The stale soft-lock edge case is removed and the live one cites First Run Guidance G5.
- **Drop at home:** refused by the session's Wrong place, with "Put it in a stash" on Home HUD's feedback line. `cant_drop_here` is retired.
- **R4:** the regrab grace applies only with no other loose unit within `drop_regrab_cone_deg` (5°, new knob); the feedback adds ", E to take back".
- **R2:** removed-at-load overflow goes to the `salvage` crate, never destroyed; salvage → pack is added as a way in.
- **R5:** the drop-target keys are written in order and duplicates are interchangeable.
- **R6:** every non-sprint gait uses the walk slow.
- **R8:** at risk is shown only while it differs from worth; the re-make label moves to the panel.
- **R9:** a resting pointer never takes the selection; the overflow row is labelled "Over capacity" with dashed slots.
- **Formulas:**
  - F4 reports every warning; rule 1 is split into 1a and 1b. Rule 4 and 1b carry F5's paired results; the 0.468 bound and the `d / chase_time` boundary are stated.
  - F5's ramp effect is corrected (about 7.5 s and 5.8 s).
  - The Tuning window is now 0.492 to 0.571, with walk-slow thresholds 0.184 and 0.536.
- **Edge Cases:** the canister soft-lock (Open Question 13, new) and Discard while a stash panel is open.
- **Dependencies:** the downstream table is refreshed; stale cross-doc text is noted.
- **Acceptance Criteria:**
  - Revised: 5, 8, 12, 14, 16, 17, 26, 28, 30, 31, 32, 35, 37, 38, 41 and 42.
  - Added: 31b, 35b and 43 to 49 (drop-target line, R11 publish, panel close, last-run haul, at-risk line, discard-then-gather, regrab cone).
- **Open Question 7** gains the thin-margin notes; **Decisions** 16 to 20 are added.

The header Status still reads In Review. A fresh-session `/design-review` decides Approved. The cross-doc fixes and the designer question (Open Question 13) go to the orchestrating session; they are not applied here.

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 2
Summary: Narrow re-review with two questions: are the prior entry's 12 blockers resolved, and does any MVP rule contradict another doc or prove unbuildable? All 12 are resolved in the doc (Discard integrated with surplus canisters, drop at home is the session's Wrong place, regrab cone, salvage, F4 reports every warning with 1a/1b, F6 window 0.492 to 0.571, AC31/37/12/16/30 rewritten, AC43 and AC5's height limit). Cross-doc checks against Session & Authority (discard in the home-action row), Economy R10 (surplus canisters row), Oxygen (`canister_carry` 2), Run Flow (launch refusal), Home HUD, Player Controller and Game Data & Tuning found no contradiction. The freshness check reported the doc CHANGED, which the skill treats as a full review; this run kept the designer's narrow scope.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Tensions row and Decision 4: said Discard was rock and sticks only; fixed in this pass to include surplus canisters (Decision 21).
- [RECOMMENDED] Cross-doc (Input, Drop Item row): still says Pack's home Discard is "rock and sticks only"; should add surplus canisters (Pack R5a, Decision 21). Not edited here.
Reviewed-Content-Hash: design/gdd/pack.md fc33dcb5fba0a173d08ea5fa26bdeba74cf64966
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/oxygen.md d08c95e4d2f47cdb405a1ce5ae7542ecd8e086ba
Reviewed-Content-Hash: design/gdd/input.md 33f47376bcbfcaa561cd2835b681cf061129d3f3
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md b36161c15fc3e1b0df1de564aed11c27e69871f1
Reviewed-Content-Hash: design/gdd/run-flow.md 4e606018f567fb2e6fbcc104625b3ddd82f143f1
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 4583c9b9302e41befe16c48443e478c2d086b240
Note: the pack.md header Status is set to Approved; systems-index.md is left to the orchestrating session.

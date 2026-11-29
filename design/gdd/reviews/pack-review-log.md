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

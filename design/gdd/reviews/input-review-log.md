# Review Log: Input

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: ux-designer, accessibility-specialist, unity-specialist, qa-lead, game-designer, creative-director (senior)
Blocking items: 9 | Recommended: 12
Summary: The context-map structure is good, but the failures were concrete: Escape and P were bound to two actions in one context against the doc's own rule, opening the pack on a run froze the player while creatures hunt, the re-press rule also stopped Move, scroll handling lost input and wrapped wrongly, and building and panels could not be done without a mouse. Rulings: Pause / Back is one context-dependent action with Escape reserved; the run pack is non-modal; Drop Item added; fresh presses for buttons only; Space left unbound for a future Jump; the tap-or-hold timer cut; the whole MVP keyboard-playable; the missing rebinding screen in the MVP recorded as a gap.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Core Rules R2 / R7: Escape (and P) double-bound to Pause / Back, Close Panel and Cancel; Close Panel defaults do not follow rebinding
- [BLOCKING] Core Rules R4: the pack panel on a run kills Move and Use Canister while creatures hunt
- [BLOCKING] Core Rules R2: no Drop Item action, which the full-pack decision needs
- [BLOCKING] Core Rules R5: the re-press rule also stops Move after a wait or panel
- [BLOCKING] Formulas F5: no remainder (the engine keeps none), negative wrap broken in C#, no sign convention, notch size unresolved
- [BLOCKING] Core Rules R2 / R4: keyboard-only gaps (Place and Cycle Piece mouse-only, panels mouse-only, quick-move a chord, cursor capture needs a click)
- [BLOCKING] Core Rules R10: the UI module's default actions let a gamepad move menus in the MVP
- [BLOCKING] Core Rules R5 / R3: buttons must not fire on a key already held; Move resumes; same-frame delivery needs frame-update processing
- [BLOCKING] Acceptance Criteria: AC1 cannot pass, AC18 misses negative wrap, undesigned dependencies not provisional, AC9 mistyped, AC13 tests nothing, AC14 wall-clock; several rules and edge cases uncovered
- [RECOMMENDED] Core Rules R9 / F1: no action uses tap versus hold; cut F1
- [RECOMMENDED] Core Rules R2: Space as Use Tool collides with a future Jump
- [RECOMMENDED] Formulas F4: mouse delta is raw device counts, not pixels; retune `look_sens`; discard the first delta after capture
- [RECOMMENDED] Edge Cases: cursor-lock loss has no event; poll it; the capture click must not fire Use Tool
- [RECOMMENDED] Edge Cases: a missing mouse side button cannot be detected; fall back only on unresolvable paths or a parse failure
- [RECOMMENDED] UI Requirements: hint strip per context; quiet feedback for refusals and dropped presses
- [RECOMMENDED] Core Rules R4: Frozen closes open panels
- [RECOMMENDED] Core Rules R7: Escape reserved, P removable, Enter always Confirm, each Move direction rebindable
- [RECOMMENDED] Core Rules R8: keyboard look speed setting; invert covers the arrow keys
- [RECOMMENDED] Open Questions: rebinding screen only at Vertical Slice as a recorded gap
- [RECOMMENDED] Open Questions: hold-duration multiplier, split sensitivity, toggle restore, one-handed preset (Alpha)
- [RECOMMENDED] Open Questions: hammer repair versus build mode (Building)
Reviewed-Content-Hash: design/gdd/input.md f385068b2c3dd573b538fb000c6f5d9a794ed947
Reviewed-Content-Hash: design/registry/entities.yaml 91b6aada4b259dfb9ce48d8a77908f108897d523
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 22b2414d61b302121046b75b87f54d25e342a7ba
Reviewed-Content-Hash: design/gdd/session-and-authority.md f37a68281a0fd4afd3cb7fba25e689512daff35a
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Note: the target's hash stamps the document as reviewed (before revision 1); Game Data & Tuning and Session & Authority are stamped at their revised versions.

### Revision 1 — 2026-11-28 (not a review)
Every blocking item revised in the same side session, at the designer's standing approval: Pause / Back with a per-context table, Escape and Enter reserved, panels close on their opening action; a Run Pack context that keeps Move, Sprint and Use Canister live; Drop Item; Navigate, Confirm and Quick Move in panels, Place on F, Cycle Piece on `[` `]`, Space unbound; R5 limited to buttons with Move resuming; R11 cursor capture; F1 and `hold_threshold_s` removed; F5 with its own remainder, sign convention and safe wrap; F4 in raw counts; keyboard-and-mouse-only UI scheme; acceptance criteria rewritten (30, with a traceability table). The CD rulings are decisions 9 to 18. Status In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: ux-designer, accessibility-specialist, unity-specialist, qa-lead, game-designer, creative-director (senior)
Blocking items: 13 | Recommended: 17
Summary: Re-review of revision 1. Most first-review blockers are resolved, but the context model still contradicts itself. Left Shift does two things in Run Pack, panels close on actions that are not live there, and Build both leaves build mode and opens panels. The toggled-sprint reset fights the Run Pack edge case, and Frozen and pause disagree with Session & Authority's frozen flag. Keyboard-only play has no way to drop a chosen stack on a run, and the R8 settings have no player-facing screen in the MVP. Rulings: Quick Move and its chord leave Run Pack; Open Pack and Interact are close-only in panels; no panels from Build; Drop Item (G) acts on the selected slot in Run Pack; a Locomotion group keeps Move and Sprint live; Frozen is S&A's published flag, cited, not restated; Input owns a fresh-press latch and the busy-cue event (the HUD owns how it looks); `[` and `]` become Next/Previous Piece buttons; ClearToggle for Player Controller; the Remove Piece hold is capped at 1.0 s with a release grace. The MVP Controls page is a scope change left to the designer; the alternative that changes no scope (Open Question 6 widened) is written.
Prior verdict resolved: Partly (4 of 9 fully; Close Panel, Drop Item, keyboard-only and the AC items partly)
Findings:
- [BLOCKING] Core Rules R2 / R7: Left Shift bound to Sprint and to the Quick Move chord in Run Pack; the conflict rule does not count modifiers
- [BLOCKING] Core Rules R2 / R4: panels close on Open Pack and Interact, which are not live in Panel or Run Pack
- [BLOCKING] Core Rules R2 / States / Edge Cases: Build → Panel contradicts "Interact leaves build mode"
- [BLOCKING] Core Rules R2: no keyboard drop of a chosen stack on a run; Drop Item wording disagrees with Pack R5
- [BLOCKING] Core Rules R5 / R8: toggled Sprint resets on every context change, against AC4 and the Run Pack edge case; held Sprint drops when the action map changes
- [BLOCKING] Core Rules R4 / Pause table: Frozen restates S&A's states and opens a pause menu where S&A cannot pause
- [BLOCKING] Core Rules R5 / UI Requirements 6: the busy cue can never trigger
- [BLOCKING] Core Rules R8 / Open Questions 6: R8 settings unreachable in the MVP; only rebinding recorded as a gap
- [BLOCKING] Core Rules R5: a key held across a focus return may read as a fresh press; Input needs its own latch
- [BLOCKING] Core Rules R2 / F5: `[` and `]` on an Axis 1D action step every frame while held
- [BLOCKING] Core Rules R11: cursor-lock-loss detection may never fire on Windows
- [BLOCKING] Core Rules R8: Player Controller's ClearToggle(action) is not defined here
- [BLOCKING] Acceptance Criteria 9: the GIVEN says On Foot and should say Build
- [RECOMMENDED] Core Rules R7: a binding belongs to an action and is checked in every context that has that action
- [RECOMMENDED] Open Questions 1 and 4: close (no jump; Pack R9 answers the panel actions)
- [RECOMMENDED] Dependencies: Pack and Player Controller rows stale
- [RECOMMENDED] Acceptance Criteria 8, 12, 16, 17, 25: provisional marks
- [RECOMMENDED] Acceptance Criteria 2, 20, 23, 24: AC2 gets the full lint list; AC20 bans tap and hold interactions; AC23 uses exact 0.25-notch steps; AC24 counts frames
- [RECOMMENDED] Formulas F5: set the scroll delta behaviour explicitly, give the sign of the engine's value, use an exact ±0.999 clamp
- [RECOMMENDED] Core Rules R2: no key auto-repeat for Navigate in the MVP
- [RECOMMENDED] Core Rules R7: only the main Enter key is reserved
- [RECOMMENDED] UI Requirements 1: the hint strip hides actions that do not apply in the current place
- [RECOMMENDED] UI Requirements 6: how refusals look belongs to the HUDs (drop "not a toast")
- [RECOMMENDED] Core Rules R4: Turn unavailable in Run Pack, recorded as a pillar tension
- [RECOMMENDED] Formulas F2: Remove Piece hold capped at 1.0 s, with a release-grace knob
- [RECOMMENDED] Open Questions: rebinding mechanics; binding mask and default action sources; F4 delta units added to the input spike
- [RECOMMENDED] Open Questions: sibling drift reported to the owners (pack.md "Close Panel" and drop wording, player-controller.md `rad_per_px`, S&A "Not written")
- [RECOMMENDED] Core Rules R2: Build Mode is not an S&A intent class (not taken up in revision 2)
- [RECOMMENDED] UI Requirements 6: a UI criterion for how the busy cue looks (left to the HUD specs)
Reviewed-Content-Hash: design/gdd/input.md 6c2d7fb845c3742dc665e7b98075adc21ce5afcd
Reviewed-Content-Hash: design/registry/entities.yaml dba2667d949f768cd92c4d8899f79aae6e9e338c
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 325fb9e5944896335f807db6ead897452855076d
Reviewed-Content-Hash: design/gdd/session-and-authority.md db413ee6b2babe3ac9300429bc1bfce4920f726a
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/pack.md 17efe87b9d5bf2e236506c4e61a72b36cf6c49d5
Reviewed-Content-Hash: design/gdd/player-controller.md f6183f18447fc4afa4f458fe1db828bd49dc9f8a
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Note: the input.md hash stamps the version that was reviewed (revision 1, before revision 2). Game Data & Tuning, Session & Authority, Player Controller and the registry are stamped at uncommitted working copies that another session was revising at the time. This review ran in the claude/trusting-euler-6drhcf side session; the parallel session took Game Data & Tuning and Session & Authority.

### Revision 2 — 2026-11-28 (not a review)
Every blocking item was revised in the same side session, under the designer's standing approval:
- Quick Move is Panel-only, and modifiers count in binding conflicts.
- Open Pack and Interact are close-only in panels.
- No panels open from Build.
- Drop Item (G) drops the selected slot in Run Pack and is Alternate Click's keyboard default.
- A Locomotion group keeps Move and Sprint live; a toggled Sprint resets only on Panel, Menu or Frozen.
- Frozen cites S&A's frozen flag, and pause works only where S&A allows Paused.
- A fresh-press latch, and a press that captures the cursor never fires an action.
- The busy-cue event, with `busy_cue_interval_s`.
- Next/Previous Piece buttons.
- Focus replaces lock-loss detection until a spike settles it.
- ClearToggle.
- Remove Piece hold of 0.2 to 1.0 s, with `hold_release_grace_s`.
- Open Question 6 widened to all five R8 settings; the MVP Controls page is recorded as awaiting the designer (scope change).
- Acceptance criteria 31 to 39 added and the traceability table corrected.

The CD rulings are decisions 19 to 32. Status In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, ux-designer (accessibility lens), unity-specialist, qa-lead, creative-director (senior)
Blocking items: 11 | Recommended: 24
Summary: Third review, of revision 2 plus the 2026-11-29 later-tier additions. The MVP rules (R1 to R10, F2 to F5) held up. Two things failed: the later-tier section was added without being reconciled with the existing rules, and the doc had drifted from Accessibility & Options and from Menus & Settings R4, which now gives the MVP an Options page with mouse sensitivity. In the later-tier section, Sneak was On Foot only, so opening the pack silently ended a sneak; "last pressed wins" was undefined on release; Melee's heavy strike was a tap-or-hold key that R9 bans; and the gamepad defaults collided with A&O R9. Rulings a to k were applied in revision 3. Action-map structure and package settings were downgraded to the input ADR or first story.
Prior verdict resolved: Yes for the second review's 13 blockers (no regressions found); new blockers come from the later-tier additions and sibling docs written since
Findings:
- [BLOCKING] Later-tier additions: Sneak On Foot only; opening Run Pack drops a sneak near wardens
- [BLOCKING] Later-tier additions / R4 / R8: Sprint-Sneak "last pressed wins" undefined on release; no Sneak toggle, R5 reset or ClearToggle; "Locomotion group" used in two senses
- [BLOCKING] R9: Melee's heavy strike (held at release) is a delayed tap-or-hold; Use Tool toggle with a weapon undefined; Melee missing as Use Tool owner
- [BLOCKING] Later-tier additions: gamepad defaults collide with A&O R9 (Dodge on B = Back; Sneak on L3 = Sprint); Block's "weapon equipped" context is an owner refusal; Space still "reserved for Jump" in R2, OQ1, decision 13
- [BLOCKING] F2 / R9: A&O hold multiplier (hold_eff_s up to 3.0 s) not applied; AC19 contradicts it
- [BLOCKING] R9: A&O arm-then-confirm has no armed state, timer owner or disarm rule in Input
- [BLOCKING] R2 / F4 / R5: A&O gather repeat, split sensitivity and restore toggles not reflected; restoring Use Tool breaks R5's safety rule
- [BLOCKING] R8 / R7 / UI Req 3 / OQ6: stale against Menus & Settings R4 (MVP Options page with mouse sensitivity)
- [BLOCKING] R1 / R5 / R2: listeners must read Input's snapshot; hold-mode Sprint must resume after Frozen or a menu; the Quick Move chord cannot suppress Click
- [BLOCKING] Acceptance Criteria: no criteria for Sneak, Block, Dodge, A&O rules, swap or reset; AC5 not runnable; AC17 and AC19 contradicted; traceability omits the later-tier section
- [BLOCKING] Dependencies: Downstream table says "Not written" for 13 written docs; Melee and Stealth missing
- [RECOMMENDED] Unity implementation notes: action maps by group, UI module repeat and cancel, device restriction, background and Editor behaviour, execution order, scroll read, stable binding IDs (moved to OQ15)
- [RECOMMENDED] R7: named default sets for the one-handed layouts; Escape in Menu through Pause / Back only (applied)
- [RECOMMENDED] F4: raw counts unverified on Windows; no frame-time factor; no mouse look before capture (applied)
- [RECOMMENDED] Block toggle and keyboard alternate; combat press buffering; parry timestamps; Space habit at home (partly applied: owner buffering, frame time in snapshot, refusal at home; rest requested in OQ14)
- [RECOMMENDED] MVP Options page: add invert and the Sprint and Use Tool toggles (advisory request, OQ6)
- [RECOMMENDED] Unbound state for essential actions; Sticky Keys prompt; hint strip showing modes and last-used device; press-again cue; busy event naming the wait (not applied; for the Vertical Slice rebinding and HUD work)
- [RECOMMENDED] Acceptance Criteria: provisional marks on written docs, AC6, AC7, AC2, AC8, AC11, AC24, AC25, AC36, AC38, AC39, AC1 matrix, uncovered rules (most applied: 2, 7, 8, 13, 16, 22, 25, 36, 38, 39; AC1, AC6, AC11, AC24 and the Menu → previous and Frozen → Build states still open)
Reviewed-Content-Hash: design/gdd/input.md b8760c4a65157b889b92f40fbd1202780114a95a
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md fe7ff0992dfe5fac581e7e67e9c3a0270c8de7bd
Reviewed-Content-Hash: design/gdd/menus-and-settings.md a4737320124ed50f1c1e86eaa4f27e5b79f15c49
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md 781dc09378dd6119b44fcd3aff14ce7ed9ce3338
Reviewed-Content-Hash: design/gdd/stealth-and-guard-ai.md 41916bd4f9b7670e837723c2e2182239544d9db6
Reviewed-Content-Hash: design/gdd/player-controller.md 8e8294e3abdd37f5400fcb2aa10258a81cbcb430
Reviewed-Content-Hash: design/gdd/pack.md 8ee2e24194f02e0bff80ff7dcf83fb9c2bd8020a
Reviewed-Content-Hash: design/gdd/tools-and-gear.md ee731d0830a49d67bf7f40795b66671d0971bab2
Note: the input.md hash is the committed version that was reviewed (HEAD, revision 2 plus the later-tier additions), not revision 3. The sibling docs are stamped at their working copies on 2026-11-29; other review sessions were running in the same folder.

### Revision 3 — 2026-11-29 (not a review)
Every blocking item was revised in the same side session, under the designer's standing approval (CD rulings a to k, decisions 33 to 43):
- Sneak joined the Locomotion group. Sprint and Sneak became mutually exclusive modes with hand-over on release. Sneak got a toggle setting, R5's reset and ClearToggle.
- Charge actions were added to R9 (the press acts at once, the hold changes the result), and Melee was added as a Use Tool owner.
- The gamepad defaults were removed from the later-tier table. Block's context became On Foot. Space is Dodge from Tier 3.
- F2 now times hold_eff_s. Input owns the arm-then-confirm state and its timer. Input never repeats a press but reports Interact as held. F4 now takes m_x and m_y. Restore toggles cover Sprint and Sneak only.
- R8 and OQ6 were updated to Menus & Settings R4.
- Listeners read Input's snapshot (R1). Hold-mode Sprint resumes after a wait. Quick Move became a shift-click that the panel reads.
- In the acceptance criteria, AC5 was rewritten, ACs 40 to 46 were added, provisional marks were removed where the docs now exist, and the traceability table was extended.
- The Downstream table and the bidirectional check were refreshed.

Requests to other owners are in OQ14 and implementation notes in OQ15. Status In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, ux-designer (accessibility lens), unity-specialist, qa-lead, creative-director (senior)
Blocking items: 13 | Recommended: 28
Summary: Fourth review, of revision 3. Nothing structural is left: the context model, the latch, the snapshot and the charge-action shape held up, and the registry values (hold_time, msg_min_s, tool_slots, setting_value) match. Three groups remained: stale cross-doc facts (AC42 against R5 on Sneak through Frozen, AC38's drop slot against Pack R5, F4 in radians while Player Controller uses degrees per count, the MVP Options list behind Menus & Settings R4); edge rules at the engine and UI boundary (UI actions outside the snapshot, a capture press that ate Escape, co-op focus loss, multi-party swaps, the arm-then-confirm tremor and disarm); and untestable or wrong criteria. The CD recommends a lean fifth pass (main review plus qa-lead).
Prior verdict resolved: Yes for the third review's 11 blockers (no regressions); the new blockers come from sibling docs revised since (Pack, Player Controller, Menus & Settings, Accessibility & Options) and from edges the earlier reviews did not reach
Findings:
- [BLOCKING] Acceptance Criteria 42: a toggled Sneak "off" when Frozen begins, against R5 and Later-tier additions
- [BLOCKING] Acceptance Criteria 38: "the last filled slot", against R2 and pack.md R5 (cheapest slot)
- [BLOCKING] Formulas F4: `look_sens` in radians per count and "must be retuned"; Player Controller defines 0.126 degrees per raw count
- [BLOCKING] Overview / Player Fantasy / R8 / UI Requirements 3 / OQ6: MVP Options list stale against Menus & Settings R4 (invert and the Sprint and Use Tool modes are now in the MVP)
- [BLOCKING] Core Rules R1: UI actions are read by the engine's UI module, not the snapshot; gating and the latch for UI undefined; a held arrow could step Navigate on entering Run Pack
- [BLOCKING] Core Rules R11: the capturing press swallowed Escape; re-capture after Panel, Menu or Frozen undefined
- [BLOCKING] Core Rules R5: focus loss with no menu (co-op) left a toggled Sprint or Sneak running and axes undefined
- [BLOCKING] Core Rules R7: swap undefined when a key conflicts with more than one action, or the displaced action then conflicts
- [BLOCKING] Core Rules R2 / AC13: Quick Move's shift-click read Shift outside Input (R1, AC2); AC13 contradicted "nothing suppressed" and named an impossible setup and the wrong conflict
- [BLOCKING] Core Rules R9: under arm then confirm a tremor's double press confirms a removal
- [BLOCKING] Core Rules R9: no way for an owner to disarm; contradicts Accessibility & Options R6 on aim leaving the target
- [BLOCKING] Core Rules R7: one-handed sets "authored to pass" the conflict check, yet Accessibility & Options R8 fails it
- [BLOCKING] Acceptance Criteria 17, 19, 44: tiers mixed; an undefined "default"; a held-duration field the snapshot lacks
- [RECOMMENDED] Core Rules R5: a held Shift on leaving a home panel launches a sprint (latched on Panel exit)
- [RECOMMENDED] Later-tier additions: Sprint/Sneak resume with no fresh press undefined (the mode in force resumes)
- [RECOMMENDED] Edge Cases: tool change while drilling; covered by Tools & Gear's re-press flag, cross-referenced
- [RECOMMENDED] Later-tier additions: Block has no keyboard default; Dodge and Block not live in Run Pack (recorded as tensions; requests to Melee)
- [RECOMMENDED] R8 / Interactions: ClearToggle's stop and turn triggers must spare Sneak (request to Player Controller)
- [RECOMMENDED] Formulas F4: dy sign undefined (set, confirmed by the spike); F5: remainder after the cap (dropped)
- [RECOMMENDED] Edge Cases / Tuning / Dependencies: the "Saving…" wait, "2 tools", stale upstream note (fixed)
- [RECOMMENDED] Interactions: Tools & Gear's ClearToggle and charge flag flow In (fixed)
- [RECOMMENDED] Core Rules R3: a press and release in one frame (not applied; for the first input story)
- [RECOMMENDED] Core Rules R9: one clock for press frame time and holds, shared with Melee's `heavy_hold_s` (requested, OQ17)
- [RECOMMENDED] UI Requirements: toggle state shown, busy cue timer restarts, Frozen state shown on its own, hint strip floor and overflow (requested of the HUDs, OQ17)
- [RECOMMENDED] Core Rules R2: no UI scroll action for long panel lists (asked of Stash and Crafting, OQ17)
- [RECOMMENDED] Open Questions 5: spike items for the dy sign, UI Toolkit routing, cursor re-lock on refocus (added)
- [RECOMMENDED] Acceptance Criteria: split AC5, AC13, AC19 further; AC6 has no WHEN; AC20 machine-checkable button kinds; AC21 stick Alpha mark; AC24 N and log filter; AC26 provisional on OQ5; AC29 hint refresh timing; AC39 provisional and 5 m measure; AC40 cancel branch; keyboard look clamp and hold-mode ClearToggle tests (partly applied: AC2, AC13, AC19, AC23, AC45, AC46; the rest open)
- [RECOMMENDED] Traceability: Menu → previous, Frozen → Build, Interact in Build, co-op focus loss, default sets (applied: AC46, 47 to 52); unpacking-sequence latch, restore toggles, same-frame delivery of two actions, hint refresh after a rebind (open)
Reviewed-Content-Hash: design/gdd/input.md 14c0a7056683a6434872fd1fe6d40940712d18b7
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/session-and-authority.md a5ac6275e60bddbdd02efc8ce87f497c62757ff1
Reviewed-Content-Hash: design/gdd/pack.md bb9e23502ab5fdaae484b2cd3d74c95821d50b7e
Reviewed-Content-Hash: design/gdd/player-controller.md 17b836e41cf0e84922d218d803965efeff47c24c
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md 1d2619789af9121115726fff6b25d27a79276f11
Reviewed-Content-Hash: design/gdd/menus-and-settings.md 60d0a8745a191b9e9137656c51591f164c3bb762
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 1e2b35bac7a142b7c7ab05fc4084d81f5025d92b
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md f3eefd23d4b107088351bb28a2fea8252f3437fe
Reviewed-Content-Hash: design/gdd/stealth-and-guard-ai.md 784b3164c58653dabeb4d0fbdb2b2398afa5cb5c
Note: the input.md hash stamps the version that was reviewed (revision 3), not revision 4. Sibling docs are stamped at their working copies on 2026-11-29; other review sessions were running in the same folder.

### Revision 4 — 2026-11-29 (not a review)
Every blocking item was revised in the same side session, under the designer's standing approval (CD rulings a to m, decisions 44 to 56):
- AC42 and AC38 corrected. F4 is now in Player Controller's degrees per count, with a sign. The MVP Options list matches Menus & Settings R4.
- UI actions are R1's exception, gated by context, and a held Navigate is latched. Pause / Back never captures the cursor. Returning from a panel, menu or wait re-captures it.
- Focus loss with no menu clears the Sprint and Sneak toggles and zeroes axes. A swap needs exactly one conflict. Quick Move's modifier comes from the snapshot.
- New: `arm_min_gap_s` (a knob in `tuning.input`) and Disarm(action). Every shipped default set must pass R7.
- AC17, AC19, AC44 and AC13 rewritten; AC 47 to 52 added; traceability updated.
- Recommended items applied: Panel exit latches a held Sprint; mode resume; F5 remainder dropped at the cap; the tool-change edge case; Tier 3 tensions; stale lines.

Requests to other owners are in OQ17 (Accessibility & Options' one-handed clashes and R6 wording, Player Controller's ClearToggle triggers, Melee's Block key and Dodge in Run Pack, HUD presentation, Stash and Crafting scrolling). Status In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean)
Blocking items: 0 | Recommended: 3
Summary: Fifth review, a narrow re-review of revision 4 chosen by the designer to end the loop of full reviews. Two questions only: are the fourth review's 13 blockers resolved in the doc, and does any MVP rule contradict another design doc or make the system unbuildable. Both answers are clean. The freshness check reported the doc changed (it would ask for a full review); the designer's narrow scope was applied instead.
Prior verdict resolved: Yes, all 13 (AC42 toggled Sneak survives Frozen; AC38 lets Pack pick the slot; F4 in Player Controller's 0.126 degrees per count with a dy sign; MVP Options list matches Menus & Settings R4; R1 UI-action exception with gating and a Navigate latch; R11 Escape never captures, re-capture on return; R5 focus loss with no menu; R7 swap needs exactly one conflict and a clean re-check; Quick Move modifier from the snapshot, AC13 rewritten; R9 `arm_min_gap_s`; Disarm(action); R7 default-set requirement plus AC49; AC17 split by tier, AC19 names its values, AC44 uses press frame time)
Cross-doc check (MVP): Player Controller `look_sens` 0.126 deg per count; Menus & Settings R4 options; Pack R5 cheapest-slot drop; Game Data & Tuning `tuning.input` keys including `arm_min_gap_s`; registry `msg_min_s` 1.5, `tool_slots` 3, `arm_min_gap_s` 0.25 all agree.
Findings:
- [RECOMMENDED] Open Questions 17: the owners' requests are still open (Accessibility & Options' one-handed sets fail R7's requirement, which blocks shipping those sets at Alpha, not the MVP; Player Controller's ClearToggle triggers; Melee's Block key and Dodge in Run Pack; HUD presentation; panel scrolling)
- [RECOMMENDED] Acceptance Criteria: the fourth review's open AC splits and traceability gaps (AC5, AC6, AC20, AC21, AC24, AC26, AC29, AC39, AC40; unpacking-sequence latch, two actions in one frame, hint refresh after a rebind)
- [RECOMMENDED] Open Questions 15 and 16: the input ADR (UI gating) and the Interact arbiter are needed before epics
Reviewed-Content-Hash: design/gdd/input.md 33f47376bcbfcaa561cd2835b681cf061129d3f3
Reviewed-Content-Hash: design/registry/entities.yaml 173365189025c05ce289328ad4992249d80a9bcc
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/player-controller.md e20b765d534c0882e9f19588b8d3eb7134973780
Reviewed-Content-Hash: design/gdd/menus-and-settings.md 843e4b8332ac81a99f2f8c2d876e728a075fa207
Reviewed-Content-Hash: design/gdd/pack.md 67f74348b3d4d78c30dffc3b3b621ad811af057f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 49adb175016d5f9bf98772ec25c85d6fa9eb4905
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 47237997d326bc8a67af0f3ff7db8ba7ca4f6a36
Note: systems-index status not edited here (left to the orchestrating session); set Input to Approved.

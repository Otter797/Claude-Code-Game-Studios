# Gathering — Design Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M (producer should verify before sprint planning)
Specialists: game-designer, systems-designer, economy-designer, ux-designer, gameplay-programmer, qa-lead; senior: creative-director
Blocking items: 15 | Recommended: 24
Summary: The design is sound and its fantasy holds; with Home Valley's revised values the rebuild's gathering is about 115 s (worst case about 160 s), well inside the 300 s budget. The problems were stale numbers from before Home Valley's revision (stick yield 5, need 24/47) and gaps in the press-to-result loop (out-of-range presses refused Too far, a silent Busy under jitter, undefined ray geometry and lock clock), which turn "pluck, walk, pluck" into "press, nothing, press". Ten of the blocking items were fixable in this doc and were fixed; five go to other owners.
Prior verdict resolved: First review
Completeness: 8/8 sections present (workflow full).
Registry values: searched material.rock / material.stick / gatherable.rock / gatherable.stick (yield, regrow_s, spots_in_layout), stack_max, worth, gather_range_m, gather_lock_s, rebuild_gather_time, gather_request_count, gather_pick_rate. Conflict with the owning GDD: stick yield 3 in Summary, R1, F1 example, AC 2 (Home Valley now 5; the registry itself still says 3, Home Valley's hand-over lists the registry fix). Registry notes for gather_pick_rate (rate 0.97, output range 0.03 to 10) and rebuild_gather_time (about 103 s) are stale.
Findings:
- [BLOCKING] Summary, R1, Core Rules lens, F1, F2, Game Feel, AC 2/13/20: numbers from before Home Valley's revision (stick yield 3, 80 units/27 presses, d_hop 8, rate 0.97, ~103 s, 173 s boundary, 40/40 rebuild) [all]
- [BLOCKING] AC 9: Launching Run refused Not now; Session & Authority gives Saving [main, qa-lead, gameplay-programmer]
- [BLOCKING] R4: check order differs from Session & Authority's; Busy, Too far and spot-Malformed have no declared owner [main, gameplay-programmer]
- [BLOCKING] R6 / AC 17: "held E never repeats" ignores Accessibility & Options R7; repeat timing, aim and stop conditions unspecified [main, ux, gameplay-programmer, qa-lead]
- [BLOCKING] R4 step 7: `Add(material, p)` does not match Economy's `Add(c, id, n, src)`; "faucet posts p" reads as a double posting; take-then-add could fail between [economy-designer, gameplay-programmer]
- [BLOCKING] R2 / Tuning: ray geometry undefined (sphere vs raycast, layers, triggers, inside-sphere); `target_ray_m ≥ gather_range_m` insufficient from a 1.6 m eye [systems-designer, gameplay-programmer]
- [BLOCKING] R6: Busy lock has no clock, start point, in-flight state or jitter tolerance (silent dropped presses) [gameplay-programmer, game-designer, systems-designer]
- [BLOCKING] R3 / States: a targeted out-of-range press is sent and refused Too far (common in the 1.5 m band); prompt shows in Build and Panel where E does something else [ux-designer, game-designer]
- [BLOCKING] R5 / UI: "+3 Rock" vs "+3 Sticks" plural contradiction; "(pack full)" glued on; no single template [ux-designer]
- [BLOCKING] Player Fantasy: "never blocked by anything but a full pack" overpromises (a stripped valley waits up to regrow_s) [game-designer]
- [BLOCKING] AC 21: 1,000 gathers in a row impossible; no build, hardware or statistic [qa-lead, gameplay-programmer]
- [BLOCKING, other owner] Ore & Item Economy R7 counts valley spot units as "world", so spot stock could enter the ledger wrongly [economy-designer] (OQ 9)
- [BLOCKING, other owner] Player Controller R8 never says which point "position" is (feet vs capsule centre) [systems-designer, gameplay-programmer] (OQ 8)
- [BLOCKING, other owner] Home Valley UI shows "Already taken" at the spot; this doc at the crosshair [ux-designer] (OQ 14)
- [BLOCKING, other owner] No owner for the client-side Interact arbiter (before epics) [gameplay-programmer, creative-director] (OQ 7)
- [RECOMMENDED] F2: rate range 0.03 to 10 wrong (0.05 to 57); v_walk "above 0" vs 2 to 8; aim_s said to be read by no rule [systems-designer]
- [RECOMMENDED] F2: t_pick charges the lock in full though the player walks during it (conservative; state it) [systems-designer]
- [RECOMMENDED] F3: 3D distance from the feet shrinks reach on slopes (1.77 m at 45°); no host slack for a stale position [systems-designer, gameplay-programmer, game-designer]
- [RECOMMENDED] R2: a spot sphere can steal the target from an adjacent stash; host never checks line of sight (state as shortcut) [ux-designer, gameplay-programmer]
- [RECOMMENDED] Visual/Audio / Game Feel: success animation starts on press but refusals "stop short"; transition unspecified [game-designer]
- [RECOMMENDED] R5 / UI: wording for Saving, Wrong place, Not now, Paused not stated; lines should replace, not stack; "No room" should name the item [ux-designer]
- [RECOMMENDED] R7 / Edge Cases: unbounded stash stockpile and strip-before-storm not named as accepted outcomes [economy-designer, game-designer]
- [RECOMMENDED] Later-tier: seeds break "worth 0 cannot snowball"; p = 0 from a kind mismatch reported as No room [economy-designer]
- [RECOMMENDED] Acceptance Criteria: AC 4 needs room in the pack; AC 5, 7, 8, 10 ambiguous setups or hard-coded times; AC 6 depends on unwritten Building walls; AC 16 mislabelled; AC 18/19 need retained screenshots; missing criteria for result_text_s, worth 0, five edge cases, the ray limit, F5 validation [qa-lead]
- [RECOMMENDED] Dependencies: Accessibility & Options and Tools & Gear missing from tables; downstream statuses "Not written" for designed docs; OQ 1 already answered [main]
- [RECOMMENDED, other owner] Ore & Item Economy R10 "Endless" should read renewable and bounded (OQ 18); Session & Authority to confirm owner-returned reasons (OQ 15); Home Valley RegrowTo vs Session & Authority request-drain order (OQ 16); Pack's 3D pick-up reach vs F3 (OQ 17); Pack must accept seeds (OQ 12); Building, Visual Feedback, Audio don't name Gathering, Accessibility numbers it 4 (OQ 13)
Specialist disagreements and rulings (creative-director):
- Distinct gatherable look readable at 15 m (game-designer) vs Home Valley / art bible "gatherables look like scenery, rim is the one marker". Ruled: keep plain; distance readability is the art-director's (placement, far cue), checked by a playtest criterion (AC 27, OQ 11).
- Aim-assist cone (game-designer) vs the logged "no auto-target". Ruled: keep no auto-target; revisit only if playtests show misses.
- Out-of-range presses: client blocks (ux, gameplay-programmer) vs 0.3 s buffer (game-designer) vs send-and-refuse (doc). Ruled: client blocks; a shown prompt means the press is sent; host Too far stays authoritative; no buffer.
- Result line at the crosshair (this doc) vs at the spot (Home Valley). Ruled: crosshair; Home Valley to align.
- Interact arbiter specified now (gameplay-programmer) vs deferred to the UX spec. Ruled: split; this doc states its candidate contract and rule now, the arbiter's owner is named before epics, the prompt's look stays with the UX spec.
- Shared interaction-prompt rule (ux-designer: blocking) — creative director: blocks epics, not this GDD.
Revisions applied 2026-11-29 (same session, autonomous): all items above that sit in gathering.md. Not applied (other owners): OQ 7, 8, 9, 12 to 18. Not taken: distinct look, aim cone, material name in the prompt.
Receipt note: the gathering.md hash below is the content that was reviewed (HEAD blob, before the revisions), so the next run sees the revised doc as CHANGED and re-reviews it in full. The other files are stamped as read.
Reviewed-Content-Hash: design/gdd/gathering.md e97e73bbcc6ee531a5e47c779354f1a5baa94ada
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/home-valley.md 311d6647b0d28c792061af43e544a600ac6db5b7
Reviewed-Content-Hash: design/gdd/session-and-authority.md c3093ff8cf716fd43d743301def4d1f12fc0220f
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 413a800616c081d8bfab12e5e03521b896c003a3
Reviewed-Content-Hash: design/gdd/pack.md d675f038e8f4dc0a152ca6a86bd599b4ff1bdb92
Reviewed-Content-Hash: design/gdd/player-controller.md dcb8b6eff049d9e5ccaeb0fe1b730a8b9441c6cc
Reviewed-Content-Hash: design/gdd/input.md c248bb4725be3ec34eda9bfa11cfa1cebe99b495
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md fe7ff0992dfe5fac581e7e67e9c3a0270c8de7bd
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 117b1fd0a0193a758df0479c8cf512c1c7fd900d
Reviewed-Content-Hash: design/gdd/storms.md b8a752164a9e6df5d4ce308dc37edf74d4beae70
Reviewed-Content-Hash: design/gdd/market-and-trading.md cbcca13c0898a44ed58b7a4ba9a50f4d4ba9d7fc
Reviewed-Content-Hash: design/gdd/farming.md e0f6d8ec03567ac75bbae4a8d0b1582e5c1d8846
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M (producer should verify before sprint planning)
Specialists: game-designer, systems-designer, economy-designer, ux-designer, gameplay-programmer, qa-lead; senior: creative-director
Blocking items: 14 (10 in this doc, 4 other owners) | Recommended: 30
Summary: Re-review. The core design, the fantasy, F1 to F5 (115.4 s typical, about 160 s worst case, busy_ticks 12, F5 3.38 ≤ 4.0) and every registry value hold, and most of the previous blocking items are fixed. What was left sat where a press becomes a result: the repeat-while-held rule cancelled itself after one gather, the client and host locks ran on different clocks (a pause or hitch gave a silent Busy), the apply step had no rollback and the reply no payload, the arbiter could let an out-of-range spot beat an in-range unit, an out-of-range press was silent, and the result templates and timings contradicted each other. All of it was local specification work, not a redesign; the in-doc items were fixed in this session.
Prior verdict resolved: Partly. Fixed: stale numbers (one left in Player Fantasy, now fixed), S&A order and AC 9, Add signature and ledger, ray geometry, the plural template (re-broken by a contradiction, now fixed), the Player Fantasy overpromise, AC 21, Economy R7 (OQ 9), Player Controller R8 (OQ 8), Home Valley "Already taken" (OQ 14). Not fixed until this revision: held E (line 16), the Busy clock (line 19, part), atomicity (line 17, part), out-of-range presses (line 20, part). Still open with another owner: the arbiter's owner (OQ 7, Input OQ 16).
Completeness: 8/8 sections present (workflow full).
Registry values: searched material.rock / material.stick / gatherable.rock / gatherable.stick (yield, regrow_s, spots_in_layout), stack_max, worth, gather_range_m, gather_lock_s, gather_height_m, host_range_slack_m, busy_tolerance_s, rebuild_gather_time, gather_request_count, gather_pick_rate, gather_busy_ticks, gather_ray_reach_ok, walk_speed. No conflicts. Registry gap: gather_in_range (F3) has no entry. This revision changes host_range_slack_m (0.25 to 0.6), the spot_target_radius_m range and gather_busy_ticks (ms arithmetic, output 1 to 90), listed for the registry in OQ 24.
Findings:
- [BLOCKING] R6 Held E / AC 17, 17b: repeat stops at "no prompt", true at the end of every Picking up since one gather empties the spot; AC 17 cannot fail, AC 17b cannot pass [game-designer, ux, gameplay-programmer, qa-lead]
- [BLOCKING] R6 / F4: client lock in wall time, host lock in ticks; a pause, waited write or capped hitch during Picking up gives a silent Busy [gameplay-programmer]
- [BLOCKING] R4 step 6: no rollback if a call throws or the take returns other than p; TakeFromSpot's clockMs missing [gameplay-programmer]
- [BLOCKING] R4 / R5: no reply payload for the client's result line (gives, p, pack stopped it) [gameplay-programmer]
- [BLOCKING] R2 arbiter: out-of-range offers can beat in-range ones; the collider bias names only stash and workbench [ux]
- [BLOCKING] R3: an out-of-range press is silent on gatherables that look like scenery (reshaped by the creative director: local "Too far", no rim) [game-designer]
- [BLOCKING] R5 vs UI Requirements: "one template, not a suffix" vs "a separate template, never a suffix"; rock pack-full forms missing [ux]
- [BLOCKING] R5: result_text_s 1.0 s is below Home HUD F2's msg_min_s 1.5 s for refusals [ux]
- [BLOCKING] F4: single-precision floor gives 8 for 9 at lock 0.35, tolerance 0.05 [qa-lead; systems-designer called it recommended]
- [BLOCKING] AC 10: "both or neither" passes a save that loses a confirmed gather [qa-lead]
- [BLOCKING, other owner] Accessibility & Options R7, its edge case and AC 12: repeat assumes one unit per press (OQ 22) [game-designer, ux, gameplay-programmer, qa-lead]
- [BLOCKING, other owner] Home HUD & Panels R4/R6: out-of-range press gets the owner's Too far, rim at the crosshair, plain nearest-hit, "+3 Rock" (OQ 21) [ux, gameplay-programmer]
- [BLOCKING, other owner] Home Valley Edge Cases: S&A refuses an unknown spot id Malformed; Gathering does (OQ 20) [qa-lead, main]
- [BLOCKING, other owner] Interact arbiter owner still unnamed (OQ 7, Input OQ 16) [all]
- [RECOMMENDED] F4: tick_rate_hz 20 to 60, output 1 to 90 [systems-designer]
- [RECOMMENDED] F3: host slack 0.25 m is about one tick at sprint; slack ignored Δy [systems-designer]
- [RECOMMENDED] R2 / Tuning: a radius above eye height puts the eye in a sphere (prompt looking at the sky); inside-start needs a facing test; tie-break for t_entry 0 [systems-designer, gameplay-programmer]
- [RECOMMENDED] F5: a free-space check only (terrain, pitch_max, smoothing) [systems-designer]
- [RECOMMENDED] F2: "still under 300 s" holds for Gathering's knobs only [systems-designer]
- [RECOMMENDED] R3: "E Gather" shows with a full pack; show "Pack full" [game-designer, ux]
- [RECOMMENDED] R6: Request in flight has no exit; whether Gathering offers during the lock; last-accepted starts as none [game-designer, gameplay-programmer]
- [RECOMMENDED] Visual/Audio: unshown refusals start the reach with no end [game-designer]
- [RECOMMENDED] R5: "(pack full)" defined three ways; cant_go_there missing; prompt and line overlap [qa-lead, ux]
- [RECOMMENDED] R4 / Later-tier: cant_go_there has no mechanism (Add returns only p); check accepts first [economy-designer]
- [RECOMMENDED] R7: home discard (Pack R5a) missing; "nothing caps it but stash space" is no cap [economy-designer, main]
- [RECOMMENDED] R2: name one blocking layer mask; targeting after the camera's look; testability seams [gameplay-programmer]
- [RECOMMENDED] Acceptance Criteria: hard-coded distances, AC 8 negative at the minimum lock, AC 12 no Partial case, AC 21/27 labels, AC 22 fade vs visible, AC 23 visual part, AC 25 bundles three checks, AC 26 missing cases; no criteria for unknown spot, check order, rollback, longest line, seeds, "instant" [qa-lead]
- [RECOMMENDED] Housekeeping: Tools & Gear "R8" should be R5 (4 places); "three sticks, then three more"; UI pointer to Player Controller OQ 16 (is Input's); stale OQ text, dependency rows and statuses; Last Verified [main, all]
- [RECOMMENDED, other owner] Economy: no faucet source ids; Gathering row describes add-then-leave; F3 boundary line and cant_go_there reason (OQ 19). Home Valley: spot position as the ground point, spacing from lips (OQ 20). Pack: host slack for pick-up (OQ 23). Registry updates (OQ 24) [economy-designer, systems-designer]
- [NICE-TO-HAVE] Seeds: Economy's later-tier faucet row has no numbers (16 rootbulb, 3 glowcap per 600 s; about 94 chits of avoided purchases per cycle, for Farming's and Market & Trading's bound) [economy-designer]
Specialist disagreements and rulings (creative-director):
- D1 repeat fix: latch-and-pause (game-designer, ux, gameplay-programmer) vs stop at the instant the lock ends (qa-lead). Ruled latch-and-pause.
- D2 F4 float floor: blocking (qa-lead) vs recommended (systems-designer). Ruled blocking.
- D3 out-of-range feedback: show the rim out of range (game-designer) vs the earlier ruling and Home Valley's in-range rim. Ruled: keep the rim in range only; show a local "Too far" line without sending.
- D4 full-pack prompt: "Pack full" prompt (game-designer, ux) vs send-and-refuse. Adopted as recommended.
- Not taken: a press buffer during the lock (game-designer; reverses the earlier no-buffer ruling).
Revisions applied 2026-11-29 (same session, autonomous): all ten in-doc blocking items and the in-doc recommended items: R2 (facing test, tie-break, InteractBlock mask, ranking, offering while locked, testability), R3 (local Too far, Pack full prompt), R4 (Busy starts as none, accepts check, staged apply, clockMs, Gather result), R5 (template table with keys, per-line durations, cant_go_there), R6 (simulation-time lock, exit on state change, latch), R7 (discard, uncapped), F3 slack 0.6 m on reach and height, F4 in whole ms, F5 free-space note, tuning ranges, edge cases, Visual/Audio, UI Requirements, dependencies, criteria rewritten (1 to 34 with 8b, 8c, 17b, 23b, 25b), Open Questions closed and 19 to 24 added, decisions 19 to 29. Not applied (other owners): OQ 7, 19 to 24.
Receipt note: the gathering.md hash below is the content that was reviewed (HEAD blob, before this revision), so the next run sees the revised doc as CHANGED and re-reviews it in full. The other files are stamped as read.
Reviewed-Content-Hash: design/gdd/gathering.md dfa6dfab38ca0e60004bbed9ebff284cc79e5623
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/home-valley.md a74bada785b566666db6657e6b7441930a63b4b5
Reviewed-Content-Hash: design/gdd/session-and-authority.md bbada129d122c4c6b118afba79b2dd75655b4a0d
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 8664f4f4dbdbd727b4352c77dae3bbba2c14239e
Reviewed-Content-Hash: design/gdd/pack.md 3e658e313b9a1a05659153ec8ed70588ebba7986
Reviewed-Content-Hash: design/gdd/player-controller.md 0f85e7494d31467a284d6b812ab01953d8bb14f5
Reviewed-Content-Hash: design/gdd/input.md 82f87971d6c90c60a050e5f510633edd1019c4c3
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md 1d2619789af9121115726fff6b25d27a79276f11
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 300ba4e7edc3632963a3c5d215bcc337d34dfd01
Reviewed-Content-Hash: design/gdd/storms.md 7455822f41b6a2ef0c6e8cbb7fb4ee9c48aa78b7
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md f073a861d32476783d3e5897064dd54227ea7afd
Reviewed-Content-Hash: design/gdd/building.md 62361c5e2582f8abd94e18c4dfac756baa4e4650
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M (producer should verify before sprint planning)
Specialists: none (lean)
Blocking items: 0 | Recommended: 5
Summary: A narrow re-review the designer chose to end the loop of full reviews. Only two questions could block: (1) is each blocking item from the previous entry resolved in the doc, and (2) does any MVP rule contradict another doc or make the system impossible to build? Both answers are clean. The freshness check reported the doc CHANGED (it had been revised), which would normally call for a full review. The designer's narrow scope was applied instead.
Prior verdict resolved: Yes. All ten in-doc items are fixed: the held-E latch (R6, criteria 17 and 17b), the simulation-time lock (R6, criterion 8c), the staged apply with rollback and clockMs (R4, criterion 30), the Gather result payload (R4), the arbiter ranking (R2, criterion 7), the local "Too far" (R3), the template table (R5 and UI Requirements agree), the durations (refusals use t_msg ≥ msg_min_s), F4 in integer milliseconds (criterion 26) and criterion 10's kill points. Of the other-owner items, Home Valley (OQ 20), Home HUD R4, R6 and F2 (OQ 21) and Accessibility R7 (OQ 22) now match, so those OQs are closed. OQ 7 (who owns the arbiter) is still open. Its rule is fully specified, so it does not block.
Completeness: 8/8 sections present (workflow full).
Registry values: gather_range_m, gather_lock_s, gather_height_m, host_range_slack_m (0.6), busy_tolerance_s and gather_busy_ticks match the registry. No conflicts. S&A's check order and intent table, Economy's Add(pack, gives, p, gathering), Home Valley's TakeFromSpot(spotId, n, clockMs) and Pack R5a also match.
Findings:
- [RECOMMENDED] Rebuild figures (pending cross-doc fix): Home Valley is adding the stash to the rebuild set (28 rock, 55 stick). The 24/47 figures, "18 presses", the 160 s bound in F2 (about 183 s with 21 pickups, still under 300 s), and the figures in criteria 13 and 20 need updating once Home Valley lands.
- [RECOMMENDED, other owner] Home HUD Visual/Audio table: "Cream rim at the crosshair" should say "on the pile" (OQ 21 leftover).
- [RECOMMENDED, other owner] Economy: there is still no closed list of faucet source ids (OQ 19).
- [RECOMMENDED, other owner] Registry: gather_in_range (F3) has no entry; also check the spot_target_radius_m range and the gather_busy_ticks output range (OQ 24).
- [RECOMMENDED] Accessibility & Options: the edge case and criterion 12 of its R7 were not re-checked against the latch (Alpha).
Reviewed-Content-Hash: design/gdd/gathering.md 0190637196129a05dcce2ebe1a2ab1f2bff25c54
Reviewed-Content-Hash: design/registry/entities.yaml 173365189025c05ce289328ad4992249d80a9bcc
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/home-valley.md d89ab793e8e35d3afa0e70d9743f2d345a70d12f
Reviewed-Content-Hash: design/gdd/session-and-authority.md 656fba5b5e9550b43b53c06d1b9d3120831cd4ba
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 2ec908422aa4e8683cb211067aa2eb610dd792cd
Reviewed-Content-Hash: design/gdd/pack.md 67f74348b3d4d78c30dffc3b3b621ad811af057f
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md 6189011ae6e35aab38a0448213ad6d5c6ca38c93
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md a87ac8c7ba0a1aa4b8494c0d32766e86a3f54f71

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

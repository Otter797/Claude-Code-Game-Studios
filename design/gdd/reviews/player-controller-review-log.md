# Review Log: Player Controller

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, qa-lead, unity-specialist, network-programmer, gameplay-programmer, ux-designer, creative-director (senior)
Blocking items: 7 | Recommended: 12
Summary: The core design is sound and traces to Pillars 1 and 2: no jump, sprint forward only, oxygen as the sprint cost, a slow that grows with pack fill. What blocks is the movement maths and the state machine under it. F4 does not reset vy on leaving the ground and counts gravity twice while sliding. Stepping down drops the player into Falling, which flickers the sprint flag. Frozen has no reason set. There is no per-frame order. Unit tokens break Game Data & Tuning's R5. Several ACs cannot pass at real frame rates. An MVP comfort floor is missing. Rulings: the networking blockers (the Place RPC with an epoch, a persistent or a respawned player object, the tick and NetworkVariable split) gate Tier 2a co-op, not the solo MVP, and go to an ADR-0001 amendment before co-op. Float vs double: GDT R3 already defines float as 64-bit, so only the narrowing at the engine boundary needs stating. The escape bracket is real, but its numbers belong to Pack and Creature AI and to playtest. AC26 must be rewritten as a time-to-catch target either way.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Formulas F4: grounded vy = −ground_stick is never reset on leaving the ground, so a 2 m fall takes 0.47 s, not the 0.64 s in the example and AC13. Sliding adds gravity twice (vy and v_slide), never combines with or resets against F2, and is capped only at terminal 50 m/s. Use one slide vector along the slope with `slide_speed_max`, F2 off while sliding.
- [BLOCKING] Core Rules R2 / F4 / States: stepping down a 0.45 m step, or going downhill at sprint, flickers into Falling (ground_snap 0.1 m, ground_stick pulls about 0.03 m a frame), and each flicker drops the sprinting flag. Name the ground check (a SphereCast from the capsule bottom), snap down within `step_offset`, add about 0.1 s coyote grace.
- [BLOCKING] States and Transitions / R10: Frozen exits on "unpause" despite four causes. Use a set of freeze reasons (pause, saving, dead, launching or ending run). Add Sliding↔Falling and Inactive→Falling. Placement must not unfreeze. Define death in mid-air. R10's "velocity kept at zero" contradicts the Edge Case and AC18 (a paused fall resumes); R10 omits the Saving freeze (Session & Authority).
- [BLOCKING] Core Rules R3: no per-frame order (look, F1 and F2, ground, F4, one Move, rebuild v_h from the actual displacement, kill and bounds, bob, publish). Does F6 clamp keyboard look?
- [BLOCKING] Tuning Knobs: unit tokens break GDT R5 (`m_per_s`, `rad_per_s`, `rad_per_px`; degrees not allowed, so slope and FOV go to `rad`; no acceleration unit for gravity, so ask GDT's revision for `m_per_s2`). The `restart` keys give no reason (GDT R3); most can be `live`.
- [BLOCKING] Acceptance Criteria: AC8 and AC22 cannot pass at 60 fps (5 frames = 0.083 s), and F2's "5 frames (0.074 s)" has the same error. AC12's tolerance is below one frame at 30 fps. AC21 is a tautology in solo. AC13, AC16 and AC23 cannot be EditMode, "Playtest" is not a project story type, and AC25 reads FOV off a screenshot. Coverage gaps: live tuning swap, out of bounds, placement on load, sliding transitions, Inactive, F6 normal frame and dt = 0, terminal velocity, step-down, moving threshold. Boundaries should be 44°/46° and 0.44/0.46 m.
- [BLOCKING] Visual/Audio / R11 / UI Requirements: no MVP comfort floor. The FOV and head-bob settings are deferred to an unwritten system while bob defaults on. Add one "Reduce motion" setting (bob, sway, landing dip, shake), an FOV setting, and a keyboard turn speed setting (1.9 rad/s fixed; a 180° turn takes 1.65 s), or ship bob at 0 until they exist. AC27 must include motion-susceptible testers and a run session.
- [RECOMMENDED] Core Rules R9 / Edge Cases: there is no way out when stuck (V-crevices between steep slopes, pits deeper than 0.45 m, self-built enclosures). Add a stuck rule (re-place after N s with no net movement) and authoring rules for Mining, Building and Asteroid World. The creative director calls this a required addition, not a choice.
- [RECOMMENDED] Formulas F2: the rate is picked by comparing magnitudes, so speed sags on a 90° strafe and the reversal text is false. Pick by dot(v_h, target).
- [RECOMMENDED] Core Rules R4: any move.y > 0 sprints, so a near-sideways sprint works, and a half-push sprint (3.1 m/s) is slower than a walk yet costs oxygen and noise. Designer's choice: a move.y threshold of 0.7 and a full push.
- [RECOMMENDED] Core Rules R4 / R9: the sprint toggle has two owners (Input and Player Controller). Input should expose a clear call, the toggle should clear when move.y ≤ 0, and Build has no sprint.
- [RECOMMENDED] Edge Cases: the focus-loss case says "not paused", but Input and Session & Authority R9 auto-pause by default.
- [RECOMMENDED] Formulas F1 / Tuning Knobs: the escape bracket is too thin (14/16 slots: 4.30 vs 4.4 m/s, 100 s to close 10 m; AC26 cannot pass). Set time-to-catch targets and re-solve `full_pack_slow` and `burrower_speed` with Pack and Creature AI. "Fill" must be defined by Pack (slots or units). Designer's choices: linear or weight bands; a ramp that scales with fill.
- [RECOMMENDED] Open Questions 8: settle the full-pack slow at home now. The creative director recommends slowing In Run only (Pillar 5's unpacking payoff). Designer's decision.
- [RECOMMENDED] Tuning Knobs: ranges break their own contracts (`capsule_radius` max 0.5 vs the 0.9 m doorway; the `step_offset < capsule_height` check can never fail; `eye_height` up to 1.75 clips ceilings; gravity 9.81 is off its 0.1 step). Hardcoded values (0.1 m/s moving threshold, 0.15 s bob fade, landing dip, sway) should be knobs, and F5's `w` easing needs defining.
- [RECOMMENDED] Dependencies: Pack is not written. Name an injected Pack-load interface with an MVP stub, and say where `full_pack_slow` lives until Pack exists.
- [RECOMMENDED] Formulas F6 / AC16: `CharacterController.Move` already sweeps, so the clamp is about no teleport on a hitch, not tunnelling. Set `minMoveDistance` to 0. The `max_move_dt` min of 0.02 slows 30 fps play.
- [RECOMMENDED] Core Rules R1 / R8 / R9 (co-op, before Tier 2a; ADR-0001 amendment): a host→owner Place RPC with a placement epoch and NetworkTransform teleport; the CharacterController disabled while placing; a persistent vs respawned player object across scene loads; the Simulation tick vs NGO's tick; pitch and flags in an owner-writable NetworkVariable; the host reads the latest state, not the interpolated one; a range-check tolerance band; frozen and dead latency; the sprint flag read through a host-side interface.
- [RECOMMENDED] Player Fantasy / cross-system: forward-only sprint means running home without looking back, so the pursuer must be audible. Record this as a requirement on Creature AI and Audio. The no-jump rationale should name collision scope and Building, since a hop adds no horizontal speed.
- [RECOMMENDED] UI Requirements: the crosshair has no size, contrast or reach feedback, and its owner is unclear (R7 says no crosshair logic). Holding Shift while strafing fails silently.
Reviewed-Content-Hash: design/gdd/player-controller.md 693cb5edb01eeec46dd5903567cd2d3f61908ea6
Reviewed-Content-Hash: design/registry/entities.yaml 91b6aada4b259dfb9ce48d8a77908f108897d523
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/input.md 71e9d167dbb156709c9e41ec5d1bd03eaca25847
Reviewed-Content-Hash: design/gdd/session-and-authority.md f37a68281a0fd4afd3cb7fba25e689512daff35a
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 22b2414d61b302121046b75b87f54d25e342a7ba
Reviewed-Content-Hash: design/gdd/home-valley.md 5c961ce5cd566ede00ea37f3a102576775aebcbe

## Revision 1 — 2026-11-28 — status In Review (awaiting re-review)
Applied in the same session as the review, on the designer's go-ahead with the recommended choices. All 7 blocking items addressed: F4 rewritten (vy reset on leaving the ground; one capped slide vector); ground check named (sphere cast), snap-down within `step_offset`, 0.1 s grace; freeze reasons as a set, kept velocities, missing transitions, a dead body that still falls; a 12-step per-frame order (Frozen check before look); units moved to GDT R5 tokens, angles in rad, `restart` reasons given or keys made live (`m_per_s2` requested from GDT); ACs rewritten (46, frame-exact at fixed dt, story types fixed, coverage gaps closed); MVP comfort floor (field of view, Reduce motion; bob 0 until they ship). Designer choices taken: slow on a run only (OQ 8 resolved); escape targets 8 s / 6 s (Pack accepted and set `full_pack_slow` 0.5 in 4ce403c; fill = slots used ÷ `pack_slots`); linear slow with a second cue; `sprint_min_forward` 0.7; `full_pack_accel_mult` 1.5; no jump kept with the corrected rationale. Also: F2 ramps the along and across parts separately; toggle owned by Input (clear call requested, OQ 9); focus loss follows S&A auto-pause; stuck rule for slides plus the pause menu's return; audible pursuer and crosshair contracts as open questions; co-op networking items collected in OQ 5 for an ADR-0001 amendment. Registry: `slope_limit_deg` renamed `slope_limit_rad` (0.785), units `m_per_s`, notes revised.

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: systems-designer, qa-lead, game-designer, unity-specialist, ux-designer, creative-director (senior)
Blocking items: 8 | Recommended: 13
Summary: Re-review of revision 1 (98e5252). Revision 1 fixes the freeze-reason model and the tuning units, and the registry matches the GDD (walk_speed, sprint_speed, step_offset, slope_limit_rad, full_pack_slow 0.5, move_target_speed). But the new per-frame order's step 8 feeds the actual displacement back into F2's ramp, so walking along a wall or up a slope gets slower as the frame rate rises. The sliding, grace and step-camera rules contradict each other or the comfort promise. The fixes stay inside R3, F2, F4, R2, R9 and the ACs, with no redesign; the next pass should be judged on one test: a 45° wall slide and a walkable uphill give the same speed at 30, 60 and 144 fps.
Prior verdict resolved: No. Resolved: #3 (freeze reasons, kept velocities, transitions, dead body falls) and #5 (units and `restart` reasons, against the committed GDT). Partly resolved and carried below: #1 (vy reset fixed; the slide contradiction remains), #2 (snap-down and grace added; the grace and steep-normal flicker remain), #4 (the order exists; step 8 adds new defects), #6 (most ACs rewritten; new defects), #7 (floor named; not binding, and the step camera pops).
Rulings: (a) step 8: F2 integrates the intended velocity with no feedback; the actual displacement feeds only *moving*, bob and the position report; v_h is zeroed only on a near head-on hit. Projecting out the hit normal alone still drifts (systems-designer over unity-specialist). (b) Game Data & Tuning's uncommitted revision 2 makes degrees the only angle unit. This GDD matches the committed GDT, so the conflict is a propagation item, not a blocker: when that revision lands, convert look_sens, key_turn, pitch_max, slope_limit and FOV in the same changeset and close Open Question 13 (`m_per_s2` now exists); the producer coordinates. (c) The camera pop blocks (ux over unity-specialist). (d) The run placement blocks; the stuck timer firing on a long slope is recommended. (e) The full-pack slow of 0.5 and the walk/sprint split are the designer's call, but the 1.9 m/s full-pack walk below `walk_speed`'s minimum of 2 must be reconciled.
Findings:
- [BLOCKING] Core Rules R3 step 8 / F2: the actual displacement ÷ dt fed back into the ramp makes speed depend on frame rate: a 45° wall slide at walk settles at 2.44, 1.22 and 0.51 m/s at 30, 60 and 144 fps (2.69 without the rebuild); uphill likewise if the CharacterController returns about cos²θ. F2 should integrate the intended v_h; store the impact speed before zeroing vy, or the landing dip never fires.
- [BLOCKING] Formulas F4 / R3 step 5: R3 says the slide replaces the downhill part of the velocity; F4 says only the uphill part is removed. Under F4, step 8 feeds the slide back (+0.64 m/s a frame at 60 fps on 50°). Pick "replaces", define v_s on entering Sliding, and define the downhill direction in a V (average the normals).
- [BLOCKING] Core Rules R3 step 8 / F6: step 8 divides by dt, but F6 allows dt = 0 (Unity's deltaTime at timeScale 0), so a NaN position reaches the host report. Guard it: run only mouse look and Publish, and keep the velocities.
- [BLOCKING] Core Rules R2 / States / F4: the grace says the body falls at once, but F4 keys its rules on state names and the state table gives Grounded the ground stick "including the grace" (−2 m/s for 0.1 s is 0.2 m, against 0.049 m from gravity). Key F4 on a physical airborne flag, and say whether air_control applies during the grace (AC15 depends on it).
- [BLOCKING] Core Rules R2 / States: Grounded→Sliding is immediate, and a sphere cast returns contact normals, so the edge of a 0.45 m foundation reads steep, drops the sprinting flag (oxygen and noise flicker) and starts the stuck timer. Confirm the face normal with a raycast, require a short dwell before Sliding, and cast with radius minus skin from higher up.
- [BLOCKING] Core Rules R2 / R11: snap-down and the controller's step-up move the camera up to 0.45 m in one frame, on every stair and foundation edge, which makes "no forced camera motion" false. Smooth only the eye's vertical offset (`eye_smooth_s` about 0.1 s), never the look direction, and say whether the view ray uses the raw or the smoothed eye.
- [BLOCKING] Core Rules R9: on a run, the stuck rule and out-of-bounds both place the player at the "nearest arrival point", which is the landing area by the ship. That is a free trip home with a full pack, and Edge Cases and Open Question 11 forbid it. On a run, place them at their last safe Grounded position.
- [BLOCKING] Acceptance Criteria:
  - Wrong as written: AC40 (Unity's Euler sign, and degrees), AC20 (vacuous: a 100 m fall lands at 44.3 m/s and never reaches 50), AC32 (contradicts R4: no sprint while Falling), AC44 ("8 s ± 1" allows 9 s).
  - Results decided by float rounding at exact boundaries: AC2 (move.y 0.70), AC23 (a 0.45 m step down), AC25 (0.09 and 0.11 s at 1/60), AC41 (a 0.15 s fade). Move the values off the boundary and state frame counts.
  - AC24 "never stop unexpectedly" cannot be measured.
  - AC45's mean hides the motion-sensitive testers, and no AC makes the comfort floor binding on an MVP build.
  - Missing: sliding transitions, and the angled wall slide at 30, 60 and 144 fps.
- [RECOMMENDED] Core Rules R3 / R10: Frozen returns before Publish, so the sprinting flag stays on through Saving, Launching Run and Ending Run. Publish both flags false while Frozen.
- [RECOMMENDED] Core Rules R10 / Dependencies: Session & Authority publishes one frozen flag with no reason, and Player Controller reads only that flag. R10 expects reasons and applies the local pause directly. The behaviour is the same, but align the interface text.
- [RECOMMENDED] Core Rules R9: the stuck timer fires on a legitimate long slope (3 m/s × 3 s is only 9 m). Count it only while net movement over 1 s is under 0.5 m; pause it while Frozen; replace the "one frame" overlap check with a time and name the overlap query.
- [RECOMMENDED] Formulas F1 / R5: a full-pack walk at 1.9 m/s is below `walk_speed`'s minimum of 2, and a full sprint (3.1) is below an empty walk (3.8), so players hold Sprint all the way home. Designer's call: split the slow by gait (walk 0.3, sprint 0.5). Add a mid-fill escape target. Take the starting gap from burrower emergence, not a fixed 10 m.
- [RECOMMENDED] Core Rules R4: auto-clearing the toggle surprises toggle users (stick drift to 0.69, a brief W release). Suspend the sprint instead of clearing it, clear after 0.25 s of zero Move, and add hysteresis (0.7 to enter, 0.6 to exit).
- [RECOMMENDED] Formulas F5 / R11: the sprint hand lowering pops 6 cm; ease it. State Reduce motion's scope (the lowering stays; placements fade). The "Unstuck" notice needs wording and a duration. Label the field of view setting in horizontal degrees.
- [RECOMMENDED] Formulas F4: leaving Sliding or a downhill run resets vy to 0, which throws away 2 to 4 m/s of downward speed (a visible float). Carry the last actual vertical speed.
- [RECOMMENDED] Tuning Knobs: skin width is unspecified, and radius 0.4 plus Unity's default skin of 0.08 is 0.96 m, too wide for the 0.9 m doorway. Add `skin_width_m` and the constraint `ground_snap_m < step_offset`. Unity's slopeLimit is in degrees. Fix the stepOffset wording.
- [RECOMMENDED] Core Rules / Player Fantasy / R12 / AC3: stale text: the lens bullet still says "35% slower, 6.2 × 0.65 = 4.0"; Pillar 3 still lists "no jump over a burrower" and R12 says each item changes escape speeds, both against the corrected jump rationale; AC3's 0.35 reads as the shipped value.
- [RECOMMENDED] Edge Cases / AC26: sprinting against a wall keeps the sprinting flag on, so oxygen drains at 0 m/s. Designer's decision.
- [RECOMMENDED] Acceptance Criteria coverage: the F5 fill hand-lowering term, the landing dip, R9's deep overlap, look before move, mouse look not clamped by F6, and Frozen→unfrozen re-checking the ground. AC11 and AC12 should state frames; AC15 should say "in the Falling state".
- [RECOMMENDED] Tuning Knobs (propagation): convert the angle keys to degrees if Game Data & Tuning's revision 2 lands with degrees only, and fix line 827 and Open Question 13 to match.
- [RECOMMENDED] Formulas F2 / F5 (nice-to-have): it is unclear whether a time of 0 under air_control means instant. 0.785 and 1.222 sit off their 0.017 step (D2 snaps them on the first click; 0.785 is just under 45°). The dip's 2 and 10 m/s constants are hardcoded. full_pack_accel_mult could also apply to turning. Ship bob off by default once the settings exist.
Note: input.md, session-and-authority.md and game-data-and-tuning.md were stamped as read during this review. Other sessions edited them while it ran (Session & Authority was committed in 92eac6c), so the next check will report them CHANGED.
Reviewed-Content-Hash: design/gdd/player-controller.md f6183f18447fc4afa4f458fe1db828bd49dc9f8a
Reviewed-Content-Hash: design/registry/entities.yaml dba2667d949f768cd92c4d8899f79aae6e9e338c
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/input.md 123a39b8d66752a5f1718db489bfbdcd16ce400d
Reviewed-Content-Hash: design/gdd/session-and-authority.md 786ef6a96e32d3e73cb35ea2120fe2acc0c3e0a8
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 3820c8782c927d3768755c3e57fac387e168babe
Reviewed-Content-Hash: design/gdd/home-valley.md 5c961ce5cd566ede00ea37f3a102576775aebcbe
Reviewed-Content-Hash: design/gdd/pack.md 17efe87b9d5bf2e236506c4e61a72b36cf6c49d5

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: systems-designer, qa-lead, game-designer, unity-specialist, ux-designer, creative-director (senior)
Blocking items: 12 | Recommended: 9
Summary: Third review, of the committed 8e8294e text. None of review 2's 8 blocking findings had been revised. Since then the doc had only gained the Later-tier additions, the lens fix and Open Questions 12 and 16 marked answered. Two advisory items now block, because their owners committed: Game Data & Tuning R5 is degrees only, and Session & Authority R3 publishes one frozen flag that Player Controller must read. The fixes stay within R2, R3, R9, R10, F2, F4, F6 and the ACs, with no redesign. Test for the next pass: a 45° wall slide at walk gives 2.687 m/s at 30, 60 and 144 fps.
Prior verdict resolved: No. Review 2's eight blockers all still stood. They were applied in revision 2, below.
Rulings (creative director):
1. Zero nothing on a head-on wall hit. Zeroing makes speed depend on the frame rate (0.43 m/s at 30 fps, 0.09 at 144). This reverses review 2's ruling (a).
2. Eye smoothing: critically damped, vertical only, 0.1 s, the lag clamped to ±`step_offset`. It runs in every state and snaps only on placement, arrival or load. It stays on under Reduce motion. The view ray starts at the smoothed eye.
3. On a run, R9 uses Asteroid World's R7/F4 by reference. "Last safe Grounded" is rejected. The chased-placement exploit goes to Asteroid World.
4. Dodge is RECOMMENDED here (Tier 3), with a hard gate: it cannot be built until its cycle meets the escape targets. Melee owns the values.
5. The designer's calls, each taken as recommended:
   - the slow is split by gait, walk 0.3 and sprint 0.5
   - the sprinting cost flag is "eligible and moving"
   - a toggled sprint is suspended; the toggle is cleared only after 0.25 s, with hysteresis 0.7/0.6
   - head bob is off by default, with no first-launch prompt
   - a mid-fill escape target, timed from `aggro_m`
Findings:
- [BLOCKING] Core Rules R3 step 8 / F2: the actual displacement feeds back into `v_h`, so wall slides and uphill speed depend on the frame rate (carried from review 2). Also, the landing dip reads `vy` after it has been zeroed.
- [BLOCKING] Core Rules R3 / F6: `dt` = 0 makes step 8 divide by zero, and a NaN reaches the host report (carried).
- [BLOCKING] Formulas F2: a time of 0 (infinite rate) × `air_control` 0 = NaN.
- [BLOCKING] Formulas F4: the slide contradicts R3; v_s on entering is undefined; averaging the normals in a V reads a symmetric V as flat; the vertical speed is thrown away on leaving a slide or a downhill (carried).
- [BLOCKING] Core Rules R2 / F4 / States: the grace is keyed on state names. The ground stick drops the body 0.2 m during the grace, where gravity alone gives 0.049 m (carried).
- [BLOCKING] Core Rules R2: sphere-cast contact normals at a ledge rim start a slide at once. A sphere cast can miss colliders that overlap its start. Skin width is unspecified (carried).
- [BLOCKING] Core Rules R2 / R11: snap-down and step-up pop the camera up to 0.45 m in one frame (carried).
- [BLOCKING] Core Rules R9: on a run the player is placed at the "nearest arrival point" (the landing area). Asteroid World R7/F4 now owns the choice (carried).
- [BLOCKING] Tuning Knobs / F3: angles are stored in rad, `rad_per_px` and `rad_per_s`, against the committed Game Data & Tuning R5, which allows degrees only.
- [BLOCKING] Core Rules R10: R10 keeps its own set of freeze reasons, but Session & Authority R3 publishes one frozen flag. The flags stay on while Frozen.
- [BLOCKING] Stale text:
  - the Pillar 3 bullet and R12's rationale
  - the jump warning in the lens bullet
  - "Space unbound" (Input binds Dodge to Space and Sneak to Left Ctrl)
  - a "walking flag" that is never published
  - AC3 still at 0.35
  - "Not written" rows for docs that now exist
  - the 0.9 m doorway (Building's is 1.2 m)
- [BLOCKING] Acceptance Criteria:
  - wrong as written: AC20, AC30, AC31, AC32, AC40, AC41, AC44
  - decided at a float boundary: AC2, AC23, AC25, AC35
  - unmeasurable: AC22, AC24, AC45 (the mean)
  - missing: the angled wall slide at 30, 60 and 144 fps; sliding transitions; dt = 0; eye smoothing; run placement; a build AC that makes the comfort settings binding
- [RECOMMENDED] Later-tier additions: chaining Dodge with sprint averages 5.53 m/s at 15/16 slots, beating a burrower. It has no state.
- [RECOMMENDED] Formulas F1 / R5: a full walk at 1.9 m/s is below `walk_speed`'s minimum; split the slow by gait. Escape targets ignore `aggro_m` and `chase_time_s`, and F1's "12 slots caught in 19 s" is in fact an escape.
- [RECOMMENDED] Core Rules R4: oxygen and noise are charged while sprinting into a wall. The toggle clears on stick drift or a one-frame release, and clearing is level-triggered, so a toggle pressed at rest is lost.
- [RECOMMENDED] Core Rules R9: the stuck timer fires on a long slope; it is not paused while Frozen; the "one frame" overlap check is unnamed; the notice has no wording or duration.
- [RECOMMENDED] Formulas F5 / R11: the sprint hand-lowering pops; the scope of Reduce motion is unstated; the bob default; Accessibility & Options' Head bob and Hit shake toggles.
- [RECOMMENDED] Later-tier additions / F1: Sneak and Block do not stack with the pack slow in F1, and their keys are not pointed to.
- [RECOMMENDED] UI Requirements: the crosshair's contrast, when it hides, and its styles.
- [RECOMMENDED] Core Rules R12: creatures shorter than `step_offset` can be stood on.
- [RECOMMENDED] Acceptance Criteria: AC3, AC9, AC11, AC29, AC37, AC39, AC43, AC46 and review 2's untested items (landing dip, fill lowering, deep overlap, look before move, F6 not clamping mouse look, stuck timer while Frozen).
Note: the unity-specialist's engine claims (SphereCast start-overlap, CollisionFlags, the overlap query and recovery) were not checked against the pinned 6.3 reference. The revision marks them "to be verified against docs/engine-reference/unity".
Reviewed-Content-Hash: design/gdd/player-controller.md 8e8294e3abdd37f5400fcb2aa10258a81cbcb430
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/input.md c248bb4725be3ec34eda9bfa11cfa1cebe99b495
Reviewed-Content-Hash: design/gdd/session-and-authority.md c3093ff8cf716fd43d743301def4d1f12fc0220f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 2a5b17e69d05a6cedfbcdd3c3a5e22d11249bc5a
Reviewed-Content-Hash: design/gdd/pack.md 8ee2e24194f02e0bff80ff7dcf83fb9c2bd8020a
Reviewed-Content-Hash: design/gdd/asteroid-world.md 6cc2c86269342fa637b64add2b07b8ab19642174
Reviewed-Content-Hash: design/gdd/creature-ai.md d4d36f1271cab701f2bd736de3c66dac0ca84240
Reviewed-Content-Hash: design/gdd/menus-and-settings.md a4737320124ed50f1c1e86eaa4f27e5b79f15c49
Reviewed-Content-Hash: design/gdd/building.md 70732ad6557a0fd58b5af8e9666413580ba21298
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md fe7ff0992dfe5fac581e7e67e9c3a0270c8de7bd

## Revision 2 — 2026-11-29 — status In Review (awaiting re-review)
Applied in the same session as review 3, under the designer's standing approval, taking the creative director's rulings and the recommended option at each choice. All 12 blocking items and all 9 recommended items are addressed in player-controller.md. Nothing else was edited.
- R3 step 8: the actual velocity feeds only *moving*, the bob, the stuck timer and the report, never `v_h`. Impact speed is stored for the landing dip.
- R3 step 1: if `dt` < 1e-6, only mouse look and Publish run.
- R3 step 2: Frozen publishes both flags as false.
- F2: an `air_control` of 0 gives a rate of 0.
- F4 rewritten: the downhill direction, crease direction in a V, entry and exit continuity, and the airborne flag.
- R2: a skin of 0.035 m, a confirming ray, `slide_enter_s` 0.1, and snap-down as a second Move.
- R11: eye smoothing; Reduce motion's scope; head bob off by default.
- R9: the run uses Asteroid World's recovery point; the stuck timer counts net movement and pauses while Frozen; a named overlap query; the notice reads "Unstuck: moved to a safe spot" for 3 s.
- R10: reads only the frozen flag.
- Angles moved to degrees: `look_sens` 0.126 `deg_per_px`, `key_turn` 109 `deg_per_s`, `pitch_max` 77, `slope_limit_deg` 45, `fov_vertical_deg` 70.
- R4: the published flag is "eligible and moving"; hysteresis 0.7 to start, 0.6 to stop; the toggle is suspended, then cleared after 0.25 s.
- R5 and F1: the slow is split by gait (pending Pack); Sneak and Block enter through `g`; a mid-fill target.
- Dodge gets a Dodging state and a build gate.
- Stale text fixed.
- ACs rewritten (1 to 46) and ten added (47 to 56).
- Open Questions 4, 9 and 13 answered; 2, 3 and 11 updated; 18 to 22 added for other docs.
- 11 new tuning keys: `sprint_exit_forward`, `sprint_clear_s`, `skin_width_m`, `slide_enter_s`, `eye_smooth_s`, `sprint_lower_s`, `land_dip_min_speed`, `land_dip_full_speed`, `stuck_net_m`, `overlap_place_depth_m`, `overlap_grace_s`.

Not applied, because they belong to other docs (in the session report):
- the registry renames `slope_limit_rad` to `slope_limit_deg` and the new keys
- Pack's gait split and mid-fill check
- Asteroid World's chased placement
- Melee Combat & Bosses' dodge values
- Accessibility & Options' Head bob default and Reduce motion precedence
- Creature AI's collider height
- Input keeping a toggled sprint across Frozen
- Building's ramp collider and the 0.40 m test value
- Menus & Settings storing the field of view in degrees
- Session & Authority closing its open conflict 1
- Perception's systems-index row

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, qa-lead, unity-specialist, ux-designer, creative-director (senior)
Blocking items: 14 | Recommended: 22
Summary: Fourth review, of the committed revision 2 text. The systems designer recomputed every worked number and all hold; review 3's twelve blockers are fixed. What failed is local: stale text from Pack's gait split, Building's foundation drop now 0.40, a mismatch with Session & Authority's frozen-flag reason, a few undefined terms (eye smoothing time, crease normals, snap probe, downhill exit speed) and test indexing. The creative director ruled on ten choices and judged that, once applied, the remaining items are other docs' handoffs, Tier 3 gated or implementation notes, and should not block approval.
Prior verdict resolved: Yes. Review 3's twelve blocking items were applied in revision 2 and hold; this review's items are new.
Rulings (creative director):
1. Eye smoothing applies only to the one-frame step-up and snap-down offsets; falls and slides are followed exactly. `eye_smooth_s` is the smooth-damp smoothing time (ω = 2 ÷ it).
2. Only Move held at zero for 0.25 s clears a toggled sprint, eligible or not; turning aside only suspends it.
3. The full-pack sprint is dominated; the claim that it stays the choice when chased is removed (a rationale correction, the designer to confirm).
4. Crease acceleration is g × (−d.y); no grace when leaving a slide.
5. Player Controller reads an on-a-run flag beside the frozen flag, and is Inactive while the flag's reason is *Not in play*.
6. Every notice-bearing placement fades through 0.2 s of black for every player.
Findings:
- [BLOCKING] Detailed Rules R5, F1, Dependencies, Tuning Knobs, Open Questions, AC3: stale "both gaits use `full_pack_slow`" text after Pack's split; the stub lacked `WalkSlow`; duplicated sentence.
- [BLOCKING] Tuning Knobs `step_offset`, Open Questions 2, AC50: Building's `foundation_max_drop_m` is 0.40 in the registry, not 0.45; AC50 tested exactly the step limit.
- [BLOCKING] Core Rules R10 / AC31: Session & Authority sets the frozen flag with reason *Not in play* for Starting to Stopping and says Player Controller never reads the session state; R10 read the state; AC31 froze the player during a waited save at home, against R10.
- [BLOCKING] Core Rules R5: no defined source for home versus run once the session state is not read.
- [BLOCKING] Core Rules R3: the dt < 1e-6 step ran mouse look before the Frozen check.
- [BLOCKING] Formulas F4: slide entry from the ground added the ground stick (walk onto 50° gave 3.97 clamped to 3.0, AC21 expects 2.44).
- [BLOCKING] Formulas F4: the second normal of a V had no source; parallel normals undefined; the crease slid at the face's g sin θ and jumped to 0 at the 0.05 cutoff.
- [BLOCKING] Formulas F4: the downhill-exit `vy` read an unspecified frame's displacement ÷ `dt` (the ground stick's own fall, or a spike on a tiny `dt`).
- [BLOCKING] Core Rules R11: eye smoothing in every state made the camera hang up to 0.45 m above the eye in a fall (above the capsule top) and drop on landing; `eye_smooth_s` undefined (at ω = 10 AC50 fails).
- [BLOCKING] Core Rules R4: a stick arcing more than 53° aside for 0.25 s cleared a toggled sprint mid-chase; a toggle switched on while strafing waited unseen.
- [BLOCKING] Core Rules R2: the snap-down needed ground within `step_offset` but the cast reached only `ground_snap_m` + 2 × skin; the grace's timing and whether it applies leaving a slide were undefined.
- [BLOCKING] Core Rules R9: an overlap query gives no depth; what 0.05 m is measured against and whether Frozen frames count were unstated.
- [BLOCKING] Acceptance Criteria: frame indexing (AC19, 20, 25, 28, 49); AC35 and AC56 start points; AC52 continuous-time value and an unsampled peak; AC53 without `w` = 1; Logic fixture missing inputs.
- [BLOCKING] Detailed Rules (tension table): the claim that a full-pack sprint stays the choice when chased is false (caught from 6 m in 4.6 s against 3.45 s walking).
- [RECOMMENDED] Later-tier additions (Dodge): 5.53 m/s inconsistent with no sprint in the cooldown (4.22); dash uses `s_walk`; full-fill gate dodged by one slot; backward dodge. Tier 3 gated.
- [RECOMMENDED] Edge Cases: drop-and-reclaim is a free escape (Pack, Creature AI).
- [RECOMMENDED] Formulas F1: the real escape edge is fill 0.70 (11.2 slots), not the 9.3-slot crossover; sprint-over-walk at every fill needs a Pack-side inequality.
- [RECOMMENDED] Formulas F4: slide plus sideways walk can reach 5.64 m/s inside the ranges; the across part's ramp rate.
- [RECOMMENDED] Formulas F2: `air_control` with an instant ramp time is a discontinuity.
- [RECOMMENDED] Formulas F3: yaw wrap method for large inputs. F5: "never more than 5" holds only at the MVP value.
- [RECOMMENDED] Core Rules R2 / R3 / R9: ground tolerance, layer mask, execution order mechanism, the first move's collision flags (engine notes, unverified against the 6.3 reference).
- [RECOMMENDED] Engine notes: SyncTransforms on placement, controller centre, yaw/pitch split, maximum allowed timestep, captureDeltaTime teardown, a 60° wedge AC, AC46 marker scope.
- [RECOMMENDED] Core Rules R11: placement was a hard cut without Reduce motion.
- [RECOMMENDED] UI Requirements: the crosshair in Run Pack, size with resolution, an owner for hiding it; the notice's caption, screen-reader event and sound.
- [RECOMMENDED] Core Rules R6: gamepad look curve and deadzone have no owner.
- [RECOMMENDED] Core Rules R9: a run softlock in a pit if Run Flow offers no return.
- [RECOMMENDED] Later-tier additions (Sneak): it only matters where `walk_noise` exists.
- [RECOMMENDED] Visual/Audio: weight cues thin with the bob off; scale sway with fill.
- [RECOMMENDED] Tuning Knobs: `fov_vertical_deg` minimum 55 is below the player setting's 60.
- [RECOMMENDED] Acceptance Criteria: AC5, 6, 9 (file I/O), 16, 23, 24, 29, 41, 43, 45, 48, 54 rewrites; missing ACs (downhill exit, placement fade, Inactive on unload, 44° exit, dead while sliding, execution order, Look in Build, slow clamp).
Reviewed-Content-Hash: design/gdd/player-controller.md 17b836e41cf0e84922d218d803965efeff47c24c
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/pack.md 3e658e313b9a1a05659153ec8ed70588ebba7986
Reviewed-Content-Hash: design/gdd/session-and-authority.md bbada129d122c4c6b118afba79b2dd75655b4a0d
Reviewed-Content-Hash: design/gdd/input.md 82f87971d6c90c60a050e5f510633edd1019c4c3
Reviewed-Content-Hash: design/gdd/building.md 62361c5e2582f8abd94e18c4dfac756baa4e4650
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md 1d2619789af9121115726fff6b25d27a79276f11
Reviewed-Content-Hash: design/gdd/creature-ai.md 5acc6753e075d983506018f32681238c6a37716d
Reviewed-Content-Hash: design/gdd/asteroid-world.md 34be58e2d0c0b75c058d3c7c308fb2d853df054d
Reviewed-Content-Hash: design/gdd/home-valley.md a74bada785b566666db6657e6b7441930a63b4b5
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md fdd1c85fdd6b18be2d8d71dc8045dec81a61d55d
Reviewed-Content-Hash: design/gdd/menus-and-settings.md 60d0a8745a191b9e9137656c51591f164c3bb762
Reviewed-Content-Hash: design/gdd/oxygen.md f4f03a67dfbe5260599e664821be26c00bcb3e6f
Reviewed-Content-Hash: design/gdd/perception.md c72a6807d09cc481e71e15cc356c2670c9cd0b66

## Revision 3 — 2026-11-29 — status In Review (awaiting re-review)
Applied in the same session as review 4, under the designer's standing approval, taking the creative director's rulings and the recommended option at each choice. All 14 blocking items are addressed in player-controller.md; the recommended items are applied where cheap and in-doc, and the rest are listed in Open Questions 21 and 23 to 28. Nothing else was edited.
- R2: the grace and slide dwell timed (0 in the first frame, Falling once greater); no grace leaving a slide; a snap probe over `step_offset` + 2 × skin, accepted only on a collision from below and a walkable ray; the ground tolerance (0.065 m), layer mask and triggers.
- R3: the Frozen check is step 1, the dt step is step 2 (only a debug time scale of 0 causes it); the first move's collision flags are kept; step 11 reads this frame's flags; the execution order mechanism is named.
- R4: only zero Move for 0.25 s clears the toggle, eligible or not; turning aside suspends.
- R5: Pack's `Fill`, `SprintSlow` and `WalkSlow`; the on-a-run flag; slows clamped to 0 to 0.6; the stub supplies both slows.
- R9: overlap depth by a penetration computation on the real capsule; Frozen and dt-skipped frames do not count; every notice-bearing placement fades through 0.2 s of black.
- R10: Inactive while no session or the flag's reason is *Not in play*, and on place unload; Frozen for every other reason.
- R11: eye smoothing on one-frame steps only, smooth-damp with ω = 2 ÷ `eye_smooth_s`; Reduce motion no longer owns the placement fade.
- F1: the gait split everywhere; the 0.70 (11.2-slot) escape edge; the full-pack-sprint rationale; the sprint-over-walk inequality.
- F3: yaw wrapped by `Repeat`. F5: the rate cap reads `bob_max_rate`.
- F4: slide entry from the ground leaves out the ground stick; the downhill exit uses the last ground plane, `vy = min(0, −(v_h · n_g) ÷ n_g.y)` (the systems designer's proposed displacement form was rejected: subtracting the ground stick cancels the whole drop); the V's second normal from the move's contacts, parallel normals as one plane, crease acceleration `g × −d.y`, `vy = v_s × d.y` on leaving.
- Tension table, States, Interactions, Dependencies, Tuning Knobs (`step_offset`, `sprint_clear_s`, `eye_smooth_s`), Visual/Audio, Game Feel and Edge Cases updated to match.
- ACs: the Logic fixture lists every injected input; a frame convention; AC3, 5, 9, 16, 31, 35, 49, 50, 52, 53, 54, 56 rewritten; AC57 to 63 added.
- Open Questions 2, 20 answered and closed; 10, 11, 21 updated; 23 to 28 added. Decisions 40 to 46.

Not applied, because they belong to other docs (in the session report):
- the registry's `move_target_speed` expression and notes (still one `full_pack_slow`, full walk 1.9)
- Session & Authority publishing the on-a-run flag and confirming no flag in Off and Refused (Open Questions 24)
- Pack or Creature AI closing drop-and-reclaim (Open Questions 25)
- the HUD, Accessibility & Options, Audio, Input and Run Flow items (Open Questions 28)
- Melee Combat & Bosses' dodge values at Tier 3 entry (Open Questions 21)
- the designer's confirmation of the full-pack-sprint rationale (Open Questions 23)

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 1 (fixed in this session) | Recommended: 3
Summary: Narrow re-review (two questions: are review 4's blockers resolved, and does any MVP rule contradict another doc or make the system unbuildable). The freshness check reported the doc changed, so a full review would normally run; the designer's narrow scope was applied instead. 13 of review 4's 14 blockers hold in the text. The frame-indexing blocker was only partly fixed: AC25 and AC49 still expected Falling or Sliding at frame 7, where the grace or dwell timer is exactly 0.1 s and R2 needs it greater, so it first changes at frame 8. Fixed here. No MVP rule contradicts an owning doc: Session & Authority R3 now publishes the on-a-run flag and *Not in play* reason; the registry's `move_target_speed` has the gait split; Building's 0.40 m drop fits under `step_offset` − skin (0.415).
Prior verdict resolved: Partly. 13 of 14 held; the frame-indexing item fixed in this session.
Findings:
- [BLOCKING] Acceptance Criteria AC25, AC49: frame 7 sits exactly on the 0.1 s grace and slide-dwell threshold; changed to frame 8 (fixed in this session).
- [RECOMMENDED] Open Questions 24: answered by Session & Authority R3; marked Done (applied).
- [RECOMMENDED] Cross-doc (Pack R6, line ~294): still says Player Controller "decides from the session state" when the slow applies; it reads the on-a-run flag (Pack to reword).
- [RECOMMENDED] Formulas F4: in a V, `v_s` carried in is set to 0 at once when the crease levels past `|c.y|` < 0.05, not eased; a playtest note.
Reviewed-Content-Hash: design/gdd/player-controller.md 4abd9c0f804b9164ee8204add75a33a19860bc07
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/pack.md 6020e0d6373f3bf184d6ca2976823c65792a8014
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873

## Revision 4 — 2026-11-29 — status In Review (awaiting re-review)
Applied in the same session as the narrow re-review: AC25 "absent for 7 frames" → 8, AC49 "Sliding by frame 7" → "on frame 8", each noting the threshold frame is untested; Open Questions 24 marked answered. Nothing else edited. A narrow re-review that checks only AC25 and AC49 should be enough to approve.

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full — narrow confirmation: AC25 and AC49 now expect frame 8 (timer 7 ÷ 60 > 0.1), consistent with R2; status set to Approved.
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232

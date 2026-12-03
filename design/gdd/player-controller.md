# Player Controller

> **Status**: Approved (2026-11-29, narrow lean re-review after revision 4's AC25 and AC49 frame-indexing fix)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-03 (pre-production gate fix: `hands_fov_vertical_deg` added to the Tuning Knobs with its range, 45° to 70° step 1); 2026-12-01 (ADR-0010 sync, designer confirmed: R11's fixed hands field of view is `hands_fov_vertical_deg` 55° vertical); 2026-11-30 (ADR-0008 sync: R3's order comes from ADR-0005's `LocalMovement` slot, not script execution order; Open Questions 27 decided by ADR-0008, its verifications pending); 2026-11-30 (ADR-0007 accepted: Game Feel and AC 46 now name the reference machine (ADR-0007)); 2026-11-30 (cross-GDD review r3: W2: Perception and Run HUD downstream rows Hard, matching their upstream rows; W3: Pack row no longer says Pack is missing from the index); 2026-11-30 (gate-concern fixes, cross-GDD review r2: Run Flow and Hunter Escalation downstream (Hard); Open Questions 3 closed; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-29 (revision 3: review 4 findings and the creative director's rulings; revision 2 earlier the same day: review 2 and 3 findings; later-tier additions requested by Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 2 (Risk is a choice)
> **Creative Director Review (CD-GDD-ALIGN)**: CONCERNS (accepted) 2026-11-28 — run in-session as a checklist (no agent spawned). Pillars 1, 2 and 3 are served by rules, not only the fantasy text: F1 (the pack slows the body; full-pack sprint below burrower speed), R4 (sprint forward only), R6 (unsmoothed look), R12 (no rescue mobility). One concern: R5 applies the pack's slow at home too, so walking a full haul to the stash could make the home payoff (Pillar 5, the concept's "unpacking the haul at home is satisfying") feel sluggish. Accepted for now as one consistent body; recorded as Open Question 8 for the first playable. Pillar 4 does not apply. No anti-pillar is crossed. **Revision 1:** the concern is resolved: the slow now applies on a run only (R5, Open Question 8).

## Summary

Player Controller is the player's first-person body: walking at 3.8 m/s,
sprinting forward at 6.2 m/s, slowed on a run by the pack's fill, looking with
an unsmoothed mouse, falling, sliding and colliding, with no jump. It runs on
the player's own client, reports position to the host for range checks, and
publishes the view ray every tool and interaction aims with. Its speeds set
the run's stakes, written as escape targets: an empty pack outruns a burrower,
a full one is caught within 8 seconds.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Input, Session & Authority, Game Data & Tuning, Pack, Home Valley`

## Overview

Player Controller is the player's body in first person: walking, sprinting,
looking, falling, bumping into rock and walls, and the camera at eye height
that every other system aims through. The player uses it every second of play,
at home and on a run. Its numbers are small and few: a walk speed, a sprint
speed, how much a heavy pack slows you, how fast the view turns. Those numbers
decide most of how the game feels, and they set the stakes the run's other
systems lean on: how long the walk back to the ship takes with a full pack, and
whether you can outrun what is chasing you.

It runs on the player's own client, as ADR-0001 decided ("Player movement and
look | Owning client"): movement is never a request and never waits for the
host. The client reports its position, and the host trusts it for range checks
(pickup, mining, extraction). Player Controller also supplies the *view ray*
(the line from the eye through the centre of the screen) that Mining,
Gathering, Building, Stash and Crafting use to find what the player is looking
at. It does not own the actions themselves (Input does), what the tools do
(their owners), health or death (Health & Damage, Run Flow), or where the
player may go (Home Valley and Asteroid World supply bounds and arrival
points).

## Player Fantasy

**Framing:** Direct. The player feels this system in every step and every turn
of the head.

**Creative-direction lens applied** (`lens-creative-director.md`, in-session,
no agent spawned). Three candidate framings:

1. **"Every step home is heavier."** Anchor moment: turning for the ship with a
   glowing, full pack, and feeling your sprint come out slower than it was on
   the way in. Pillar 1: *"Every system exists to make loot more desirable or
   getting it home more tense."* Asks of the design: the pack's weight must be
   felt in speed, the empty-pack walk must feel brisk, and the difference must
   be obvious within seconds.
2. **"Careful hands, steady feet."** Anchor moment: easing round a boulder,
   looking before stepping into the open. Concept, Moment-to-Moment: *"tense
   and deliberate"*. Asks of the design: precise, unsmoothed look; no slide or
   drift; nothing that makes the body do what the player did not ask.
3. **"A light, quick body."** Anchor moment: darting between rocks. Risk: works
   against Pillar 2's chosen risk and Pillar 1's weight; a body that can always
   escape makes the haul safe.

**Chosen (autonomous, recommended):** framing 1, with framing 2 as how it must
feel moment to moment. Framing 3 is rejected as a clash with Pillars 1 and 2,
not as a style choice.

> *Your body is how you carry your fortune. Empty, you move briskly and turn
> exactly where you look; every step does what you asked. As the pack fills,
> you slow, and the walk back to the ship becomes the price of the haul: with
> a full pack you cannot outrun a burrower, so the choice to stay for one more
> seam is a choice you feel in your legs.*

What it serves:

- **Pillar 1.** On a run, the pack's fill slows the body (Pack's
  `full_pack_slow`, applied here, F1; not at home, R5). The walk back is where "pressure rises with the value
  carried" (concept, Short-Term) is felt, not shown in a number.
- **Pillar 2.** Movement is predictable and readable: the same input always
  gives the same motion, look is never smoothed or accelerated (Input, F4), and
  speeds are fixed, so a player can judge in advance whether they can make it
  back. Danger is something they *chose* to get close to.
- **Pillar 3.** The body does not get a rescue: no sprint, slide or (from
  Tier 3) dodge that outpaces a hunter with a full pack. The art is friendly;
  the legs are honest.

## Detailed Design

### Core Rules

**Specialist lenses applied before drafting** (in-session, no agents spawned).
Two routing rows fit (**Animation, character movement** and **Camera, input,
controls**), so their union is used: `game-designer` (primary in both);
`ux-designer` (feel), `gameplay-programmer` (feasibility and feel),
`art-director` (pose and motion), `technical-artist` (rig and camera
constraints).

- **game-designer.** Movement speeds are the run's real clock alongside oxygen:
  walk 3.8 m/s and sprint 6.2 m/s bracket the burrower's 4.4 m/s (prototype,
  retest round 2), so an empty-pack sprint escapes and a walk does not; a full
  pack (50% slower, Pack's `full_pack_slow` 0.5) cannot escape even sprinting
  (6.2 × 0.5 = 3.1). That is intended. *Warning:* anything that adds
  horizontal speed (a chained dodge, backwards sprint while watching the
  threat) undoes it. A jump adds none; it is left out for collision scope
  (tension table).
- **ux-designer.** First-person comfort: a steady horizon, no forced camera
  motion, head bob off-able, a field of view wide enough not to feel cramped
  (motion sickness is the main risk for a first-person game). Every movement
  key must do something visible at once. *Warning:* instant start and stop
  feels twitchy in 3D; a short ramp reads as weight.
- **gameplay-programmer.** Owner-side `CharacterController` with manual gravity
  (the documented pattern, physics reference); frame-rate independent; clamp
  very long frames so the capsule cannot pass through thin walls. Movement
  never touches the Simulation. *Warning:* jumping onto built pieces and
  creatures multiplies collision cases for a first 3D game.
- **art-director.** The player's own body is hands, tool and a helmet lamp
  (art bible, Section 5). Teammates later see a rounded suit with the square
  pack; their walk and sprint read by pack bounce. Nothing in this system adds
  colour.
- **technical-artist.** Camera at eye height on the capsule; hands and tool on
  a separate camera layer so they never clip into walls; one field of view.

**Tensions found and how they were settled** (autonomous mode: the recommended
option, logged; the designer reviews at the first playable):

| Tension | Options | Chosen |
|---|---|---|
| Jump? (ux-designer: building games usually have it · game-designer and gameplay-programmer: it breaks escape speeds and multiplies collision cases) | A: no jump in the MVP; a step-up height and Building's stairs · B: add Jump on Space | **A.** A hop adds no horizontal speed, so the escape bracket is not the reason (corrected in revision 1): no jump keeps collision cases within a first 3D build's scope and Building's pieces simple. Space carries no jump (Input binds it to Dodge from Tier 3). Building must keep any piece edge the player walks onto at or below the step height, or give stairs (Open Questions, 1 and 2) |
| Start and stop (gameplay-programmer: the prototype was instant and tested · ux-designer: instant is twitchy in 3D) | A: instant · B: a short ramp, 0.12 s up and 0.08 s down | **B.** Reads as weight without feeling slow; tunable to 0 |
| Head bob (art and feel vs comfort) | A: none · B: subtle (2 cm), with a player setting to turn it off · C: strong | **B.** *Revision 2:* the bob is **off by default**; a Head bob player setting turns it on at 2 cm (R11) |
| Sprint direction (prototype: any direction · game-designer: backwards sprint lets the player watch the threat while escaping) | A: any direction · B: only while moving forward; strafing and backing up stay at walk speed | **B.** Escaping means turning your back on the danger (Pillar 2: a chosen risk). Oxygen and noise follow the same rule |
| Fall damage | A: none in the MVP · B: damage over a height | **A.** No pits or cliffs are planned in either map; Health & Damage can add it later |
| *Revision 1.* Pack slow at home (CD-GDD-ALIGN concern; game-designer) | A: everywhere, one body · B: on a run only | **B.** At home there is no threat and no oxygen cost, so the slow would be a tax with no choice; Pillar 1's tension lives on the run and Pillar 5's payoff at home |
| *Revision 1.* How close the race with a burrower is (game-designer: at 14 of 16 slots the gap closes at 0.1 m/s, 100 s from 10 m) | A: keep the prototype numbers · B: set escape targets and re-solve the values | **B.** Targets in R5; the values belong to Pack and Creature AI (Open Questions, 10) |
| *Revision 1.* How the slow grows with fill (game-designer: weight bands · systems-designer: linear is simplest to tune) | A: linear in fill, plus a second cue · B: weight bands | **A**, with the hands lowering and footsteps getting heavier as fill grows (Visual/Audio); bands left to Pack and playtest (Open Questions, 14) |
| *Revision 1.* Sprint threshold (systems-designer, game-designer: near-sideways and light-push sprints) | A: any forward part · B: forward part at least 0.7 | **B.** Allows a keyboard diagonal, refuses strafing and a light push slower than a walk |
| *Revision 1.* Ramp and fill (game-designer) | A: the ramp ignores fill · B: speeding up takes longer with a full pack | **B**, `full_pack_accel_mult` 1.5 on a run; stopping is unchanged |
| *Revision 2.* One slow for both gaits (game-designer: a full walk of 1.9 m/s is below `walk_speed`'s own minimum and a full sprint, 3.1, is slower than an empty walk, so players hold Sprint all the way home) | A: one `full_pack_slow` · B: split by gait, walk 0.3 and sprint 0.5 | **B** (creative director). A full walk of 2.66 m/s is a walk someone chooses and is still caught. Pack owns both values, `full_pack_walk_slow` 0.3 and `full_pack_slow` 0.5 (R5, Open Questions 18, answered). *Revision 3:* with a full pack, running cannot outpace a creature (caught from 6 m in 3.45 s walking, 4.6 s sprinting); the full-pack escape is dropping ore, and sprinting saves the player only below a fill of about 0.70 (F1). This is a rationale correction, not a mechanic change (designer to confirm, Open Questions 23) |
| *Revision 2.* What the sprint costs against a wall (game-designer: oxygen and noise were charged at 0 m/s) | A: charge while sprint is eligible · B: charge only while eligible and moving | **B.** Speed selection still uses eligibility, so there is no loop (R4) |
| *Revision 2.* Toggle sprint clearing (game-designer, ux-designer: stick drift or a one-frame W release killed the sprint mid-chase; a toggle pressed at rest was cleared at once) | A: clear whenever Move stops or turns aside · B: suspend, and clear only when a sprint ends and stays ended for 0.25 s | **B**, with hysteresis: forward 0.7 to start, below 0.6 to stop (R4). *Revision 3 (creative director):* only Move held at zero for 0.25 s clears the toggle; turning aside suspends it and never clears it, so a stick arcing round a boulder keeps the sprint |

---

**R1. Who runs it.** Player Controller runs on the client that owns the
player (ADR-0001). It reads Input's Move, Look, Turn, Look Up/Down and Sprint
every frame in Input's On Foot and Build contexts, and Move and Sprint (not
Look) in Run Pack (Input, R3 and R4), moves
the player's capsule with collision against the world and built pieces, and
reports the resulting position and facing to the Authority layer. On other
peers (co-op, later) the player is shown from those reports. Movement is never
a request, is never refused, and never waits for a tick. Its numbers come from
`tuning.player_controller`, read on every peer (Game Data & Tuning, R10), held
as 64-bit floats (its R3) and narrowed to 32-bit at the engine boundary
(`CharacterController`, vectors). A new catalog revision is used from the next
frame; the ramp (F2) absorbs any speed change.

**R2. The body.** A standing capsule, `capsule_height` 1.8 m and
`capsule_radius` 0.35 m, with the eye (the camera) at `eye_height` 1.6 m above
the capsule's base. The player never crouches, crawls, swims, climbs or jumps
in the MVP. They can walk up a step of up to `step_offset` 0.45 m without
stopping, and up a slope of up to `slope_limit_deg` 45°. On ground steeper
than that they cannot walk up, and slide down it (F4). The controller's skin
width is `skin_width_m` 0.035 m (about a tenth of the radius; Unity's default
of 0.08 is too wide for the capsule), and its minimum move distance is 0.

*Ground check.* Each frame, after moving (R3, step 9), a sphere of radius
`capsule_radius − skin_width_m` is cast straight down from the lower sphere's
centre raised by `skin_width_m`, over `ground_snap_m` + 2 × `skin_width_m`,
against the world and built pieces (not the player, not triggers). The cast
gives a contact point; at an edge its contact normal can read any angle, so
the slope is **confirmed** with a ray straight down from 0.05 m above the
contact point, nudged 0.01 m towards the capsule's axis, over 0.15 m. The
ray's face normal is the ground's slope. If the ray misses (the contact is on
a ledge's rim), or its normal is walkable, the ground counts as walkable. The
cast and rays use a layer mask of the world and built pieces and ignore
triggers. Because the capsule floats `skin_width_m` above the ground and the
cast starts raised, the ground counts as found when it is within
`ground_snap_m` − `skin_width_m` (0.065 m) below the capsule's base. The
controller's own grounded flag is not used: it reads true on steep slopes and
flickers on bumps. *(The cast and ray calls are to be verified against
`docs/engine-reference/unity` at implementation: a sphere cast may ignore
colliders its start sphere already overlaps, which the raised start
avoids.)*

*Snapping down.* While on the ground (Grounded the previous frame, not
Sliding) and moving, if the ground check finds no ground, a second, longer
**snap probe** runs: the same sphere cast from the same start, over
`step_offset` + 2 × `skin_width_m`, then the same confirming ray. If it finds
walkable ground, the capsule is moved down onto it in the same frame by a
second `CharacterController.Move` straight down by the probe's distance less
`skin_width_m` (never a transform write, which the next move can undo). The
snap is accepted only if that move reports a collision from below and the
confirming ray under the new position reads walkable; otherwise the body is
airborne. The collision flags step 8 reads are the ones the **first** move
returned (R3), never the snap's. Walking down a step or a slope never counts
as a fall.

*Airborne.* The body is **airborne** in any frame where the ground check found
no ground and there was nothing to snap to. Being airborne is physical: it
starts gravity at once (F4), turns the ground stick off and puts F2 at
`air_control`, whatever the state.

*Grace.* From Grounded, the *state* becomes Falling only after
`coyote_time_s` 0.1 s of being airborne. During that grace the Grounded flags
hold (sprinting, bob, footsteps), so the sprinting flag, and the oxygen and
noise it costs, never flicker on rough ground. The grace delays only those
flags, never the body. *Timing (revision 3):* the grace timer is 0 in the frame
whose ground check first finds no ground and adds `dt` in each later airborne
frame; the state becomes Falling once it is **greater than** `coyote_time_s`.
There is **no grace when leaving a slide**: Sliding becomes Falling in the
first frame without ground (a slide is already off walkable ground, so there
is nothing to forgive).

*Entering a slide.* The state goes from Grounded to Sliding only after the
confirmed ground has been steeper than `slope_limit_deg` for `slide_enter_s`
0.1 s, timed like the grace (0 in the first steep frame, then adding `dt`,
Sliding once greater than `slide_enter_s`); leaving a slide is immediate. The
rim of a step or a foundation edge never starts a slide.

**R3. Each frame, in this order.** Player Controller runs in the frame update
(never the fixed update), after Input has updated its actions (Input, R3):

1. **Frozen?** If Frozen (R10), only step 12 runs, publishing the sprinting
   and moving flags as **false** and the unchanged position; no look, no
   movement, and the velocities are kept for when the freeze ends. This is
   checked first, so nothing below runs while Frozen.
2. **Step.** `dt` from F6. If `dt` is below 1e-6 (the engine's scaled frame
   time is 0, which only a debug or tool time scale of 0 causes: pause never
   changes the time scale, Session & Authority decision 27), only step 3's
   mouse look (under step 3's rules) and step 12 run, step 12 republishing
   the previous frame's flags; steps 4 to 11 are skipped, every velocity and
   timer is kept, and the frame does not count towards any timer. Nothing
   divides by `dt`.
3. **Look.** Yaw and pitch from F3 (skipped while dead, R10). Mouse look uses
   this frame's mouse movement and is never clamped by F6; keyboard look uses
   `dt`. Looking before moving means this frame's movement uses this frame's
   facing.
4. **Target.** The target speed (F1) and the target velocity: that speed along
   the Move direction, turned by the facing's yaw only (looking up or down
   never changes walking speed or direction). Dead or no Move: target 0.
5. **Ramp.** The intended horizontal velocity `v_h` moves towards the target
   (F2); while airborne at `air_control` of the rate. While Sliding, F4's
   slide replaces the part along the slope and F2 ramps only the part across
   it.
6. **Vertical.** The ground stick, the fall or the slide (F4).
7. **Move.** One `CharacterController.Move` with the combined velocity × `dt`;
   it sweeps the capsule and slides it along what it hits. The position
   before and after, and the collision flags this call returns, are recorded
   (the snap-down's later move must not overwrite them, R2).
8. **What happened.** The actual displacement ÷ `dt` gives the *actual
   velocity*, used only for the moving flag (R4), the bob (F5), the stuck
   timer (R9) and the position report (R8). **It never feeds back into
   `v_h`**: hitting a wall changes where the body went, not what the player
   is asking for, so speed along a wall or up a slope does not depend on the
   frame rate (a 45° wall slide at walk moves at 2.687 m/s at 30, 60 and
   144 fps). If the move was stopped from below while airborne, the vertical
   speed is stored as the impact speed `vy_impact` (for the landing dip, F5)
   before the landing rule (F4) sets it; if stopped from above, the vertical
   speed is set to 0.
9. **Ground.** The ground check, snap down, airborne flag, grace and slide
   dwell (R2) update the state (Grounded, Falling, Sliding).
10. **Bounds.** The kill height, bounds, stuck and overlap checks (R9).
11. **Presentation.** The eye's smoothed height (R11), head bob, hand sway,
    hand lowering and landing dip (F5).
12. **Publish.** The view ray (R7), the sprinting and moving flags (R4), and
    the position report (R8).

`v_h` is changed only by F2, by placement (R9), by the Dead ramp (R10) and by
F4's slide rules; no momentum is carried beyond them. Player Controller runs
after Input in the frame and before any system that casts the view ray in the
same frame. **Decided 2026-11-30 by ADR-0008 (D3) and ADR-0005:** the order
is not set with the engine's script execution order; Player Controller runs
once per frame from the frame pipeline's `LocalMovement` slot (P4), after
Input's snapshot (P2) and the frame physics sync (P3), before targeting (P5),
never from its own `Update` or `FixedUpdate` (same order, different
mechanism). Step 11 reads this frame's sprinting and moving flags,
computed from step 8; step 12 publishes the same values.

**R4. Sprinting.** The player's sprint is **eligible** while all of these
hold: Sprint is active (held, or toggled on: Input's setting); the Move axis's
forward part is at least `sprint_min_forward` 0.7 to start (`move.y` ≥ 0.7,
which allows a keyboard diagonal, 0.707, and a stick pushed mostly forward)
and stays eligible until it drops below `sprint_exit_forward` 0.6
(hysteresis, so stick drift around 0.7 does not flicker it); the player is
Grounded (including the grace, R2); no canister is in use (Oxygen R5.3);
they are not dead, sneaking or blocking (later tiers). While eligible, F1 uses `sprint_speed` instead of
`walk_speed`. Moving sideways, backwards, at a shallow diagonal or with a
light push is at walk speed, Sprint or not. Sprint is live in On Foot, Build
and Run Pack (Input's action table).

*The toggle belongs to Input.* In toggle mode Input holds the toggle (its
settings; its context table resets it on Panel and Menu, not Frozen). Player
Controller keeps no toggle of its own. A sprint that stops being eligible is
**suspended**, not cleared: turning aside (forward below
`sprint_exit_forward`) never clears it, however long it lasts, and pushing
forward again resumes it. *Revision 3 (creative director):* Player
Controller calls Input's `ClearToggle(Sprint)` only when Move has been at
zero for `sprint_clear_s` 0.25 s, counted only after Move has been non-zero
at least once since the toggle was switched on, and when the player is placed
(R9). The rule does not ask whether the sprint was ever eligible, so a toggle
switched on at rest or while strafing ends at the player's next stop instead
of waiting unseen. A toggle switched on while standing still stays on until
the player moves and stops again; a one-frame release of W to steer round a
boulder, or a stick arcing well aside, keeps the sprint.

*Sprinting*, the flag published every frame, is **eligible and moving**;
*moving* is the actual horizontal speed (R3, step 8) at or above
`moving_threshold` 0.1 m/s. Oxygen uses *sprinting* for faster oxygen use
(the prototype's `sprint_oxygen_mult`) and Perception for sprint noise
(`sprint_noise`); both read the same flag, so the player never pays one cost
without the other, and a player sprinting into a wall pays nothing. Speed
selection uses eligibility, not the published flag, so there is no loop
between speed and the flag. There is no stamina in the MVP: oxygen is the cost
of sprinting on a run, and at home sprinting is free.

**R5. The pack's weight.** The pack's fill (0 when empty, 1 when full; by Pack
F1 it is slots used ÷ `pack_slots`, so a slot of sticks weighs the same as a
slot of ore) and the full-pack slow come
from Pack through a read-only pack-load interface handed to Player Controller
when it is built. *Revision 2:* the slow is **split by gait**: a walking slow
(0.3) and a sprinting slow (0.5), so a full walk is 2.66 m/s (a pace someone
chooses, and still caught) and a full sprint 3.1 m/s. Pack owns both values,
`full_pack_walk_slow` and `full_pack_slow` (its R6; Open Questions 18,
answered); the interface gives `Fill`, `SprintSlow` (`full_pack_slow`) and
`WalkSlow` (`full_pack_walk_slow`) (Pack R6). **The slow applies only on a
run** (Session & Authority's Launching Run, In Run and Ending Run states): at
home F1 and F2 use fill 0, so carrying a haul from the landing spot to the
stash is at full speed (revision 1; Open Question 8 resolved). Player
Controller learns home or run from one read-only **on-a-run** flag Session &
Authority publishes beside the frozen flag (true in Launching Run, In Run and
Ending Run); it never reads the session state itself (revision 3, creative
director; asked of Session & Authority, Open Questions 24). On a run the fill
slows walking and sprinting, each by its gait's slow (F1), and makes speeding
up slower (F2). A slow reported outside 0 to 0.6 (a bug) is clamped to that
range and logged once per distinct bad value, as the fill is (Edge Cases).
Until Pack exists, a stub supplies fill 0 and both slows from Game Data &
Tuning's records, so the tuning loader never fails and tests use a fake.

*Escape targets.* The run's escape test, which Pack's `full_pack_slow` and
Creature AI's `burrower_speed` must meet together with this system's speeds:
with a **full pack**, a burrower 10 m behind catches a forward-sprinting
player in **at most 8 s**; with an **empty pack**, the player gains 10 m on it
in **at most 6 s**. With `sprint_speed` 6.2 and `burrower_speed` 4.4, the empty
target is met (1.8 m/s, 5.6 s). The full target needs the sprinting slow
(`full_pack_slow`) ≥ 0.492:
the prototype's 0.35 failed (caught after 27 s), so Pack now sets 0.5,
provisional (Pack F5's escape check: caught after 7.7 s). A chase really
starts when a burrower wakes, at Creature AI's `aggro_m` (6 m) or closer, and
a burrower gives up after its `chase_time_s` (16 s); 10 m is kept as the
worst case for being caught, and from 6 m a full pack is caught in 4.6 s.
*Mid-fill target (revision 2):* at fill 0.75 a forward-sprinting player is
caught from `aggro_m` within `chase_time_s` (now 11.4 s), so the pack's
weight matters before it is full. Pack and Creature AI own those values; AC 9
checks the shipped data (Open Questions, 10 and 18). The targets are
provisional until playtest.

**R6. Looking.** Look turns the view by Input's look value (raw mouse counts,
Input F4) times `look_sens` (degrees per raw count);
Turn and Look Up/Down turn it at `key_turn` per second (F3). Turning left and
right (yaw) is unlimited; looking up and down (pitch) is limited to
`pitch_max` 77° either way. Look is never smoothed,
accelerated or eased by this system (Input, F4: "never smoothed or accelerated
by this system"); the camera turns in the same frame the mouse moves.

**R7. The view ray.** Every frame Player Controller publishes the view ray:
from the eye, through the centre of the screen, in the facing direction
(yaw and pitch). The eye is the camera's actual position: the **smoothed**
eye height (R11), without the head bob, so the player aims at what they
see. Systems that act on what the player looks at (Mining,
Gathering, Building, Stash, Crafting, Pack pick-up, Run Flow's exit) cast it
themselves with their own reach and layers. Player Controller does not decide
what is targeted and has no crosshair logic beyond the ray.

**R8. Reporting to the host.** The owning client reports position (the feet
point: the bottom of the capsule, on the ground; Gathering's and Pack's reach
checks measure from it), yaw, pitch
and the sprinting and moving flags to the host every tick (Session &
Authority's tick rate), as owner-authoritative state (ADR-0001: Netcode's
owner authority mode). The host uses the latest report for range checks; it
does not check speed or collision (accepted shortcut, ADR-0001, to revisit
before networked melee).

**R9. Placing the player.** When the place in play (Home Valley at home,
Asteroid World on a run) says where the player goes (an arrival point at home,
the landing area at the start of a run), Player Controller places the capsule
there: the `CharacterController` is disabled, the capsule's centre is set to
the point + up × (`capsule_height` ÷ 2 + `skin_width_m`) and the facing set,
and it is enabled again (a position set on an enabled controller can be undone
by its next move); the pitch is the place's (an arrival point's baked pitch,
Home Valley R3, 0° to −12°; 0 where the place gives none, decided 2026-11-29
after Home Valley's re-review), all velocities 0, the grace, slide-dwell and stuck
timers cleared, the eye's smoothing snapped to the new height (R11), and Input
asked to clear the sprint toggle (R4). Placing never touches the frozen flag
(R10): a player placed while frozen stays frozen. If there is no ground under
the point, the player starts Falling.

Each place supplies its arrival points, its bounds (an axis-aligned box) and
its kill height (a height below which the player is lost). After each move
(R3, step 10), if the player is below the kill height or outside the box,
Player Controller asks the place where to put them and places them there. The
place owns the choice; this document copies none of its rules: at home, Home
Valley's arrival point (its R3 and R6); **on a run, Asteroid World's recovery
point (its R7 and F4), never the landing area unless that rule picks it**.
On a run the position it passes is the player's **last grounded position**
(the feet point after the last move that ended Grounded), never where they
fell to, as Asteroid World's F4 reads it.
At home the choice is one call, Home Valley's `PlacementFor(position,
reason)` (its R3), with reason Out of bounds, Stuck or Return to arrival
point; Player Controller never picks the nearest arrival point itself, and the
bounds box is the one Home Valley defines (its R6). The player's position is
never saved: loading always places them (Home Valley, R8).

*Stuck rule.* With no jump, a player can be trapped. The stuck timer counts
while the player is Sliding and their actual net movement over the last 1 s
is under `stuck_net_m` 0.5 m (a V between two steep slopes, or a level crease
in one, F4), and pauses while Frozen; a long, real slide down a slope keeps
moving and never counts. A fall is not counted, since it ends on the ground or
below the kill height. After `stuck_time_s` 3 s the player is placed by the
place as above. A player Grounded in a pit or a ring of their own walls is
not detected automatically (they may be standing still on purpose); the pause
menu's return gets them out (Home Valley at home; on a run Run Flow's R11
lets them return whenever no nearby awake creature has a path to them, Open
Questions 11).

*Deep overlap.* The controller's overlap recovery is on. After each move a
capsule overlap query (the controller's sphere centres, radius minus 0.01 m,
world and pieces only, triggers and the player's own collider skipped)
finds what the capsule touches; an overlap query gives no depth, so for each
collider found the penetration depth of the **real** capsule (full radius)
into it is computed, and the largest is the depth. If that depth stays above
`overlap_place_depth_m` 0.05 m for `overlap_grace_s` 0.25 s of counted frames
(Frozen frames and `dt`-skipped frames do not count), the player is placed by
the place as above. *(The query and penetration calls, and whether the
penetration call takes the controller itself or needs a matching capsule
shape, are to be verified against `docs/engine-reference/unity` at
implementation; the pinned reference does not cover them, Open Questions 27.)*

*The notice and the fade.* Every placement by the stuck rule, out of bounds,
the kill height or deep overlap raises a notice for the HUD in play:
**"Unstuck: moved to a safe spot"**, shown for 3 s, and fades the view
through 0.2 s of black around the move, for every player (revision 3,
creative director: a hard-cut teleport disorients anyone). Arrival, load and
run-start placements raise no notice and no fade of their own (the scene
change covers them).

**R10. When it does not move the player.** Movement and look follow Session &
Authority's one published **frozen flag** and its **reason** (its R3).
*Revision 3:* the body is **Inactive** while no session exists (Off or
Refused: no flag is published) or while the flag is set with the reason
*Not in play* (Starting, Loading, Resolving, Stopping), and while the place
is unloaded (the scene change between home and run). Otherwise the player is
**Frozen** exactly while the flag is set with any other reason (*Paused*,
*Saving*, *Launching Run*, *Ending Run*). At home a waited save that is pending or
retrying does **not** freeze the player (Session & Authority decision 26): they
walk and look while its requests are refused "Saving…". Player
Controller reads only that flag, its reason and the on-a-run flag (R5), never
the session state or the paused flag, and keeps no reasons of its own: Session
& Authority decides when the flag clears, so unpausing during Launching Run
leaves the player frozen because the flag stays set. While Frozen there is no
movement, no look, no gravity and no ground check, the sprinting and moving
flags are published false (R3, step 1),
and the velocities are **kept, not zeroed**, so a fall paused mid-air resumes
at the same speed.

Input's Panel and Menu contexts deliver no Move or Look, and Run Pack no Look,
so opening a home panel or a menu brings the player to a stop through the
ramp-down (F2); that is not Frozen. On a run, opening the pack does not stop
the player (Run Pack keeps Move and Sprint live, Input R4).

*Dead.* When Health & Damage or Run Flow says the player is dead, input stops
at once (no move target, no look, no sprint), but the body is not frozen:
gravity and collision continue and the horizontal velocity ramps to zero, so a
player who dies mid-air falls and comes to rest on the ground (teammates will
see it in co-op). This lasts until Run Flow ends the run.

**R11. Camera and comfort.** One first-person camera at the eye, vertical
field of view `fov_vertical_deg` 70° (about 102° horizontal at 16:9). Hands and the held tool are drawn with their own fixed field of view,
`hands_fov_vertical_deg` 55° vertical (designer, 2026-12-01, ADR-0010 D3), so
they never clip into walls and are not stretched by the player's field of
view setting (art bible, Section 5: hands and tool "always next to the
camera"). Head bob (F5) moves the camera up and down a little with each stride
while Grounded and moving; it never moves the view ray, so aiming is
unaffected. There is no camera roll, no field of view change on sprint and no
camera shake from this system.

*Eye smoothing (revision 2; narrowed in revision 3).* Snap-down and the
controller's step-up move the capsule up to `step_offset` (0.45 m) in one
frame; the camera must not jump with it. Only those **one-frame steps** are
smoothed: the camera height is the capsule base + `eye_height` + a lag `o`.
In a frame where the snap-down moves the capsule, its drop is added to `o`;
in a frame where the first move rises more than the horizontal distance it
moved × tan(`slope_limit_deg`) + 0.01 m (a step-up: no walkable slope rises
that fast), the rise beyond that allowance is subtracted from `o`. Either
way the camera stays where it was; `o` is clamped to ±`step_offset`. Each frame `o` decays to 0 with
critical damping in the form of the engine's smooth-damp, `eye_smooth_s`
0.1 s being its smoothing time (angular frequency ω = 2 ÷ `eye_smooth_s` =
20 per second): frame-rate independent, without overshoot, a 0.40 m step
settling within 0.01 m in about 0.28 s. Falling, sliding and walking a slope
add nothing to `o`, so the camera follows the capsule exactly and is never
above the capsule's top (revision 3, creative director: smoothing continuous
motion made the camera hang up to 0.45 m above the eye in a fall and drop on
landing). `o` is set to 0 (a snap) on a placement (R9), arrival and load.
Yaw and pitch are never smoothed (R6). It stays on under Reduce motion,
because it removes motion. The view ray starts at this smoothed eye (R7).

*Comfort floor (MVP).* Two player settings are in the MVP build, on the pause
menu's Options page (Menus & Settings R4; Open Questions 12 answered):

- **Field of view**: 60° to 90° vertical, default 70°; it overrides the
  designer default. Menus & Settings owns the setting's range and shows the
  horizontal value beside it.
- **Reduce motion**: on or off, default off. On sets head bob, hand sway and
  the landing dip to 0 (F5); the sprint and fill hand-lowering stay (they
  carry information) and so does the eye smoothing. The placement fade (R9)
  plays for every player, Reduce motion or not. Every other system's camera
  shake (a storm, a hit) must read it and do the same.

*Head bob is off by default (revision 2).* The bob plays only while the
player's **Head bob** setting is on (default off), at
`head_bob_amplitude_m`. Until that setting is in the build (Accessibility &
Options, Alpha), the bob does not play; Reduce motion on forces it off
whatever the setting (Open Questions, 19). Keyboard look speed is already a
player setting (Input, settings table).

**R12. What the player cannot do with their body in the MVP.** Jump, crouch,
dodge, climb, swim, fall-damage, push creatures or objects, stand on
creatures, sprint sideways or backwards, or carry momentum. Dodging, sideways
or backwards sprinting and carried momentum would add horizontal speed and
break the escape targets (R5); jumping, crouching, climbing, swimming,
pushing and standing on creatures would add collision cases the first 3D
build cannot afford; fall damage needs falls the maps do not have. Creatures
must therefore have colliders taller than `step_offset`, or the controller's
step-up would let the player stand on a small one (Creature AI, Open
Questions 20).


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Sneak (Tier 2b; Stealth & Guard AI R4).** While Sneak is held (Input:
  Left Ctrl, Locomotion group with Sprint) the player moves at
  `sneak_speed_share` (0.5) of `walk_speed` through F1's gait share `g`, the
  pack's walking slow still applying, and Player Controller publishes a
  **sneaking** flag; Perception treats a player who is moving and sneaking
  as making no footstep noise. No sprinting while sneaking (R4). Sneak's speed
  and its silence hold in Build and Run Pack too, where Input keeps Sneak live
  (its R4). Height, eye and capsule are unchanged: R12's "no crouch" holds.
  A toggled Sneak is never ended by the triggers that end a toggled sprint
  (R4: Move at zero for `sprint_clear_s`, placement): those call
  `ClearToggle(Sprint)` only, never `ClearToggle(Sneak)`, since stopping is
  how a sneak is used; only Input's own resets (its R5) end a toggled Sneak.
- **Block (Tier 3; Melee Combat & Bosses R4).** While Block is held with a
  weapon equipped, speed is `block_move_share` (0.5) of `walk_speed` through
  `g`, no sprinting (R4).
- **Dodge (Tier 3; Melee Combat & Bosses R5).** A dash of `dodge_m` (3 m) over
  `dodge_s` (0.3 s) in the movement direction (backwards with none; Input:
  Space), using the same collision as walking (no passing through
  creatures), then `dodge_cooldown_s` (0.6 s). Not allowed at full pack fill,
  while a canister is in use or while dead. *Structure (revision 2):* a
  **Dodging** state, entered from Grounded only; gravity and snap-down still
  apply; F2 is suspended and the dash moves in distance steps of
  `min(dodge speed × dt, remaining)`; it ends after `dodge_s`, on a side hit,
  or if the ground is lost (then `v_h` is clamped to `walk_speed`, so there is
  no ledge launch). On exit `v_h` = min(dodge speed, `|v_t|`) along the dash.
  No sprinting during the dash or its cooldown. The dash distance is scaled by
  `(1 − s_walk × f)` like any other movement. **Not implementable until the
  sustained speed of a dodge cycle meets R5's escape targets**: today a dodge
  chained with sprinting averages 5.53 m/s at 15 of 16 slots, faster than a
  burrower (Open Questions, 21; the 5.53 figure, the slow used for the dash,
  the full-fill gate and the backward dodge are to be re-checked at Tier 3
  entry, as Open Questions 21 lists). R12's "no dodge in the MVP" is unchanged for
  the MVP; in the MVP build Left Ctrl and Space change neither speed nor
  state.

### States and Transitions

| State | Moves and looks | Vertical motion | Typical cause |
|---|---|---|---|
| **Inactive** | No body: the capsule and camera are disabled; no flags, no reports | — | No session, the frozen flag's reason *Not in play* (starting, loading, resolving, stopping), the scene change between home and run (R10) |
| **Grounded** | Yes; sprint allowed | Ground stick while on the ground; gravity once airborne, during the grace (F4) | Normal play, including the grace after losing the ground (R2) |
| **Falling** | Look; Move steers at `air_control` of the ramp rate (F2); no sprint | Gravity, continuing from the grace (F4) | Walking off an edge higher than `step_offset`, standing on a piece that is destroyed, placed above empty ground |
| **Sliding** | Look; Move steers only across the slope, never up it; no sprint | Along the slope, capped at `slide_speed_max` (F4) | Ground steeper than `slope_limit_deg` for `slide_enter_s` |
| **Frozen** | No; velocities kept, not zeroed; flags published false | None | Session & Authority's frozen flag set with a reason other than *Not in play* (R10) |
| *Dodging (Tier 3)* | Look; the dash replaces F2; no sprint | Gravity and snap-down as Grounded | A dodge from Grounded (Later-tier additions) |

**Dead** is a flag on top of Grounded, Falling or Sliding, not a state of its
own: input is ignored but the body keeps falling and colliding (R10).

| From | To | Trigger |
|---|---|---|
| Inactive | Grounded, or Falling if there is no ground under the point | The place places the player (R9) at session start, load or run start |
| Grounded | Falling | Airborne (no ground and nothing to snap down to) for `coyote_time_s` (R2) |
| Grounded | Sliding | The confirmed ground is steeper than `slope_limit_deg` for `slide_enter_s` (R2) |
| Falling | Grounded | The ground check finds walkable ground within `ground_snap_m` |
| Falling | Sliding | Lands on confirmed ground steeper than `slope_limit_deg` (no dwell: a landing has no rim to misread) |
| Sliding | Grounded | The confirmed ground is at or below `slope_limit_deg` |
| Sliding | Falling | No ground within `ground_snap_m` (slid off an edge), in that first frame: no grace (R2) |
| Grounded, Falling, Sliding | Frozen | The frozen flag is set (R10) |
| Frozen | The state it froze in | The frozen flag clears; the ground is checked again that frame |
| Grounded, Falling, Sliding, Frozen | The same state, at the new place | Placed by the place (R9), including out of bounds, the stuck rule and deep overlap; the frozen flag is not touched |
| Any | Inactive | The session stops, the frozen flag's reason becomes *Not in play*, or the place unloads (the scene change between home and run) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Input (3) | In | Move, Look (after Input's F4), Turn, Look Up/Down, Sprint, and the sprint hold or toggle setting | Input |
| Session & Authority (2) | Both | In: the one published frozen flag and its reason (its R3; *Not in play* and no session mean Inactive), the on-a-run flag (R5; asked of it, Open Questions 24), the tick rate. Out: position, yaw, pitch, sprinting and moving flags each tick (R8) | Session & Authority |
| Game Data & Tuning (1) | In | `tuning.player_controller`, read on every peer | Game Data & Tuning (format) |
| Pack (8) | In | `Fill` (0 to 1), `SprintSlow` (`full_pack_slow`) and `WalkSlow` (`full_pack_walk_slow`), through a read-only pack-load interface; used on a run only (R5) | Pack |
| Home Valley (5), Asteroid World (16) | In | Arrival points (home) or the landing point and recovery points with Asteroid World's F4 choice (run), bounds, kill height; walkable ground (scene colliders) | The place |
| Building (11) | Both | In: built pieces' colliders (walls, floors, stairs). Out: the view ray for placement; the capsule, so Building can refuse a piece that would overlap the player | Building |
| Mining (21), Gathering (10), Stash (12), Crafting (13), Run Flow (22) | Out | The view ray; position for their range checks (host side, from R8) | Each owner (reach and targets) |
| Oxygen (19) | Both | Out: the sprinting flag. In: the canister-in-use flag (no sprint, R4) | Oxygen (what sprinting costs; when a canister is in use) |
| Perception (18) | Out | The sprinting and moving flags; position | Perception (noise and sight) |
| Creature AI (20) | Out | Position (host side, from R8) | Creature AI. Design intent shared with it: `burrower_speed` sits between walk and sprint speed (F1, Edge Cases) |
| Health & Damage (17), Run Flow (22) | In | Death and run states that freeze movement (R10) | Their owners |
| Run HUD (24), Home HUD & Panels (15) | Out | The "Unstuck: moved to a safe spot" notice (R9); the walk-back estimate's inputs (F1's current speed) if the HUD shows one | The HUD in play |
| Menus & Settings (27), Accessibility & Options (29) | In | Field of view and Reduce motion (MVP pause menu, Menus & Settings R4); Head bob and crosshair style (Accessibility & Options, Alpha) | Their owners |

## Formulas

**Systems-designer lens applied** (`lens-systems-designer.md`, in-session):
every variable put at its minimum, its maximum and 0. Feedback loops: one
intended negative loop, the haul slows the carrier (F1), which raises the risk
of carrying more; nothing damps it except choosing to leave. No positive loop.

### F1. Target speed

The `move_target_speed` formula is defined as:

`v_target = base × g × (1 − s × f) × |move|`, where
`base = eligible ? sprint_speed : walk_speed`,
`s = eligible ? s_sprint : s_walk`, and
`g = eligible ? 1 : min(1, sneaking ? sneak_speed_share : 1, blocking ? block_move_share : 1)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| walk_speed | float, m/s | 2 to 8 (the range applies to this base value, not the slowed speed) | data file (`tuning.player_controller`) | Walking speed |
| sprint_speed | float, m/s | 3 to 12, and at least `walk_speed` | data file | Sprinting speed (R4) |
| eligible | bool | — | calculated (R4) | Sprint active, forward part past the hysteresis (0.7 to start, 0.6 to stop), Grounded, not dead, sneaking or blocking |
| s_walk, s_sprint | float, share | 0 to 0.6 (clamped, R5) | Pack: `WalkSlow` (`full_pack_walk_slow` 0.3) and `SprintSlow` (`full_pack_slow` 0.5) (R5) | Share of speed lost with a full pack, per gait |
| g | float, share | above 0 to 1 | calculated from the later-tier shares (Stealth & Guard AI, Melee Combat & Bosses); 1 in the MVP | Gait share for Sneak and Block |
| f | float, share | 0 to 1 | calculated (Pack's fill on a run, clamped to 0 to 1; 0 at home, R5) | How full the pack is |
| \|move\| | float | 0 to 1 | calculated (Input, F3) | How far the Move axis is pushed |
| v_target | float, m/s | 0 to 12 | calculated | The horizontal speed the body ramps towards |

**Output Range:** 0 (no input) to 12 m/s (maximum sprint, empty pack). With
MVP values on a run: empty walk 3.8, empty sprint 6.2, full sprint 3.1; full
walk 2.66 with the split slow (a single 0.5 slow would give 1.9, below
`walk_speed`'s own minimum of 2, which is why the slow is split); at home
always the empty values. At the same push a sprint is faster than a walk at
every fill only while `sprint_speed × (1 − s_sprint)` ≥ `walk_speed × (1 −
s_walk)` (3.1 ≥ 2.66 with MVP values); `walk_speed ≤ sprint_speed` alone does
not guarantee it, so AC 9 checks it. With a full pack and the split slow, a sprint at the lowest forward
push, `move.y` 0.7 and `|move|` 0.7 (a stick, not a keyboard diagonal, which
is `|move|` 1), is 2.17 m/s, slower than a full-push walk (2.66); pushing
fully matters more than Sprint at that fill. Accepted: Perception and Oxygen
charge only while moving (R4).
**Boundaries:** `s` at its maximum 0.6 and `f` = 1 leave 40% of speed, so a
full pack never stops the player (the slowest possible walk is 2 × 0.4 =
0.8 m/s, and 0.4 m/s sneaking at the lowest later-tier share 0.5). `s` = 0
makes the pack weightless, which removes Pillar 1's main movement cost; the
min stays 0 so a playtest can try it. `walk_speed` above `sprint_speed` would
make sprinting slower than walking; Game Data & Tuning's constraint
`walk_speed ≤ sprint_speed` refuses it.
**Example:** pack 8 of 16 slots full (f = 0.5), sprinting on a run:
6.2 × (1 − 0.5 × 0.5) = 6.2 × 0.75 = **4.65 m/s**, above the burrower's
4.4 m/s. At 12 slots (f = 0.75): 6.2 × 0.625 = **3.875 m/s**, below it;
caught from `aggro_m` 6 m in 11.4 s, but from 10 m it would take 19 s, past
the burrower's `chase_time_s` of 16 s, so from 10 m that is an escape (R5's
mid-fill target is set from `aggro_m` for this reason). Full: **3.1 m/s**,
caught from 10 m in 7.7 s. The crossover (sprint equal to burrower) sits at
about 9.3 of 16 slots, but the burrower gives up after `chase_time_s`, so a
chase from `aggro_m` is only lost once the gap closes faster than
6 ÷ 16 = 0.375 m/s: sprint below 4.025 m/s, a fill above about **0.70
(11.2 slots)**. That is the design's real escape edge (revision 3); between
9.3 and 11.2 slots the burrower gains slowly and gives up first. With a full
pack running cannot outpace a creature: from 6 m a full walk is caught in
3.45 s and a full sprint in 4.6 s, so the full-pack escape is dropping ore
(Edge Cases), not the sprint. With the
prototype's 0.35 the crossover sat at about 13 slots but the gap near it
changed by only centimetres a second (100 s to be caught from 10 m at 14
slots), too little to feel; that is why R5 sets escape targets.

### F2. Ramp to target velocity

The `move_ramp` formula is defined as:

The horizontal velocity `v_h` is split into its part along the target
direction, `v_par` (a signed speed), and the part across it, `v_perp`
(a vector). Each frame:

`v_par ← MoveTowards(v_par, |v_t|, r × dt)`, with `r = a_down` while
`v_par < 0` or `v_par > |v_t|`, else `r = a_up`

`v_perp ← MoveTowards(v_perp, 0, a_down × dt)`

`a_up = sprint_speed / (accel_time × (1 + (full_pack_accel_mult − 1) × f))`,
`a_down = sprint_speed / decel_time`

`v_h` is the **intended** velocity: only this formula, placement (R9) and
F4's slide rules change it; what the body actually did (R3, step 8) never
feeds back. The rate for `v_par` is chosen once, at the start of the frame. A
time of 0 means that part is set to its target at once. While airborne (R2)
both rates are multiplied by `air_control`; if `air_control` is 0 the rate is
0 (no steering), and only otherwise does a time of 0 mean instant, so the
product is never infinity × 0. With no target (`|v_t|` = 0), `v_par` is
measured along the current velocity and ramps down at `a_down`; with no
target and `v_h` = 0 there is nothing to ramp.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| v_h | vector, m/s | length 0 to 12 | calculated (this formula; never from the distance actually moved) | Intended horizontal velocity |
| v_t | vector, m/s | length 0 to 12 | calculated (F1 and R3) | Target horizontal velocity |
| v_par, v_perp | m/s | −12 to 12; length 0 to 12 | calculated | Parts of `v_h` along and across `v_t` |
| accel_time | float, `s` | 0 to 0.5 | data file | Time from standing to full sprint with an empty pack |
| decel_time | float, `s` | 0 to 0.5 | data file | Time from full sprint to standing |
| full_pack_accel_mult | float, multiplier | 1 to 3 | data file | How much longer speeding up takes with a full pack on a run |
| f | float, share | 0 to 1 | Pack's fill on a run; 0 at home (R5) | How full the pack is |
| air_control | float, share | 0 to 1 | data file | Share of both rates while airborne |
| dt | float, `s` | 0 to `max_move_dt` | calculated (F6) | This frame's time step |
| a_up, a_down | float, m/s² | 2 (3 / (0.5 × 3) at the slowest) to unbounded (a time of 0: instant) | calculated | Ramp rates |

**Output Range:** with MVP values and an empty pack, `a_up` = 51.7 m/s² and
`a_down` = 77.5 m/s²: a walk start takes 0.074 s, a full sprint start 0.12 s,
a stop from sprint 0.08 s, a reversal from forward sprint to backwards walk
0.080 + 0.0735 = 0.153 s in continuous time (at 1/60 the frame that crosses
zero runs wholly at `a_down`, so 3.8 m/s backwards is reached on frame 10,
0.167 s). On a run with a full pack, `a_up` = 34.4 m/s². In
frames, a walk start reaches 3.8 m/s on the **5th** frame at 60 fps
(0.861 m/s per frame, 0.083 s) and the 11th at 144 fps; a stop from 6.2 m/s
reaches 0 on the 5th frame at 60 fps and the 12th at 144 fps.
**Boundaries:** a time of 0 would divide by zero; it is defined as "set at
once" instead (the prototype's instant movement). At the slowest allowed
values (time 0.5, mult 3, sprint 3) `a_up` = 2 m/s², still reaching walking
speed in about a second. A reversal passes through zero at the down rate and
then rises at the up rate, with no overshoot. A 90° change of direction ramps
the old direction down at `a_down` while the new one rises at `a_up`, so the
speed dips briefly (to about 2.1 m/s at walk) and recovers within 0.074 s.
**Example:** standing, Move pushed forward, walking, empty pack: `a_up` =
6.2 / 0.12 = 51.7 m/s²; after one 1/60 s frame `v_par` = 0.861 m/s; it
reaches 3.8 m/s on the 5th frame (0.074 s in continuous time).

### F3. Look

The `look_angles` formula is defined as:

`yaw ← yaw + lx × look_sens + turn × key_turn × dt`
`pitch ← clamp(pitch − ly × look_sens + updown × key_turn × dt, −pitch_max, pitch_max)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| lx, ly | float, pixels | any | calculated (Input, F4: mouse movement after sensitivity and invert) | Look this frame; ly positive is down the screen |
| look_sens | float, `deg_per_px` | 0.029 to 0.344 | data file | Degrees per raw mouse count (Input F4 passes device counts; the unit token's "px" is one count) |
| turn, updown | float | −4 to 4 | calculated (Input's Turn and Look Up/Down, after its keyboard look speed setting, 0.25 to 4, and invert) | Keyboard look axes; updown positive is up |
| key_turn | float, `deg_per_s` | 29 to 229 | data file | Keyboard turn rate |
| pitch_max | float, `deg` | 57 to 88 | data file | Up and down limit |
| yaw | float, `deg` | wrapped to −180 (inclusive) to 180 by `Repeat(yaw + 180, 360) − 180`, so any single input, however large, lands in range | calculated | Facing left and right: 0 faces world +z, and yaw increases clockwise seen from above (looking right raises it) |
| pitch | float, `deg` | −pitch_max to pitch_max | calculated | Facing up and down; 0 is level, positive is up |

Angles are authored and stored in degrees (Game Data & Tuning R5); code may
convert once, at load (its R6). Unity's camera rotation takes degrees, with a
positive x rotation looking **down**, so the camera's rotation is
`Euler(−pitch, yaw, 0)`.

**Output Range:** yaw unbounded (wrapped), pitch within ±77° with MVP values.
**Boundaries:** `pitch_max` at 90 would let the view flip over the top; the
maximum 88 stays below it. `look_sens` has no 0 in range, and Input's
sensitivity multiplier has no 0, so look cannot be turned off. Mouse look is
frame-rate independent by nature (pixels moved, not per second); keyboard
look uses `dt`.
**Example:** the mouse moves 100 px right at sensitivity 1: yaw changes by
100 × 0.126 = **12.6°**. Holding the right arrow for 1 s turns **109°**.

### F4. Gravity, falling and sliding

The `vertical_motion` formula is defined as:

The rules key on the physical **airborne** flag (R2), never on the state's
name, so the grace never changes how the body falls.

`on the ground, not Sliding: vy = −ground_stick` (a small downward move each
frame that keeps the capsule in contact; it is never carried into a fall)
`on becoming airborne from the ground: vy = max(min(0, −(v_h · n_g) ÷ n_g.y), −terminal_fall_speed)`,
where `n_g` is the confirmed ground normal of the **last frame the body was
on the ground**: the vertical speed of walking along that ground at the
intended velocity. On flat ground (`n_g` = up) this is 0; walking downhill
off an edge keeps the downhill's own drop (3.8 m/s on 30°: −2.19 m/s);
walking uphill gives 0. It is set in the frame whose ground check first finds
no ground, and gravity integrates from the next frame (revision 3: one rule
for flat and downhill, never the ground stick's own fall or a snap, and no
division by `dt`; `n_g.y` ≥ cos(`slope_limit_deg`) since that ground was
walkable)
`airborne: vy ← max(vy − gravity × dt, −terminal_fall_speed)`, in any state,
from the frame after the ground was lost
`on landing: vy_impact = vy` (R3, step 8), then `vy = −ground_stick`

*Sliding.* The downhill direction is `d = normalize(−up + cos(θ) × n)`, where
`n` is the confirmed ground normal and θ its angle from up. *Where `n1` and
`n2` come from (revision 3):* `n1` is the confirmed ground normal (R2); `n2`
is the normal of any other steep contact the frame's first move reported
(the controller's per-contact hits), steeper than `slope_limit_deg` and not a
wall (θ below 85°). The two make a **V** when they differ by more than 5° and
their horizontal parts point towards each other (their dot product is
negative); otherwise, including two nearly parallel normals, the ground is
treated as one plane with `n1`. In a V, `d` is along their crease,
`c = normalize(n1 × n2)`, taken pointing down; **if the crease is nearly
level (`|c.y|` < 0.05), `v_s` is 0**, the state stays Sliding and the stuck
timer runs (R9). (Averaging the two normals is wrong: in a symmetric V it
points straight up and reads as flat ground.) The slide's velocity is
`v_s × d` plus the across-slope part of `v_h`, the part perpendicular to `d`
in the ground plane (in a V, none: the across part is 0, since across points
into a face). F2 ramps the across part towards the across part of the
target at `a_up` while it grows and `a_down` while it shrinks, and the slide
replaces both the downhill and the uphill parts, so Move can never push
uphill. `vy` is not integrated separately.

`on entering Sliding from the ground: v_s = clamp(v_h · d, 0, slide_speed_max)`
(the ground stick is not speed and is left out; walking onto a slope never
dead-stops)
`on landing onto a slope: v_s = clamp((v_h + vy × up) · d, 0, slide_speed_max)`
`Sliding: v_s ← min(v_s + gravity × (−d.y) × dt, slide_speed_max)` (on one
plane `−d.y` = sin θ; in a V it is the crease's own pitch, so speed falls
smoothly towards 0 as the crease levels)
`on leaving Sliding to the ground: v_h = horizontal part of (v_s × d) + the across part`
`on leaving Sliding into the air: vy = v_s × d.y` (= −v_s × sin θ on a plane), `v_h` as above

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| gravity | float, m/s² | 1 to 30 | data file | Gravity's pull (9.81 in both places in the MVP) |
| terminal_fall_speed | float, m/s | 10 to 80 | data file | Fastest fall |
| ground_stick | float, m/s | 0.5 to 5 | data file | Small downward speed that keeps the capsule on the ground over bumps |
| slide_speed_max | float, m/s | 1 to 6 | data file | Fastest slide; below `burrower_speed` by design, so a slide is never an escape |
| θ | float, `deg` | above `slope_limit_deg` to 90 | calculated (the confirmed ground normal, R2) | The steep slope's angle; `sin(θ)` takes it in degrees |
| n, n1, n2 | unit vectors | — | calculated (R2) | Confirmed ground normals; two in a V |
| d | unit vector | pointing down the slope | calculated | Downhill direction |
| vy | float, m/s | −terminal_fall_speed to 0 | calculated | Vertical velocity (never upwards: no jump) |
| vy_impact | float, m/s | −terminal_fall_speed to 0 | calculated (R3, step 8) | Vertical speed at the moment of landing, for the landing dip (F5) |
| v_s | float, m/s | 0 to slide_speed_max | calculated | Slide speed along the slope |

**Output Range:** falls from 0 to 50 m/s down with MVP values; slides from 0
to 3 m/s. A 10 m fall takes 1.43 s and lands at 14.0 m/s, with no damage
(R12).
A fall reaches `terminal_fall_speed` (50 m/s) after 5.1 s, about 127 m: no
planned fall comes close.
**Boundaries:** `gravity` = 0 is outside the range (the player would float off
an edge forever). θ near 90° (a wall) is not walkable ground: the cast hits it
side-on and the body is airborne. θ is above `slope_limit_deg` by range, so
`d` is always defined (θ = 0 would need a guard only). A slide never exceeds
`slide_speed_max` down the slope however long it is; the across part can add
up to walking speed sideways (at 50° with a 3.8 m/s sideways walk, 4.26 m/s
horizontal, under `burrower_speed`; Open Questions 26 asks whether to cap the
total). A level crease gives `v_s` = 0 rather than an undefined direction,
and two parallel normals are one plane, never a zero-length cross product.
**Example:** walking off a 2 m foundation edge: `vy` starts at 0, the player
falls 2 m in 0.639 s and lands at 6.26 m/s. A 50° slope: the slide gains
9.81 × 0.766 = 7.51 m/s² and reaches its 3 m/s cap after 0.40 s. Leaving that
slide over an edge at the cap: `vy` = −3 × 0.766 = −2.30 m/s, so the fall
continues the slide instead of floating.

### F5. Head bob

The `head_bob_offset` formula is defined as:

`bob_y = A × w × sin(2π × d / stride_m)` (the camera, up and down)
`sway_x = S × w × sin(π × d / stride_m)` (the hands, side to side)
`hands_y = −L_s × e × w − (on a run ? L_f × f : 0) − dip`

where:

- `d ← (d + min(horizontal distance moved, bob_max_rate × stride_m × dt)) mod (2 × stride_m)`,
  advanced only while Grounded; `d` keeps its value while stopped, so the
  stride resumes where it left off.
- `w ← MoveTowards(w, (Grounded and moving) ? 1 : 0, dt / bob_fade_s)`: a
  linear fade in and out.
- `e ← MoveTowards(e, sprinting ? 1 : 0, dt / sprint_lower_s)`: the sprint
  lowering eases in and out over `sprint_lower_s` 0.15 s, so the hands never
  jump 6 cm in a frame when the flag changes.
- `dip`: on landing with an impact speed `|vy_impact|` (F4) of at least
  `land_dip_min_speed` 2 m/s, `dip` rises to
  `land_dip_m × min(1, |vy_impact| / land_dip_full_speed)` over 0.03 s and
  falls linearly to 0 over `land_dip_s`. It moves the hands only, never the
  camera. (`vy` itself has already been set to the ground stick by then, so
  the dip must read the impact speed.)
- `A` is 0 unless the player's **Head bob** setting is on (default off, R11).
  With **Reduce motion** on, `A`, `S` and `dip` are 0; the sprint and fill
  lowering stay.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| A | float, `m` | 0 to 0.06 | data file (`head_bob_amplitude_m`) while the Head bob setting is on; else 0, and 0 with Reduce motion | Bob height |
| e | float | 0 to 1 | calculated | Sprint lowering weight |
| sprint_lower_s | float, `s` | 0.05 to 0.5 | data file | Sprint lowering ease time |
| land_dip_min_speed, land_dip_full_speed | float, m/s | 1 to 5; 5 to 20 | data file (2 and 10) | Smallest impact that dips the hands; impact for the full dip |
| S | float, `m` | 0 to 0.04 | data file (`hand_sway_m`), 0 with Reduce motion | Hand sway |
| L_s | float, `m` | 0 to 0.12 | data file (`sprint_hand_lower_m`) | How far the hands drop while sprinting: the visible sign of a sprint |
| L_f | float, `m` | 0 to 0.08 | data file (`fill_hand_lower_m`) | How far the hands drop with a full pack on a run |
| stride_m | float, `m` | 0.8 to 3.0 | data file | Distance per full bob |
| bob_max_rate | float, per second | 2 to 8 | data file | Most bobs per second, at any speed |
| bob_fade_s | float, `s` | 0.05 to 0.5 | data file | Fade in and out time |
| w | float | 0 to 1 | calculated | Fade weight |
| d | float, `m` | 0 to 2 × stride_m | calculated | Stride phase |
| bob_y, sway_x, hands_y | float, `m` | ±A, ±S, 0 to −0.3 | calculated | Offsets; never applied to the view ray (R11) |

**Output Range:** with the Head bob setting on, ±2 cm of bob with MVP values,
about 2.4 bobs per second at walk speed and 3.9 at sprint, never more than
`bob_max_rate` (5);
with it off (the default), none. `d` advances with the actual distance moved
(R3, step 8).
**Boundaries:** `A` = 0 turns bob off. The rate cap stops the buzz a short
stride and a fast sprint would make (0.8 m at 12 m/s would be 15 per second;
capped at 5). `d` wraps, so it never loses precision over a long session.
**Example:** walking 3.8 m/s with stride 1.6 m: 2.4 bobs per second, peak
2 cm; stopping fades the bob out in 0.15 s.

### F6. Long-frame clamp

The `move_dt` formula is defined as:

`dt = min(frame_time, max_move_dt)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| frame_time | float, `s` | 0 and up | calculated (the engine's **scaled** frame time, `Time.deltaTime`, which the engine itself caps at its maximum delta time, above `max_move_dt`; 0 at a time scale of 0) | Time since the last frame |
| max_move_dt | float, `s` | 0.05 to 0.2 | data file | Longest step movement may take in one frame |
| dt | float, `s` | 0 to `max_move_dt` | calculated | Step used for F2, F4, F5 and keyboard look (F3) |

**Output Range:** up to 0.1 s with MVP values. A frame longer than that (a
hitch or a load spike) moves the player only 0.1 s worth, so the player never
jumps a long way in one frame. It is not about tunnelling:
`CharacterController.Move` sweeps the capsule, so a long step still stops at a
wall. At 30 fps (0.033 s) and above the clamp never acts.
**Boundaries:** `dt` below 1e-6 (including `frame_time` = 0) runs only mouse
look and Publish (R3, step 2): it moves nothing, keeps every velocity,
divides by nothing and publishes finite values. Below
10 fps the player moves slower than real time while the Simulation (oxygen,
creatures) keeps real time: an accepted disadvantage on very slow machines in
the MVP (Open Questions, 17). The controller's minimum move distance is set to
0, so very small moves are never dropped.
**Example:** a 0.4 s hitch while sprinting moves the player 0.62 m, not 2.48 m.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included. Revised after the 2026-11-28 design review.

**Movement and speed**

- **If W and S are both held**: Input cancels them to zero (Input, F3); the
  player stops through the ramp-down.
- **If Sprint is held while moving sideways, backwards, at a shallow diagonal
  or with a light push** (`move.y` below `sprint_min_forward`): walk speed; the
  sprinting flag stays off, so Oxygen and Perception charge nothing, and the
  hands stay up, which is the sign that no sprint is happening.
- **If Sprint is toggled on and the player turns aside**: the sprint is
  suspended for as long as they move aside, and pushing forward again
  resumes it; turning aside never clears the toggle (R4, revision 3).
- **If Sprint is toggled on and the player stops**: pushing forward again
  within `sprint_clear_s` (0.25 s) resumes it. After 0.25 s with Move at
  zero, Player Controller calls Input's `ClearToggle(Sprint)` (R4), and
  moving forward again is at walk speed until Sprint is pressed again.
- **If Sprint is toggled on while standing still**: it stays on; the first
  forward push sprints. **If it is toggled on while strafing or backing up**
  (never eligible): it does not sprint, and the player's next 0.25 s stop
  clears it, so it never waits unseen for minutes (R4).
- **If Pack reports a slow outside 0 to 0.6** (a bug): it is clamped and
  logged once per distinct bad value (R5).
- **If a stick drifts around the 0.7 threshold**: the hysteresis (on at 0.7,
  off below 0.6) keeps the sprint steady.
- **If the pack's fill changes mid-stride on a run** (picking up ore while
  moving, or dropping it): F1's target changes that frame; the ramp (F2)
  carries the body to the new speed, so there is no jolt. At home the fill is
  ignored (R5).
- **If Pack reports a fill outside 0 to 1** (a bug): it is clamped to 0 to 1
  and logged once per distinct bad value, not every frame.
- **If `walk_speed` and `sprint_speed` are equal**: valid; sprinting looks the
  same and only costs oxygen and noise. Tuning, not a bug.
- **If the player is falling and holds Sprint**: no sprint while Falling (R4);
  on landing, sprint resumes in the first Grounded frame if still held and
  pushing forward.
- **If the player sprints into a wall**: the actual speed (R3, step 8) drops
  to near zero, so *moving* turns off, and with it the published *sprinting*
  flag (eligible and moving, R4): Oxygen charges no sprint cost and
  Perception hears nothing from a player pushing against a wall. The intended
  velocity is unchanged, so turning along the wall moves off at once.
- **If the player walks along a wall at an angle or up a walkable slope**:
  the controller slides them along it; the speed along the wall does not
  depend on the frame rate (R3, step 8).
- **If the player opens the pack on a run while sprinting** (Run Pack
  context): Move and Sprint stay live (Input, R4), so they keep running at the
  same speed; only Look stops. **If a home panel opens while sprinting**
  (Panel context): Move and Sprint stop arriving and the player ramps to a
  stop within `decel_time`.

**Ground and collision**

- **If the ground has a step up higher than `step_offset`** (0.45 m): the
  player stops against it. Building must keep walkable piece edges at or below
  it or provide stairs (Open Questions, 2).
- **If the player walks down a step or a slope**: the snap-down (R2) keeps
  them Grounded for any drop up to `step_offset` onto walkable ground, so
  sprint, bob and footsteps never flicker. A drop higher than that is a fall.
- **If the player crosses the rim of a step or a foundation edge**: the
  sphere cast's contact normal at the rim can read steep, but the confirming
  ray (R2) reads the face, and Sliding needs `slide_enter_s` of confirmed
  steep ground, so no slide, sprint flicker or stuck timer starts.
- **If the ground is steeper than `slope_limit_deg`**: the player slides down
  at up to `slide_speed_max` (F4) and cannot walk up. Home Valley's rim and
  Asteroid World's walls rely on this (Home Valley, R6; Asteroid World, R6).
- **If two steep slopes meet in a V and the player slides into it**: they
  slide along the crease (F4); if the crease is level they stop there, still
  Sliding, and after `stuck_time_s` without net movement the stuck rule has
  the place put them back (R9). Asteroid World keeps such Vs out of walkable
  ground (its R6); built pieces can still make one.
- **If the player is in a pit deeper than `step_offset`, or walled in by
  their own pieces**: they are Grounded and cannot get out on foot. The pause
  menu's return gets them out (Home Valley at home; on a run, Run Flow decides
  whether it is offered, Open Questions 11). Asteroid World keeps such pits
  out of walkable ground (its R6), and Mining must not dig one.
- **If the player steps up or snaps down a 0.45 m step**: the capsule moves
  in one frame, the camera eases to the new height through the eye smoothing
  (R11), settling in about 0.3 s, and the view ray starts at the smoothed
  eye, so the crosshair stays on what it points at.
- **If the player falls or slides**: the eye smoothing adds nothing; the
  camera follows the capsule exactly and is never above its top, so landing
  never drops the camera (R11).
- **If the player stands on a piece that a storm destroys**: the piece's
  collider is gone the next frame; after the grace the player falls to
  whatever is below. No damage.
- **If Building is asked to place a piece overlapping the player's capsule**:
  Building refuses it (Building's rule; Player Controller supplies the
  capsule). If a piece appears overlapping the capsule anyway (a co-op
  teammate's placement, later), the controller's overlap recovery pushes the
  player out on the next move; if the overlap is deep (the capsule inside a
  piece), it may push the wrong way, so a capsule still more than
  `overlap_place_depth_m` deep after `overlap_grace_s` is placed by the place
  (R9's deep-overlap rule).
- **If a long frame occurs** (over `max_move_dt`): only `max_move_dt` of
  movement is applied (F6); the sweep still stops the player at walls.
- **If the player is pushed into a creature**: creatures block like walls in
  the MVP; neither pushes the other. Creature AI decides creature collision,
  and its colliders must be taller than `step_offset` so the step-up never
  lifts the player onto one (R12).
- **If the frame time is 0** (a time scale of 0): only mouse look and Publish
  run; nothing moves and nothing divides by zero (R3, step 2).

**Placement and bounds**

- **If the player falls below the kill height or leaves the bounds**: the
  place chooses where and the player is placed there (R9), with the "Unstuck"
  notice. At home that is Home Valley's R3; on a run it is Asteroid World's
  recovery point (its R7 and F4), never a free trip to the ship while a
  creature hunts the player. While chased, Asteroid World's R7 and F4 pick a
  point no closer to the ship, so neither the fallback nor leaving the bounds
  is a free trip home or a way to shake a pursuer (Open Questions 11,
  answered).
- **If the player is placed where the capsule overlaps something**: the place
  is responsible for clear arrival points (Home Valley keeps its clearance
  free); if it overlaps anyway, the deep-overlap rule above applies.
- **If the player is placed while frozen** (out of bounds during a save, say):
  the pose changes and the player stays Frozen until the frozen flag clears
  (R9, R10).
- **If the game loads**: the position was never saved; the place places the
  player (R9).

**States, pause and death**

- **If the game is paused mid-fall**: the player freezes in the air (R10);
  falling resumes from the same speed on unpause.
- **If the player is sprinting when the game freezes**: the sprinting and
  moving flags go false in the first frozen frame (R3, step 1), so no oxygen
  or noise is charged while frozen. Input keeps a toggled sprint through
  Frozen (Input R5; Open Questions 22, answered), so a toggle user does not
  re-press Sprint after an autosave.
- **If the player unpauses during Launching Run**: they stay Frozen while
  Session & Authority keeps the frozen flag set (R10). A waited save at home
  does not freeze them, so its retries leave them free to walk.
- **If the window loses focus**: Input releases held buttons (Input, R5). The
  player is not paused, and not frozen, unless the player pauses or Session &
  Authority's auto-pause fires (its R9: on by default in player builds, off by default in the editor
  and development builds); paused, the player freezes. Otherwise Move follows
  the keys as they are and a released key ramps the player to a stop.
- **If the player dies mid-sprint**: input stops that frame (R10); the
  sprinting flag goes off, so Oxygen stops charging the sprint cost; the body
  ramps to a stop.
- **If the player dies mid-air or on a slope**: the body keeps falling or
  sliding until it rests on the ground (R10); it is not frozen in the air.
- **If the player is dead and the game is paused**: Frozen wins while paused;
  on unpause the body continues as a dead body.

**Network (co-op later, solo now)**

- **If the client reports a position the host finds out of range for an action**:
  the owning system refuses the action (its range check). Player Controller
  does nothing extra. With latency, a legitimate action may race the position
  stream; the tolerance band for that is a co-op item (Open Questions, 5).
- **If the client reports an impossible position** (a cheat or a teleport bug):
  the host trusts it (ADR-0001's accepted shortcut). Revisit before co-op
  (Open Questions, 5).
- **If a new catalog revision arrives mid-run** (live tuning, development
  builds): the new values are used from the next frame (R1); the ramp absorbs
  a speed change. Values marked `restart` wait for a restart.

**Degenerate strategies checked**

- **Backpedal-sprinting or strafe-sprinting while watching a creature**: not
  possible (R4: forward part at least 0.7).
- **Walking along the rim wall to see over it**: the wall stops the capsule;
  nothing beyond is reachable.
- **Dropping ore to outrun a creature**: allowed and intended; with a full
  pack it is the only escape (F1). Lightening the pack is a real choice (Pack
  decides whether dropping exists). It costs the haul only if the dropped ore
  cannot simply be picked up again once the burrower gives up: five drops
  take a full pack to 11 slots, under the 11.2-slot escape edge, so
  drop-and-reclaim is a free escape unless Pack or Creature AI prevents it
  (Open Questions 25). The drop changes `f` when the host confirms it, a tick
  later.
- **Standing on a built roof to escape storms or reach the rim**: no jump, so
  only stairs reach a roof; the rim wall still holds (Home Valley, Edge
  Cases).
- **Sliding down a slope to escape**: slides are capped below
  `burrower_speed` (F4).
- **Chaining dodges to escape with a heavy pack (Tier 3)**: today's dodge
  values average 5.53 m/s at 15 of 16 slots, faster than a burrower. Dodge
  is not implementable until its cycle meets the escape targets (Later-tier
  additions; Open Questions, 21).
- **Leaving the bounds while chased to be placed away from a creature**:
  Asteroid World's F4 picks a point clear of awake creatures; whether that
  shakes a pursuer is Asteroid World's to settle (Open Questions, 11).
- **Holding Sprint everywhere at home**: allowed. Sprinting at home costs
  nothing (no oxygen, no threat), so it is a convenience, not a strategy.
- **Using the stuck rule or a return to flee to the ship on a run**: R9 uses
  Asteroid World's recovery point, never the landing area unless its rule
  picks it (Open Questions, 11).

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Input (3) | Hard | Move, Look, Turn, Look Up/Down, Sprint (later Sneak); contexts On Foot, Build, Run Pack (Move and Sprint only), Frozen; the sprint hold or toggle setting and its keyboard look speed setting (its R2 to R5, F3, F4); `ClearToggle(Sprint)` | Approved. Space carries no jump; Input binds Dodge to it (Tier 3) and Sneak to Left Ctrl (Tier 2b) |
| Session & Authority (2) | Hard | The one published frozen flag and its reason (its R3), the only thing read to stop movement (reason *Not in play*, or no session, means Inactive); the on-a-run flag (R5); auto-pause on focus loss (its R9); the tick for position reports (R8) | Approved. Its open conflict 1 (read only the frozen flag) is applied by revision 2; the on-a-run flag is asked of it (Open Questions 24) |
| Game Data & Tuning (1) | Hard | `tuning.player_controller`, read on every peer; the constraints `walk_speed ≤ sprint_speed` and `eye_height < capsule_height`; its units (R5: degrees only, `m_per_s2`) | Approved. Revision 2 stores every angle in degrees |
| Pack (8) | Hard | A read-only pack-load interface: `Fill` (0 to 1, exactly defined by Pack), `SprintSlow` (`full_pack_slow`) and `WalkSlow` (`full_pack_walk_slow`); the escape targets (R5) | Designed (Pack R6 provides this interface, F1 the fill, F5 the escape check, F6 the full-walk check). Until Pack is built, a stub supplies fill 0 and both slows. The gait split and mid-fill target are in Pack (Open Questions 18, answered). In this row's Depends On in the systems index; the index's Dependency Map puts Pack in the Core layer (cross-GDD review r3 W3) |
| Home Valley (5) | Hard | Arrival points, bounds (a box), kill height, the pause menu's return to an arrival point | Approved. In this row's Depends On in the systems index (Open Questions, 3, closed) |
| Asteroid World (16) | Hard (Milestone B) | Landing point, recovery points and their choice (its R7, F4), bounds, kill height; no V-crevices or deep pits in walkable areas (its R6); gravity 9.81 | Designed |
| Health & Damage (17), Run Flow (22) | Soft | Death (input stops, the body still falls), run states that freeze movement (through the frozen flag), whether a return is offered on a run | Designed |
| Menus & Settings (27) | Hard (comfort floor) | Field of view and Reduce motion, in the MVP pause menu's Options page (its R4), and the field of view range | Designed |
| Accessibility & Options (29) | Soft (Alpha) | The Head bob setting (default off here), crosshair style | Designed. Its R1 defaults Head bob off and forces it off under Reduce motion (Open Questions 19, answered) |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Gathering (10) | Hard | View ray, position | Designed |
| Building (11) | Hard | View ray for placement; the capsule, to refuse a piece over the player; the step height (`foundation_max_drop_m` 0.40 ≤ `step_offset` − `skin_width_m`) and the doorway width (1.2 m) its pieces must respect; stairs of 27° with one smooth ramp collider per flight (within the limits) | Designed |
| Oxygen (19) | Hard | Sprinting flag (eligible and moving) | Designed |
| Creature AI (20) | Hard | Position; walk and sprint speeds for the escape targets (R5); a directional chase sound from behind (Open Questions, 15); colliders taller than `step_offset` (Open Questions, 20) | Designed |
| Mining (21) | Hard | View ray, position; no pits deeper than `step_offset` without a way out (Open Questions, 11) | Designed |
| Perception (18) | Hard | Sprinting and moving flags (later sneaking), position | Approved. Its index row lists Player Controller (Hard), matching |
| Stash (12), Crafting (13) | Soft | View ray and position for interaction range | Approved |
| Run Flow (22) | Hard | Placement at the landing point and at the ramp on return; the stuck rule | Approved (Run Flow lists Player Controller as Hard) |
| Run HUD (24) | Hard | The "Unstuck: moved to a safe spot" notice (R9); current speed, if a walk-back estimate is shown | Approved; its index row lists Player Controller |
| Home HUD & Panels (15) | Soft | The "Unstuck: moved to a safe spot" notice (R9); current speed, if a walk-back estimate is shown | Designed |
| Hunter Escalation (23) | Hard | Position, facing; `sprint_speed` for its F2 | Approved |
| Audio (26) | Soft | Footstep timing and ground type, heavier steps with fill on a run, the landing thud (Visual/Audio) | Designed |
| Home Valley (5) | Soft | `walk_speed` in its F4 rebuild time (unslowed at home, matching R5); `slope_limit_deg` for its rim | Designed: it names Player Controller in its Interactions and Tuning Knobs, matching |
| Stealth & Guard AI (33), Melee Combat & Bosses (34) | Soft (Tier 2b, Tier 3) | Sneak, Block and Dodge movement (Later-tier additions) | Designed |

Bidirectional check: Input lists Player Controller for Move, Look, Turn, Look
Up/Down, Sprint and Sneak, matching. Game Data & Tuning lists Player
Controller as reading `tuning.player_controller` on every peer in degrees and
`m_per_s2`, matching revision 2. Session & Authority lists Player Controller
as reading only its frozen flag and its reason, matching R10; it does not yet
publish the on-a-run flag R5 reads (Open Questions 24). Pack lists Player
Controller as applying `full_pack_slow` and `full_pack_walk_slow`, matching R5. Home Valley and Asteroid World
list Player Controller as the reader of their placement points, bounds and
kill height, matching this doc's upstream rows. Perception's systems-index row
lists Player Controller (Open Questions, 3, closed 2026-11-30).

## Tuning Knobs

### This system's tuning set: `tuning.player_controller`

All in Game Data & Tuning's R3 record shape and R5 units, read on every peer,
held as 64-bit floats and narrowed to 32-bit at the engine boundary. Values
marked *prototype* are carried over from `prototypes/star-haul/config.js`
(retest round 2, 2026-11-27); the others are new starting values. All
`provisional: true` until the first playable in Unity: the browser prototype
cannot settle first-person feel (prototype REPORT: "cannot settle first-person
feel in Unity"). Angles are stored in degrees (`deg`, `deg_per_s`, `deg_per_px`: R5's only
angle units); code converts once, at load (its R6), where it needs radians.

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `walk_speed` | float | 3.8 | 2 | 8 | 0.1 | `m_per_s` | live | Trudging; walk back too long | A walk outpaces burrowers; no need to sprint | *Prototype.* Below `burrower_speed` 4.4 on purpose; Home Valley's F4 divides by it, and the min keeps it above 0 |
| `sprint_speed` | float | 6.2 | 3 | 12 | 0.1 | `m_per_s` | live | An empty pack cannot escape (fails R5's empty target) | A full pack escapes (fails R5's full target) | *Prototype.* With burrower 4.4, an empty pack gains 10 m in 5.6 s |
| `sprint_min_forward` | float | 0.7 | 0.3 | 1 | 0.05 | `share` | live | Near-sideways sprints; below 0.61 a light-push sprint is slower than a walk | Above 0.707 a keyboard diagonal cannot sprint | Allows a keyboard diagonal (0.707), refuses strafing and light pushes. The forward part needed to *start* a sprint |
| `sprint_exit_forward` | float | 0.6 | 0.3 | 1 | 0.05 | `share` | live | A sprint survives turning well aside | Stick drift around the start value flickers the sprint | The forward part below which an eligible sprint stops (hysteresis, R4); at most `sprint_min_forward` |
| `sprint_clear_s` | float | 0.25 | 0 | 1 | 0.05 | `s` | live | A one-frame release of W ends a toggled sprint | A stopped player starts sprinting again by surprise | How long Move must stay at zero before the toggle is cleared (R4); turning aside never clears it |
| `look_sens` | float | 0.126 | 0.029 | 0.344 | 0.001 | `deg_per_px` | live | Sluggish turning | Twitchy aim | *Prototype* 0.0022 rad/px converted (0.12605) and rounded. Players scale it with Input's mouse sensitivity |
| `key_turn` | float | 109 | 29 | 229 | 1 | `deg_per_s` | live | Keyboard-only players cannot turn in time | Overshoot | *Prototype* 1.9 rad/s converted (108.9) and rounded. Players scale it with Input's keyboard look speed (0.25 to 4) |
| `pitch_max` | float | 77 | 57 | 88 | 1 | `deg` | live | Cannot look at the ceiling or floor seams | Near-vertical views feel odd (90 flips the view) | *Prototype's* clamp, 1.35 rad converted (77.3) and rounded. A live decrease clamps pitch at once, a one-frame snap in development builds only |
| `accel_time` | float | 0.12 | 0 | 0.5 | 0.01 | `s` | live | 0: instant, twitchy | Floaty, unresponsive | Weight without slowness |
| `decel_time` | float | 0.08 | 0 | 0.5 | 0.01 | `s` | live | 0: instant stop | Slides past cover | Stops a little faster than it starts |
| `full_pack_accel_mult` | float | 1.5 | 1 | 3 | 0.1 | `multiplier` | live | 1: a full pack feels as nimble as an empty one | Sluggish starts under threat | A full pack takes 1.5× as long to reach its (lower) top speed: the weight is felt in the start, not only the speed |
| `air_control` | float | 0.3 | 0 | 1 | 0.05 | `share` | live | 0: no steering in a fall | Full steering in the air | Falls are short (no jump); a little steering avoids feeling stuck |
| `gravity` | float | 9.81 | 1 | 30 | 0.01 | `m_per_s2` | live | Floaty falls | Harsh drops | Earth gravity in both places (Asteroid World R6 keeps 9.81) |
| `terminal_fall_speed` | float | 50 | 10 | 80 | 1 | `m_per_s` | live | Long falls look slow | Long falls look like teleports between frames (no gameplay effect: `Move` sweeps) | Generous; long falls are not planned |
| `slide_speed_max` | float | 3 | 1 | 6 | 0.1 | `m_per_s` | live | Steep slopes feel sticky | A slide becomes an escape | Below `burrower_speed` 4.4, so a slide is never an escape |
| `ground_stick` | float | 2 | 0.5 | 5 | 0.1 | `m_per_s` | live | Bouncing over bumps | Glued to slopes | Standard for a `CharacterController` |
| `ground_snap_m` | float | 0.1 | 0.02 | 0.3 | 0.01 | `m` | live | Flickers between Grounded and Falling on bumps | Lands early, hovering | The ground check's tolerance (R2); stepping down reaches `step_offset`. Must stay below `step_offset` |
| `skin_width_m` | float | 0.035 | 0.01 | 0.08 | 0.005 | `m` | restart | Jitter and snagging against walls | The capsule floats visibly; doorways fit worse | About a tenth of the radius (Unity's default 0.08 is too wide). The capsule floats this far above the ground, so `eye_height` is measured from the visual ground. **Restart:** as `capsule_height` |
| `slide_enter_s` | float | 0.1 | 0 | 0.3 | 0.01 | `s` | live | 0: step rims start slides | Steep ground walkable for a moment | Confirmed steep ground needed before Grounded becomes Sliding (R2) |
| `coyote_time_s` | float | 0.1 | 0 | 0.3 | 0.01 | `s` | live | 0: sprint and footsteps flicker on rough ground | Flags lag a real fall | Holds the Grounded flags over small gaps; the body falls at once |
| `moving_threshold` | float | 0.1 | 0.01 | 0.5 | 0.01 | `m_per_s` | live | Tiny drift counts as moving (noise) | Slow walking counts as still | Actual speed at or above it publishes *moving* |
| `eye_smooth_s` | float | 0.1 | 0.05 | 0.2 | 0.01 | `s` | live | Step-ups pop the camera | The view lags behind the body on stairs | The smooth-damp smoothing time of the one-frame step offsets (ω = 2 ÷ it; R11); falls and slopes are not smoothed; not turned off by Reduce motion |
| `eye_height` | float | 1.6 | 1.4 | 1.6 | 0.05 | `m` | live | Feels like crouching | (max 1.6 keeps the camera at least 0.15 m below the lowest capsule top, so it never clips a ceiling) | Average standing eye height; a change moves the camera the next frame |
| `capsule_height` | float | 1.8 | 1.75 | 2.0 | 0.05 | `m` | restart | Fits under low ceilings it should not | Blocked by low cave ceilings | Standing adult. **Restart:** a live resize can embed the capsule in a ceiling or a built piece, and Building's clearance checks read it when they are built |
| `capsule_radius` | float | 0.35 | 0.25 | 0.4 | 0.01 | `m` | restart | Slips through gaps between pieces | Snags on door frames | At its max, 0.8 m plus skin still fits well inside Building's 1.2 m doorway (Open Questions, 2). **Restart:** as `capsule_height` |
| `step_offset` | float | 0.45 | 0.1 | 0.6 | 0.05 | `m` | restart | Stuck on small ledges and foundations | Walks up waist-high blocks | Restart-only (2026-11-29, Building's re-review): Building's F5 ground-fit constraint depends on it, so it never changes mid-session. Lets the player step onto a low foundation; Building keeps edges at or below it less the skin width (its `foundation_max_drop_m` is 0.40, so a foundation edge never sits exactly on the limit; Open Questions 2, answered). Well inside the engine's limit (`capsule_height` + 2 × `capsule_radius`) by range |
| `slope_limit_deg` | float | 45 | 20 | 60 | 1 | `deg` | live | Cannot climb the valley's gentle slopes | Climbs out of the valley | Home Valley and Asteroid World author their walls steeper than this. Passed straight to the controller's slope limit, which takes degrees. Was `slope_limit_rad` 0.785 (registry rename, Open Questions 13) |
| `fov_vertical_deg` | float | 70 | 55 | 90 | 1 | `deg` | live | Cramped, motion sickness risk | Fish-eye; distant seams too small | About 102° horizontal at 16:9. The designer default; the player's field of view setting (Menus & Settings owns its 60° to 90° range) overrides it (R11). Was `fov_vertical_rad` 1.222 |
| `hands_fov_vertical_deg` | float | 55 | 45 | 70 | 1 | `deg` | live | The tool fills the lower screen and looks oversized | Hands look small and far, like the world view | R11, ADR-0010 D3 (designer, 2026-12-01). Range set 2026-12-03 (pre-production gate fix, standing approval): it is a camera override on the `Hands` Render Objects pass, independent of the player's 60° to 90° setting (ADR-0010 R4 held the hands' size across that range); max 70 is the designer's default view, so the hands are never drawn wider than the world view; min 45 is reasoned, to be checked at the first grey-box |
| `head_bob_amplitude_m` | float | 0.02 | 0 | 0.06 | 0.005 | `m` | live | 0: off | Nausea | Subtle. Plays only while the player's Head bob setting is on (default off); Reduce motion forces it off (R11) |
| `hand_sway_m` | float | 0.015 | 0 | 0.04 | 0.005 | `m` | live | Hands look frozen | Distracting | Reduce motion sets it to 0 |
| `sprint_hand_lower_m` | float | 0.06 | 0 | 0.12 | 0.01 | `m` | live | Sprint not visible (there is no field of view change) | Tool leaves the screen | The visible sign of a sprint |
| `sprint_lower_s` | float | 0.15 | 0.05 | 0.5 | 0.01 | `s` | live | The hands pop when the sprint starts or stops | The cue lags the sprint | Ease of the sprint lowering (F5) |
| `fill_hand_lower_m` | float | 0.03 | 0 | 0.08 | 0.01 | `m` | live | The weight has only one cue | Tool leaves the screen | A second cue for a full pack on a run |
| `land_dip_m` | float | 0.04 | 0 | 0.1 | 0.01 | `m` | live | No landing feedback | Jarring | Hands only; Reduce motion sets it to 0 |
| `land_dip_s` | float | 0.1 | 0.05 | 0.3 | 0.01 | `s` | live | Snaps | Floaty | |
| `land_dip_min_speed` | float | 2 | 1 | 5 | 0.5 | `m_per_s` | live | Every step down dips | Real landings give no feedback | Smallest impact speed that dips the hands (F5) |
| `land_dip_full_speed` | float | 10 | 5 | 20 | 1 | `m_per_s` | live | Small drops give the full dip | Only long falls register | Impact speed for the full dip (F5) |
| `stride_m` | float | 1.6 | 0.8 | 3.0 | 0.1 | `m` | live | Fast bob | Slow, wading bob | About a walking stride |
| `bob_fade_s` | float | 0.15 | 0.05 | 0.5 | 0.01 | `s` | live | Bob pops on and off | Bob lingers after stopping | |
| `bob_max_rate` | float | 5 | 2 | 8 | 0.5 | `per_s` | live | Sprint bob looks slow | Buzz | Caps the bob's frequency at any speed and stride |
| `stuck_time_s` | float | 3 | 1 | 10 | 0.5 | `s` | live | Placed away while still sliding out of a real slope | Trapped players wait too long | Time Sliding without net movement before the stuck rule places the player (R9) |
| `stuck_net_m` | float | 0.5 | 0.1 | 2 | 0.1 | `m` | live | A slow creep in a crease never counts as stuck | A long slow slide counts as stuck | Net movement over 1 s below which the stuck timer counts (R9) |
| `overlap_place_depth_m` | float | 0.05 | 0.01 | 0.2 | 0.01 | `m` | live | Light contact re-places the player | A player stays embedded in a piece | Overlap depth that counts as deep (R9) |
| `overlap_grace_s` | float | 0.25 | 0.05 | 1 | 0.05 | `s` | live | Re-placed before recovery can work | Embedded too long | Time for the controller's recovery before a deep overlap re-places (R9) |
| `max_move_dt` | float | 0.1 | 0.05 | 0.2 | 0.01 | `s` | live | The game slows on frame drops | Long jumps on hitches | Read every frame |

**Constraints between keys:** `walk_speed ≤ sprint_speed` (already in Game
Data & Tuning); `eye_height < capsule_height` (holds by the ranges; kept as a
guard if the ranges change); `ground_snap_m < step_offset`;
`sprint_exit_forward ≤ sprint_min_forward`; `skin_width_m < capsule_radius / 4`.
The escape targets (R5) involve other sets'
values, which a constraint may not (Game Data & Tuning, R3), so an EditMode
data test checks them instead (Acceptance Criteria, 9).

**Knobs that interact:**

- `walk_speed`, `sprint_speed`, Pack's two slows (`full_pack_slow`, `full_pack_walk_slow`)
  and Creature AI's `burrower_speed`, `aggro_m` and `chase_time_s` together
  decide who escapes (F1, R5's escape targets). Name them all in any balance
  pass; AC 9 checks them. From Tier 3, Melee Combat & Bosses' dodge values
  join them.
- `slide_speed_max` must stay below `burrower_speed`.
- `stride_m`, the speeds and `bob_max_rate` together set the bob's rate (F5).
- `slope_limit_deg` must stay below the steepest walls of Home Valley's rim and
  Asteroid World's edges, or the player can climb out.
- `step_offset` and `capsule_radius` constrain Building's piece edges and
  doorways.

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| `full_pack_slow` (0.5, the sprint slow, provisional; was 0.35), `full_pack_walk_slow` (0.3, the walk slow); the fill (slots used ÷ `pack_slots`) | Pack | F1, F2, R5 |
| `aggro_m` (6), `chase_time_s` (16) | Creature AI | R5's escape targets |
| `sneak_speed_share`, `block_move_share`, `dodge_m`, `dodge_s`, `dodge_cooldown_s` | Stealth & Guard AI, Melee Combat & Bosses | F1's `g`, Later-tier additions |
| Mouse sensitivity multiplier, invert, sprint hold or toggle | Input (player settings) | F3, R4 |
| `burrower_speed` (4.4) | Creature AI | Design intent in F1 |
| `sprint_oxygen_mult`, `sprint_noise` | Oxygen, Perception | Read the sprinting flag (R4) |
| Keyboard look speed | Input (player setting) | F3 |
| Field of view (and its 60° to 90° range) and Reduce motion as player settings | Menus & Settings | R11, F5 |
| Head bob and crosshair style as player settings | Accessibility & Options | R11, F5, UI Requirements |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row; art
bible Sections 1 to 5 read by heading). Required for this `Gameplay` system.

**Art bible principles that apply most directly:**

- **Section 5, The player:** in first person the player is "hands, the tool in
  them ... and a helmet lamp". Teammates (later) see a rounded, matte suit in
  stone-neutral tones with cream trim and the square pack; they are told apart
  by a shape mark on the pack, never a new hue.
- **Section 5, Detail at distance:** hands and the held tool "are always next
  to the camera and get the most detail in the game".
- **Principle 1:** nothing on the player's body is glossy or saturated except
  what they carry (the pack's glow is Pack's).

**Visual feedback for this system's events:**

| Event | What the player sees | Owner of the asset |
|---|---|---|
| Walking | Hands and tool sway gently with each stride, in step with head bob (F5) | Player Controller (motion); Tools & Gear (the tool model) |
| Sprinting | Hands and tool lower by `sprint_hand_lower_m` and swing faster, **only while the sprinting flag is on**, so Shift held while strafing visibly does nothing; field of view does **not** change (no FOV kick: comfort) | Player Controller |
| Full pack (on a run) | Slower stride and slower starts; the hands sit lower by up to `fill_hand_lower_m` as the pack fills. Speed is not the only cue | Player Controller |
| Landing from a fall | A short dip of the hands (`land_dip_m`, `land_dip_s`, F5); no camera shake | Player Controller |
| Unstuck (R9) | A notice on the HUD, "Unstuck: moved to a safe spot", for 3 s after the stuck rule, out of bounds, the kill height or deep overlap places the player; the placement fades through 0.2 s of black for every player | The HUD in play (notice); Player Controller (fade) |
| Teammate (co-op later) | Walk and sprint animations on the suit, the pack bouncing with stride; sprint reads by a forward lean | Player Controller (animation set) |
| Helmet lamp | Not in the valley's daylight; on the asteroid its cone follows the view ray | Visual Feedback & Lighting |

**Animation constraints:** first-person hand motion is driven by speed and
stride (F5), so it slows with a full pack without a separate animation. No
animation ever moves the view ray. The teammate body set (walk, sprint, idle,
fall) is needed only when co-op arrives (Tier 2a); the MVP needs only the
first-person hands.

**Audio:** footsteps every half stride (two per F5 cycle) while Grounded and
moving, chosen by ground type: grass and dirt in the valley, stone on the
asteroid, wood or stone on built floors depending on the piece (the places and
Building tag ground types; Audio owns the sounds). Sprint footsteps are louder
and quicker; on a run footsteps grow heavier with the pack's fill, a second
cue for the weight besides speed; the suit breathes harder while sprinting on
a run (Oxygen may own the breath, since it signals oxygen cost). A soft
landing thud after a fall. Footstep sound is presentation only: Perception's
noise comes from the sprinting flag, not from the audio. Because sprinting
means turning your back on the danger, a burrower chasing from behind must be
audible and directional (a requirement on Creature AI and Audio, Open
Questions 15). Reduce motion (R11) silences nothing; it only stops motion.

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:player-controller` to produce
> per-asset visual descriptions, dimensions, and generation prompts from this
> section.

## Game Feel

Required for this `Gameplay` system. Measured in the built game, at 60 fps on
the reference machine (ADR-0007):

- **Input to motion.** A Move key press shows movement in the next rendered
  frame (the ramp starts at once; at 60 fps the first frame adds 0.86 m/s).
  Mouse look turns the camera in the same frame as the mouse report: no
  smoothing.
- **Weight.** Full walk speed in 0.074 s (the 5th frame at 60 fps), full
  sprint in 0.12 s, a stop in 0.08 s (F2); on a run with a full pack, starts
  take 1.5× as long. Players should describe the body as "solid", not
  "slippery" or "sluggish" (AC 45).
- **The pack is felt on a run.** After the pack fills naturally over a run,
  testers describing the walk back mention being slower or heavier, with
  speed, starts, lower hands and heavier footsteps as cues (AC 44).
- **Escape is legible.** With an empty pack, a sprint gains 10 m on a chasing
  burrower in under 6 s; with a full pack, the burrower catches up from 10 m
  within 8 s (R5, AC 9, AC 44).
- **Comfort.** No forced camera motion from this system: the bob is off by
  default (a 2 cm bob only with the Head bob setting on, and never with
  Reduce motion); step-ups and snap-downs reach the camera through the eye
  smoothing (about 0.3 s), never as a jump, and falls never lag or drop the
  camera; an Unstuck placement fades through black; no FOV change on sprint; horizon always
  level (no camera roll); field of view adjustable from 60° to 90° (R11).
  Discomfort is measured per tester, with motion-sensitive testers reported
  separately, at home and on a run (AC 45).
- **No snags.** Walking along a built wall, through Building's 1.2 m doorway,
  up its 27° stairs, up foundation edges (at most 0.40 m, Building) and down
  any step up to `step_offset` never stops the player or drops them into a fall (AC 23,
  AC 24).

## UI Requirements

Player Controller draws one piece of UI: a small, plain **crosshair dot** at
the screen's centre, showing where the view ray points (R7). It is a fixed
mark drawn by this system's camera rig, with no targeting logic (R7 still
holds: what is targeted is each system's business). It is 6 px across at
1080p with a 1 px dark outline, scaled with the UI scale setting, in Beacon
Cream so it reads on grass, rock and sky (art bible: cream is "ours"; never
magenta); the outline keeps it visible on cream-lit surfaces, with the fill
or the outline at a contrast of at least 3:1 against any background (AC 43).
It sits on the view ray, which starts at the smoothed eye (R7). It is hidden
while the player is dead, while Frozen, and in Input's Panel and Menu
contexts. Accessibility & Options' crosshair styles (small, large, large with
a ring) replace the dot's size from Alpha. Systems
that target things change how their target is highlighted; they do not change
the dot. A shared in-reach highlight that tells "in reach" from "out of reach"
by shape or thickness, not hue, belongs in the interaction pattern library
(Open Questions, 16). The dot can be hidden by a player setting later. Field
of view and Reduce motion belong to Menus & Settings (MVP), Head bob to
Accessibility & Options; this doc only states how they act (R11, F5). The
"Unstuck: moved to a safe spot" notice (R9) is raised for the HUD in play,
which draws it for 3 s.

> 📌 **UX Flag — Player Controller**: This system has UI requirements. In
> Phase 4 (Pre-Production), run `/ux-design` to create a UX spec for each
> screen or HUD element this system contributes to **before** writing epics:
> the crosshair in `design/ux/hud.md`, and the field of view and head bob
> options in the settings screen. Stories that reference UI should cite
> `design/ux/[screen].md`, not the GDD directly.

## Cross-References

| This doc | References | Mechanic, value or rule | Where |
|---|---|---|---|
| R1, R4, R6, F1, F3 | Input | Actions and contexts including Run Pack and Frozen (R2 to R4), releases on context change and focus loss (R5), the sprint toggle, `ClearToggle` and keyboard look speed settings, move vector (F3), look after settings (F4), Space bound to Dodge and Left Ctrl to Sneak (later tiers) | [input.md](input.md) |
| R1, R8, R10 | Session & Authority | Movement is not a request, the one published frozen flag (R3), movement per session state (R5), auto-pause on focus loss (R9), tick | [session-and-authority.md](session-and-authority.md) |
| R1, Tuning Knobs | Game Data & Tuning | Record shape, 64-bit floats and constraints (R3), units (R5: degrees only, `m_per_s2`), conversion at load (R6), read on every peer (R10), live changes and `apply` (R12), `walk_speed ≤ sprint_speed`, prototype starting values, Pack owns `full_pack_slow` | [game-data-and-tuning.md](game-data-and-tuning.md) |
| R2, R9, Edge Cases | Asteroid World | No V-crevices or deep pits in walkable ground (R6), recovery points and their choice (R7, F4), gravity 9.81 | [asteroid-world.md](asteroid-world.md) |
| R11 | Menus & Settings | Field of view and Reduce motion in the MVP pause menu (R4), field of view display (F2) | [menus-and-settings.md](menus-and-settings.md) |
| R5, F1 | Creature AI | `burrower_speed`, `aggro_m`, `chase_time_s`, the speed bracket (F2) | [creature-ai.md](creature-ai.md) |
| R2, Tuning Knobs | Building | Doorway 1.2 m, stairs 27° with 0.3 m steps, `foundation_max_drop_m` ≤ `step_offset` | [building.md](building.md) |
| R9, Edge Cases | Home Valley | Arrival points (R3), bounds and kill height (R6), position not saved (R8), rim steeper than `slope_limit_deg`; the pause menu's return to an arrival point | [home-valley.md](home-valley.md) |
| R1, R8 | ADR-0001 | Player movement and look are owner-authoritative; the host trusts reported position | [adr-0001-network-model.md](../../docs/architecture/adr-0001-network-model.md) |
| R5, F1, F2 | Pack | Fill and `full_pack_slow` (owner), the escape targets this doc asks of it | [pack.md](pack.md) |
| Edge Cases | ADR-0003 | The clock keeps running with the window in the background | [adr-0003-home-and-storm-persistence.md](../../docs/architecture/adr-0003-home-and-storm-persistence.md) |
| Player Fantasy, F1 | Game concept | Pillars 1, 2 and 3; "tense and deliberate"; pressure rises with value carried | [game-concept.md](game-concept.md) |
| Visual/Audio, UI | Art bible | Section 5 (the player, detail at distance), Section 4 (Beacon Cream, no magenta) | [art-bible.md](../art/art-bible.md) |
| Tuning Knobs, F1 | Browser prototype | walk 3.8, sprint 6.2, full_pack_slow 0.35, look_sens 0.0022 rad/px, key_turn 1.9 rad/s, pitch clamp 1.35 rad (converted to degrees here), burrower 4.4 | `prototypes/star-haul/config.js`, `index.html` |

## Acceptance Criteria

**QA-lead lens applied** (`lens-qa-lead.md`, against Sections C, D and E as
written), rewritten after the 2026-11-28 design review and again in revision 2
after the third review. Every core rule R1 to R12, formula F1 to F6 and state
transition has at least one criterion.

**Story types** (project testing standards): **Logic**, an EditMode test of
the plain movement class (F1 to F6, R2's grace and slide dwell, R4, R10),
which takes as injected inputs `dt`, the input values, the pack-load
interface (`Fill`, `SprintSlow`, `WalkSlow`), the frozen flag and its reason,
the on-a-run flag, the dead flag, the Head bob and Reduce motion settings, a
fake place (placement calls and the points it returns), a logger, and the
ground contact (one confirmed normal, or two for a V; and, for wall cases, a
fake collision that returns the displacement the controller would allow), so
it runs without a scene or a `CharacterController`; **Integration**, a PlayMode test
with the frame step pinned by `Time.captureDeltaTime`, or a documented
playtest where marked; **Visual**, a retained screenshot in
`production/qa/evidence/` with lead sign-off. Logic tests drive a fixed `dt`
(1/60 unless stated) and count frames with an integer, so frame counts are
exact; no criterion sits exactly on a threshold. *Frame convention (revision
3):* frame 1 is the first frame run after the GIVEN state; "the frame the
ground is lost" is the frame whose ground check (R3, step 9) first finds no
ground, and "frame k without ground" counts the frames after it (k = 1 is
the next frame, the first in which gravity acts, F4). Integration tests pin
the capture step (1/60 unless stated) and reset `Time.captureDeltaTime` to 0
in teardown.

**Speed and sprint (R3, R4, R5, F1)**

1. **GIVEN** fill 0, walking, `move` (0, 1), **WHEN** 60 frames run, **THEN**
   horizontal speed is 3.8 m/s ± 0.01. *(Logic)*
2. **GIVEN** Sprint held, **WHEN** `move` is (0, 1) for 60 frames, **THEN**
   speed is 6.2 ± 0.01 and the sprint is eligible; **WHEN** (1, 0) or
   (0, −1), **THEN** 3.8 ± 0.01 and not eligible; **WHEN** (0.707, 0.707),
   **THEN** eligible; **GIVEN** not yet sprinting, **WHEN** `move.y` is 0.68,
   **THEN** not eligible, and at 0.72, eligible; **GIVEN** sprinting at
   `move.y` 0.72, **WHEN** it drops to 0.62, **THEN** still eligible, and at
   0.58, not. The published *sprinting* flag is on only while eligible and
   *moving*. *(Logic)*
3. **GIVEN** a fake pack-load with `SprintSlow` 0.5 and `WalkSlow` 0.3,
   sprinting forward, **WHEN** on a run In Run at fill 1.0, Launching Run at
   fill 0.75 and Ending Run at fill 1.0, **THEN** speed is 3.10, 3.875 and
   3.10 ± 0.005; **AND GIVEN** At Home (on-a-run false) at fill 1.0, **THEN**
   6.20 ± 0.005; **AND GIVEN** walking In Run at fill 1.0, **THEN** 2.66 ±
   0.005 (a test that swaps the two slows fails); **AND GIVEN** `SprintSlow`
   0.9 and `WalkSlow` −0.1, **THEN** F1 uses 0.6 and 0, with one log line
   each. *(Logic)*
4. **GIVEN** walking, fill 0, **WHEN** `|move|` is 0.5, **THEN** speed is
   1.90 ± 0.01; **WHEN** `|move|` is 0, **THEN** 0. *(Logic)*
5. **GIVEN** toggle mode with a toggled sprint at 6.2 and a fake Input,
   **WHEN** `move` goes to (0, 0) for 12 frames (0.2 s) and back to (0, 1),
   **THEN** `ClearToggle` is not called and the sprint resumes; **WHEN** it
   goes to (1, 0) for 120 frames and back to (0, 1), **THEN** `ClearToggle`
   is not called and the sprint resumes; **WHEN** it goes to (0, 0) for 18
   frames (0.3 s), **THEN** `ClearToggle(Sprint)` is called exactly once
   (the fake Input then reports Sprint inactive) and, back at (0, 1) with no
   new Sprint press, speed settles at 3.8; **AND GIVEN** the toggle switched
   on while `move` is (1, 0), **WHEN** `move` goes to (0, 0) for 18 frames,
   **THEN** `ClearToggle(Sprint)` is called once; **AND GIVEN** the toggle switched on while standing still,
   **WHEN** 60 frames pass and then `move` goes to (0, 1), **THEN**
   `ClearToggle` was never called and speed settles at 6.2. *(Logic)*
6. **GIVEN** airborne and Falling with Sprint held and `move` (0, 1),
   **THEN** not eligible; **WHEN** the injected ground makes the state
   Grounded, **THEN** eligible in that first Grounded frame. *(Logic)*
7. **GIVEN** a fake pack-load reporting fill 1.4 for 100 frames, **THEN** F1
   uses 1.0 and exactly one log line is written; **AND GIVEN** −0.2, **THEN**
   F1 uses 0. *(Logic)*
8. **GIVEN** actual horizontal speed 0.09 m/s, **THEN** *moving* is off; at
   0.11 m/s, on. *(Logic)*
9. **GIVEN** the shipped data (`walk_speed`, `sprint_speed`, Creature AI's
   `burrower_speed`, `aggro_m` and `chase_time_s`, Pack's sprinting slow
   `s`), **WHEN** the escape check runs, **THEN** `walk_speed` <
   `burrower_speed`; `10 / (sprint_speed − burrower_speed)` ≤ 6 s;
   `10 / (burrower_speed − sprint_speed × (1 − s))` ≤ 8 s; and
   `aggro_m / (burrower_speed − sprint_speed × (1 − 0.75 × s))` ≤
   `chase_time_s`, each with a positive divisor; and `sprint_speed × (1 −
   s)` ≥ `walk_speed × (1 − s_walk)` (Pack's walking slow). *(Config/Data
   validation test: the data is loaded through Game Data & Tuning's injected
   source, not read from disk by the unit test; with today's data: 5.6 s,
   7.7 s, 11.4 s and 3.1 ≥ 2.66; failed with the prototype 0.35. From Tier 3 the dodge cycle's sustained speed joins it, Later-tier
   additions)*

**Ramp (F2)**

10. **GIVEN** standing, empty pack, walking, **WHEN** `move` goes to (0, 1),
    **THEN** speed is below 3.8 after frame 4, exactly 3.8 after frame 5, and
    never above it; at `dt` 1/144, exactly 3.8 after frame 11. **WHEN** `move`
    is released from 6.2, **THEN** speed is 0 after frame 5 (1/60) and after
    frame 12 (1/144). *(Logic)*
11. **GIVEN** sprinting forward at 6.2, **WHEN** `move` flips to (0, −1)
    walking, **THEN** speed passes through 0 and reaches 3.8 backwards on
    frame 10 at 1/60, and `|v_h|` is never above 6.2. *(Logic)*
12. **GIVEN** walking forward at 3.8, **WHEN** `move` changes to (1, 0),
    **THEN** the forward part is 0 on frame 3 and the sideways part reaches
    3.8 on frame 5 at 1/60. *(Logic)*
13. **GIVEN** `accel_time` and `decel_time` 0, **WHEN** Move is pressed and
    released, **THEN** speed equals the target in the same frame and 0 on
    release, with no NaN or infinity; **AND GIVEN** also `air_control` 0 and
    airborne, **THEN** the horizontal velocity is unchanged and finite.
    *(Logic)*
14. **GIVEN** In Run with fill 1 and `full_pack_accel_mult` 1.5, **WHEN** the
    player starts walking, **THEN** the first frame adds 0.574 m/s ± 0.001
    (34.4 m/s²); **AND GIVEN** At Home with fill 1, **THEN** it adds
    0.861 ± 0.001. *(Logic)*
15. **GIVEN** airborne from standing with `air_control` 0.3, **WHEN** `move`
    is (0, 1), **THEN** the first frame adds 0.258 m/s ± 0.001, in the grace
    as well as in the Falling state. *(Logic)*

**Look (R6, F3)**

16. **GIVEN** a look input of 100 px right, **THEN** yaw changes by
    12.6° ± 0.01 in the same frame, also in a 0.4 s frame (mouse look is not
    clamped by F6); **AND GIVEN** 10,000 px down or up, **THEN** pitch stops
    at −77 or +77; **AND GIVEN** yaw at 178 and 20 px right, **THEN** yaw
    wraps to −179.48 ± 0.01; **AND GIVEN** yaw 0 and 10,010 px right, **THEN**
    yaw is −178.74 ± 0.01 (one input of 1,261.26°). Fixture: `look_sens`
    0.126, Input's sensitivity multiplier 1. *(Logic)*
17. **GIVEN** Turn at 1, **WHEN** 30 frames of `dt` 1/30 run, and separately
    144 frames of `dt` 1/144, **THEN** yaw changes by 109° ± 0.01 in both;
    **AND GIVEN** a frame with a look input and Move (0, 1), **THEN** that
    frame's target velocity uses the new yaw. *(Logic)*
18. **GIVEN** the Run Pack context, **WHEN** the mouse moves and Move and
    Sprint are held, **THEN** yaw and pitch do not change while the player
    keeps moving and sprinting. *(Integration with Input)*

**Ground, falling, sliding (R2, F4, F6)**

19. **GIVEN** walking off a 2 m ledge, **THEN** vertical velocity is 0 in the
    frame the ground is lost, and the player lands after 0.639 s ± one frame
    at 6.26 ± 0.1 m/s with no damage. *(Logic for the formula; Integration in
    a test scene with ± 0.03 s)*
20. **GIVEN** airborne with no ground for 400 frames at 1/60, **THEN** `vy`
    reaches −50 on frame 306 and stays exactly −50. *(Logic)*
21. **GIVEN** an injected 50° slope, **WHEN** the player slides from rest,
    **THEN** the slide speed rises by 0.125 m/s per frame (7.51 m/s²), never
    exceeds 3.0 m/s, and no separate vertical gravity is added; **AND GIVEN**
    walking straight downhill at 3.8 onto it, **THEN** `v_s` on entering is
    2.44 ± 0.01 (no dead stop); **AND GIVEN** Move pushing uphill, **THEN**
    `v_s` is never reduced by it. *(Logic)*
22. **GIVEN** a test scene with a 5 m ramp at 44° and a slope at 46°, at
    capture steps 1/30, 1/60 and 1/144, **WHEN** the player holds `move`
    (0, 1), **THEN** the time to climb the 44° ramp differs by at most 5%
    between the three, and on the 46° slope the capsule base is no more than
    0.05 m above its start after 2 s. *(Integration)*
23. **GIVEN** a test scene with a 0.40 m step up, a 0.55 m step up, a 0.40 m
    step down, a 0.55 m step down and a 40° downhill, **WHEN** the player
    sprints over each, **THEN** they step up 0.40 m without stopping, are
    stopped by 0.55 m, stay Grounded with the sprinting flag on in every
    frame of the 0.40 m step down and the downhill, and become Falling on the
    0.55 m step down. *(Integration)*
24. **GIVEN** Building's 1.2 m doorway (approached straight and 15° off axis)
    and its 27° stair with 0.3 m steps, **WHEN** the player walks through and
    up, **THEN** after the ramp the horizontal speed is never below 3.4 m/s
    for more than 2 consecutive frames and the state is never Sliding or
    Falling. *(Integration)*
25. **GIVEN** the injected ground absent for 5 frames, **THEN** the state is
    Grounded and the sprinting flag on; absent for 8 frames, **THEN**
    Falling (the grace timer is 7 ÷ 60 > 0.1 in the 8th frame; the 7th sits
    exactly on the threshold and is not tested); **AND** in frame k without ground `vy` is −9.81 × k / 60 ± 0.001
    (the body falls from the first frame, with no ground stick). *(Logic)*
26. **GIVEN** sprinting into a wall head-on, **THEN** within 2 frames of
    contact the actual speed is under 0.1 m/s, *moving* and *sprinting* are
    off, and the intended `v_h` is still 6.2; **WHEN** Move turns along the
    wall, **THEN** the player moves off along it in the next frame.
    *(Integration)*
27. **GIVEN** `frame_time` 0.016, 0.1 and 0.4, **THEN** `dt` is 0.016, 0.1 and
    0.1; **AND GIVEN** a 0.4 s frame while sprinting at 6.2 with no wall,
    **THEN** the player moves 0.62 ± 0.01 m; **AND GIVEN** `frame_time` 0
    while moving at 3.8 and falling at −5, **THEN** `v_h` and `vy` keep those
    values (not zeroed, not NaN), the position is unchanged, the published
    position is finite, the flags equal the previous frame's, mouse look is
    applied and the bob is unchanged. *(Logic)*
28. **GIVEN** the player standing on a piece, **WHEN** the piece is removed,
    **THEN** they start falling that frame, are Falling after the grace, and
    land on what is below. *(Integration with Building)*

**States, placement, reporting (R8, R9, R10)**

29. **GIVEN** the player sprinting at 6.2, **WHEN** the frozen flag is set,
    **THEN** in the first frozen frame both flags are false and the position
    does not change; **WHEN** the local pause is lifted but the flag stays
    set (Launching Run), **THEN** the player is still Frozen; **WHEN** the
    flag clears, **THEN** they move again with `v_h` 6.2 kept. *(Logic)*
30. **GIVEN** falling at `vy` −5, **WHEN** frozen for 10 s and unfrozen,
    **THEN** the position did not change while frozen, `vy` is −5.000 at the
    start of the first unfrozen frame and −5.164 ± 0.001 after it, and the
    ground is checked that frame. *(Logic)*
31. **GIVEN** no session (Off, Refused) or the frozen flag set with the
    reason *Not in play* (Starting, Loading, Resolving, Stopping), **THEN**
    the body is Inactive: capsule and camera disabled, no flags, no report;
    **AND GIVEN** Launching Run or Ending Run, **WHEN** Move and Look are
    held, **THEN** position and view do not change; **AND GIVEN** a waited
    save pending at home, **WHEN** Move and Look are held, **THEN** position
    and view change. *(Integration with Session & Authority)*
32. **GIVEN** the player dies while Grounded and sprinting at 6.2, **THEN**
    the sprinting flag is off that frame and `v_h` is 0 after frame 5;
    **AND GIVEN** the player dies while airborne at `vy` −5, **THEN** Move
    and Look are ignored, `vy` keeps integrating and the body lands and comes
    to rest. *(Logic)*
33. **GIVEN** the player at home below Home Valley's kill height, or outside
    its bounds box, **THEN** within one frame they are at an arrival point,
    facing its facing and pitch, velocity 0, the eye at the new height with no
    smoothing, Input's `ClearToggle` called, the "Unstuck: moved to a safe
    spot" notice raised, and the frozen flag untouched (placed while frozen,
    still frozen). *(Integration with Home Valley)*
34. **GIVEN** session start and a load, **THEN** the player goes from Inactive
    to Grounded at an arrival point; **AND GIVEN** an arrival point with no
    ground beneath it in a test scene, **THEN** Falling. *(Integration)*
35. **GIVEN** a test scene at home with a V between two 60° slopes meeting in
    a level crease, **WHEN** the player slides into it, **THEN** they are
    placed by Home Valley after 180 to 182 frames of counted stuck time (the
    count starting in the first frame whose last-1-s net movement is under
    `stuck_net_m`), with the 0.2 s fade, and the notice is raised; **AND GIVEN** a 20 m slope at
    50°, **WHEN** the player slides its whole length, **THEN** no placement
    happens. *(Integration)*
36. **GIVEN** a session that stops, **THEN** the capsule and camera are
    disabled, both flags are off and no position report is sent. *(Integration)*
37. **GIVEN** a development build walking at 3.8 with the capture step 1/60,
    **WHEN** live tuning sets `walk_speed` to 5.0, **THEN** the target is 5.0
    from the next frame and the speed rises by at most `a_up` × `dt` a frame;
    **AND WHEN** `capsule_height` is changed live, **THEN** the capsule does
    not change until a restart. *(Integration with Game Data & Tuning and
    Session & Authority)*
38. **GIVEN** a solo session and, separately, a simulated second peer,
    **WHEN** the player moves, **THEN** the host's stored position is within
    0.01 m of the last position the client sent, never older than one tick
    interval, and yaw, pitch and both flags match. *(Integration with Session
    & Authority)*
39. **GIVEN** sprinting at home with the capture step 1/60, **WHEN** a stash
    panel opens, **THEN** the player is stopped after 5 frames and the flag
    is off; **AND GIVEN** sprinting on a run, **WHEN** the pack panel opens,
    **THEN** speed and the flag are unchanged. *(Integration with Input)*

**View ray, camera, presentation (R7, R11, F5)**

40. **GIVEN** any yaw, pitch, bob phase and eye smoothing offset, **THEN** the
    view ray's origin is the capsule base + (0, `eye_height` + the smoothed
    offset, 0) and its direction is `Quaternion.Euler(−pitch, yaw, 0)` ×
    forward (degrees), both within 1e-4, the same at bob peak and trough.
    *(Logic)*
41. **GIVEN** the Head bob setting on, walking at 3.8 m/s, stride 1.6 m,
    amplitude 0.02 m, for 10 s, **THEN** the largest `|bob_y|` is between
    0.0195 and 0.02 m with 47 ± 1 zero crossings; **WHEN** the player stops,
    **THEN** `w` is 0 by the 10th frame after *moving* goes off; **AND**
    there is no bob while airborne or Sliding; **AND GIVEN** the Head bob
    setting off (the default), **THEN** `bob_y` is 0; **AND GIVEN** Reduce
    motion on with nonzero tuning and Head bob on, **THEN** bob, sway and dip
    are 0 while the sprint and fill lowering still apply; **AND GIVEN** 12 m/s
    with stride 0.8, **THEN** at most 5 bobs per second. *(Logic)*
42. **GIVEN** the field of view setting at its default, 60° and 90°, **THEN**
    the camera's vertical field of view reads 70°, 60° and 90° from the next
    frame, and the hands' field of view does not change. *(Integration)*
43. **GIVEN** default settings at 1920 × 1080, **WHEN** screenshots are taken
    with the capsule touching a wall, against bright sky, a cream-lit wall and
    a dark cave, and as a pair walking and sprinting from the same spot,
    **THEN** the hands and tool are visible and never clip into the wall, the
    crosshair dot is centred and its fill or outline has a contrast of at
    least 3:1 against each background, and the hands sit visibly lower in the
    sprinting shot; **AND** a shot with a panel open shows no dot. *(Visual)*

**Playtest** *(Integration, documented playtest)*

44. **GIVEN** five testers on a test asteroid, a burrower starting 10 m
    behind, **WHEN** each sprints for the ship with an empty pack and again
    with a full pack, **THEN** none is caught over 60 m empty and every one is
    caught in at most 8.0 s full (timed by the game); **AND GIVEN** a natural
    fill over at least 5 minutes, **WHEN** asked "describe the walk back",
    **THEN** at least 4 of 5 mention being slower or heavier. *(Milestone B)*
45. **GIVEN** ten testers, at least two of whom report motion sensitivity,
    in 30-minute sessions split between home and a run on a route with at
    least 20 step-ups or foundation edges, at the default field of view, each
    motion-sensitive tester playing both with Head bob on and off, **WHEN**
    each rates discomfort from 0 to 10 at 10, 20 and 30 minutes, **THEN** no
    tester rates above 4 at any checkpoint, each motion-sensitive tester's
    highest rating is at most 3 (reported separately), no tester stops early,
    and at least 7 describe movement as solid or responsive rather than
    floaty, slippery or sluggish. *(Milestone B)*

**Performance**

46. **GIVEN** the reference machine (ADR-0007), **WHEN** a profiler marker wraps the movement
    maths for 600 frames, **THEN** its average is under 0.05 ms and its worst
    frame under 0.2 ms; the host does no movement work beyond storing the
    reported position. *(Integration)*

**Added in revision 2**

47. **GIVEN** the MVP build, **THEN** field of view and Reduce motion can be
    reached from the pause menu's Options page and take effect at once;
    **AND GIVEN** a build without the Head bob setting, **THEN** no head bob
    plays (a build check). *(Integration with Menus & Settings)*
48. **GIVEN** walking at 3.8 into a 45° wall, at capture steps 1/30, 1/60 and
    1/144, **THEN** the settled speed along the wall is 2.687 m/s ± 2% at all
    three; **AND GIVEN** walking up a 30° slope, **THEN** the speed along it
    agrees within 2% across the three; **AND GIVEN** a fake collision that
    returns the projected displacement, **THEN** `v_h` is still at its target
    after 60 frames. *(Integration; Logic for the last part)*
49. **GIVEN** injected ground that turns steeper than `slope_limit_deg`,
    **THEN** the state is still Grounded on frame 5 and Sliding on frame 8
    (the dwell is 7 ÷ 60 > 0.1; frame 7 sits on the threshold and is not tested),
    and the sprint is not eligible from that frame; **AND GIVEN** landing on
    steep ground, **THEN** Sliding in the landing frame; **AND GIVEN** Sliding
    onto walkable ground, **THEN** Grounded that frame with `v_h` equal to the
    slide's horizontal part ± 0.01; **AND GIVEN** sliding off an edge at
    3.0 m/s on 50°, **THEN** Falling in the first frame without ground (no
    grace) with `vy` −2.30 ± 0.01; **AND GIVEN** a V with a level crease,
    **THEN** `v_s` is 0 and the state stays Sliding; **AND GIVEN** a V of two
    60° faces whose crease falls at 10°, **THEN** `v_s` rises by
    9.81 × sin 10° ÷ 60 = 0.0284 m/s ± 0.001 per frame; **AND GIVEN** two
    steep normals 3° apart, **THEN** it slides as one plane; **AND GIVEN**
    Sliding onto ground at 44°, **THEN** Grounded that frame.
    *(Logic)* **AND GIVEN** sprinting across the edge of a 0.40 m foundation,
    **THEN** the state never becomes Sliding and the sprinting flag never
    drops. *(Integration)*
50. **GIVEN** walking up a 0.40 m step at a capture step of 1/60, **THEN** the
    camera's vertical change is at most 0.1 m in any frame, it reaches within
    0.01 m of the new eye height within 0.5 s, and yaw and pitch do not
    change; **AND GIVEN** a fall from 5 m and a 3 s slide down a 50° slope,
    **THEN** in every frame the camera is at the capsule base + `eye_height`
    ± 0.001 (never above the capsule's top), so landing moves the camera no
    more than it moves the capsule; **AND GIVEN** a placement, **THEN** the camera is at the new eye
    height in that frame. *(Integration)*
51. **GIVEN** a run with a fake Asteroid World, **WHEN** the player leaves the
    bounds, falls below the kill height or meets the stuck rule, **THEN** they
    are placed at the point Asteroid World's F4 returns (never the landing
    point unless F4 returns it), the pack contents and the frozen flag are
    unchanged, and the notice is raised. *(Integration with Asteroid World)*
52. **GIVEN** `vy_impact` injected as −6.26, **THEN** the dip's largest
    sampled value at 1/60 is within [0.0240, 0.0251] m (the 0.03 s peak falls
    between frames); **AND GIVEN** a 0.40 m snap-down,
    **THEN** no dip. *(Logic)*
53. **GIVEN** a run at fill 0.5, **THEN** `hands_y` includes −0.015 m from the
    fill lowering; **AND GIVEN** home at fill 1, **THEN** none. **GIVEN**
    walking for at least 10 frames (`w` = 1) and the sprint starting, **THEN**
    the sprint lowering is 0.0067 m ± 0.0005 after the first frame in which
    the sprinting flag is on (step 11 reads this frame's flag, R3) and
    complete by frame 10. *(Logic)*
54. **GIVEN** a capture step of 1/60 and the capsule placed 0.2 m deep inside
    a solid box that encloses it on every side, so the controller's recovery
    cannot clear it, **THEN** the player is placed by
    the place by frame 17 and not before frame 14; **AND GIVEN** a 0.02 m
    overlap, **THEN** recovery clears it and no placement happens.
    *(Integration)*
55. **GIVEN** the MVP build, **WHEN** Left Ctrl or Space is pressed while
    moving, **THEN** neither speed nor state changes (R12). *(Integration
    with Input)*
56. **GIVEN** the stuck timer at 120 counted frames, **WHEN** the frozen flag
    is set for 5 s and cleared, **THEN** the stuck placement happens 60 ± 1
    frames after the freeze ends, not during it. *(Logic)*

**Added in revision 3**

57. **GIVEN** walking at 3.8 m/s straight down an injected 30° walkable
    slope, **WHEN** the ground ends, **THEN** `vy` in the frame the ground is
    lost is −2.19 ± 0.01 (the downhill's own drop, not the ground stick);
    **AND GIVEN** walking off flat ground or off the top of an uphill,
    **THEN** 0. *(Logic)*
58. **GIVEN** walking straight downhill at 3.8 from flat ground onto an
    injected 50° slope, **THEN** `v_s` on entering is 2.44 ± 0.01 (the ground
    stick is not added); **AND GIVEN** standing still when the ground turns
    steep, **THEN** `v_s` is 0 at entry. *(Logic)*
59. **GIVEN** an out-of-bounds placement at home, with Reduce motion off and
    then on, **THEN** the view fades through 0.2 s ± one frame of black both
    times; **AND GIVEN** an arrival or load placement, **THEN** no fade from
    this system. *(Integration)*
60. **GIVEN** the place unloading for the scene change between home and run,
    **THEN** the body is Inactive that frame: capsule and camera disabled, no
    flags, no report. *(Integration)*
61. **GIVEN** the player dies while Sliding on 50°, **THEN** Move and Look are
    ignored, the slide continues down the slope and the body comes to rest
    Grounded at the bottom. *(Logic)*
62. **GIVEN** a frame in which Mining casts the view ray, **THEN** its origin
    and direction equal the ray Player Controller published that frame,
    within 1e-5 (execution order, R3). *(Integration)*
63. **GIVEN** the Build context, **WHEN** the mouse moves, **THEN** yaw and
    pitch change as in AC 16. *(Integration with Input)*

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | No jump in the MVP is a decision taken on the designer's behalf. A hop adds no horizontal speed, so it would not break the escape bracket; the reasons are collision scope and keeping Building's pieces simple. If the designer wants it, Jump takes Space (Input, R2), and the stuck cases (pits, enclosures) mostly go away. | Designer | First playable |
| 2 | Building must keep any piece edge the player walks onto at or below `step_offset` (0.45 m) or provide stairs, keep doorways at least 0.9 m wide for the capsule (radius at most 0.4), and refuse a piece that would overlap the player's capsule. **Revision 2:** Building's doorway is 1.2 m, its stairs 27° with 0.3 m steps (inside the slope and step limits), and its `foundation_max_drop_m` 0.45 sits exactly on `step_offset`; tests use 0.40 m. **Answered (revision 3):** Building now sets `foundation_max_drop_m` 0.40 (at most `step_offset` less the skin width, so no edge sits exactly on the limit) and one smooth ramp collider per stair flight. | Building (11) | Done |
| 3 | The systems index's Depends On for this row lists Session & Authority, Game Data & Tuning and Input, but not Pack, Home Valley or Asteroid World. Perception's row does not list Player Controller. Home Valley's Dependencies still calls Player Controller "Not written". Add them, or record why not. **Revision 2:** Home Valley's and the downstream rows now exist; Perception's index row still omits Player Controller. **Closed 2026-11-30:** the index's Depends On now lists every Hard upstream row, so row 6 lists Pack, Home Valley and Asteroid World and Perception's row lists Player Controller. | `/map-systems` (producer) | Done |
| 4 | **Answered by Asteroid World (its R6 and decision 6):** gravity 9.81 on the asteroid, as in the valley. | Asteroid World (16) | Done |
| 5 | **Co-op networking (deferred, not blocking the solo MVP).** For an ADR-0001 amendment before Tier 2a: (a) placement as a host-to-owner call carrying a placement number, applied with the network transform's teleport so other peers snap; reports older than the current number are ignored; (b) the player object persists across scene loads with its body disabled while Inactive, or is despawned and respawned; (c) the network tick set equal to `tick_rate_hz`, position and yaw on the network transform, pitch and both flags in one owner-writable network variable; the host reads the latest report, not the interpolated one; (d) a range-check tolerance band, so a request racing the position stream is not refused; (e) the host ignores reports while a player is frozen or dead; (f) Oxygen and Perception read sprinting through a host-side motion interface, so a later speed check can replace the reported flag; (g) a speed sanity check exempt across a placement; (h) network tuning (interpolation buffer, tolerances) in Session & Authority's set. | network-programmer, technical-director | Before Tier 2a co-op |
| 6 | Does breathing harder while sprinting belong to Oxygen (it signals oxygen cost) or here? | Oxygen (19), audio-director | Oxygen design doc |
| 7 | All feel values are provisional: the browser prototype could not test first-person feel in Unity. The first playable must re-tune walk, sprint, ramps, field of view and bob. | Designer, game-designer | First Unity playable |
| 8 | **Resolved in revision 1 (2026-11-28):** the full-pack slow applies on a run only (R5). At home there is no threat and no oxygen cost, so the slow would be a tax with no choice, and unpacking the haul (Pillar 5) stays brisk. Taken on the designer's behalf on the creative director's recommendation. | Designer (to confirm) | First playable that has runs |
| 9 | **Answered by Input:** `ClearToggle(action)` exists (its settings section). Player Controller calls it as R4 says. | Input (3) | Done |
| 10 | **Escape targets (R5).** A full pack is caught from 10 m in at most 8 s; an empty pack gains 10 m in at most 6 s. With `sprint_speed` 6.2 and `burrower_speed` 4.4, Pack's `full_pack_slow` must be at least 0.492. The prototype's 0.35 failed (caught after 27 s); Pack now sets 0.5, provisional (caught after 7.7 s; with Pack's walking slow 0.3 a full-pack walk is 2.66 m/s, Open Questions 18), and its F5 warns outside the targets. Remaining: Creature AI must keep `burrower_speed` within the targets, and Game Data & Tuning's starting-values table still says 0.35 (Pack's Open Question 7). The targets themselves are the designer's, provisional until playtest. | Creature AI (20), Game Data & Tuning (1), designer | Creature AI design doc; playtest |
| 11 | **Getting unstuck on a run, and not making traps.** Asteroid World and Run Flow decide the run's "return to an arrival point" (it must not be a free trip to the ship: never the landing area while a creature hunts the player). Mining must not leave a pit deeper than `step_offset` without a way out, and Asteroid World keeps V-crevices of slopes over `slope_limit_deg` out of walkable areas. **Revision 2:** the place half is answered by Asteroid World R6 (no V-crevices or deep pits in walkable ground, validated) and R7/F4 (recovery points every 30 m or less, the nearest clear of awake creatures); R9 uses it by reference. **Answered by Asteroid World (2026-11-29): while a creature chases the player, its R7 and F4 pick the nearest point not closer to the ship by walking distance, ignoring the clearance.** Was open, for Asteroid World: F4's fallback (the point furthest from the nearest creature) can pick the landing point, a free trip home while hunted, against its own edge case; and leaving the bounds while chased places the player at least `recovery_clear_m` from the pursuer, which can shake it. Recommended: while any creature is chasing, take the nearest point that is not closer to the ship by walking distance, ignoring the clearance. Whether the pause menu offers a return on a run stays with Run Flow. | Asteroid World (16), Run Flow (22), Mining (21) | Asteroid World revision |
| 12 | **Comfort floor in the MVP build.** Field of view (60° to 90°) and Reduce motion (R11) must ship in the MVP, but Menus & Settings is Vertical Slice in the systems index. Put them in the pause menu's options for the MVP, or move Menus & Settings into the MVP. Every system with camera shake must read Reduce motion. Until they exist, head bob ships at 0. **Answered 2026-11-29 by Menus & Settings R4: field of view and Reduce motion ship in the MVP pause menu's Options page.** | producer, Menus & Settings (27), Accessibility & Options (29) | Done |
| 13 | **Answered by Game Data & Tuning R5:** `m_per_s2` exists, and degrees are the only angle unit. Revision 2 converts `look_sens` (`deg_per_px`), `key_turn` (`deg_per_s`), `pitch_max`, `slope_limit_deg` and `fov_vertical_deg` (`deg`). The registry entry is now `slope_limit_deg` (45 deg), and Home Valley and Asteroid World name it (2026-11-29). Closed. | producer | Registry update |
| 14 | How the slow grows with fill: linear (chosen for now) or weight bands (Light, Laden, Overloaded) with a cue at each band edge. What fill counts is settled: slots used ÷ `pack_slots` (Pack F1). | Pack (8), designer | Playtest |
| 15 | Forward-only sprint means running home without looking back, which is only fair if the pursuer can be heard: a burrower chasing from behind needs a directional sound audible from at least 10 m. | Creature AI (20), audio-director | Creature AI design doc |
| 16 | The crosshair and reach: a shared in-reach highlight for every targeting system (shape or thickness, not hue) in `design/ux/interaction-patterns.md`, and a one-time hint the first time Sprint is held without pushing forward ("Sprint works forward only"). **Answered 2026-11-29 in part by First-Run Guidance T12 (the sprint hint); the shared in-reach highlight stays with the interaction-patterns spec.** | ux-designer | Done |
| 17 | Below 10 fps the long-frame clamp (F6) slows the player while the Simulation keeps real time. Accepted for the MVP; sub-step movement if playtests on minimum hardware show it matters. | performance-analyst | First performance pass |
| 18 | **Answered (Pack revision, 2026-11-29).** Pack now owns a walking slow `full_pack_walk_slow` (0.3) and a sprinting slow `full_pack_slow` (0.5): a full walk is 2.66 m/s, a full sprint 3.1 m/s. R5's mid-fill target (fill 0.75 caught from `aggro_m` within `chase_time_s`) is checked in Pack F5 (11.4 s). | Pack (8), Creature AI (20), producer | Pack revision |
| 19 | **Answered (2026-11-29):** Accessibility & Options R1 now defaults Head bob off, and Reduce motion forces Head bob and Hit shake off (greyed out). | Accessibility & Options (29) | Its revision |
| 20 | **Answered (Creature AI, 2026-11-29):** every creature's collider is taller than `step_offset` (0.45 m), and a validation check refuses one of 0.45 m or less, so the step-up never lifts the player onto a creature (R12). | Creature AI (20) | Done |
| 21 | **Dodge versus the escape targets (Tier 3).** With `dodge_m` 3, `dodge_s` 0.3 and `dodge_cooldown_s` 0.6, a dodge chained with sprinting averages 5.53 m/s at 15 of 16 slots and 7.47 m/s empty, faster than a burrower and than a sprint. Asked of Melee Combat & Bosses: dodge distance scaled by the pack slow, a cooldown that keeps the cycle's sustained speed under R5's targets at the crossover fill, and no sprint during the dash or the cooldown. Dodge is not implementable until AC 9's escape check includes the cycle. **Review 4 (re-check at Tier 3 entry):** under the rule "no sprint during the dash or its cooldown" the cycle at 15 of 16 slots is 4.22 m/s, not 5.53, so the figure or the rule is wrong; the dash is faster than a sprint, so it should take the sprinting slow, not `s_walk`; "not at full fill" is dodged by keeping one slot free (gate by a fill share such as 0.75); a backward dodge with no Move is the backward escape R12 forbids. | Melee Combat & Bosses (34) | Before Tier 3 |
| 22 | **Answered (2026-11-29):** Input now keeps a toggled sprint (and sneak) through Frozen; only Panel and Menu reset it (Input R5). Was: Input's Frozen context reset a toggled sprint on every save or launch freeze. | Input (3) | Input revision |
| 23 | **Full-pack sprint (revision 3, creative director's rationale correction).** With a full pack, sprinting no longer saves the player (caught from 6 m in 4.6 s against 3.45 s walking, for 2.4× oxygen and sprint noise); the full-pack escape is dropping ore, and the sprint's escape edge is a fill of about 0.70 (11.2 slots, F1). No mechanic changed; the tension table's claim that sprinting stays the choice when chased was removed. If the designer wants a full-pack sprint to be worth something, that is a new target (what being caught costs, Run Flow and Health & Damage). **Decided 2026-11-29 by the designer: confirmed. With a full pack, sprinting no longer saves the player from a chase; the cost of a full pack is the point. No mechanic change.** | Designer | Done |
| 24 | **The on-a-run flag and *Not in play*.** R5 reads one on-a-run flag that Session & Authority publishes beside the frozen flag (true in Launching Run, In Run and Ending Run); R10 makes the body Inactive while the frozen flag's reason is *Not in play* or no session exists. **Answered (Session & Authority R3, 2026-11-29):** it publishes the on-a-run flag (false in Starting, Loading, Resolving, At Home and Stopping) and no flag in Off and Refused. | Session & Authority (2) | Done |
| 25 | **Drop-and-reclaim.** Five drops take a full pack to 11 slots, below the 11.2-slot escape edge; once the burrower gives up after `chase_time_s`, the player walks back and picks the ore up, so dropping costs nothing. Pack or Creature AI decides: a burrower that gave up stays near dropped ore, dropped stacks are lost, or another cost. | Pack (8), Creature AI (20) | Their revisions |
| 26 | **Recommended, not yet applied:** cap a slide's total horizontal speed (at `slide_speed_max` 6 and 46°, slide plus sideways walk reaches 5.64 m/s, above `burrower_speed`); a floor on the airborne ramp time so `air_control` scales smoothly when `accel_time` or `decel_time` is 0; scale hand sway with fill as a third weight cue now that the bob is off by default; `fov_vertical_deg`'s minimum (55) is below the player setting's 60; Sneak only silences footsteps where `walk_noise` exists (outposts), so it should say so; AC 45 should add 60° field of view, Reduce motion, at least three motion-sensitive testers and a forced Unstuck placement. | game-designer, systems-designer, ux-designer | Next revision or first playable |
| 27 | **Engine calls to verify at implementation** (the pinned `docs/engine-reference/unity` does not cover them; these are training-data judgements): the penetration call for overlap depth and whether it takes the `CharacterController`; `SphereCast` ignoring colliders its start overlaps; the snap's collision flags; a step-offset larger than the radius hopping up short steep wedges (add an Integration AC with a 0.4 m, 60° wedge); `Physics.SyncTransforms` after re-enabling the controller on placement; the controller's centre fixed at (0, height ÷ 2, 0); yaw on the body and pitch on the camera child; the project's maximum allowed timestep at least 0.2 s so F6's clamp, not the engine's, acts; AC 46's profiler marker scope (with `Move`, the casts and the overlap query) after 60 warm-up frames in a development build. Record in the controller's ADR or story. **Decided 2026-11-30 by ADR-0008:** the calls are fixed there (D3 components and queries, D5 placement with toggle + `Physics.SyncTransforms()` and the penetration fallback); the checks above are its Verification 1 (controller spike, including the 0.4 m, 60° wedge), 2 (maximum timestep ≥ 0.2 s) and 5 (AC 46), run before the first controller story. | unity-specialist, lead-programmer | ADR-0008 Verification 1, 2, 5 (before the controller story) |
| 28 | **Other docs' presentation items from review 4:** a HUD pip showing a latched sprint toggle (Run HUD); the crosshair in Run Pack, where the cursor is free (hide or dim it); the crosshair's size scaling with resolution (6 px × screen height ÷ 1080 × UI scale); an owner for hiding the dot (Accessibility & Options has no Off value); the Unstuck notice as a caption and screen-reader event with a soft sound (Accessibility & Options, Audio); a gamepad look curve, deadzone and sensitivity (Input F4); a run softlock in a pit or a ring of pieces if Run Flow offers no return. | Run HUD (24), Accessibility & Options (29), Audio (26), Input (3), Run Flow (22) | Their revisions |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Overview framed as both the body and its role for other systems.
2. Player Fantasy: "Every step home is heavier", felt as "careful hands,
   steady feet".
3. **No jump, crouch or dodge in the MVP.** *Major: it shapes Building's
   pieces.* Rationale corrected in revision 1: collision scope and Building,
   not the escape bracket.
4. Start and stop ramp of 0.12 s and 0.08 s, instead of the prototype's
   instant movement.
5. Subtle head bob (2 cm), switchable off by Reduce motion.
6. Sprint only while pushing forward; sideways and backwards stay at walk
   speed.
7. No fall damage in the MVP.
8. One gravity value (9.81) for both places.
9. No stamina: oxygen is the sprint cost on a run; sprinting at home is free.
10. Prototype values kept: walk 3.8, sprint 6.2, look 0.0022, key turn 1.9,
    pitch limit 1.35; the pack's slow applies linearly with fill.
11. New starting values: capsule 1.8 × 0.35 m, eye 1.6 m, step 0.45 m, slope
    limit 45°, vertical field of view 70°.
12. A centre crosshair dot in Beacon Cream; no field of view change on sprint.
13. Long frames clamped to 0.1 s of movement.
14. The player's position is never saved; each place puts the player at its
    arrival point.

**Revision 1 (after the 2026-11-28 design review):**

15. **The full-pack slow applies on a run only** (Open Questions 8 resolved).
    *Major: it changes Pillar 1's reach and Home Valley's walking times.*
16. **Escape targets** set as 8 s (full pack caught) and 6 s (empty pack gains
    10 m); Pack accepted and set `full_pack_slow` 0.5. *Major: it changes run
    balance.*
17. The slow stays linear in fill, with a second cue (hands lower, heavier
    footsteps); weight bands left to Pack and playtest.
18. Sprint needs a forward part of at least 0.7 (`sprint_min_forward`).
19. A full pack makes speeding up slower (`full_pack_accel_mult` 1.5).
20. A stuck rule: placed at the nearest arrival point after 3 s Sliding
    without walkable ground; pits and enclosures rely on the pause
    menu's return.
21. A dead player's body keeps falling and colliding; it is not frozen in the
    air.
22. A paused fall keeps its speed; freezing is a set of reasons.
23. A comfort floor in the MVP: field of view and Reduce motion settings; head
    bob 0 until they ship.
24. Air control of 30% while falling.
25. Angles stored in radians to fit Game Data & Tuning's units.

**Revision 2 (after the third design review, 2026-11-29; the creative
director's rulings, each the recommended option):**

26. **The intended velocity never takes the actual displacement back** (R3,
    step 8; F2): nothing is zeroed on a wall hit, so wall slides and slopes
    are frame-rate independent. *Reverses the second review's ruling (a).*
27. Sliding replaces the slope's downhill and uphill parts; a V slides along
    its crease, and a level crease stops the slide and runs the stuck timer
    (F4). Vertical speed is carried on leaving a slide or a downhill.
28. A physical airborne flag drives gravity, ground stick and air control;
    the grace delays only the published flags (R2, F4).
29. The ground check confirms the slope with a ray and needs 0.1 s of steep
    ground before a slide (R2); skin width 0.035 m.
30. The eye's height is smoothed (0.1 s, critically damped, vertical only, in
    every state, kept under Reduce motion); the view ray starts at the
    smoothed eye (R7, R11).
31. On a run, out of bounds, the kill height, the stuck rule and deep
    overlap use Asteroid World's recovery point (R9).
32. Angles stored in degrees, as Game Data & Tuning R5 now requires (replaces
    decision 25).
33. Player Controller reads only Session & Authority's frozen flag and
    publishes both flags false while Frozen (replaces decision 22's set of
    reasons).
34. **The pack's slow is split by gait**, walking 0.3 and sprinting 0.5,
    pending Pack. *Major: it changes run balance; Pack owns the values (Open
    Questions, 18).*
35. The published sprinting flag is eligible and moving: no cost at 0 m/s.
36. A toggled sprint is suspended, cleared only after 0.25 s ended, with
    hysteresis 0.7 to start and 0.6 to stop.
37. **Head bob off by default**, on through a Head bob setting; no
    first-launch prompt.
38. Escape targets gain a mid-fill target (fill 0.75 caught from `aggro_m`
    within `chase_time_s`); 10 m stays the worst case for the full target.
39. Dodge (Tier 3) gets a Dodging state and may not be built until its cycle
    meets the escape targets (Open Questions, 21).

**Revision 3 (after the fourth design review, 2026-11-29; the creative
director's rulings, each the recommended option):**

40. Eye smoothing applies only to one-frame step-ups and snap-downs; falls,
    slides and slopes are followed exactly (replaces part of decision 30).
    `eye_smooth_s` is the smooth-damp smoothing time (ω = 2 ÷ it).
41. Only Move held at zero for 0.25 s clears a toggled sprint, whether or
    not it was ever eligible; turning aside only suspends it (replaces
    decision 36's clearing rule).
42. **A full-pack sprint is not an escape**: the tension table's claim was
    removed; the full-pack escape is dropping ore (Open Questions 23).
    *Rationale only; confirmed by the designer on 2026-11-29 (47).*
43. Crease slides accelerate by the crease's own pitch (`g × −d.y`); two
    nearly parallel normals are one plane; no grace when leaving a slide.
44. Player Controller learns home or run from an on-a-run flag beside the
    frozen flag, and is Inactive while the flag's reason is *Not in play*
    (asked of Session & Authority, Open Questions 24).
45. Every notice-bearing placement fades through 0.2 s of black for every
    player, not only under Reduce motion.
46. Slide entry from the ground leaves out the ground stick; walking off a
    downhill keeps the ground plane's own drop.

### Decisions by the designer (2026-11-29, round 2)

47. **Confirmed: with a full pack, sprinting no longer saves the player from
    a chase**; the cost of a full pack is the point. No mechanic change
    (Open Questions 23; decision 42).

### Decisions by the designer (2026-11-30, Milestone B reviews)

48. **A pit-stuck player on a run may return to a recovery point whenever no
    nearby awake creature has a path to them** (Run Flow R11 owns it; R9's
    stuck rule points there).

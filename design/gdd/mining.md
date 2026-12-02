# Mining

> **Status**: Approved (design review 2026-11-30, narrow lean re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fix, decided by the designer: R2 states which prompt shows when a seam and an Interact target are both live (the arbiter winner first, per ADR-0006 section 6)); 2026-11-30 (cross-GDD review r3 W1: a sleeping creature carried through the Edge Cases, Visual/Audio and AC 16); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C9: a sleeping creature is drilled like rock (R3, decision 16); C11: depends on Creature AI (Hard), Perception downstream row removed; Input upstream; column headed Apply; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (designer decisions from the Milestone B reviews: the better drill is not louder, drilling a creature makes no extra noise, drill-wait-drill deferred to playtest); 2026-11-29 (first design review, lean, NEEDS REVISION, revisions applied: the 0.4 s stun and Creature AI F3's reach threshold, `Emit` by kind, the host range check from the eye with `range_grace_m`, the seam prompt outside a use and replicated seam state, where overflow ore lands, F1's tick tolerance, dependencies)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 2 (Risk is a choice)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: per-piece rewards with a pop (R4), worth per second rising with tier so deeper is richer per second of noise too (F2), and a full pack forcing a choice on the ground rather than losing ore (R4, R7). Pillar 2 by the seam's worth, tier and needed drill shown before the press (R2), and noise per piece through Perception (R3, R4). Pillar 3 is served elsewhere (loss on death). Concept respected: drilling takes seconds and makes noise; no weapons (stun only). Looked hardest for hidden information: none.

## Summary

Mining turns a seam into ore: aim the drill at a seam within 3.6 m, read what
it holds and what it is worth, hold to drill, and each piece (2 to 6 seconds
depending on ore and drill) breaks free into the pack, or onto the ground if
the pack is full. Every second of drilling and every piece is noise that
carries to the dens, and the same drill held on a creature stuns it. It is the
run's only faucet and its core verb: every piece is a choice the player can
hear.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Tools & Gear, Asteroid World, Ore & Item Economy, Pack, Perception`

## Overview

Mining turns a seam into ore. On a run the player aims the drill at one of
Asteroid World's seams within `mine_range_m` (3.6 m) and holds Use Tool; each
piece takes the ore's `toughness` divided by the drill's power (2 to 6 seconds
with the basic drill), shakes and cracks while it is drilled, and breaks free
into the player's pack, or onto the ground beside the seam if the pack is
full. Drilling is loud: every second of it and every piece breaking free is
noise that Perception carries to the dens. The same drill, held on a creature,
stuns it (Creature AI). Tier-3 ore refuses the basic drill: "Needs a better
drill".

The system owns targeting with the drill, drilling progress, the time per piece
(F1), a seam's state during a run (pieces left, the current piece's progress),
what happens to a piece that breaks free, the noise it raises (through
Perception's `Emit`), the drill's contact time on creatures, and the feedback
on the seam. It does not own the seams' places or contents (Asteroid World),
ore values (Ore & Item Economy), drill tiers and power (Tools & Gear), the
pack (Pack) or what noise wakes (Perception).

It is the core verb of the first game: the 30-second loop is "find a seam,
read what it is worth, decide whether to drill it" (concept, Moment-to-Moment).

## Player Fantasy

**Every piece is a choice you can hear.** The player steps up to a gild seam,
reads "Gild · 4 left · 35 each" at the crosshair, and sets the drill to it.
The rock shakes, cracks spread, the whine climbs, and a glowing piece snaps
free and flies to the pack: the worth on the HUD ticks up with a pop. Somewhere
a den shifts. Three more, or move on?

*Pillar 1*: "make loot more desirable or getting it home more tense." The
pop of each piece is the heartbeat; the noise is the tension.
*Pillar 2*: the seam says what it holds and what it needs before the first
press; nothing about a seam is hidden.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"Every piece is a choice you can hear"** (chosen). Asks: per-piece
   rewards with a pop, noise per piece, the seam's worth readable before
   drilling.
2. **"The satisfying grind"**: drilling as tactile pleasure for its own sake.
   Kept as feel (shake, cracks, pop) but not the lead; the bet is the point.
3. **"Prospector"**: finding hidden seams. Rejected for the MVP: seams are
   visible by glint (art bible); the scouting is for danger, not ore.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; no single routing row covers a gathering verb on a run, so the union
of the *Economy* row (economy-designer: faucet rates) and the *Animation,
character movement* row (art-director and gameplay-programmer: feedback and
feasibility), with game-designer primary; systems-designer for the formulas.

- **game-designer.** The decision is per piece, so progress, reward and noise
  must all be per piece. The seam must say what it holds and what it needs
  before the press. Warns: a progress bar on the HUD would pull eyes off the
  den; show progress on the rock.
- **economy-designer.** Mining is the run's only faucet; worth per second of
  drilling must rise with tier so deeper is richer per second too, not only per
  piece (F2). A full pack must not destroy ore: overflow goes to the ground,
  where it can be swapped for (Pack's drop and pick-up).
- **gameplay-programmer.** Targeting from Player Controller's view ray each
  tick on the host; progress in fixed ticks; contact time on creatures for the
  stun; owner-authoritative movement means the host checks range against the
  reported position (as Gathering does).
- **art-director.** The piece shakes and cracks under the drill; ore never
  moves when idle (retest note); a spent seam leaves an empty, cracked socket
  (art bible, Section 6); the piece flies to the pack (Pack's Visual/Audio:
  Mining owns the flight).

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) progress kept on a seam when the player stops, or lost:
**kept** for the run, so stepping away from a stirring den does not waste the
drilling already paid for in noise (chosen); (b) a progress readout on the HUD
or on the rock: **on the rock** (cracks, shake, pitch) plus a thin arc at the
crosshair (chosen); (c) walking while drilling or rooted: **walking allowed**,
progress continues while the seam stays in range and aim (chosen); (d) overflow
when the pack is full: **onto the ground at the seam**, never lost (chosen).

**R1. Aiming.** Mining casts Player Controller's view ray (its R7) up to
`mine_range_m` (3.6 m) from the eye, in two places:

- **For the prompt (client, every frame on a run, whatever is in hand).** The
  owning client casts the ray to show the seam prompt (R2) and the cream rim.
  This is presentation only and never changes seam state.
- **For drilling (host, every tick while a drill use is running,** Tools &
  Gear's Using state). The host casts the ray from the reported eye point
  (below) along the reported yaw and pitch (Player Controller, R8) and acts on
  the target (R3).

The first thing hit is the **target**: a seam's drilling surface, a creature's
body, or rock (nothing to drill). A seam is *in range* when the hit point is
within `mine_range_m` of the eye, and, on the host, when the **reported eye
point** (the reported feet position, Player Controller R8, raised by
`eye_height`, Player Controller's 1.6 m) is within `mine_range_m` +
`range_grace_m` (0.5 m) of the seam's drilling point, straight-line distance
(Session & Authority R3: the host trusts the reported position). The grace
absorbs the lag between the client's smoothed camera and the last report, so
a seam the client shows as in range is not refused by the host for being
measured from the feet. A creature needs no extra check: the ray's length is
its reach.

**R2. The seam prompt.** When a seam is targeted and in range, the crosshair
shows its ore name with its tier mark, how many pieces are left, the worth of
each, and the key: "[Use Tool]  Drill · Gild ◆◆ · 4 left · 35 each". If the
equipped drill's tier is too low: "Gild ◆◆◆ · Needs a better drill" instead of
the key. With no drill in hand (the hammer, bare hands) the prompt shows the
ore, tier mark, pieces left and worth with no key: reading a seam is free
(Pillar 2). An empty seam shows nothing (it is a cracked socket). The prompt
reads the seam's replicated state (R5). This is how the player
"reads what it is worth" before deciding (concept). **One prompt, two
sources** (decided 2026-12-01 by the designer, per ADR-0006 §6): the seam is a
Use Tool readout, not an Interact arbiter offer, so it never competes in the
arbiter's ranking. The shared prompt shows the arbiter's winner whenever it
has one to show (in range, actionable, prompt style not None: a loose unit,
the exit); the seam prompt shows only when there is no such winner (Home HUD
& Panels R4: one prompt at a time).

**R3. Drilling.** Tools & Gear's begin intent starts a **use**; its end intent
stops it. The begin intent carries no tool data and no ray: Mining reads the
equipped drill's `drill_tier` and `drill_power` from the host's tool slots
(Tools & Gear, its Interactions) and casts the look each tick (R1). When
Mining ends a use itself (the seam is spent, the run ends), it tells Tools & Gear "use ended" so its `useActive` clears and a fresh
press is needed (Tools & Gear, R8.4). While the use is on, every tick:

1. If the target is a seam in range with pieces left and the drill's tier is
   enough (Tools & Gear's F1), the seam's current piece gains `drill_power ×
   tick_dt_s` of progress (F1), and Mining calls Perception's
   `Emit(drill, seam socket, player)`: one tick of drilling. Perception owns
   the amount (`drill_noise` × tick time) and radius; Mining passes no
   numbers (Perception, R1). Every drill tier makes the same noise per second;
   the better drill is not louder (designer, 2026-11-30).
2. If the target is an awake creature, its **contact time** rises by `tick_dt_s` and
   is sent to Creature AI (stun at its `stun_drill_s`, 0.4 s; Creature AI, R7);
   drill noise is emitted the same way, `Emit(drill, creature position,
   player)`, and nothing more: drilling a creature makes no extra noise
   (designer, 2026-11-30). Contact resets to 0 when the target changes
   or the use stops.
3. If the target is rock, nothing or a **sleeping creature** (treated as rock:
   Creature AI R7, decided 2026-11-30, cross-GDD review C9), the drill spins
   with a short scrape and no noise (nothing bites); no contact time builds.
4. If the tier is too low, the seam is refused once per press with "Needs a
   better drill" (Tools & Gear's edge case: never repeated every tick); no
   progress, no noise. The refusal stays inside the drilling use and does not
   end it (Tools & Gear R8.4): the use keeps running until the release, and
   turning to a seam the drill can mine starts progress with no new press.

The player can walk while drilling; progress continues while the same seam
stays targeted and in range. Use Tool is not live while sprinting, during a
canister (Oxygen, R5) or in a panel, and a use in progress ends then: these
are Tools & Gear's stow reasons (its R9), which end the use there, not ends of
Mining's own.

**R4. A piece breaks free.** When the current piece's progress reaches the
ore's `toughness` (F1), in the same tick:

1. The seam's `pieces_left` falls by 1 and the progress above `toughness`
   carries to the next piece (no drilling is lost between pieces).
2. Mining calls `Emit(break, seam socket, player)`; Perception applies
   `break_noise` (Perception, R1).
3. `Add(ore, 1)` to the miner's pack (Economy, R6; Economy's faucet, R10). If
   it fits, the piece flies to the pack (Presentation) and the pack box ticks
   up (Pack). If not (`no_room`), the piece drops at the seam's **drop point**
   (R7) as a **loose unit** in the world (Economy, R7's ledger; Pack, R4 can pick it up),
   and the HUD shows "Pack full" (Run HUD; Pack's hint).
4. If `pieces_left` is now 0, the seam is **spent**: an empty, cracked socket
   for the rest of the run, and the use stops.

**R5. Seam state.** Each seam has, for the run only, `pieces_left` (from
Asteroid World's layout) and `progress` on its current piece. Progress is
**kept** when the player stops or turns away, so a seam half-drilled can be
finished later in the run. Seams are reset by Asteroid World at the start of
every run (its R8) and never saved. Seam state is host-owned and replicated
to every client on the run: `pieces_left` when it changes, and the current
piece's progress as a fraction of `toughness` (for the prompt, the drilling
arc and the three crack stages). Clients never change it.

**R6. One seam, one driller.** In solo, one player drills. In co-op (later),
two players on one seam add their drill power to the same piece (each one's
noise is emitted) and the piece goes to whoever's drilling completed it; not
designed further for the MVP (Open Questions, 2).

**R7. Loose ore.** A piece dropped because the pack was full lies at the
seam's **drop point**: the ground point found by a downward cast from the
drilling point, if it is walkable ground within Pack's pick-up reach of the
miner's reported position (Pack R4: 2.5 m across, 1.5 m up or down); otherwise (a seam over a ledge,
or above a drop) the miner's reported feet position. So the pile is always
where the miner can pick it up. It is picked up with Interact (Pack, R4), and stays until picked up or
the run ends (then Run Flow posts it to the left-in-the-world sink: Economy,
R10). Several pieces from one seam stack into one loose unit by ore id
(Economy: stacks), so a full-pack player sees one pile per ore.

**R8. What Mining does not do.** It does not dig terrain (no pits: Player
Controller, Open Questions 11), damage creatures (stun only), mine at home
(there are no seams; the drill at home is refused with an empty swing, Tools &
Gear R8), or decide noise falloff and waking (Perception).

### States and Transitions

**A use** (per player):

| State | Meaning | Ends when |
|---|---|---|
| **Idle** | No begin intent | Begin intent → Drilling |
| **Drilling** | Each tick acts on the target (R3); a seam the drill's tier cannot mine shows "Needs a better drill" once per press and makes no progress, inside this state | End intent, or Tools & Gear ending the use (a stow reason: sprint, canister, panel; death; a session-state change) → Idle; Mining's own ends: the seam is spent, the run ends → Idle |

**A seam** (per run):

| State | Meaning |
|---|---|
| **Full** | All pieces, no progress |
| **Worked** | Some progress or fewer pieces; progress kept |
| **Spent** | `pieces_left` 0: empty, cracked socket |

| From | To | Trigger |
|---|---|---|
| Full | Worked | First progress |
| Worked | Spent | Last piece breaks free |
| Any | Full | Next run (Asteroid World, R8) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Tools & Gear (9) | Both | In: begin and end intents (no tool data, no ray: Mining reads the host's slots and casts the look); F1's gate. Out: "use ended" when Mining ends a use itself | Tools & Gear owns tools; Mining owns the use |
| Player Controller (6) | In | View ray, reported position, sprinting flag | Player Controller |
| Asteroid World (16) | In | Seams (id, ore, pieces, position, drilling point, facing) at run start | Asteroid World |
| Ore & Item Economy (4) | Both | In: `toughness`, `drill_tier`, worth, tier. Out: `Add(ore, 1)` (faucet); loose units to the world (ledger) | Economy owns operations and the ledger |
| Pack (8) | Out | The target of `Add`; loose units it can pick up; "Pack full" hint | Pack |
| Perception (18) | Out (calls) | `Emit` for drilling (per tick) and each break | Perception owns amounts and radius |
| Creature AI (20) | Out | Drill contact time on a creature | Creature AI owns the stun |
| Oxygen (19) | In | "Canister in use" stops drilling | Oxygen |
| Session & Authority (2) | In | Tick, host authority, refusal reasons | Session & Authority |
| Run Flow (22) | In | Run start and end (loose units to the sink) | Run Flow |
| Run HUD (24) | Out | Seam prompt, drilling arc, refusals, "Pack full" | Run HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Shake, cracks, break, fly-to-pack, spent socket, drill sound | Presentation |

## Formulas

Specialist lens applied (systems-designer and economy-designer,
`lens-systems-designer.md`, in-session): every variable run at its minimum,
maximum and 0. Ore values are Economy's, drill values Tools & Gear's. Mining
is the run's only faucet; its rate is bounded by the pack (16 pieces), the
seams (Asteroid World's 111 pieces) and oxygen, so no loop gives unbounded
gain.

### F1. Time per piece

The piece_time formula is defined as:

`t_piece = toughness / drill_power`; progress per tick `+= drill_power × tick_dt_s`; the piece breaks when progress ≥ `toughness`, the excess carrying to the next piece

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| toughness | float, `s` | 0.5 to 20 | data file (Economy: 2.0 / 3.5 / 6.0 by tier) | Seconds per piece at drill power 1 |
| drill_power | float, `level` | 0.3 to 6 for a drill (Tools & Gear R2's CI rule; 0 for other tools, which never reach this formula) | data file (Tools & Gear: basic 1.0, better 2.0) | Toughness removed per second |
| tick_dt_s | float, `s` | 1/60 to 1/20 | calculated (Session & Authority) | One tick |
| t_piece | float, `s` | 0.08 to 67 | calculated | Seconds to drill one piece (20 / 0.3 = 66.7 s at the extremes) |

**Output Range:**

| Ore tier | Basic drill (1.0) | Better drill (2.0) |
|---|---|---|
| 1 (ochre, seaglass) | 2.0 s | 1.0 s |
| 2 (gild, verdite) | 3.5 s | 1.75 s |
| 3 (sunstone, tidestone) | refused (tier gate) | 3.0 s |

`drill_power` 0 (the hammer, bare hands) never reaches this formula: Tools &
Gear sends no drill use for it, and Mining refuses a drill use with power 0 as
Malformed. Ticks are whole, so a piece breaks on the first tick at or past
`toughness` (at most one tick late; the carry keeps the average exact).
"At or past" is `progress ≥ toughness − 1e-4` (seconds at power 1), so
floating-point sums of `tick_dt_s` do not add a tick: 105 ticks of 1/30 s
reach 3.5. The carried excess is `progress − toughness`, floored at 0.
**Example:** gild with the basic drill at 30 Hz: 3.5 / (1.0 / 30) = 105 ticks.

### F2. Worth per second of drilling

The drill_rate formula is defined as:

`rate = worth / t_piece = worth × drill_power / toughness`; the check requires `rate` to rise with ore tier for each drill

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| worth | int, `credits` | 1 to 100,000 | data file (Economy: 10 / 35 / 120) | Worth of one piece |
| rate | float, `credits` per s | calculated | calculated | Worth gained per second of drilling (and of drill noise) |

**Output Range:** basic drill: tier 1 **5 per s**, tier 2 **10 per s**;
better drill: tier 1 10, tier 2 20, tier 3 **40 per s**. Deeper ore is richer
per second of noise as well as per slot, so the gradient holds (Asteroid World,
F2). If Economy changed tier 3 to toughness 15 at worth 120, its better-drill
rate (16) would fall below tier 2's (20) and the check fails, naming the ores.
**Example:** verdite with the better drill: 35 × 2 / 3.5 = 20 per second.

### F3. Drilling time for a full pack (reference)

The pack_fill_time formula is defined as:

`t_fill = pack_slots × Σ over zones z ( visit_share_z × Σ over seams s in z (pieces_s × t_piece(s)) / pieces(z) )`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| pack_slots | int, `count` | 16 | data file (Pack) | Pieces a pack holds |
| visit_share_z, pieces_s, pieces(z) | — | — | Asteroid World (F3 there) | The reference haul's mix |
| t_piece(s) | float, `s` | F1 | calculated | Seconds per piece of seam s |
| t_fill | float, `s` | calculated | calculated | Drilling seconds in a reference haul |

**Output Range:** with the better drill, **27 s** of drilling for Asteroid
World's reference haul (6.5% of a 420 s tank); with the basic drill on tier 1
and 2 alone, about 50 s (12%). Drilling is a small share of a run; the rest is
scouting, walking and waiting out stirs, which is where the bet lives. This is
an observation printed by CI with the Ore pacing report, not a pass or fail.
**Example:** sixteen gild pieces with the basic drill: 56 s.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If the pack fills on the last slot and the next piece breaks**: it drops at
  the seam's drop point (R7) as a loose unit and "Pack full" shows (R4); the player can
  drop a cheaper piece and pick it up (Pack R4, R5).
- **If the player keeps drilling with a full pack**: every piece drops; loose
  pieces of one ore stack (R7); drilling noise continues.
- **If the player turns away mid-piece**: progress is kept on that seam (R5);
  the use continues on whatever the ray hits next (rock: nothing).
- **If the target switches from one seam to another during one use**: progress
  goes to whichever seam is targeted each tick; each keeps its own.
- **If the player walks out of range while holding**: no progress, no noise
  until back in range; the use stays on.
- **If an awake burrower walks between the player and the seam**: the ray hits
  the creature: contact time starts (stun at 0.4 s); seam progress pauses.
  A sleeping roamer is rock (R3.3): seam progress pauses, with no contact, no
  stun and no noise until it wakes or leaves the ray.
- **If drilling a creature and it moves out of the ray**: contact resets (R3).
- **If the basic drill is held on tier-3 ore**: refused once per press; no
  progress or noise (R3.4).
- **If the use is ended by sprint, a canister or a panel**: progress kept;
  Input's latch requires a fresh press to restart (Tools & Gear, R9).
- **If the seam is spent mid-use**: the use stops (R4.4); holding the key does
  nothing more until a new press on another seam.
- **If the player is on safe ground drilling a Landing seam**: drilling works;
  Perception drops the noise (its R7).
- **If a tick's progress passes several pieces' toughness** (an extreme drill
  power): only one piece breaks per tick; the excess carries, so no piece is
  skipped and none is lost.
- **If the run ends mid-piece**: progress is discarded with the asteroid
  (Asteroid World, R8); loose units go to Economy's left-in-the-world sink.
- **If the player dies with loose ore on the ground**: it stays until the run
  ends, then the sink (Run Flow).
- **If an ore's `toughness` or a drill's `drill_power` changes live**
  (development builds): an action already started keeps the values it started
  with (Game Data & Tuning R12): the piece being drilled keeps the time per
  piece it began with; the next piece uses the new values. `range_grace_m` is
  a tuning key and applies on the next tick (no exception); `mine_range_m` is
  `restart` (Tuning Knobs), because Asteroid World checks seam reach against it
  when the record is baked.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Player Controller (6) | Hard | View ray, reported position, `eye_height`, sprinting flag | Approved |
| Input (3) | Hard | Use Tool held to drill (through Tools & Gear's begin and end intents) | Approved |
| Pack (8) | Hard | The pack as `Add`'s target; pick-up of loose units, `pickup_range_m` | Approved |
| Tools & Gear (9) | Hard | Begin and end intents, `drill_tier`, `drill_power` (read from the host's slots); "use ended" sent back | Approved |
| Game Data & Tuning (1) | Hard | Ore and tool definitions, `tuning.mining`, validation | Approved |
| Asteroid World (16) | Hard | Seams | Approved |
| Ore & Item Economy (4) | Hard | `toughness`, `drill_tier`, worth; `Add`; the ledger | Approved |
| Perception (18) | Hard | `Emit(kind, position, player)` | Approved |
| Session & Authority (2) | Hard | Tick, authority | Approved |
| Oxygen (19) | Soft | "Canister in use" | Approved |
| Creature AI (20) | Hard | The stun response, called with the contact time (R3.2); creature bodies to drill | Approved |
| Run Flow (22) | Soft | Run start and end (ends a use; loose units to the sink) | Designed |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Run HUD (24) | Hard | Seam prompt, drilling arc, refusals, "Pack full" |
| Creature AI (20) | Soft | `mine_range_m` for its F3 check |
| Ore & Item Economy (4) | Soft | Faucet events for the ledger and pacing |
| Hunter Escalation (23) | Soft (if it reads drilling) | — (it does not in the prototype) |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Feedback events |

Decided 2026-11-30 (designer's standing approval, cross-GDD review C11): a call
is not a dependency. This system calls Perception's `Emit` and Creature AI's
stun response, so it depends on both (upstream rows); neither depends on Mining
for them. Creature AI reads only `mine_range_m`, for its F3 check (Soft above).

## Tuning Knobs

### This system's tuning set: `tuning.mining`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `mine_range_m` | float | 3.6 | 2 | 8 | 0.1 | m | restart | Fiddly aiming; drill reach on a burrower shrinks (Creature AI F3's reach check fails below about 2.02 m; at the minimum, 2.0 m, reach is 2.27 m < bite reach 2.3 m) | Drilling through gaps from safety; seams reached from cover | Prototype; `restart` because Asteroid World validates seam reach against it at bake (its R9, Edge Cases), so a live change could leave a baked seam out of reach; a new value must pass that check at the next bake |
| `range_grace_m` | float | 0.5 | 0 | 1.5 | 0.1 | m | live | Moving slightly breaks the drill; client and host disagree on range | Range checks meaningless | R1: grace on the host's eye-point check |

### Knobs owned elsewhere (pointed to)

- `toughness`, worth, `drill_tier` (Economy's ore definitions).
- `drill_power`, `drill_tier` of tools (Tools & Gear).
- `drill_noise`, `break_noise`, `hear_radius` (Perception).
- `stun_drill_s` (Creature AI).
- Seam ores and piece counts (Asteroid World's layout).
- `pack_slots` (Pack).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 1, 4 and 6).

**Art bible principles that apply:** gloss and facets belong to ore, which is
found by its glint (Section 1); ore never moves when idle (prototype retest);
"A mined seam stays as an empty, cracked socket" (Section 6); ore tiers read by
facet count and cluster size as well as saturation (Section 4, colourblind
backup).

| Event | Visual | Audio |
|---|---|---|
| Seam targeted | Cream interactable rim on the current piece | None |
| Drilling a piece | The piece shakes; cracks spread in three stages as progress rises; dust and sparks at the bit | Drill whine rising in pitch with progress; rock grind; louder in the Deep (reverb) |
| Drilling rock (nothing) | Bit skids, a few sparks | Short scrape, no grind |
| Piece breaks free | It snaps loose with a flash of its glint and flies to the pack (Mining owns the flight; Pack ticks the worth with a pop) | A crack and a bright chime, pitched by tier |
| Piece drops (pack full) | It snaps loose and tumbles to the drop point (R7), glinting | A duller clatter |
| Seam spent | The last piece leaves an empty, cracked socket, no glint | The drill winds down |
| Tier too low | The bit skids off the facets | A hard clank |
| Drilling a sleeping creature (rock, R3.3) | Bit skids on its hide; no sparks, no flinch | Rock's short scrape, no grind, no pained sound |
| Drilling an awake creature | Sparks on its hide; it flinches (Creature AI's stun takes over at 0.4 s) | Grind with a pained sound |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:mining` to produce per-asset
> visual descriptions, dimensions, and generation prompts from this section.

## Game Feel

- **Instant bite.** Shake, whine and sparks start in the frame the drill bites
  (client-side presentation from the press, confirmed by the host).
- **Progress you can feel without looking down.** Pitch rises and cracks grow;
  the crosshair arc is a backup, not the main readout.
- **The pop is the payoff.** Each break has its own chime and the pack worth
  ticks in the same frame (Pack: within one frame of the add).
- **No dead time between pieces.** Excess progress carries (F1); holding through
  a whole seam is one continuous action.
- **Budget.** One ray per drilling player per tick: under 0.02 ms per tick.

## UI Requirements

- **Seam prompt** at the crosshair (R2): ore name, tier mark (shape, not only
  colour), pieces left, worth each, the bound key; "Needs a better drill" when
  the tier is too low.
- **Drilling arc**: a thin cream arc around the crosshair filling with the
  current piece's progress (part of the interact prompt element, art bible,
  Section 7).
- **Refusals** on the feedback line: "Needs a better drill" (once per press).
- **"Pack full"**: Pack's hint when a piece drops (Run HUD).
- **Accessibility:** tier shown by mark and name, not colour alone; progress by
  arc, cracks and sound.

> **📌 UX Flag — Mining**: include the seam prompt, drilling arc and refusals
> when `/ux-design` runs for the Run HUD (`design/ux/hud.md`) **before**
> writing epics.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| `toughness`, `drill_tier`, worth, `Add`, ledger, faucet, left-in-the-world sink | [ore-and-item-economy.md](ore-and-item-economy.md) | R2, R3, R6, R7, R10 | R3, R4, R7, F1, F2 |
| Begin and end intents, F1 gate, R9 (when tools cannot be used), "Needs a better drill" | [tools-and-gear.md](tools-and-gear.md) | R8, R9, F1, Edge Cases | R1, R3 |
| `Add` target, pick-up, "Pack full", Mining owns the flight | [pack.md](pack.md) | R2, R4, Visual/Audio | R4, R7 |
| Seams, reset each run, seam reach validation | [asteroid-world.md](asteroid-world.md) | R3, R8, R9, Edge Cases | R5, Tuning Knobs |
| `Emit(kind, position, player)`, drill and break noise, safe ground silent, tick order | [perception.md](perception.md) | R1, R7, R11 | R3, R4 |
| Stun by contact time | [creature-ai.md](creature-ai.md) | R7, F3 | R3 |
| Canister in use | [oxygen.md](oxygen.md) | R5 | R3 |
| View ray, reported position, `eye_height`, no pits | [player-controller.md](player-controller.md) | R7, R8, Open Questions 11 | R1, R8 |
| "Find a seam, read what it is worth" | [game-concept.md](game-concept.md) | Core Loop | Overview, R2 |
| Ore look, empty socket | [art bible](../art/art-bible.md) | Sections 1, 4, 6 | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`).

1. **GIVEN** a gild seam whose drilling point is 3.0 m from the eye in the
   view ray with the basic drill, **THEN** the prompt shows "Gild", its tier
   mark, pieces left, "35 each" and the key; at 3.7 m, no prompt; with the
   hammer in hand at 3.0 m, the same text with no key. *(Logic + UI)*
2. **GIVEN** the basic drill held on gild at 30 Hz, **THEN** the first piece
   breaks on tick 105 (not 106), `Emit(drill, …)` is called every tick at the
   seam, and one `Emit(break, …)` at the break, with no amounts passed.
   *(Logic, with a fake Perception)*
3. **GIVEN** the better drill on tidestone, **THEN** a piece takes 3.0 s; with
   the basic drill, the press is refused once with "Needs a better drill" and
   no noise or progress follows while held. *(Logic)*
4. **GIVEN** an empty pack, **WHEN** a piece breaks, **THEN** `Add(ore, 1)`
   succeeds and the seam has one fewer piece; with a full pack, the piece is a
   loose unit at the seam's drop point (R7; for a seam over a ledge, at the
   miner's feet), the ledger records it in the world, and
   "Pack full" shows. *(Logic + Integration with Pack)*
5. **GIVEN** three pieces dropped from one seam with a full pack, **THEN** they
   form one loose unit of 3. *(Logic)*
6. **GIVEN** 2.0 s of progress on a gild piece, **WHEN** the player stops and
   returns later in the run, **THEN** the piece breaks after 1.5 s more.
   *(Logic)*
7. **GIVEN** a tick that overshoots `toughness` by 0.02, **THEN** the next
   piece starts with 0.02 progress. *(Logic)*
8. **GIVEN** the last piece breaks, **THEN** the seam is spent, the use stops,
   and no prompt shows on it. *(Logic)*
9. **GIVEN** the drill on a burrower for 0.4 s continuously, **THEN** Creature
   AI receives contact 0.4 and stuns it; a break in contact, or the ray moving
   to another target, resets the time.
   *(Integration with Creature AI)*
10. **GIVEN** drilling, **WHEN** the player starts sprinting or uses a
    canister, **THEN** the use ends with progress kept, and does not restart
    without a fresh press. *(Logic)*
11. **GIVEN** the player walks while drilling and stays in range, **THEN**
    progress continues; when the reported eye point is more than 3.6 m + 0.5 m
    from the drilling point, it pauses with no noise. A seam whose hit point
    is 3.5 m from the eye but 4.3 m from the feet is in range. *(Logic)*
12. **GIVEN** the CI run, **THEN** F2 prints worth per second (5, 10 basic; 10,
    20, 40 better) and passes; a test ore set breaking the order fails naming
    the ores. *(Logic)*
13. **GIVEN** a capture of a piece being drilled, breaking and the seam spent,
    **THEN** shake and three crack stages, the fly-to-pack and the empty socket
    are visible, and ore shows no movement when not drilled. *(Visual)*
14. **GIVEN** the next run, **THEN** every seam is full again. *(Integration
    with Asteroid World)*
15. **GIVEN** one use moved from seam A (1.0 s of progress) to seam B and back,
    **THEN** each keeps its own progress, and the client's arc on A shows the
    replicated fraction (1.0 / 3.5 for gild). *(Logic + Integration)*
16. **GIVEN** a sleeping burrower away from its den held in the drill ray for
    1.0 s, **THEN** no contact time is sent to Creature AI, it is not stunned,
    no `Emit` is called, and the drill gives rock's scrape (R3.3).
    *(Logic, with a fake Perception and a fake Creature AI)*

**Playtest questions:** do players read a seam's worth before drilling? Does
the pop feel like a reward on every piece?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Should the better drill be louder per second (Tools & Gear OQ8, Perception OQ2)? F2 and Perception's F5 show it is richer and quieter per piece. **Decided 2026-11-30 by the designer: no; every drill makes the same noise per second (R3).** | game-designer | Done |
| 2 | Co-op: two drills on one seam (R6). | Co-op Sessions (32) | Tier 2a |
| 3 | Seam drilling points need a surface the ray can hit from walkable ground; Asteroid World's validation uses `mine_range_m`. Its scene check measures from a route node with a line from 1.7 m, while Mining measures eye (1.6 m) to hit point in a straight line (R1), so a drilling point near the limit can pass the bake and be out of reach; the check should use Mining's eye-point distance. `mine_range_m` also reloads live while seam reach is validated at bake. **Answered 2026-11-29: Asteroid World's bake check now uses R1's rule (eye 1.6 m above a route node, straight line, `mine_range_m` with no extra margin), and `mine_range_m` is `restart`.** | Asteroid World, level-designer | First asteroid grey-box |
| 4 | Whether drilling a creature should cost extra noise (it is the only fight back). Not in the MVP. **Decided 2026-11-30 by the designer: no extra noise; a creature is drilled with the drill's usual noise (R3).** | game-designer | Done |
| 5 | Drill, wait, drill (Perception, Open Questions 9): decay clears a piece's noise in seconds, so pausing between pieces may always be best, costing only oxygen and time. Does it dominate? | game-designer, systems-designer | Deferred (decided 2026-11-30): playtest |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "Every piece is a choice you can hear" (of three).
3. **Progress kept on a seam for the run.** *Major.*
4. Progress shown on the rock (cracks, shake, pitch) with a thin crosshair arc,
   no HUD bar.
5. Walking while drilling allowed.
6. **Overflow ore drops at the seam's foot, never lost.**
7. The seam prompt shows worth before drilling.
8. One piece breaks per tick, excess carried.

### Decisions taken in the first design review (2026-11-29, autonomous mode)

9. The seam prompt is cast on the client every frame on a run, with any tool
   in hand (no key without a drill); drilling is cast on the host from the
   reported eye point. Seam state is host-owned and replicated.
10. The host range check measures from the reported eye point with
    `range_grace_m`, not from the feet.
11. Overflow ore lands at a drop point the miner can always reach (R7).
12. F1 compares with a 1e-4 tolerance so tick counts are exact.

### Decisions by the designer (2026-11-30, Milestone B reviews)

13. **The better drill is not louder**: every drill makes the same noise per
    second (R3; Open Questions, 1).
14. **Drilling a creature makes no extra noise** beyond the usual drill noise
    (R3; Open Questions, 4).
15. Whether drill, wait, drill dominates is deferred to the playtest (Open
    Questions, 5; Perception, Open Questions 9).
16. Decided 2026-11-30 (designer's standing approval, cross-GDD review C9,
    option a): **a sleeping creature is drilled like rock** (R3.3): no
    contact time, no stun, no noise, matching Creature AI R7's "cannot be
    drilled asleep" for a sleeping roamer met away from its den.

# Game Data & Tuning

> **Status**: Approved (lean narrow re-review 2026-11-29, verdict APPROVED; revision 5 resolved all fifth-review blockers. Open Questions 9 and 10 were decided by the designer on 2026-11-29 and are carried through the whole document)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-27 (run in-session by `/design-system` as a checklist, no agent spawned; autonomous mode). Senior review in `/design-review`: NEEDS REVISION 2026-11-27, 2026-11-28 and 2026-11-29, see `design/gdd/reviews/game-data-and-tuning-review-log.md`
> **Author**: designer + Claude (design-system, autonomous mode)
> **Last Updated**: 2026-12-03 (pre-production gate fix: the `tuning.navigation` row points to the ranges now set in Asteroid World); 2026-12-01 (ADR-0011 sync, designer confirmed its choices: a new tuning set `tuning.navigation`, owned by Asteroid World, listed under Starting values and in Asteroid World's Downstream row); 2026-11-30 (ADR-0007 accepted: AC 33 now names the reference machine (ADR-0007); the release gate keeps it advisory until first measured on it); 2026-11-30 (cross-GDD review r3 W2: Home HUD & Panels downstream row Hard, matching its upstream row); 2026-11-30 (gate-concern fixes, cross-GDD review r2: dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: R1 marks a key read only by a CI or load check `restart`); 2026-11-29 (revision 5: decisions 47 and 48 carried through, fifth review's fixes) (earlier: revision 4 the same day; revision 3 and consistency fixes 2026-11-28)
> **Last Verified**: 2026-11-29 (downstream design docs and their id kinds checked against this document)
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes); serves every pillar indirectly

## Summary

Game Data & Tuning is where every definition (materials, items, tools,
building pieces, recipes, creatures, storm strengths) and every gameplay number
in Star Haul lives, under stable ids, each number with its safe range, unit,
owner and reason. It checks all of it before the game starts and refuses to run
on a value it cannot trust, hands each system only its own values, and lets the
designer change numbers live in development builds. Players never see it; they
feel that the rules, forecasts and costs are the same every time they play.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `None` (upstream); read by every Simulation system · Category: `Core`

## Overview

Game Data & Tuning is the single place where Star Haul's content and numbers
live. It holds two kinds of data. **Definitions** describe the things in the
game: every material, item, tool, building piece, recipe, creature and storm
strength, each under a stable string id such as `ore.cobalt` or
`piece.wall.stick`. **Tuning values** are every number a balance pass would
change: walk speed, oxygen in a full tank, the 50 to 70 minute storm interval,
the cost of a wall. This system defines how both are written, named, checked
and handed to the rest of the game; it does not decide what any of them are.
Each value's meaning and starting number belong to the system that uses it
(Storms owns the storm interval, Building owns piece costs), and that system's
design doc lists it under Tuning Knobs. The player never touches this system.
What they get from it is a game whose rules are the same every time they play,
a forecast that means what it says, and costs that do not shift under them. The
developer gets the other half: no gameplay number is written into code, so a
change to the game's balance is a change to data, checked before the game runs,
and in a development build it can be tried live without a restart. Without this
system every other design doc would invent its own way of storing numbers, the
save could not refer to content safely, and the coding standard "gameplay values
must be data-driven, never hardcoded" would have nothing to point to.

## Player Fantasy

**Indirect: the player experiences what this system guarantees, never the
system itself.**

**The rules hold still.** The moment this system serves is the one before a
choice: the player stands at the run console, sees the next storm's strength and
that it arrives in 14 minutes, looks at the stick walls that took one storm already, and
decides whether there is time for one more run. That decision is only a real
choice if the numbers behind it are the same numbers that were there last
session, and the same ones the forecast was computed from. Pillar 2 says it
directly: *"Danger is always readable and can be scouted before it is lethal."*
A danger is readable only if it behaves the same way each time it is read.

Two supporting lines follow from the same guarantee:

- **Every loss was fair.** Pillar 3 asks the game to keep the sting: *"Debating
  softening a loss to match the art or keeping the sting, this pillar picks the
  sting."* A loss stings in the right way only when the player knows the game
  did not cheat: the hunter rose at the time it always rises, the oxygen ran out
  at the rate it always runs. A game whose numbers drift, or that silently
  substitutes a default for a broken value, turns a fair loss into a bug report.
  This system refuses to start rather than run with a value it cannot trust.
- **Change a number, play it now** (designer-facing). The tension retest passed
  on its second round because every number in the browser prototype could be
  changed while playing. The Unity build keeps that: in a development build the
  designer can change a tuning value mid-session and feel the result on the next
  Simulation tick (or as soon as the game unpauses), then keep it. That holds
  for values marked `apply: live`; a `next_run` value is felt at the next run
  launch or return home, a `restart` value only after keeping it and
  restarting, and field-limits records are never live. Numeric definition
  fields (a creature's speed, an ore's toughness) are live too (decided
  2026-11-29 by the designer, Open Question 9; R12), except where the
  guarantee above forbids it: a storm strength's fields are never `live`,
  because the forecast storm must arrive as forecast. Layouts (where spots
  and dens sit) are restart-only, so they are iterated in the editor scene
  and baked, not changed from the panel: the trade-off is deliberate,
  because a layout is part of what a co-op join compares.

What this asks of the rest of the design: no system may hide a number in code
or in a scene, and no system may treat a tuning value as something the player
can change. Wealth, gear and progress come only from play (anti-pillar: *"NOT
gear sold or granted outside play"*), so release builds read no file a player
could edit.

## Detailed Design

### Core Rules

Specialist lenses applied before drafting (Foundation/Infrastructure row):
`systems-designer` (primary), `gameplay-programmer` and `engine-programmer`
(supporting). Their main points are folded into the rules below: the
systems-designer asked for an exact value record and a closed state list; the
gameplay-programmer asked that each system receive its own tuning by injection,
never through a global lookup, so it stays unit-testable; the engine-programmer
asked that the asset format and loading path go to an ADR rather than this doc.
Where they pulled apart (live tuning is valuable but costly), the choice was
taken on the designer's behalf and is listed in Open Questions.

**R1. Two kinds of data.** Everything this system holds is either a
*definition* (a thing in the game: a material, item, tool, building piece,
recipe, creature, storm strength) or a *tuning value* (a number or switch a
rule reads). Nothing else is game data. Save contents, player progress and
settings are not game data: they belong to Save & Load and Menus & Settings.
Build and development settings (such as the live tuning switch) are not game
data either: they are not in the catalog and not fingerprinted. **Performance
budgets and test budgets are not game data**: a load-time budget, a save-size
budget or a frame budget lives in the owning design doc and in the test that
measures it, never in a tuning set, since no rule of the game reads it.
**A key that only a CI or load check reads** (a threshold, a margin or
another check input, read by no rule of the running game) is a tuning value
like any other and is marked **`restart`** (decided 2026-11-30 by the
designer, cross-GDD review C1), as Ore & Item Economy's pacing and band keys
already are: there is no fourth `apply` value, and "build" is not one.

Where a number belongs: a number that describes **one thing** (a creature's
speed and bite, an ore's toughness and worth, a recipe's input counts) is a
*field of that thing's definition*; a number that describes **a rule** (the
oxygen tank size, the storm interval, how fast noise decays) is a *tuning
value*. A family of keys with one entry per thing (`tough_*`, `value_*`,
`burrower_*`, `spitter_*`) is a sign the numbers belong on definitions;
recipe costs (`drill2_*`, `canister_*`) are `recipe` definitions, not tuning.
Every numeric definition field is checked by the same formula as a tuning
value (D1), so moving a number between the two never loosens its checks.

**Field-limits records.** A definition field's range, unit and step are
written **once per kind and field**, not on each definition, in a third kind
of record that is neither a definition nor a tuning set: the *field-limits
record*. Each kind that has numeric fields of its own has one, with the id
`limits.<kind>` (for example `limits.ore`), owned by the kind's owner. The
numeric shared holdable fields (`stack_max`, `worth`, `tier`, R2) are limited
once, in the shared record `limits.holdable`, owned by Ore & Item Economy, and
apply to every holdable kind; `limits.<kind>` holds only that kind's other
numeric fields, so no field is limited twice. For each field a limits record
holds `type`, `min`, `max`, optional `step`, `unit` and a **required
`apply`** (`live`, `next_run` or `restart`, as R3), with the same rules as R3,
and **no `value`**: the default shown to authors is an editor hint in the
owner's schema, never data. Unlike a tuning value's, a limits field's `apply`
has **no default**: check 4 rejects a field that omits it, so every owner
decides, field by field, whether a live change is safe. A kind whose
instances are scheduled ahead or saved by id with their numbers in force
(today `storm`) may not mark any field `live` (check 4). A numeric part of a
record inside a list (a recipe input's `count`, a piece cost's `count`) is
limited once per kind, field and part, written `inputs[].count`, not once per
list index. Limits records are rules data: they are checked by
R9 and fingerprinted (D4). They are **restart-only** themselves: never
live-tunable, never changed by R12, never shown as editable on the panel (the
`apply` they hold governs the definition fields they limit, not the record). Each definition holds
only its numbers, so no single ore can widen its own range.

**Layout records** *(decided 2026-11-29 by the designer, Open Question 10)*.
A fourth class of record, neither a definition, a tuning set nor a limits
record: a *layout record* says where things sit in one place the host builds
without reading a scene (ADR-0001): the Home Valley, an Asteroid World, and
later outposts and planets. Each has the id `layout.<place>[.<qualifier>…]`
(kind `layout`, R2), owned by the system that owns the place; spot ids inside
it (such as `layout.valley.spot.rock.07`) are ids under R2 and R14. Layout
records are checked by R9, **restart-only** like limits records (never
changed by R12, never editable on the panel) and **fingerprinted** (D4), so a
layout mismatch blocks a co-op join (R13). Their baked format is ADR-0004's.
**Every number in a layout record is checked** (R9 check 8): positions and
sizes are distances in `m` and rotations are angles in `deg` (R5), each
written as a decimal text token with at most 3 decimals and passed through D1
against the place's bounds, which the place's owner declares in
`limits.layout` (min and max per axis, `apply: restart`); so no NaN, infinity
or out-of-bounds spot can reach Ready, and every layout number is exact as a
scaled integer for the fingerprint (D4). The scene a layout is baked from, and
the scene's geometry, never ship in a remote content update (R11), so a
content update cannot move rocks the layout does not know about. Who bakes,
when, and the CI check that a bake matches its scene are ADR-0004's.

A tuning value that a player may adjust (look sensitivity, a stick dead
zone) is the **designer's default**. Menus & Settings stores the player's own
setting separately and passes it in; the tuning value is never changed by the
player, and the player's setting is never game data.

**R2. Stable ids.** Every definition has an id of the form
`<kind>.<name>[.<qualifier>…]`:

- the whole id matches
  `^[a-z][a-z0-9_]*(\.[a-z0-9][a-z0-9_]*){1,5}$` and is at most 64 characters:
  lowercase ASCII letters, digits and underscores; segments joined by single
  dots; 2 to 6 segments; no empty segment, no leading or trailing dot, no
  segment starting with an underscore, and the kind segment starts with a
  letter;
- the first segment is a *kind* from the closed list below; adding a kind is a
  change to this document;
- ids are compared exactly (no case folding, no trimming);
- an id, once released in any build, **is never reused** for different
  content (ADR-0002). An id that is taken out of the game moves to the
  *retired list* (R14) and stays there.

| Kind | What it names | Owning system (decides fields and content) |
|---|---|---|
| `ore` | Ores mined on runs | Ore & Item Economy |
| `material` | Non-ore materials (rock, stick, refined goods) | Ore & Item Economy |
| `item` | Anything else that sits in a container (canisters, consumables; from Alpha also seeds, crops and meals, named `item.seed.*`, `item.crop.*`, `item.meal.*`) | Ore & Item Economy (Farming and Crafting name the seed, crop and meal content) |
| `good` | Trade and heist goods (Tier 2b and later): holdable, worth only as haul | Ore & Item Economy (Stealth & Guard AI names its heist goods) |
| `tool` | Tools: drill tiers, hammer | Tools & Gear |
| `gear` | Wearable gear (Tier 1a and later) | Tools & Gear |
| `piece` | Building pieces | Building |
| `recipe` | Crafting recipes | Crafting |
| `creature` | Creature types, including wardens (`creature.guard.*`, Full Vision) | Creature AI (Stealth & Guard AI owns the guard fields it adds) |
| `boss` | Bosses (Full Vision); saved by id in Save & Load's version 3 bosses-beaten list | Melee Combat & Bosses |
| `dest` | Ship destinations (Alpha); saved by id as the ship's destination | Ship & Destination Map |
| `upgrade` | Ship upgrades (Alpha) | Ship & Destination Map |
| `storm` | Storm strength levels | Storms |
| `gatherable` | Things picked up in the valley (rock and stick nodes) | Home Valley / Gathering |
| `zone` | Asteroid zones | Asteroid World |
| `tuning` | Tuning sets (R4) | Each owning system |
| `limits` | Field-limits records (R1): `limits.<kind>` for one kind's own numeric fields, `limits.holdable` for the shared holdable fields | Each kind's owner; `limits.holdable` is owned by Ore & Item Economy |
| `layout` | Layout records (R1; added 2026-11-29, Open Question 10): the Home Valley, Asteroid Worlds, later outposts and planets, and the spots inside them | The place's owner (Home Valley, Asteroid World; later Ship & Destination Map, Stealth & Guard AI) |
| `set` | Named lists of piece and tool ids with a count per id, read by validation (definitions, not tuning sets; added 2026-11-29 by the designer): `set.rebuild` and `set.onboarding`, the rebuild and onboarding sets Home Valley's F3 and F6 sum, so no validator hardcodes their ids. Loaded with the catalog, restart-only | Home Valley |

The first segment is always the kind: a seed is `item.seed.rootbulb`, never
`seed.rootbulb` with a `kind: item` field, and a warden is
`creature.guard.<name>`. The later-tier kinds (`good`, `boss`, `dest`,
`upgrade`) were added in revision 4 because written design docs already use
them; their owners decide their fields.

**Layouts are a record class** (decided 2026-11-29 by the designer, Open
Question 10; reverses revision 3's "layout spots are scene content"). Home
Valley, Asteroid World, Gathering, Ship & Destination Map and Stealth & Guard
AI depend on a layout record loaded with the catalog (R1, kind `layout`),
restart-only and fingerprinted. A spot is named inside its layout
(`layout.valley.spot.*`), never as a kind of its own. Spot ids count toward
R2's six segments (`layout.valley.spot.rock.07` uses five; an asteroid
world's `layout.asteroid.<world>.spot.<type>.<nn>` would use all six, so
owners keep spot names flat) and are unique across the whole catalog like
any id (check 2). A spot id a save can hold is covered by R14's retirement
rules.

**Fields shared across kinds.** The *holdable* kinds (`ore`, `material`,
`item`, `tool`, `gear`, `good`) all carry four common fields, `stack_max`, `worth`,
`family` and `tier`, because every container treats them alike. Ore & Item
Economy owns those four fields on every holdable kind; the kind's owner in the
table above owns every other field (Tools & Gear owns a drill's power, not its
`stack_max`). No other field is shared between owners. The numeric ones among
them (`stack_max`, `worth`, `tier`) are limited in `limits.holdable` (R1);
`family` is an enum.

Examples consistent with the ADRs: `ore.cobalt`, `tool.drill.basic`,
`piece.wall.stick`, `recipe.drill.better`, `tuning.storms`. The ore names in
the browser prototype (glint, ember, verdite, sunstone) are not ids; Ore &
Item Economy names the real ores.

**R3. A tuning value is a full record, not a bare number.** Every tuning value
carries:

| Field | Rule |
|---|---|
| `key` | snake_case, unique inside its tuning set |
| `type` | `int`, `float` or `bool`. A `float` is parsed straight into a 64-bit double and stays a double everywhere in the catalog, the panel and the fingerprint; no value is ever held as a 32-bit float |
| `value` | the number in use (for `bool`, true or false) |
| `min`, `max` | the safe range the owning design doc gives; required for `int` and `float`; `min ≤ value ≤ max` (formula D1). Written with at most 9 decimal places, counted from the text as written (D1) |
| `step` | the increment the development tuning panel uses; optional; at least 10⁻⁹ and at most 9 decimal places. When absent, the *effective step* is used: for `float`, exactly (`max − min`) / 100, worked on scaled integers (D1); for `int`, max(1, round_half_up((`max − min`) / 100)) in 64-bit integers. The effective step is checked by D1 like a written one, except that a default float step may have up to 11 decimal places (D1's d0 + 2). When `min = max` there is no step and the value is read-only on the panel |
| `unit` | one of the fixed units in R5, allowed for this `type` (R5 table) |
| `owner` | the system whose design doc defines the value's meaning; written once per tuning set and inherited by its values |
| `apply` | when a live change takes effect (R12): `live` (next Simulation tick), `next_run` (at the next run launch or return home) or `restart` (pending until the game restarts). Optional, default `live`; the owning design doc sets `next_run` or `restart` for any value whose change would contradict state already built from it, and gives the reason in the rationale. A system that precomputes something from a value at construction (a lookup table, a grid) marks that value `restart` unless its design doc says how it rebuilds on a live change. `restart` always needs that reason: an owner that can rebuild says how, and the data validation test logs each set's count of `restart` keys so a drift toward `restart` is visible |
| `rationale` | one line: why this number, or a link to the formula or playtest it came from (design-docs rule: balance values link to their source). Must be non-empty once `provisional` is false; while provisional it may be the carry-over note |
| `provisional` | true while the value is a placeholder (for example taken from the browser prototype) and the owner's design doc has not set it; false once it has. A release-candidate build fails its data validation if any value is still provisional |

A tuning set may also carry an optional **`constraints`** list: rules between
two keys of the same set, each written `key op key` with `op` one of `<`,
`≤`, `=`, `≥`, `>` (for example `walk_speed ≤ sprint_speed`,
`interval_min_s ≤ interval_max_s`). Both keys of a constraint must be
numeric and of the same unit, and `=` is allowed only between `int` values.
Constraints are checked by R9 (check 9a that each is well formed, check 9b
that it holds) on the values in use, and again whenever live tuning makes a
new revision (R12). Data holds only constraints within one set (or within one
definition, R9). **A rule between values of different sets or systems is not
data** (R4: one owner per value): it is an owner-written CI test, an EditMode
test that reads the loaded catalog, kept outside the catalog, and it may be
advisory (for example Save & Load's retry product, or Home Valley's checks
across systems). The runtime catalog has only pass and fail: there is no
warning tier and no validation-driven `apply` mode.

This is the browser prototype's `config.js` shape (value, min, max, step),
kept because it worked, with unit, owner, apply and rationale added so a
number can never lose its reason.

**R4. Tuning sets.** Tuning values are grouped into one *tuning set* per
owning system, with the id `tuning.<system>` (for example `tuning.oxygen`,
`tuning.storms`). `<system>` is the system's name from the systems index in
snake_case (`tuning.player_controller`, `tuning.tools_and_gear`). A system
reads only its own set. Field-limits records (`limits.*`, R1) are not tuning
sets: they hold no values, and their field names are not tuning keys, so the
two-sets rule below does not apply to them.

**One owner per value.** Every value lives in exactly one set. If another
system needs it, either for display (Run HUD showing the oxygen tank size) or
for a rule two systems must agree on numerically (Player Controller's speed
penalty for a full pack), the Authority layer passes that one value into the
second system's constructor from the owner's set (R10); the second system
never reads the other set and never keeps its own copy. Validation fails if
the same key name appears in two sets, so owners name keys specifically
(`hear_radius`, not `radius`). Owners decided for the values the
prototype shared (provisional, reversible when those design docs are
written): **Pack owns `full_pack_slow`**, passed to Player Controller;
**Run Flow owns `safe_radius`**, passed to Asteroid World; **Perception owns
the noise values** (`hear_radius`, `*_noise`, `noise_decay`, `wake_noise`),
passed to Creature AI where it needs them.

**R5. Units.** Data uses one unit per quantity, so no conversion is guessed.
Each unit allows only certain types and signs; D1 checks them against `min`
and `max` (and so against the value):

| Quantity | Unit in data | Allowed type | Allowed range | Notes |
|---|---|---|---|---|
| Time, duration | `s` (seconds) | float | min ≥ 0 | Including long ones: the storm interval is 3,000 to 4,200 s. Systems that keep milliseconds convert by formula D3 |
| Distance | `m` | float | min ≥ 0 | |
| Speed | `m_per_s` | float | min ≥ 0 | |
| Acceleration | `m_per_s2` | float | min ≥ 0 | Metres per second squared |
| Angle | `deg` | float | any | Degrees are the only angle unit in data. Designers author degrees; code converts to radians once, at load, as a constant conversion (R6) |
| Turn rate | `deg_per_s` | float | min ≥ 0 | |
| Look sensitivity | `deg_per_px` | float | min ≥ 0 | Degrees of turn per pixel (or per raw input count; Input's design doc says which) |
| Fraction of something | `share` | float | 0 ≤ min, max ≤ 1 | Never percent |
| Multiplier | `multiplier` | float | min > 0 | 1 means no change |
| Health and damage | `hp`, `hp_per_s` | float or int | min ≥ 0 | |
| Worth | `credits` | int | min ≥ 0 | |
| Whole things | `count` | int | min ≥ 0 | Slots, pieces, storms, stuns |
| Rate per second of something else | `per_s` | float | min ≥ 0 | Noise per second, alert per second |
| Strength of something with no physical unit | `level` | float or int | min ≥ 0 | Noise amounts, alert thresholds, drill power; the rationale names the scale |
| Frequency | `hz` | int | min > 0 | Whole events per second, such as Session & Authority's tick rate |
| Switch | `none` | bool | (no range) | The only unit a `bool` may have, and only a `bool` may have it |

There is no catch-all unit. A quantity none of these fits is a change to this
table, made in this document, so unit checks keep their meaning. An owner that
truly needs a negative value for a unit marked `min ≥ 0` cannot have one
without changing this table. Unit tokens are written exactly as in the table
(`m_per_s`, never `m/s`). There is no size unit: a size is a distance (`m`) or
a count.

`int` values, mins, maxes and steps lie within −2,147,483,648 to
2,147,483,647 (a 32-bit integer).

**R6. What must be data, and the exceptions.** Every number that a balance
pass would change is a tuning value; no gameplay number is written in code, in
a scene or in a prefab. The only numbers that stay in code are *constants*:
format version numbers, unit conversions (1,000 ms in a second), mathematical
constants, and engine plumbing that is not gameplay (layer masks, buffer
sizes). An owning design doc marks such a number `constant` in its Formulas
variable table, so the exception is visible. Performance and test budgets are
not tuning values either (R1): they live in the owning design doc and its test.

**R7. Definitions refer to each other by id only.** A recipe lists its inputs
and output as item ids and counts; a piece lists its cost as material ids and
counts. Simulation-side data never holds an engine asset reference. The look
of a thing (display name, description, icon, mesh, sound) is *display data*,
kept beside the definition under the same id and read only by Presentation.
The Simulation never needs display data.

**R8. The catalog.** At start-up all definitions and tuning sets are loaded
into one *game data catalog*. Once ready, the catalog is read-only for the
session, except for development live tuning (R12), which replaces it with a
new revision rather than changing it. The catalog has two views:

- the **rules view**: definitions and tuning as plain values, with no engine
  type, handed to the Simulation (ADR-0001: *"The Simulation must receive
  tuning as plain config values passed in; it must never read a ScriptableObject
  or other asset itself."*);
- the **display view**: display data keyed by the same ids, for Presentation.

**The catalog is plain values, read once.** Loading reads each data asset one
time and copies what it holds into the catalog's own immutable plain values.
After that nothing reads the authoring assets again, and nothing at run time
ever writes to them: not the Simulation, not live tuning (R12), not
Presentation. The only thing that writes an authoring asset is the editor's
explicit "keep" action (R12 step 6). This matters in the Unity editor, where
a change to an asset during Play Mode would otherwise stay in the asset after
Play Mode ends. The catalog is an instance owned by the session start-up code,
never a static or global, so it is rebuilt cleanly each time the game starts
or Play Mode is entered.

**Start-up does not depend on the first scene.** The catalog is built by the
bootstrap (R11), which runs whichever scene Play Mode or the player starts in
(the editor's Play button is often pressed in the valley or an asteroid scene,
not the start-up scene), and schemas hold no mutable static state. Entering
Play Mode with domain reload turned off therefore still builds a fresh catalog
each time, with nothing left over from the last session: the bootstrap's own
static state (any "already started" flag, any scene-loaded subscription) is
reset by a `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` hook, the
same as any other static. The bootstrap's shape is fixed in R11; ADR-0004
records the implementation.

**The registration hub.** A scene object cannot hold a serialized reference
to the start-up object, which lives in another scene (`DontDestroyOnLoad`,
R11), and no lookup by name is allowed, so the hub is a **static registry**,
reset at `SubsystemRegistration` like the bootstrap's other statics. An
object registers in `Awake` and unregisters in `OnDestroy`. One that
registers before Ready is handed its values at Ready; one that registers
after Ready (a scene loaded later, an object spawned later) is handed the
current revision at once; one that registers after Failed is never handed
values. No scene object loads another scene before Ready: every scene change
goes through the start-up object, so a splash scene cannot race the
bootstrap's load.

**Nothing in a scene reads tuning before Ready.** Unity runs the first scene's
`Awake`, `OnEnable` and usually `Start` before an additively loaded bootstrap
scene has finished loading, and a start-up hook cannot wait. So no scene
object reads tuning, builds a Simulation system or starts gameplay in
`Awake`, `OnEnable` or `Start`. A scene object that needs tuning (Player
Controller, Input, any Presentation reader) registers with the start-up
object instead and is handed its values when the catalog reaches Ready
(R10); until then it does nothing that depends on tuning. If the catalog
reaches Failed, registered objects are never handed values and the data
error screen covers the scene.

**Data assets are checked when saved in the editor.** Changing a data asset
in the editor runs R9 on the catalog with that asset in place and shows any
failure records at once, so fail-hard start-up (R9) rarely surprises the
designer. It is a convenience: it never blocks the save, and start-up and CI
still run the full check. When it runs depends on the format ADR-0004
chooses: a ScriptableObject asset is checked as the editor saves it (in the
save callback, which hands the save on unchanged, and also on inspector
edits in an editor-only `OnValidate`, since an inspector edit is not saved
until the asset is); a text asset, edited
outside Unity, is checked when Unity imports it, which happens when the
editor regains focus and not at all while automatic refresh is off, so for
text the check can be late.

**R9. Validation.** Before the catalog becomes ready, every rule below is
checked, and **every** failure is collected (not just the first).

**Where the schema lives (one schema, not two).** Each owning system declares,
in its own code, a *schema*: the list of keys its tuning set must hold, and
for each kind of definition it owns, the list of fields with their type and,
for a field that refers to another definition, the kind it must refer to (a
recipe's inputs and output refer to `ore`, `material` or `item`). A field's
type is one of: `int`, `float` or `bool` (numbers checked against the field's
limits record, R1; the schema's type must equal the limits record's `type`);
`enum` with its closed list of names (a family: `amber`,
`teal`, `none`); `id` with the kind or kinds it must refer to; `list` of one
of these; or `record`, a fixed set of named fields of these types (a recipe
input `{id, count}`). A schema may also declare constraints between numeric
fields of one definition (a creature's `see_m ≤ leash_m`), written like R3's
set constraints. A schema holds names, types and kinds only, never a rule
number: the numbers, ranges, units and rationale live in data (definition
fields' ranges in their limits records, R1). The one number a schema may carry
is an author default, an editor hint that no rule reads and that is not
fingerprinted. Validation compares the data against
these schemas. The schema is what the owner's code reads, so a key can never be
present in code but missing in data, or the other way round, without
failing here.

The checks run in this order. A later check skips any entry that already
failed an earlier one, so one mistake is reported once, not as a cascade:
a definition whose own id failed check 2 is skipped by checks 4 to 9, and a
reference to an id that failed check 2 is not reported again at check 5 (a
badly formed id is reported as badly formed, not also as a missing reference
everywhere it is used). A reference to a *retired* id is always reported at
check 5, since nothing may refer to a retired id, even when a definition
wrongly reusing that id was already reported at check 3:

1. **Readable**: every data asset can be read; one that cannot is reported by
   asset name. Everything that asset should have held (its definitions, or
   the keys of its tuning set) is skipped by later checks, so an unreadable
   set is not also reported as every one of its keys missing.
2. **Ids**: every id is well formed (R2), of a kind in R2's list, and unique
   across the whole catalog.
3. **Retired**: no id appears on the retired list (R14).
4. **Fields and types**: every definition has every field its owner's schema
   requires, no field its schema does not declare (a definition that writes
   its own `min`, `max`, `step` or `unit` fails here), and each field of the
   declared type; every tuning record has the fields R3 requires for its type
   (`type`; `min`, `max` and `unit` for numbers; an inherited `owner`; an
   `apply` that is one of the three; a non-empty `rationale` once
   `provisional` is false); every limits record field has `type`, `min`,
   `max`, `unit` and an `apply` that is one of the three (no default) and no
   `value`, and no field of a `storm` limits record (R1: a kind scheduled
   ahead or saved by id) is `live`; each schema field's type equals its
   limits record's `type`; an enum value is one of its list. **A number is of
   its type here**: an `int` value, min, max or step that is not a whole
   number (2.5) fails check 4, for tuning values and definition fields alike.
5. **References**: every id a definition refers to exists, is not retired,
   and is of the kind the schema expects for that field.
6. **Keys and limits**: every key the owner's schema declares is present in
   its set, keys are unique within the set, no set holds a key its schema
   does not declare (an unknown key is an error, not a warning: a misspelt key
   is the commonest data bug and would otherwise leave the real value at its
   old number), and no tuning key name appears in two tuning sets (R4); every
   numeric definition field, and every numeric part of a record inside a
   list field (`inputs[].count`, R1), has exactly one limits entry (in
   `limits.<kind>`, or in `limits.holdable` for a shared holdable field),
   every numeric field of a layout record has one in `limits.layout`, and no
   limits record
   holds a field its kind's schema does not declare. A shared holdable field
   is limited only in `limits.holdable`, so it is never reported as a
   duplicate.
7. **Units**: every unit is one of R5's and allowed for the value's type.
8. **Values**: every tuning value, numeric definition field (including each
   numeric part of a record inside a list) and numeric layout field passes
   formula D1 (range, unit sign, step and the 32-bit and magnitude bounds),
   including its effective step (R3); a definition or layout field is checked
   against its limits record, and the record names the definition or layout,
   the field and, for an item inside a list, its index. Type (whole number or
   not) is already settled by check 4.
9. **Constraints**, in two parts:
   - **9a Well formed**: every set constraint names two keys that exist in
     that set, are numeric and share a unit, and uses `=` only between `int`
     keys; every in-definition constraint in a schema is well formed the same
     way against the kind's fields. A bad constraint gives one 9a record and
     is then skipped at 9b. A constraint naming a key that failed check 6 is
     skipped, not reported again. A constraint naming a key of another set is
     malformed (an unknown key): rules across sets are CI tests (R3).
   - **9b Holds**: every well-formed set constraint holds on the values in
     use, and every well-formed in-definition constraint holds on every
     definition of the kind (a creature with `see_m` 30 and `leash_m` 20
     breaks `see_m ≤ leash_m`); the record names the set or the definition,
     and both keys or fields.
10. **Release only**: in a release-candidate build, no value is
    `provisional` (R3). A *release-candidate build* is one made by the
    release step (any build meant for players outside the team, external
    playtests included). The release step runs this check before it builds,
    so a provisional value fails the build itself rather than showing testers
    an error screen.

Each failure is reported as a structured record (check number, data assets,
ids or sets, fields or keys, any extra typed fields such as a retired id's
`retired_in` build, and a message), so tests compare records, not wording; the
data error screen and the log print the message. The asset, id-or-set and
field-or-key fields are **lists**, since one failure can name two of each (a
duplicate id in two assets, a constraint between two keys). An unreadable
asset is mapped to the set or definitions it should hold by the generated data
asset list (R11), so check 1 can name them.

**If any check fails, the game does not start.** It shows the data error
screen (UI Requirements) with the full list, and writes it to the log. There
is no silent clamp and no fallback default: running on a value nobody chose
could put wrong storms into a save that cannot be taken back (Pillar 3). The
same validation runs as an automated test on every push, so a broken data
change fails CI long before it reaches a build.

**R10. Systems receive their data; they never look it up.** When the catalog
is ready, the Authority layer builds each Simulation system with its own tuning
set and the definitions it needs, as plain values passed in. No Simulation
system holds a reference to the whole catalog or reads it through a global.
Tests build these values with a factory in test code and never load assets
(coding standards: dependency injection over singletons; fixtures from
factories).

**Readers outside the Simulation.** Two consumers read tuning outside the
host's Simulation tick: Input (`tuning.input`) and Player Controller
(`tuning.player_controller`, plus Pack's `full_pack_slow`), which run every
frame on each player's own machine because movement is owner-authoritative
(ADR-0001). The Authority layer hands them their values the same way, as plain
values from the catalog revision it publishes. When live tuning makes a new
revision (R12), the host publishes it and these readers pick up the published
revision at the start of their own next update; there is no second path for
them. A revision is published **inside one process only**: live tuning is
solo-only (R12), so a revision never crosses the network, and in co-op every
peer runs revision 1 of its own build.

**R11. Release builds read only their own build content.** In a release build
the catalog is built only from data that shipped as part of the build. The game
never reads a tuning or definition file from anywhere else: not a loose file
beside the executable, not the user's folders, not a download. Remote content
updates (for example an Addressables content update) never carry rules data,
nor a scene a layout record is baked from (R1), so the fingerprint (R13)
always identifies the build. This removes any
supported way for a player to change tuning (anti-pillar: no gear granted
outside play) and lets co-op peers compare catalogs. Live tuning (R12) is
gated at compile time (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`): its panel and
change path exist only in the editor and development builds, and are not
compiled into a release player at all. Inside those builds a development
setting, kept outside the catalog and not fingerprinted, can switch it off; no
game data value turns it on or off. The list of data assets the catalog reads is
generated from the data folder, and a CI check fails if a data asset is
missing from it or is assigned to an Addressables group. It is **not**
tamper-proofing: a player who edits the installed build's own files can
change it, and defending against that is out of scope for this system (see
Edge Cases, Degenerate strategies).

**Loading does not depend on Addressables.** The catalog's data and everything
the data error screen needs (its UI, font and text) are **reached by the
bootstrap without Addressables** or any other loader that can itself fail, so
a loading failure can always be shown. The bootstrap is a
`RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)`
hook that additively loads a *bootstrap scene*, which is in the build's scene
list; that scene holds direct references to the catalog loader's data asset
list and to the data error screen. So the same path runs whichever scene the
game or Play Mode starts in. If Play Mode starts with the bootstrap scene
already open (alone, or beside other scenes in multi-scene editing), the hook
does not load a second copy: it checks every loaded scene by path, not only
the active one, and the start-up object's `Awake` destroys a duplicate of
itself as a second guard. The bootstrap scene's root
objects (the start-up object that owns the catalog, and the data error
screen) are moved to `DontDestroyOnLoad` as soon as they load, so a later
scene change in Single mode cannot unload them; the catalog stays Ready until
the application quits (States). The emptied bootstrap scene is then
unloaded, and a gameplay scene is made active, so objects created at run
time never land in it. The bootstrap scene must be in the scene list
of every build profile; the CI manifest check (below) fails otherwise. No
type compiled only into development builds (R11's gate) is serialized in the
bootstrap scene or any other scene, so a release build never meets a missing
script: gated code builds the tuning panel entirely in code at run time (no
prefab, since gated code could reach one only through a serialized
reference, `Resources` or Addressables). **References point one way**: the
gated live-tuning assembly references the core assemblies, never the
reverse, and starts itself through its own start-up hook; the Authority
layer, which ships in every build, exposes only an interface for applying a
revision and holds no type of the gated assembly, so a release build compiles
without it (AC42).
There is no `Resources` exception. The error screen's text
is fixed English in code, since localisation also loads through Addressables.
Addressables may serve the display view's icons, meshes and sounds, loaded
when needed; the catalog becomes Ready without waiting for any display asset.

**R12. Live tuning (development builds only).** In a development build, in a
solo session (one-player host), the designer can change a tuning value while
playing, from the development tuning panel:

1. the panel (Presentation) sends a request: tuning set and key, or
   definition id and field (with the list index for a numeric part of a
   record inside a list, such as a recipe input's count), and the new value.
   A typed value is sent as its text token; a stepped value (D2) is sent as its
   exact scaled integer and its scale d, so the request always has the
   decimals D1 needs and "keep" can write the value back as exact decimal
   text (no shortest-round-trip formatting);
2. the Authority layer checks it against D1 and the set's constraints (R3)
   (for a definition field: D1 against the kind's limits record, and the
   kind schema's in-definition constraints on that definition, R9) and
   refuses an invalid value with the reason shown on the panel. Throughout
   steps 2 to 7, "the set's constraints" means these in-definition
   constraints when the request names a definition field, and a reset or a
   held change for a definition works per definition as it works per set;
3. valid requests wait in the Authority layer's single **change queue**
   (Session & Authority's request queue), taken in arrival order with every
   other request. At the start of the first Simulation tick in At Home or In
   Run, the requests queued since the last such tick are taken in arrival order
   and **each is checked against the revision built from the requests
   accepted before it in the same tick** (D1 and every constraint of its
   set). A request that fails is refused with the reason shown on the panel
   and logged, and does not count: later requests are checked as if it had
   never been made. Among accepted requests to the same key, the later one
   wins. Example, with walk 5, sprint 6 and `walk_speed ≤ sprint_speed`:
   "sprint → 8", "walk → 7", "sprint → 6" in one tick: the first two are
   accepted (walk 7 ≤ sprint 8); the third is refused, because with walk 7
   already accepted, sprint 6 would break the constraint; the tick applies
   walk 7 and sprint 8. The accepted requests are applied together as
   **one** new revision: the catalog becomes revision n+1 (a new immutable
   catalog; revision n is not changed) and each affected owning system is
   handed its new tuning set, or the single values passed from it (R4), and
   the readers outside the Simulation get it as R10 says. If every request
   is refused, no revision is made. The systems' state (oxygen left, pieces
   built, the storm clock) is kept. While no tick runs (paused, waiting on a
   save, in a menu), requests stay queued and the panel shows them as
   "queued (paused)";
4. a value marked `apply: next_run` passes step 3's check when it is made,
   checked against the catalog **with every change already held in place**,
   and is then held until the next run launch or return home. So two
   `next_run` keys can move together: with walk 5, sprint 6 and `walk_speed ≤
   sprint_speed`, both `next_run`, holding "sprint → 8" and then "walk → 7"
   is accepted (walk 7 ≤ held sprint 8). At the launch or return home the
   held changes are **checked again** in the order they were made, each
   against the catalog of that moment plus the held changes accepted before
   it, exactly as step 3 checks a tick's batch, and the accepted ones apply
   as one revision. One that now breaks a rule (because a `live` change to a
   partner key was applied meanwhile) is refused with a check-9b (or D1)
   record shown on the panel and logged, and the rest still apply. A held
   `next_run` change is discarded, and the discard logged, when a join is
   accepted. One marked `apply: restart` is never applied in the session: the
   panel shows it as pending, and it takes effect only if "keep" writes it
   and the game restarts. Limits records (R1) are never changed live: a
   request naming one is refused with a limits-are-fixed result and the
   revision is unchanged;
5. every change is written to the log as a structured event: set and key
   (or definition id, field and list index), old value, new value, revision;
   every refused request, at whichever step it is refused, is logged the
   same way with the failure record;
6. **a save carries no tuning values and no revision.** A fingerprint may
   appear in the save's `writtenBy` as a diagnostic and is never read by any
   rule, so loading a save never depends on what was tuned live. Live values are lost on restart, unless the designer uses the
   editor's "keep" action, which writes the value back into the data asset
   (editor only, as the prototype's panel wrote back to `config.js`).
   **"Keep" checks before it writes**: it runs the full R9 validation on the
   catalog the data assets would give with the kept values in place (not
   only D1 and the set's constraints, since a schema may have changed since
   start-up), and refuses with the failure records if any check fails (for
   example keeping a walk speed of 7 while the asset still holds a sprint
   speed of 6); "keep set" writes every changed value of the set at once. So
   "keep" can never save data that will not start. "Keep" lives in an
   editor-only assembly. If the data is a text asset, "keep" writes the file
   and then has Unity re-import it, so the editor's copy matches the file.
   Loading a save inside a session keeps the session's live values;
7. the panel's "reset" for a set returns its values to those of revision 1
   (the catalog as loaded at start-up); it never reads the authoring assets
   again (R8). **Reset follows each key's `apply`**: its `live` keys revert
   as one request at the next tick (one revision), its `next_run` keys revert
   at the next run launch or return home (and any held `next_run` change to
   them is dropped), and its `restart` keys only clear their pending mark.
   A reset is never refused: revision 1's values met every constraint
   together. If reverting the `live` keys alone would break a constraint with
   a `next_run` key of the same set that has not reverted yet (sprint, `live`,
   back to 6 while walk, `next_run`, is still 7), those `live` keys wait and
   revert together with it at the next run launch or return home.
   **Definitions reset too**: the panel resets one definition, or every
   definition of a kind, to revision 1's values, following each field's
   `apply` the same way and never refused. So a session whose live changes
   (to tuning or definitions) are all reset has revision 1's fingerprint
   again and accepts joins.

**What can change live** (revised 2026-11-29 by the designer, Open Question
9). Tuning values, and the **numeric fields of definitions** (a creature's
speed, bite and windup, an ore's toughness, a drill's power, a recipe's
counts, and the like), change live in development builds under steps 1 to 7
exactly as a tuning value does: the request names the definition id and the
field, D1 checks it against that kind's limits record, and check 9b and the
change queue apply. Each such field applies as its limits record's
**required** `apply` says (R1: no default, and never `live` for a `storm`
field). A list's **shape** is frozen: its length, order, ids and references;
the numbers inside its items (a recipe input's count, a piece cost's count)
are live like any numeric field, addressed by definition id, field and list
index, and limited once per kind, field and part (R1). Everything else in a
definition stays frozen for the session: ids, references to other ids,
enums, a list's shape, which fields exist, and the definition set itself
(none added or removed). What happens to things already in the world when a
number changes is set out in Edge Cases (an action already started keeps the
values it started with, and a lowered count limit is the owner's case).
Limits records and layout records (R1) are never changed live. Live tuning is not available in release
builds, or in any session with more than one player. A join request goes
through the same queue, so a join and a live change in the same tick are
handled in arrival order: the join is refused if the session's current
fingerprint differs from that of revision 1 when it is handled (Edge Cases),
so a set reset to its loaded values does not lock joins out. When a join is
accepted, every held `next_run` change is discarded (step 4).

**R13. Every build's catalog has a fingerprint** (formula D4), shown on the
data error screen and in the development panel, and written to the log at
start-up. From Tier 2a, a host compares a joining player's fingerprint with
its own and refuses the join if they differ, because owner-authoritative
movement (ADR-0001) means clients run with their own copy of movement tuning.
In the MVP (solo only) the fingerprint is used for bug reports and support.

**R14. Changing data after release.** A tuning value can change in any patch;
it is not saved, so no migration is needed. A definition's fields can gain new
optional fields freely. Removing or renaming a definition that a save can hold
(materials, items, tools, pieces) needs a Save & Load migration, which maps
the old id to its replacement or removes it; the old id then goes on the
retired list. Renames live only in migrations, never as aliases in the catalog.
The data validation test fails a build that adds an id a save can hold to the
retired list without a Save & Load migration step that maps or removes it
(Save & Load R5, decided 2026-11-29). The same holds for a layout spot id
that a save can hold (R2).

**Lowering a number a save depends on.** A save holds counts (a stack of 40,
a container's contents), so lowering a count limit that saved state depends
on (`stack_max`, a container's capacity), whether live (then kept) or in a
patch, needs the owning system's overflow rule, agreed with Save & Load,
before the change ships: never a silent clamp, which would destroy items
the player earned. **The rule (decided 2026-11-29 by the designer, Open
Question 12):** when a lowered count limit leaves a save holding more than
allowed (a saved stack of 40 against a `stack_max` of 20), Save & Load splits
the stack at load: the slot keeps the limit and the extra goes to the
salvage container, in slots of the limit (Save & Load R5): no silent clamp,
no loss. This system flags it; the rule and its criterion live in Save &
Load's design doc.

Two committed files make this checkable, both plain text with one id per line,
kept in the repository beside the data:

- the **retired list**, append-only: CI fails if a line is removed or changed.
  Each line carries the id and the build it was retired in. It starts empty.
- the **released ids list**, regenerated by the release step from the
  catalog that shipped. The data validation test fails when an id on it is
  neither in the current data nor on the retired list. Before the first
  release it is empty and the check passes trivially. This proves "a released
  id still exists or is retired"; "never reused for different content" is
  kept by review, since meaning cannot be checked mechanically.

Tuning keys and tuning set ids are never saved, so they are not retired: a
removed key may be reused, though the owner should avoid it.

Save & Load asks the catalog about an id and gets one of three answers:
*known*, *retired* or *unknown*. What it does with each is Save & Load's
design.

### States and Transitions

The catalog has one lifecycle per application run.

| State | Meaning | Who can read it |
|---|---|---|
| **Unloaded** | Application starting; no data | Nobody |
| **Loading** | Data assets being read | Nobody |
| **Validating** | All R9 checks running | Nobody |
| **Ready (revision n)** | Read-only catalog; systems built from it | Authority layer (rules view), Presentation (display view) |
| **Failed** | One or more R9 checks failed | Data error screen only |

| From | To | Trigger | Notes |
|---|---|---|---|
| Unloaded | Loading | Application start | Before the main menu, before any session or save load |
| Loading | Validating | All data read | A data asset that cannot be read at all is recorded as a validation failure, so it reaches Failed through Validating |
| Validating | Ready (revision 1) | Every check passes | Fingerprint computed (D4) and logged; scene objects that registered with the start-up object are handed their values now (R8) |
| Validating | Failed | Any check fails | Terminal for this run: the only exit is quitting the game |
| Ready (n) | Ready (n+1) | At least one live tuning request accepted at a tick boundary, or a held `next_run` change applied | Development builds, solo sessions only (R12). Fingerprint recomputed; shown `modified` only when it differs from revision 1's (a reset back to the loaded values is not modified) |
| Ready (n) | Unloaded | Application quit | |

No other transition exists. In particular there is no Ready to Loading
(no reloading data from disk during a session) and no Failed to Ready.

**Before Ready, scene objects wait.** While the catalog is Unloaded, Loading
or Validating, objects in the scene the game started in may exist and run
their `Awake` and `Start`, but they read no tuning and start nothing that
depends on it (R8); they are handed their values at Ready. Scene changes
after Ready do not affect the catalog, whose owner lives in
`DontDestroyOnLoad` (R11).

**Ordering with other systems.** The catalog must be Ready before
`ISessionHost.StartSolo()` (ADR-0001) and before the Authority layer calls
`ISaveQueue.LoadAndWait()` (ADR-0003), because the session's Simulation
systems are built from it and the loaded save names content by id. This is
enforced, not a convention: the start-up code awaits Ready before it calls
either, asking the **catalog guard** (a small start-up object that answers
"may a session start / may a save load" from the catalog's state, yes only in
Ready), and both refuse to run (with an error naming the caller) if the
catalog is not Ready. If the catalog reaches Failed, neither is ever called. Save
migrations do not read the catalog: they are pure functions on the save
document (ADR-0002), so they stay correct as the catalog changes between
versions.

### Interactions with Other Systems

| System | Direction | What flows | Who owns the interface |
|---|---|---|---|
| Session & Authority | Out | Authority layer loads the catalog, builds each Simulation system with its tuning set and definitions (R10), applies live tuning through its request queue (R12), publishes the catalog revision, compares fingerprints from Tier 2a (R13); reads its own `tuning.session_and_authority` (tick rate and the like) | This system defines the catalog and its rules; Session & Authority owns the loading, queue and hand-over code path |
| Ore & Item Economy | Out | `ore`, `material`, `item`, `good` definitions and the four holdable fields on `tool` and `gear` (R2); `limits.holdable` and `limits.ore` (R1); `tuning.ore_and_item_economy` (pacing report values). Worth is a field on each definition (R1), and each container's size belongs to the system that owns the container | Ore & Item Economy owns the fields, limits and values; this system owns ids and validation |
| Every kind's owner | Out | Its `limits.<kind>` record (R1): min, max, step, unit and type per numeric field, restart-only, fingerprinted | Owner writes it; this system checks it (R9 checks 4, 6, 8) |
| Input | Out | `tuning.input`, read every frame on each player's machine; picks up a new revision at the start of its next update (R10) | Input |
| Home Valley, Gathering | Out | `gatherable` definitions; their tuning sets (respawn, yields). Valley layout spots are a layout record (R1, decided 2026-11-29); Home Valley's checks across systems are its own CI tests (R3) | Owners |
| Player Controller | Out | `tuning.player_controller` (walk and sprint speed, look sensitivity in `deg_per_px`, turn rate in `deg_per_s`, accelerations in `m_per_s2`), plus Pack's `full_pack_slow` passed in (R4). Read on every peer, since movement is owner-authoritative; picks up a new revision at the start of its next update (R10) | Owner |
| Save & Load | Out | Retired list and id lookup (known, retired or unknown, R14) for checking a loaded save; `tuning.save_and_load` (play-time note interval, about 30 s, ADR-0003). Its retry-product rule is its own CI test (R3); its size budget is a test budget, not tuning (R1); the fingerprint may sit in `writtenBy` as a diagnostic (R12 step 6) | Save & Load decides what to do with each answer; this system only answers |
| Tools & Gear | Out | `tool`, `gear` definitions; `tuning.tools_and_gear` | Owner |
| Building | Out | `piece` definitions with their costs (material ids and counts) and condition rules; `tuning.building` | Building owns the piece list and costs (systems index TD note); this system validates the ids they refer to |
| Stash, Crafting | Out | Their container sizes (in their own tuning sets, following Ore & Item Economy's container rule); `recipe` definitions; their tuning sets | Owners |
| Storms | Out | `storm` strength definitions; `tuning.storms` (interval range 3,000 to 4,200 s, strength rules) | Storms owns them (ADR-0003: "The interval range (50 to 70 minutes) and strength rules are tuning data") |
| Asteroid World, Health & Damage, Perception, Oxygen, Creature AI, Mining, Run Flow, Hunter Escalation | Out | Their definitions and tuning sets | Owners |
| Ship & Destination Map, Farming, Stealth & Guard AI, Melee Combat & Bosses, Market & Trading (Alpha and later) | Out | `dest`, `upgrade`, `boss` definitions; `item.seed.*`, `item.crop.*`, `item.meal.*`, `creature.guard.*` and `good` content (R2); their tuning sets | Owners |
| Home HUD & Panels, Run HUD, Menus & Settings | Out | Display view (names, descriptions, icons by id) | This system owns the display view's keying by id; the UI systems own layout |
| Development tuning panel (Presentation, development builds only) | In | Live tuning requests: set and key, or definition id, field and list index; value (R12 step 1) | This system owns the request's rules (R12) |

This system calls no other system. Everything flows out of it, apart from live
tuning requests, which come in through the Authority layer.

## Formulas

This system defines no balance curve; its formulas are the numeric rules every
other system's data must satisfy. Boundaries were worked at each variable's
minimum, maximum and 0 (systems-designer lens); the results are in each
formula's notes.

### D1. Tuning value validity

The `is_valid_value` formula is defined as:

For `type = int` or `float`:

`is_valid_value = finite(value, min, max) ∧ decimals(min), decimals(max), decimals(step) ≤ 9 ∧ decimals(value) ≤ 11 ∧ |V|, |Lo_v|, |Hi_v| ≤ 2⁵³ ∧ (Lo ≤ Hi) ∧ (Lo_v ≤ V ≤ Hi_v) ∧ unit_allows(unit, type, min, max) ∧ (type = int ⇒ value, min, max, step within the 32-bit range) ∧ (Lo < Hi ⇒ E ≥ 10^(d − 9) ∧ E ≤ Hi − Lo) ∧ (Lo = Hi ⇒ step absent)`

**Everything runs on scaled integers, never on multiplied doubles.**

- `decimals(x)` is counted from the **authored text token** at parse time:
  the digits after the decimal point, minus a written exponent, never below 0
  (`"0.1"` → 1, `"0.35"` → 2, `"1200"` → 0, `"1e-9"` and `"0.000000001"` →
  9; trailing zeros count as written). No shortest-round-trip routine is
  used. Parsing the token (invariant culture) must give the stored double. A
  value typed into the panel is a text token too and is counted the same way.
- From the token's digits the parser builds each number's *scaled integer*
  exactly, as a 64-bit integer, with no double arithmetic: at scale 10^d,
  `0.35` with d = 3 is 350. **Every step of this building, and every
  rescaling below, is checked arithmetic**: a result that would overflow a
  64-bit integer, or that exceeds 2⁵³ in size, stops at once and gives one
  check-8 record with the message `magnitude too large` (so `"1e20"` with no
  step, which would need 10²², and a value of 1.7 × 10³⁰⁸ both give exactly
  that record, never a wrapped number).
- An `int` token is a whole number by check 4 before D1 runs; any written
  fractional digits are all zero (`"16.0"`) and are dropped, so for an `int`
  decimals(x) is 0 in D1.
- **Scale d.** With a written step, d = max(decimals(min), decimals(max),
  decimals(step)), and E is the step at scale 10^d. With no step on a
  `float`: d0 = max(decimals(min), decimals(max)), **d = d0 + 2**, and E =
  (max − min) at scale 10^d0, which is exactly (max − min) / 100 at scale
  10^d. With no step on an `int`: d = 0 and E = max(1, round_half_up((Hi −
  Lo) / 100)), computed in int64 as (Hi − Lo + 50) div 100 when that is at
  least 1.
- Lo and Hi are min and max at scale 10^d; the step grid (E, and D2's
  positions) always stays at scale 10^d. V is the value at scale 10^d_v,
  where d_v = max(d, decimals(value)), and Lo_v and Hi_v are Lo and Hi
  rescaled to 10^d_v (checked, as above) for the comparison `Lo_v ≤ V ≤
  Hi_v`. When d_v = d, Lo_v = Lo and Hi_v = Hi.
- **No step-count cap in D1** (revision 5). A range with many steps (worth 0
  to 1,000,000 credits with step 1) is valid data; the panel coarsens its own
  grid to at most 100,000 steps (D2), since a display limit must never stop
  the game from starting. `E ≥ 10^(d − 9)` is "step at least 10⁻⁹" (for
  d < 9 it always holds once E ≥ 1).
- **Token grammar.** A number's text token matches
  `^-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?$` (so `.5`, `5.`, `+5`
  and `0x10` fail check 4 as malformed); an `int` token also has no exponent
  and any fractional digits are zero. Exponents may be written in either
  case. In every format ADR-0004 may choose, rules-data numbers are stored as
  this text token (a ScriptableObject holds them as strings), because a
  serialized double has lost the digits D1 counts.
- **Magnitude bound**: every scaled integer (Lo, Hi, E at scale d; V, Lo_v,
  Hi_v at scale d_v) is at most 2⁵³ in size. Then it is exact as a double,
  and one division by its power of ten (also exact, at most 10¹¹) gives the
  same double as parsing the decimal text, so the catalog, the panel (D2) and
  the fingerprint (D4) agree. A range too large for this fails D1 with
  `magnitude too large`. Example: min 0, max 10⁸, step 1 and value
  `3.14159265359` (11 decimals) gives Hi_v = 10¹⁹, which fails the bound
  instead of wrapping, with the message `too many decimals for this range`
  (the value's decimals caused it, below).
- **Too many decimals.** If the value's own decimals, not the range, push a
  scaled integer past 2⁵³ (min 0, max 10⁶, value `500000.00000000001`), the
  message is `too many decimals for this range` rather than `magnitude too
  large`; the record and check number are the same (check 8).
- **Range too narrow** (only when Lo < Hi; a pinned value, min = max, has
  no step and never meets this rule). If no step is written and the default E is below
  10^(d − 9) (the range is narrower than 10⁻⁷), D1 fails with the message
  `range too narrow; write a step`, blaming the range, not a step nobody
  wrote.
- `int` ranges use int64 throughout; whole-number checks are type checks (R9
  check 4), so a written `int` step is whole before D1 runs.

`unit_allows` is the R5 table's type and range column. D2's panel grid
coarsening keeps the panel's list of positions small.

For `type = bool`: `is_valid_value = value ∈ {true, false} ∧ unit = none ∧
min, max and step are all absent`.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| value | int / float / bool | any finite number, at most 11 decimals, or true/false | data file / panel | The tuning value (or definition field) in use |
| min | int / float | finite, at most 9 decimals, allowed by the unit | data file / limits record | Lower end of the safe range, from the owning design doc |
| max | int / float | finite, ≥ min, at most 9 decimals, allowed by the unit | data file / limits record | Upper end of the safe range |
| step | int / float | 10⁻⁹ ≤ step ≤ max − min, at most 9 decimals | data file (optional) | Development panel increment |
| eff_step | int / float | as step, but a default float step may have up to 11 decimals | calculated | `step` if present, else the R3 default; equals E / 10^d |
| decimals(x) | int | 0 to 9 (min, max, step); 0 to 11 (value) | parsed from the text token | Decimal places as written |
| d | int | 0 to 11 | calculated | Scale exponent: up to 9 with a written step, d0 + 2 (up to 11) for a default float step, 0 for an int with no step |
| d_v | int | d to 11 | calculated | max(d, decimals(value)), the scale for the value comparison |
| Lo, Hi | int (64-bit) | −2⁵³ to 2⁵³ | calculated | min and max at scale 10^d (the grid's scale) |
| Lo_v, Hi_v | int (64-bit) | −2⁵³ to 2⁵³ | calculated | Lo and Hi rescaled to 10^d_v for the value check |
| V | int (64-bit) | −2⁵³ to 2⁵³ | calculated | value at scale 10^d_v |
| E | int (64-bit) | 1 to Hi − Lo | calculated | Effective step at scale 10^d |
| type | enum | int, float, bool | data file | Kind of value |
| unit | enum | R5 list | data file | Unit of the value |

**Output Range:** true or false. False fails validation (R9) and the game does
not start.
**Boundaries:** `value = min` and `value = max` are valid (closed range).
`min = max` is valid and pins the value; a written `step` then fails, there
is no effective step, and the development panel shows the value read-only.
An `int` range of 0 to 16 with no step gets an effective step of
max(1, round_half_up(0.16)) = 1, not 0.16. An `int` range of 0 to 1 gets 1,
which equals max − min and is valid. A float range of 0.1 to 0.4 with no step:
d0 = 1, d = 3, Lo = 100, Hi = 400, E = 4 − 1 = 3, so the effective step is
exactly 0.003 and there are 100 steps. A float range of 0.1 to 0.3 with step
0.2: d = 1, Lo = 1, Hi = 3, E = 2 = Hi − Lo, valid (a double subtraction
0.3 − 0.1 = 0.19999999999999998 would have wrongly failed it). A float range
of 0 to 10²⁰ fails the magnitude bound (Hi = 10²² > 2⁵³). A float range of 0
to 0.00000005 with no step: d0 = 8, d = 10, E = 5, below 10^(10 − 9) = 10,
so it fails with `range too narrow; write a step`. `value = 0` is valid whenever 0 is
inside the range; whether 0 is sensible (a pack of 0 slots) is the owner's
range to forbid. NaN and infinities fail `finite`. A value need not lie on
the step grid; the first panel click snaps it to the grid (D2).
**Example:** `oxygen_tank_s`: value 420, min 120, max 1200, step 10, float,
unit `s` → all clauses hold → valid. The same value with min 500 → `value <
min` → invalid; the data error screen reads `tuning.oxygen.oxygen_tank_s:
420 is below min 500`.

### D2. Live tuning step (development panel)

The panel steps along a fixed list of *positions* P, counted from min, worked
in whole numbers scaled by 10^d so no rounding error can creep in:

`d`, `m_lo`, `m_hi`, `e`: D1's scale, Lo, Hi and E, built from the text tokens' digits as 64-bit integers (never min × S on doubles). **The grid always stays at scale d**
`S = 10^d`
`e` is the **panel step**: D1's E multiplied by `j = (((m_hi − m_lo) div E) + 99,999) div 100,000` when j > 1, else E itself; so the panel never lists more than 100,000 steps, and a range with more (worth 0 to 1,000,000 step 1 gets j = 10, panel step 10) is coarsened on the panel only. A typed value still uses D1's full step
`k_max = (m_hi − m_lo) div e` (whole-number division)
`g(k) = (m_lo + k × e) / S` for k = 0 … k_max, one exact integer (at most 2⁵³, since it lies between m_lo and m_hi) turned into a double and divided once by S
`P = [g(0), g(1), …, g(k_max)]`, followed by `max` as position k_max + 1 if `m_lo + k_max × e < m_hi`
For the nearest index only, with `r = 10^(d_v − d)` (D1's d_v; r = 1 when the value has no more decimals than d): `v` = the value at scale 10^d_v, `a = m_lo × r`, `b = e × r`, `c = (m_lo + k_max × e) × r`, `h = m_hi × r`, all bounded by D1's magnitude check
`i0 = clamp(round_half_up((v − a) / b), 0, k_max)`, with round_half_up on integers as `(2(v − a) + b) div 2b` (v − a is never negative once clamped at 0)
`i = k_max + 1` if max is an extra position and `2v ≥ c + h` (nearer to max, ties up); otherwise `i = i0`
`live_step_value = P[clamp(i + n, 0, length(P) − 1)]`

Each position is computed from min with one multiplication on whole numbers,
never by adding steps one after another, and divided by S once at the end. So
a step of 0.1 gives 0.3, not 0.30000000000000004; a float range of 0 to 1 with
no written step gets d = 2, e = 1 (effective step 0.01) and 101 distinct
positions; and the stored value, the panel and the fingerprint (D4) all see
the same double, because D1's magnitude bound keeps every scaled integer exact
in a double. No position can exceed max, because the grid stops at the last
whole step that fits in the scaled integers. The nearest index is found on
the integers too: with min 0, max 1, step 0.1 and value 0.15 (d = 1, d_v =
2, r = 10, a = 0, b = 10, v = 15), i = round_half_up(15 / 10) = 2, so n = 0
gives 0.2, built at scale 10 as 2 / 10.

`round_half_up` (used for the R3 default step) and the tie rule above both
round halves **up**, away from min. Every quantity rounded is a
non-negative difference from min (or a non-negative range), so "up" and
"away from zero" agree. This is stated because the C# default (`Math.Round`)
rounds halves to the nearest even number; the implementation uses the
integer formulas above, or `MidpointRounding.AwayFromZero` on those
non-negative quantities, never on a raw signed value (on −2.5 it would give
−3, toward min).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| value | int / float | min to max | data file / live | Current value |
| n | int | −B to +B, B = `live_step_big_multiplier` | calculated | Clicks: ±1 per click, ±B with the modifier key held |
| eff_step | int / float | 10⁻⁹ ≤ eff_step ≤ max − min | data file / R3 default | Increment (e / S) |
| min, max | int / float | as D1, min < max | data file | Safe range |
| d | int | 0 to 11 | calculated | D1's scale (d0 + 2 for a default float step); the grid's scale |
| S | int (64-bit) | 1 to 10¹¹ | calculated | 10^d |
| m_lo, m_hi, e | int (64-bit) | −2⁵³ to 2⁵³ (D1's magnitude bound) | calculated | Scaled min, max and panel step at scale d (e = E × j) |
| j | int | 1 to (m_hi − m_lo) div E | calculated | Panel coarsening factor; 1 for every range of at most 100,000 steps |
| r, v, a, b, c, h | int (64-bit) | −2⁵³ to 2⁵³ (D1's magnitude bound at d_v) | calculated | The value and the grid rescaled to D1's d_v, used only to find the nearest index |
| i0, i | int | 0 to k_max + 1 | calculated | Nearest position index (ties go up) |
| k_max | int | 1 to 100,000 | calculated | Last whole step that fits in the range; exact, since it is whole-number division (0 to 0.3 with step 0.1 gives 3, not 2) |
| P | list | 2 or more positions | calculated | The grid, plus max as its last position when max is off the grid |

**Output Range:** always one of the positions in P: within min to max, on
the grid or exactly max. Up and down are symmetric: one click up then one
click down always returns to the same position.
**Boundaries:** when `min = max` the panel is read-only and D2 is never
used. At the last position, `n > 0` returns it unchanged (not an error); at
the first, `n < 0` does the same. `n = 0` snaps an off-grid value to its
nearest position. When (max − min) is not a whole number of steps, max is an
extra last position: with min 0, max 10, step 3, P is 0, 3, 6, 9, 10, so one
click up from 9 gives 10 and one click down from 10 gives 9. For `int`, a
whole-number min and step keep every position whole, and max is whole.
Typing a value directly bypasses the grid but is still checked by D1 and the
set's constraints.
**Example:** `hunter_interval`: value 45, step 5, min 10, max 300, so P is
10, 15, … 300 (59 positions) and 45 is position 7. One click down: position 6
= 10 + 6 × 5 = 40. Ten clicks up from 295 (position 57): position
clamp(67, 0, 58) = 58 = 300.

### D3. Seconds in data to milliseconds in a clock

The `seconds_to_play_ms` formula is defined as:

`duration_ms = duration_s × 1000`

computed in double precision, with no rounding at conversion and no rounding
per tick (ADR-0003: the clock *"must accumulate tick time without rounding
each tick to whole milliseconds"*).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| duration_s | float | owner's min to max (the largest MVP value is the storm interval maximum, 4,200 s) | data file | A duration as written in data (R5: always seconds) |
| 1000 | int | — | constant | Milliseconds per second (R6 exception) |
| duration_ms | double | 0 to 4,200,000 in the MVP | calculated | The same duration on a millisecond clock |

**Output Range:** 0 to 4.2 × 10⁶ ms for MVP data; double precision is exact
for whole milliseconds up to about 9 × 10¹⁵, so no realistic play time loses
precision.
**Boundaries:** `duration_s = 0` gives 0 ms; whether a zero duration is
allowed is the owner's range. Negative durations cannot reach D3: unit `s`
requires min ≥ 0 (R5), so D1 rejects them. A duration whose seconds have no
exact binary form (3,612.7 s) gives a millisecond value a hair away from the
decimal one (3,612,700.0000000005); tests compare such values within 10⁻⁶ ms.
**Example:** a storm interval drawn as 3,612.5 s becomes 3,612,500 ms on the
storm clock.

### D4. Catalog fingerprint

The `catalog_fingerprint` formula is defined as:

`catalog_fingerprint = first_8_bytes(SHA256(canonical_bytes(rules_view)))`, read big-endian

`canonical_bytes` is a fixed byte layout, never formatted numbers, because
C# number formatting differs between Unity's Mono (editor) and IL2CPP
(player) runtimes:

1. Every **attribute** of the rules view becomes one record with three names
   and a value: the entry's id (a definition id, a tuning set id, or a
   field-limits record id such as `limits.ore`), the field or key name, and
   the attribute name (`value`, `min`, `max`, `step`, `unit`, `apply` for a
   tuning key; `min`, `max`, `step`, `unit`, `apply` for a limits record
   field; `value` for a definition field), then a one-byte type tag and the
   value. Limits records are rules data and are always fingerprinted, and so
   are layout records (R1, decided 2026-11-29). A layout's fields become
   records by the definition rule (layout id, field name, attribute `value`,
   a list of spots as tag 5 in data order), using this step's tags and byte
   rules, with every number already checked by D1 (R1); the exact field list
   is ADR-0004's, so the layout part of the golden test is provisional on
   it. An optional definition field that is absent writes **no record** (as
   a `bool`'s min, max and step), never tag 0. For a `bool`
   tuning key, the `min`, `max` and `step` records are **omitted** (no
   record at all, not tag 0). A tuning set's **`constraints`** list (R3) is
   rules data too: it is one record with the set's id, the field name
   `#constraints` (the `#` keeps it apart from every key, R3's keys being
   snake_case) and the attribute name `value`, holding a tag 5 list of tag 4
   strings, one per constraint, written `key op key` with ASCII operators
   (`<`, `<=`, `=`, `>=`, `>`) and single spaces, sorted by their bytes so the
   order they were written in does not matter; a set with no constraints has
   no such record. Constraints between fields of one definition are declared
   in the owner's schema (code, R9), not in data, and are not fingerprinted.
   `type` is not a separate attribute: a number's type is carried by its
   value tags (1 for `int`, 2 for `float`), and an enum or id definition
   field is written as tag 4.
2. Records are sorted by id, then by field or key name, then by attribute
   name, comparing the names' raw UTF-8 bytes (ordinal; ids, keys and
   attribute names are ASCII, R2 and R3) before any tag or length is added,
   so a shorter name sorts by its characters, not by its length.
3. Type tags and encodings:

   | Tag | Type | Bytes |
   |---|---|---|
   | 0 | absent (a numeric key's or limits field's `step` not written) | nothing |
   | 1 | int | 8-byte little-endian two's complement |
   | 2 | double | the 8 bytes of its IEEE 754 bit pattern, little-endian, with −0 written as +0 (NaN cannot occur, D1) |
   | 3 | bool | one byte, 0 or 1 |
   | 4 | string (ids, and enum values such as `unit` and `apply` written as their ASCII names) | 4-byte little-endian length, then UTF-8 bytes |
   | 5 | list | 4-byte little-endian count, then each item in the order written in data (list order can carry meaning); an item that is a pair such as a recipe input `{id, count}` is written as its parts in declared order, each with its own tag |

   Names (id, key, attribute) are written as tag 4 strings. A
   record-typed field outside a list (R9) is written as its parts in declared
   order, each with its own tag, exactly as a record inside a list is. All
   multi-byte integers are written byte by byte with explicit shifts
   (`(byte)(x >> 8·i)`), never through `BitConverter`, whose byte order
   follows the machine.
4. `apply` is always written as its value in use, so an `apply` left at its
   default and one written as `live` give the same bytes; an absent `step`
   is written as tag 0, not as its effective step. The value in use, min,
   max, step, unit and apply are each an attribute, so a change to a range
   (a tuning range or a limits record's range) or to a set's constraints
   also changes the fingerprint.
   Rationale, provisional and owner are not rules and are excluded, as are
   all display data, schema author defaults (R9) and development settings
   (R11).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| rules_view | catalog | — | calculated | Every definition, tuning value, field-limits record and layout record in the rules view (R8); display data is excluded, since a different icon cannot desync a game |
| canonical_bytes | function | — | constant | The byte layout above |
| SHA256 | function | — | constant | The standard SHA-256 hash; only the first 8 bytes are kept. A small managed implementation in the engine-free data assembly is preferred, so no runtime lookup can be stripped from an IL2CPP player (ADR-0004) |

**Output Range:** a 64-bit value, shown as 16 lowercase hexadecimal
characters (for example `3f9a0c11d2e47b80`). Two catalogs with the same rules
data always give the same fingerprint, on every machine, in the editor and in
every build, because no step depends on culture, formatting or runtime.
**Boundaries:** an empty rules view still has a fingerprint (that of zero
bytes), though an empty catalog fails validation for missing keys first. A
change to any single value, range, id or reference changes the fingerprint; a
change to display data, rationale or the provisional flag alone does not. The
order in which entries appear in the data files does not change it (step 2
sorts them). Live tuning (R12) changes it; the panel marks it `modified`
only while it differs from revision 1's. The
fingerprint detects mismatched data; it is not a security measure, and 64
bits are ample for that.
**Example:** changing `tuning.oxygen.oxygen_tank_s` from 420 to 430 changes
the 8 value bytes of one record and so the whole fingerprint; changing the
oxygen canister's icon does not. A golden test fixes the expected canonical
bytes (committed as hex, written by hand from this layout) and the expected
fingerprint of a small committed fixture catalog, so the first implementation
is checked against the specification, not only against itself (Acceptance
Criteria).

## Edge Cases

Found by walking R1 to R14 and D1 to D4 (systems-designer lens), then checked
against ADR-0001 to ADR-0003.

**Ids and definitions**

- **If two definitions have the same id string**: validation fails (R9 check
  2), listing both data assets. Neither wins. (Two definitions of different
  kinds can never collide, since the kind is the id's first segment.)
- **If one id is badly formed and other definitions refer to it**: it is
  reported once, as badly formed (check 2); the references to it are not
  reported again as missing (R9 check order).
- **If an id differs from another only by letter case or a trailing space**:
  the badly formed one fails R2 (uppercase and spaces are not allowed), so the
  pair can never both load.
- **If a definition uses an id on the retired list**: validation fails with
  `id <x> was retired in <build>; ids are never reused`. The fix is a new id.
- **If a definition refers to an id that does not exist, or to one of the wrong
  kind** (a recipe whose output is `piece.wall.stick`, if recipes may only make
  items): validation fails, naming the referring definition and field.
- **If a definition refers to a retired id**: validation fails the same way; a
  retired id exists only in the retired list, not as content.
- **If a definition is deleted from data without a migration while saves can
  hold it**: the game still starts (the catalog is valid on its own), and Save
  & Load meets an unknown id when loading. This system only answers "unknown";
  Save & Load's design doc decides the outcome. To make this rare, the data
  validation test also fails when an id that existed in the previous released
  build's catalog is neither present nor on the retired list.

**Tuning values**

- **If a value lies outside its range, or min > max, or a number is NaN or
  infinite**: D1 fails, validation fails, the game does not start. No clamp.
- **If a value is exactly at min or max**: valid.
- **If min = max**: valid and pinned; a `step` on it fails D1; the panel shows
  it read-only.
- **If an owning system declares a key that is missing from its set**:
  validation fails (`tuning.storms is missing interval_min_s`). There is no
  default value in code to fall back on.
- **If a set holds a key its owner does not declare** (a typo such as
  `oxygen_secs`): validation fails. The commonest data bug is a misspelt key
  silently leaving the real value unchanged.
- **If a `share` value has a range reaching outside 0 to 1**: D1 fails.
- **If an `int` value, min, max or step has a fraction** (2.5): check 4
  (type) fails, for a tuning value or a definition field alike.
- **If a float range is too narrow for its default step** (narrower than
  10⁻⁷ with no step written): D1 fails with `range too narrow; write a step`.
- **If a range is too large for exact scaled integers** (a float range of 0
  to 10²⁰): D1's magnitude bound fails with `magnitude too large`; the
  scaled integer is built with checked arithmetic, so it never wraps.
- **If a value has more decimals than its range and step** (min 0, max 10⁸,
  step 1, value 3.14159265359): the comparison runs at the value's scale,
  and if that pushes a scaled integer past 2⁵³ D1 fails with `too many
  decimals for this range` rather than comparing a wrapped number.
- **If a range has more than 100,000 steps** (worth 0 to 1,000,000 credits,
  step 1): the data is valid; the panel coarsens its grid (D2, panel step
  10 here) and a typed value keeps the full step.
- **If a layout number is NaN, infinite or outside its place's bounds**:
  check 8 fails, naming the layout and the field (R1); the game does not
  start.
- **If a definition field has no limits entry, or a definition writes its own
  `min`**: check 6 for the missing limits entry; check 4 for the extra field.
  A definition field above its limits max fails check 8, naming the
  definition and the field.
- **If a constraint is malformed** (an unknown key, `=` between floats, keys
  of different units): one check-9a record; it is not also checked at 9b.
- **If a rule spans two sets or two systems**: it is not data; the owner
  writes it as a CI test that reads the loaded catalog (R3). The runtime
  catalog never warns: it passes or fails.
- **If an `int` value has no step and a small range** (pack slots 0 to 16):
  the effective step is 1, never a fraction (R3).
- **If a unit does not suit the type or sign** (a `share` declared `int`, a
  `bool` with a range, a `count` with min −1, a `multiplier` with min 0):
  D1 fails (R5 table).
- **If two values break a constraint of their set** (walk speed 7 with sprint
  speed 6, when the set says `walk_speed ≤ sprint_speed`): validation fails
  (R9 check 9b), naming both keys. The same holds inside a definition (a
  creature with `see_m` 30 and `leash_m` 20): one 9b record naming the
  definition and both fields. A live change that would break it is
  refused like an out-of-range value.
- **If a value is still `provisional` in a release-candidate build**:
  validation fails (R9 check 10). Development builds allow it.

**Loading and order**

- **If a data asset cannot be read at all** (missing, corrupt): it is recorded
  as a validation failure naming the asset, so the player sees one error
  screen with every problem, not a crash.
- **If Addressables cannot initialise**: the catalog still loads and the game
  still starts, since neither the catalog nor the error screen goes through
  Addressables (R11); only display assets (icons, meshes, sounds) are missing,
  and that is the display systems' edge case.
- **If Play Mode starts in the valley scene** (not the start-up scene): the
  valley's objects run `Awake` and `Start` before the bootstrap scene has
  loaded; they read no tuning then, register with the start-up object, and
  are handed their values at Ready (R8). If Play Mode starts in the bootstrap
  scene itself, no second copy is loaded (R11).
- **If a later scene loads in Single mode** (valley to asteroid): the
  catalog's owner and the data error screen live in `DontDestroyOnLoad`, so
  the catalog stays Ready (R11).
- **If anything asks for the catalog before it is Ready** (a save load, a
  session start): this is a programming error. In every build the call is
  refused with an error naming the caller; the start-up order (States and
  Transitions) is covered by an acceptance test so it cannot ship.
- **If validation fails in a release build** (it should already have failed in
  CI): the same data error screen, with the fingerprint and the list, and a
  line asking the player to verify the game files. The save is never opened,
  so it cannot be harmed.

**Live tuning (development builds)**

- **If a live change is requested during a waited save, a scene load
  (Launching Run or Ending Run) or a run**: it is queued and applied at the
  next Simulation tick in At Home or In Run like any other (R12). In Starting,
  Loading, Resolving and Stopping it is refused with Not now (Session &
  Authority, R5). A pending waited write (ADR-0003) holds the clock but not tuning; the
  change only affects how future ticks compute. The save being written holds
  no tuning and no revision, so it is the same whichever revision is current.
- **If several live changes arrive in one tick**: each is checked against the
  revision built from the requests accepted before it; refused ones do not
  count; the accepted ones become one revision, and among accepted changes to
  the same key the later wins (R12). If all are refused, the revision does
  not change.
- **If a held `next_run` change no longer fits when its moment comes** (walk
  → 7 queued `next_run`, then sprint → 6 applied `live`): at the run launch
  or return home it is re-checked and refused with a check-9b record (R12
  step 4).
- **If two `next_run` keys joined by a constraint are changed together**
  (walk 5, sprint 6, `walk_speed ≤ sprint_speed`, both `next_run`; "sprint →
  8" then "walk → 7"): each request is checked against the catalog with the
  held changes in place, so both are held, and at launch they apply in order
  as one revision (R12 step 4).
- **If a reset would break a constraint for a moment** (sprint `live` back to
  6 while walk, `next_run`, still holds an applied 7): the `live` keys wait
  and revert together with the `next_run` key at the next run launch or
  return home; a reset is never refused (R12 step 7).
- **If a join is accepted while a `next_run` change is held**: the held change
  is discarded and the discard logged.
- **If the designer resets a set with keys of mixed `apply`**: `live` keys
  revert at the next tick, `next_run` keys at the next run launch or return
  home, `restart` keys just drop their pending mark (R12 step 7).
- **If a save is loaded inside a session that has live changes**: the live
  values stay; the save never carried tuning, so nothing is restored over them.
- **If a live change alters the storm interval or strength rules**: the next
  storm already scheduled keeps its time and strength (they are saved,
  ADR-0003); the new values apply from the storm after it.
- **If a live change hits something already under way** (a creature halfway
  through a windup, an ore 80% drilled when its toughness drops, a storm
  already forecast): **an action already started keeps the values it started
  with**, and the new value applies from the next action (the next windup,
  the next ore, the storm after the forecast one). This holds for tuning
  values and definition fields alike, unless the owning design doc states a
  different rule for that value. A storm strength's fields can never be
  `live` (R1), so the storm the console forecasts is the storm that arrives.
- **If a definition is changed live and then the session wants a co-op
  join**: the designer resets that definition or its kind (R12 step 7);
  once every change is reset, the fingerprint equals revision 1's again and
  joins are accepted.
- **If a live change lowers a `live` limit below what is in use** (a capacity
  or count the owner marked `live`, now set under the amount currently held,
  including a definition field such as `stack_max`):
  this system applies the value; what happens to the excess is the owning
  system's edge case, and if a save can then hold the excess, R14's overflow
  rule applies (never a silent clamp). Owning design docs must say
  what their rules do when a value changes mid-session, or set the value's
  `apply` field (R3) to `next_run` (applied at the next run launch or return
  home) or `restart` (shown pending on the panel, never applied in the
  session).
- **If a second player joins a session with live changes** (Tier 2a): live
  tuning is disabled once more than one player is in the session, and a session
  whose current fingerprint differs from revision 1's refuses joins, since the
  fingerprints no longer match. A session whose changes were all reset to the
  loaded values has revision 1's fingerprint again and accepts joins.
- **If two live changes are each valid alone but break a constraint
  together** (walk 5 and sprint 6, then "sprint → 5" and "walk → 6" in one
  tick): "walk → 6" is checked against the revision holding the accepted
  "sprint → 5" (R12), so it is refused with the constraint's reason and
  "sprint → 5" applies. With "sprint → 8", "walk → 7", "sprint → 6", the
  third is refused (walk 7 > sprint 6) and walk 7, sprint 8 apply.
- **If the designer keeps one value whose constraint partner was changed only
  live**: "keep" refuses, naming the constraint, and offers "keep set" (R12
  step 6). If a schema changed since start-up so the kept data would now
  fail any other check, "keep" refuses with those records too (it runs the
  full R9).
- **If the game is paused, or a save wait holds the tick, when a live change
  is made**: it waits in the queue, the panel shows "queued (paused)", and it
  applies on the first tick after.
- **If a live change alters a value read on the player's own machine** (walk
  speed, look sensitivity): Player Controller and Input pick it up at the
  start of their first update after it is published (R10).
- **If the designer changes a value live and then quits without "keep"**: the
  value reverts on the next start. Nothing live is ever in the save.

**Degenerate strategies**

- **A player editing game data to give themselves gear or slow the storms**:
  release builds offer no supported way, since they read no data from outside
  their own build content (R11). Editing the installed build's own files (for
  example local Addressables bundles or packed assets) is possible and is
  outside what this system defends; anti-cheat for co-op is the security
  audit's (before Tier 2a).
- No in-game loop can change a tuning value, so no player strategy can produce
  unbounded gain through this system.

## Dependencies

### Upstream (this system depends on)

None among game systems; it is the first system in the design order.

Constraints it must respect, from accepted ADRs:

| Source | Constraint |
|---|---|
| ADR-0001 | The Simulation receives tuning as plain values passed in and never reads an asset itself; the Authority layer loads data assets and hands values over; every tuning value comes from a data asset; Presentation never contains a rule |
| ADR-0002 | Content is referenced in saves by stable string id; an id is never reused; renames go through migrations; migrations are pure functions on the save document |
| ADR-0003 | The storm interval range and strength rules, and the play-time note interval, are tuning data; the next storm already scheduled is saved and keeps its time and strength across a tuning change |

Engine: Unity's data asset and asset loading facilities. The exact format
(ScriptableObject assets, text files, or both) and the asset loading code are
implementation choices for a new ADR (ADR-0004, see Open Questions). Whether
the catalog loads through Addressables (it does not, R11) and the fingerprint
hash (SHA-256, D4) are already decided here. No engine reference module covers this
domain (`docs/engine-reference/unity/modules/` has no core or scripting file),
so feasibility was not checked against the pinned engine; the ADR must verify
the chosen APIs for Unity 6.3.

This document already fixes some constraints that ADR-0004 must respect: the
catalog is read once into immutable plain values and authoring assets are
never written at run time except by "keep" (R8); the catalog and the error
screen load through the bootstrap scene, without Addressables or `Resources`
(R11); the fingerprint is SHA-256 over bytes, not formatted numbers, written
with explicit shifts (D4); numbers are parsed from text tokens into exact
scaled integers (D1); the retired and released ids lists are committed text
files (R14); the catalog is never static (R8). ADR-0004 must also decide:

- **SHA-256 under IL2CPP.** `SHA256.Create()` finds its class by name at run
  time, which managed code stripping can break. Preferred: a small managed
  SHA-256 in the engine-free data assembly (deterministic, no `link.xml`);
  otherwise construct `SHA256Managed` directly. AC24 proves it in the IL2CPP
  player. (Exact stripping behaviour in 6.3 is unverified.)

- **Assemblies.** The intended split is three assemblies: plain data types
  (definitions, tuning records) with no engine references; the Simulation,
  referencing only the data assembly; and the loader and catalog, which may
  reference the engine. The compiler then enforces R10. The ADR rules whether
  the Simulation may use engine value types such as `Vector3` or `Mathf`; if it
  may, the architecture test (Acceptance Criteria 29) bans `UnityEngine.Object` types instead of
  all engine references. The tuning panel and the code that builds and sends
  live tuning requests go in their own assembly whose Define Constraints are
  `UNITY_EDITOR || DEVELOPMENT_BUILD`, so a release build check (AC42) is
  "that assembly is absent and the release scripts still compile". The
  change queue itself is Session & Authority's request queue, which ships in
  every build; it exposes an interface for live requests that only the gated
  assembly implements or calls, so references point from the gated assembly
  to the core, never back (R11). Test assemblies that touch the gated
  assembly carry the same Define Constraints. "Keep" goes in an editor-only
  assembly. (Whether Define Constraints accept `||` on 6.3 is unverified;
  the ADR checks it.)
- **Layout baking.** Who bakes a layout record from its authored scene and
  when (for example on scene save), and the CI check that re-bakes every
  layout and fails when a committed bake differs from its scene, so a moved
  rock cannot ship with a stale layout; the field list and encoding of each
  layout (D4's byte rules, R1's units and 3-decimal limit).
- **Parser.** Unity's own serialisation and `JsonUtility` silently ignore
  unknown fields and fill in missing ones, which would defeat R9 checks 4 and
  6. The chosen format must hold tuning sets as lists of key and value records
  (not one typed field per value), read by a parser that reports unknown and
  missing fields.
  The practical result is likely text assets read by a custom parser, which
  must read numbers with the invariant culture so a player on a German locale
  reads "0.35" correctly.
- **Start-up.** The awaited start-up step that gates `StartSolo()` and
  `LoadAndWait()` on Ready through the catalog guard (States and
  Transitions), inside the bootstrap fixed by R11
  (`RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` loading the bootstrap
  scene additively, its roots in `DontDestroyOnLoad`, a double-load guard,
  statics reset at `SubsystemRegistration`), with domain reload on or off
  (R8); and the registration interface through which scene objects are
  handed their values at Ready (R8). The queued additive load is long-standing
  Unity behaviour; the ADR verifies it on 6.3.
- **Editor checks per format.** The save-time check (R8) for the chosen
  format: a ScriptableObject save callback, or a text-asset import callback.
- **Build gating and manifest.** Live tuning is gated by
  `#if UNITY_EDITOR || DEVELOPMENT_BUILD` plus a development setting outside
  the catalog (R11); how the release-candidate check runs before the build
  (R9 check 10: an `IPreprocessBuildWithReport` callback, or the release
  script before `BuildPlayer`, failing with `BuildFailedException`); **how a
  release-candidate build is recognised** (preferably a scripting define set
  only in the release build profile; per-profile defines are unverified for
  6.3); and how the data asset list is generated and checked in CI (R11),
  including that the bootstrap scene is in every build profile's scene list.
- **Slimming this document.** Once ADR-0004 exists, the implementation detail
  that has grown here moves to it, leaving rule-level statements: D1's and
  D2's scaled-integer mechanics, D4's byte layout, R11's bootstrap hook, R14's
  file formats, and the criteria that test them (23, 24, 28, 29, 33, 42, 43,
  48, 50). The starting-values table moves to the entity registry. Reviewers
  found the size itself slows reviews (fourth review).
- **Development-only storm reschedule.** Whether the development panel gets
  a "reschedule next storm from current values" action, so a storm tuning
  change can be felt without waiting up to 70 minutes (Edge Cases).

### Downstream (systems that depend on this one)

Every Simulation system is built from this system's data. Hard means the
dependent cannot run without it.

| System | Hard / soft | Interface | Design doc |
|---|---|---|---|
| Session & Authority (2) | Hard | Loads the catalog, builds systems from it (R10), live tuning through its request queue (R12), fingerprint check (R13); `tuning.session_and_authority` | [session-and-authority.md](session-and-authority.md) (approved) |
| Input (3) | Hard | `tuning.input`, read every frame on each player's machine (R10); it holds `stick_deadzone`, `max_steps_per_frame`, `busy_cue_interval_s`, `hold_release_grace_s` (0.1 s) and `arm_min_gap_s` (0.25 s, 0.1 to 1.0; never below `hold_release_grace_s`, a set constraint) | [input.md](input.md) (approved) |
| Ore & Item Economy (4) | Hard | `ore`, `material`, `item` definitions; the four holdable fields on `tool` and `gear` (R2); `limits.holdable`, `limits.ore` (R1); `tuning.ore_and_item_economy` | [ore-and-item-economy.md](ore-and-item-economy.md) (approved) |
| Home Valley (5) | Hard | `gatherable` definitions; `tuning.home_valley`; its layout record (R1, kind `layout`) | [home-valley.md](home-valley.md) (designed) |
| Player Controller (6) | Hard | `tuning.player_controller`, read on every peer | [player-controller.md](player-controller.md) (approved) |
| Save & Load (7) | Hard | Id lookup and retired list; `tuning.save_and_load` (play-time note interval) | [save-and-load.md](save-and-load.md) (designed) |
| Pack (8) | Hard | `tuning.pack` (owns `full_pack_slow` and `full_pack_walk_slow`, passed to Player Controller, R4, `drop_regrab_s` and `drop_regrab_cone_deg`); Pack's escape and walk checks (its F4 to F6) span sets (Pack's and Player Controller's), so they are Pack's own CI tests reading the loaded catalog, never runtime warnings (R3; open conflict below) | [pack.md](pack.md) (designed) |
| Tools & Gear (9) | Hard | `tool`, `gear` definitions; `tuning.tools_and_gear` | [tools-and-gear.md](tools-and-gear.md) (designed) |
| Gathering, Building, Stash, Crafting, Storms (10 to 14) | Hard | Their definitions (`recipe`, `piece`, `storm`) and tuning sets | Approved. Their systems-index rows list Game Data & Tuning (Depends On re-derived 2026-11-30 from each doc's Hard upstream rows) |
| Asteroid World (16) | Hard | `zone` definitions; `tuning.asteroid_world`; `tuning.navigation` (ADR-0011 D9, 2026-12-01); its layout record (R1, kind `layout`) | [asteroid-world.md](asteroid-world.md) (designed) |
| Health & Damage (17) | Hard | `tuning.health_and_damage` | [health-and-damage.md](health-and-damage.md) (designed) |
| Perception (18) | Hard | `tuning.perception` | [perception.md](perception.md) (designed) |
| Oxygen, Creature AI, Mining, Run Flow, Hunter Escalation (19 to 23) | Hard | Their definitions (`creature`) and tuning sets | Approved; listed in their index rows since 2026-11-30 |
| Ship & Destination Map, Farming (30, 31) | Hard | `dest`, `upgrade` definitions; Farming's `item.seed.*`, `item.crop.*`, `item.meal.*` content; their tuning sets | Designed (Alpha) |
| Stealth & Guard AI, Melee Combat & Bosses, Market & Trading (33 to 35) | Hard | `creature.guard.*` and `good` content; `boss` definitions; their tuning sets | Designed (Full Vision) |
| Home HUD & Panels (15) | Hard | Display view by id | Approved; its index row lists Game Data & Tuning |
| Run HUD, Visual Feedback & Lighting, Audio, Menus & Settings, First-Run Guidance, Accessibility & Options (24 to 29) | Soft | Display view by id; they work with placeholder names and icons | Designed |
| Co-op Sessions (32) | Hard | Fingerprint comparison on join (R13) | Not started |

**Bidirectional check.** Since 2026-11-30 the systems index lists Game Data &
Tuning in every MVP row whose design doc has a Hard upstream row for it (rows
2 to 23; Run HUD's link is Soft), which matches the table.
Checked 2026-11-29: every written design doc except Mining, Stash, Market &
Trading, Melee Combat & Bosses, Audio and Visual Feedback & Lighting names
Game Data & Tuning. The four Simulation docs among them (Mining, Stash, Market
& Trading, Melee Combat & Bosses) should add it to their upstream
dependencies at their next revision (Open conflicts below); for Audio and
Visual Feedback & Lighting the display view is a soft dependency.
**Every Simulation system depends on Game Data & Tuning implicitly**, and since
2026-11-30 the systems index lists it for every MVP Simulation system (its
Depends On column is each doc's Hard upstream rows). Each design doc not yet written must list Game Data & Tuning
under its upstream dependencies when written.

### Open conflicts flagged to owners

Revisions 3 and 4 changed rules that written design docs already use. This
document does not edit theirs; each owner reconciles at its next revision.
All of revision 3's rows were still open on 2026-11-29; rows marked Reconciled were applied in the owners' docs the same day.

| Owner | Conflict |
|---|---|
| Player Controller | **Reconciled 2026-11-29.** Angles are now `deg` and turn rates `deg_per_s` (R5), accelerations `m_per_s2`; `look_sens` is `deg_per_px`, and `slope_limit_rad` and `fov_vertical_rad` became `slope_limit_deg` and `fov_vertical_deg` (checked 2026-11-29 in its Tuning Knobs) |
| Home Valley | **Reconciled 2026-11-29 (round 2):** `rebuild_margin` is a `multiplier` 1.25 and the onboarding share and regrow jitter are `share`s, each turned into an integer inside F3, F5 and F6; every `apply` is `live`, `next_run` or `restart`; spot ids are `layout.valley.spot.*`; its R7 names its `limits.layout` entries. F4's gathering-time warning is still written as a validation warning. Was: Open (checked 2026-11-29): `rebuild_margin` became `rebuild_margin_pct`, an `int` with unit `percent`, which R5 does not have ("never percent"): it fails check 7 once data exists. Use a `multiplier` (1.25; its rounding can stay exact on D1's scaled integers). Its `apply` reads "restart (validation)"; `apply` is only `live`, `next_run` or `restart`. Its checks across systems and its warning tier become owner CI tests (R3). Its layout record is R1's class: spot ids such as `valley.spot.rock.07` (its Detailed Rules) become `layout.valley.spot.*`, and its layout numbers need a `limits.layout` entry (R1) |
| Asteroid World, Gathering, Ship & Destination Map, Stealth & Guard AI | Their layout records are R1's class (decided 2026-11-29, Open Question 10) |
| Save & Load | **Reconciled 2026-11-29.** `size_budget_kb` is a test budget, not tuning (R1). The retry-product constraint becomes a CI test (or ranges chosen so it always holds). A fingerprint in `writtenBy` is fine as a diagnostic (R12 step 6) |
| Input | `look_sens` takes the unit `deg_per_px` (R5); Input says Player Controller owns `look_sens`, so the unit is Player Controller's to change (row above) |
| Farming, Crafting | **Reconciled 2026-11-29.** Seeds, crops and meals are `item` content, so their ids become `item.seed.*`, `item.crop.*`, `item.meal.*` (R2: the first segment is the kind; `seed.rootbulb` with `kind: item` fails check 2). Save & Load's version 2 farm fields name them, so the rename lands before any save holds them |
| Stealth & Guard AI | **Reconciled 2026-11-29.** Wardens are `creature.guard.*`, not a `guard` kind (R2); heist goods are `good` (R2) |
| Ore & Item Economy, Melee Combat & Bosses, Ship & Destination Map | **Reconciled 2026-11-29.** Confirm `good` (now a holdable kind, so `limits.holdable` and container `accepts` sets cover it), `boss`, `dest` and `upgrade` against R2 |
| Storms | **Reconciled 2026-11-29.** Its interval conversion rounds to whole milliseconds (`round(1000 × …)`); D3 forbids rounding at conversion |
| Mining, Stash, Market & Trading, Melee Combat & Bosses | **Reconciled 2026-11-29.** Name Game Data & Tuning as an upstream dependency |
| Pack | **Reconciled 2026-11-29 (round 2):** F4 to F6 are Pack's own CI tests. Was: Open (fifth review): its F4 to F6 checks are still written as validation warnings (pack.md, its checks and warnings sections). They span Pack's and Player Controller's sets, so they become Pack's CI tests reading the loaded catalog (R3); the runtime catalog has no warning tier |
| Building, Crafting | **Reconciled 2026-11-29 (round 2):** Building's R6 and F4 refund what was actually paid; Crafting has no refund. Was: Open (fifth review): piece costs and recipe counts are now live in development builds (R12). A refund must return what was actually spent, not the cost in force at refund time, or the cost fields are marked `next_run` in their limits records |
| Ore & Item Economy, Save & Load | Reconciled 2026-11-29: `limits.holdable` and `limits.ore` state an `apply` per field (`stack_max` `restart`); the overflow rule for a lowered `stack_max` or capacity is decided (R14: Save & Load splits the stack at load and the extra goes to salvage, Open Question 12). Was: Open (fifth review): every holdable field in `limits.holdable` needs a required `apply` (R1); `stack_max` is recommended `restart`. Lowering `stack_max` or a container capacity (live then kept, or in a patch) needs an overflow rule agreed with Save & Load, never a silent clamp (R14) |
| Every kind's owner | **Reconciled 2026-11-29 (round 2):** each kind's owner states an `apply` per field (a column in its limits or definition table, or one line naming the rule); `limits.storm` has no `live` field; Mining, Creature AI and Storms state that an action already started keeps its start values. Was: Open (fifth review): every field of every `limits.<kind>` record needs a required `apply` (R1); Storms' `limits.storm` fields may not be `live`; owners whose definitions are live now state any exception to "an action already started keeps its start values" (Edge Cases) |

## Tuning Knobs

### This system's own settings

This system owns **no gameplay knob**: nothing here changes how the game plays.
Its one data value forms the set `tuning.game_data`, in the R3 record shape:

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high |
|---|---|---|---|---|---|---|---|---|---|
| `live_step_big_multiplier` | int | 10 (the B of D2) | 2 | 50 | 1 | `count` | `live` | Big steps hardly bigger than small ones | One click jumps across most of a range |

Owner: Game Data & Tuning. Rationale: matches the prototype panel's ×10
modifier. Not provisional. It is harmless in a release build, where no panel
exists.

Two former entries are **not game data** (R1) and left the catalog in
revision 3:

- **Live tuning switch**: a build and development setting. Compiled in only
  with `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, plus a development-settings
  toggle kept outside the catalog (default on), never fingerprinted (R11).
- **Catalog load budget**: a test budget of **0.5 s**, stated in Game Feel
  and measured by AC33; not in any tuning set.

### The knob convention every design doc follows

Every other design doc's Tuning Knobs section lists its values in the R3
record shape: key, type, value, min, max, step, unit, apply, rationale, and
whether it is still provisional, plus any constraints between its keys.
Numbers that describe one thing go on that thing's definitions instead
(R1), and their ranges go in the kind's field-limits record `limits.<kind>`
(or `limits.holdable` for `stack_max`, `worth`, `tier`), listed in a separate
table of field, type, min, max, step and unit, with no value (author defaults
are schema hints). Each tuning list **is** that system's tuning set
`tuning.<system>`; this document does not repeat them. A knob owned by one
system is never duplicated in another's set (R4). Constraints listed are
within one set or one definition only; a rule across sets or systems is
listed as an owner CI test, not a constraint (R3). Performance and test
budgets are listed with their test, not as knobs (R1).

### Starting values waiting for their owners

The browser prototype's `config.js` holds about 75 tuned values, two of them
retuned in the passed tension retest (round 2). They are the starting point
for the owners' sets, carried over as `provisional: true` with the rationale
"browser prototype, retest round 2 (2026-11-27)" until each owner's design doc
sets them. The prototype's ranges become each value's min and max unless the
owner changes them. They are listed by owner here so no number is lost;
the values themselves stay in `prototypes/star-haul/config.js` until moved.
Where R1 says a number belongs on a definition, the "Lands as" column says so.

| Owning system | Prototype values (key: value) | Lands as |
|---|---|---|
| Player Controller | walk_speed 3.8 m_per_s, sprint_speed 6.2 m_per_s, look_sens about 0.126 deg_per_px (converted from the prototype's 0.0022 rad/px), key_turn about 108.9 deg_per_s (converted from 1.9 rad/s) | `tuning.player_controller`, with constraint `walk_speed ≤ sprint_speed`; converted numbers are rounded by the owner when set |
| Pack | **Set by its design doc** (2026-11-28): pack_slots 16, `full_pack_slow` **0.5** share (the sprint slow, raised from the prototype's 0.35 by Pack F5; Pack owns it, R4; passed to Player Controller); added 2026-11-29: `full_pack_walk_slow` **0.3** share (the walk slow, also passed to Player Controller), `drop_regrab_s` **3.0** s and `drop_regrab_cone_deg` **5** deg. Pack's checks (F4 to F6) are its own CI tests across sets, not runtime warnings (R3). Source of truth: `design/gdd/pack.md` | `tuning.pack` |
| Oxygen | **Set by its design doc** (2026-11-28): `oxygen_tank_s` 420 s (was `oxygen_tank_s`), `sprint_oxygen_mult` 2.4, `oxygen_low` **0.40** share (raised from the prototype's 0.3, then from 0.35 by Oxygen's 2026-11-29 review, Oxygen F4), `low_margin_s` **25** s (added 2026-11-29, Oxygen F4), `suffocate_hp_per_s` 12 (was `suffocate_dps`; max 16, Health & Damage F3), `canister_refill` 0.45 share, `canister_carry` 2, `canister_use_s` 0.8 s. Source of truth: `design/gdd/oxygen.md` | `tuning.oxygen` |
| Health & Damage | max_health 100 hp | `tuning.health_and_damage` |
| Mining | `mine_range_m` 3.6 m (the registry's key name) | `tuning.mining` |
| Tools & Gear | drill_power 1, drill2_power 2 | fields of the `tool.drill.*` definitions |
| Ore & Item Economy | **Set by its design doc** (2026-11-28): six ores with `worth` and `toughness` fields replace the prototype's four `tough_*` and `value_*` values. Source of truth: `design/gdd/ore-and-item-economy.md` R2 and `design/registry/entities.yaml` | fields of the `ore.*` definitions |
| Crafting | drill2_* (8, 5, 2 pieces), canister_* (4, 1 pieces) | inputs of `recipe.*` definitions |
| Perception | hear_radius 26 m, drill_noise 1.0, break_noise 1.6, sprint_noise 1.2, noise_decay 0.4, wake_noise 6; added by its design doc (2026-11-29): `chest_height_m` 1.2 m, `stir_hysteresis` 0.05 share, `skip_cap` 0.95 share; the `senses` block gains `eye_height_m` (on the `creature.*` definitions) | `tuning.perception` (Perception owns them, R4; passed to Creature AI) |
| Creature AI | burrower_* (speed 4.4 m_per_s, bite 22 hp, windup 0.8 s, cooldown 1.5 s, reach 2.3 m, chase_time 16 s, leash 55 m, aggro 6 m, see 10 m, roam 9 m, roam_speed 1.3 m_per_s), spitter_* (see_m 0, aggro_m 11 m, range 30 m, interval 2.8 s, flight 1.7 s, splash 3.0 m, damage 18 hp) | fields of the `creature.burrower` and `creature.spitter` definitions, ranges in `limits.creature` (the definition schema may carry constraints such as `see_m ≤ leash_m`, checked at 9b) |
| Creature AI, Perception | **Set by their design docs** (2026-11-28): `sight_alert` 3 is Perception's (`tuning.perception`); `stun_drill_s` 0.4 s (was 0.45, Creature AI review 2026-11-29), `stun_s` 2.6 s and `stuns_to_flee` 2 are fields of the `creature.*` definitions (Creature AI R1), not `tuning.creature_ai` | `tuning.perception`; `creature.*` fields |
| Hunter Escalation | **Set by its design doc** (2026-11-28): `hunter_first_s` 90 s, `hunter_interval_s` 45 s, `speed_step` 0.1, `bite_step` 0.15 (was 0.3, Hunter Escalation review 2026-11-29; capped at `scale_cap_level` 3), `rise_dist_m` 24 m, `rise_s` 1.6 s, `hunter_pool` 8. Source of truth: `design/gdd/hunter-escalation.md` | `tuning.hunter_escalation` |
| Run Flow | safe_radius 34 m (Run Flow owns it, R4; passed to Asteroid World) | `tuning.run_flow` |
| Asteroid World (navigation) | **Set by ADR-0011 D9** (2026-12-01, designer confirmed its choices; not from the prototype): `path_corners_max` 64, `path_requests_per_tick_max` 6 (`live`), `from_snap_m` 0.75 m, `target_snap_m` 1.0 m, `ground_snap_m` 0.75 m, `fact_reuse_m` 0.5 m, `refusal_queries_per_tick_max` 4 (`live`), `safe_stripe_width_m` 1.0; the rest `restart`. Ranges (min, max, step) set 2026-12-03 in Asteroid World's Tuning Knobs | `tuning.navigation` (Asteroid World's Tuning Knobs) |
| Storms | interval 3,000 to 4,200 s (concept and ADR-0003, not from the prototype); strength rules open | `tuning.storms` (interval_min_s, interval_max_s, constraint `interval_min_s ≤ interval_max_s`); strength levels as `storm.*` definitions |
| Save & Load | play-time note interval about 30 s (ADR-0003) | `tuning.save_and_load` |
| Building | "a rock-and-stick shelter falls after 2 storms if not repaired" (concept) | condition values in `tuning.building`, or fields of `piece.*` definitions if they differ per piece |

Audio volume (`volume` in the prototype) is a player setting, not tuning: it
belongs to Menus & Settings and is never game data (R1).

## Visual/Audio Requirements

Optional for a `Core` system, and this one has no player-facing visuals or
sound of its own. The display view (R7, R8) carries every other system's names,
icons, meshes and sound references keyed by id; what those look and sound like
is the owning system's and the art bible's. Two screens below are
utilitarian: the data error screen uses the game's standard UI font and
colours at readable size, with no art; the development tuning panel is a
debug overlay and never appears in a release build. No asset spec is needed
for this system.

## Game Feel

Optional for a `Core` system. The feel this system owns is the designer's
tuning loop, not the player's:

- **A live change is felt on the next tick.** A valid change from the panel
  takes effect at the start of the next Simulation tick (R12): at Session &
  Authority's default 30 ticks per second, within about 33 ms of letting go of
  the button. Values read on the player's machine (walk speed, look
  sensitivity) change on the reader's first update after the revision is
  published. While the game is
  paused (including auto-pause when focus moves to the editor) the panel shows
  the change as "queued (paused)" rather than appearing to do nothing.
- **Keeping a value is one action.** The editor's "keep" writes the current
  live value back into its data asset in one step; no copying numbers by hand
  from the panel into an asset.
- **Start-up stays quick.** Loading and validating the catalog fits within a
  test budget of 0.5 s at MVP content size (AC33). The budget is not game
  data (R1).

## UI Requirements

1. **Data error screen (all builds).** Shown when the catalog reaches Failed
   (States and Transitions); the only screen available in that state. It
   shows: a one-line title ("Game data could not be loaded"), the build's
   fingerprint (D4), the number of problems, and a scrolling list with one line
   per failed check (asset, id or key, and the rule broken, as in D1's example).
   Actions: copy the list to the clipboard, open the log folder, quit. In a
   release build it adds a line asking the player to verify the game files. It
   never offers "continue anyway", in any build: a playtest run on data that
   failed validation would produce observations nobody can trust. The screen,
   its font and its text are reached by the bootstrap through the bootstrap
   scene, never through Addressables or `Resources`, and its text is fixed
   English (R11).
2. **Development tuning panel (development builds only, solo sessions).** A
   toggleable overlay listing tuning sets and their values, and, grouped by
   kind, every definition's numeric fields (list items by index, such as a
   recipe's input counts) with the range and apply mode from the kind's
   limits record. Each value shows
   key or field, current value, unit, range, apply mode, and a provisional marker (tuning values); it
   can be stepped (D2) or typed. Invalid typed values are refused with the D1
   or constraint reason. Values changed this session are highlighted, with
   their original value; values waiting for `next_run` or `restart` are
   marked pending, and changes waiting for a tick are marked "queued
   (paused)". A "reset" action per set, per definition and per kind returns
   its values to revision 1's, following each value's `apply` (R12 step 7).
   A search field filters by key, field or id. Definitions' "keep" writes
   back to the definition's asset under the same full-R9 check. "Keep" and
   "keep set" are offered in the editor only, and refuse with the reason when
   the asset would fail validation (R12 step 6). The panel shows the catalog
   revision and the fingerprint, marked `modified` only while it differs from
   revision 1's (after a reset back to the loaded values it is not marked).
   Field-limits records and layout records (R1) are not listed as editable.

> **📌 UX Flag — Game Data & Tuning**: the data error screen is a player-facing
> screen (rare, but real). It belongs with Menus & Settings' screens: when
> `/ux-design` runs for Menus & Settings, include it. The development tuning
> panel is a developer tool and needs no UX spec.

## Cross-References

| This document references | Where | What it relies on |
|---|---|---|
| `docs/architecture/adr-0001-network-model.md` | Decision 1, Implementation Guidelines | Simulation receives plain tuning values; Authority layer loads data assets; every tuning value from a data asset; owner-authoritative movement (why clients need tuning, R13) |
| `docs/architecture/adr-0002-persistence.md` | Decision 3, 7; Implementation Guidelines | Stable string ids, never reused; renames through migrations; migrations are pure functions |
| `docs/architecture/adr-0003-home-and-storm-persistence.md` | Decisions 5, 8, 15; Risks | Storm interval and strength rules are tuning data; saved next storm keeps its time and strength; play-time note interval is tuning; load order with `LoadAndWait` |
| `design/gdd/game-concept.md` | Pillars 2 and 3; anti-pillars; Open Questions (storms) | The fantasy this system serves; no gear granted outside play; storm facts (50 to 70 minutes, two storms) |
| `design/gdd/systems-index.md` | Row 1; TD notes | This system's place and dependents; Building owns its piece list and costs through this system |
| `prototypes/star-haul/config.js` and `REPORT.md` | Whole file; Tension Retest | The value record shape (R3) and the starting values waiting for their owners |
| Dependent design docs (rows 2 to 35) | Every row written except Co-op Sessions (32), checked 2026-11-29 (Dependencies) | Each owns a tuning set (and, per kind, a field-limits record) and lists its knobs in the R3 shape; open conflicts in Dependencies |

## Acceptance Criteria

Checked with the QA lens and revised after the first `/design-review`. The
traceability table at the end maps every rule, formula and state to its
criteria. **Types:**

- *Logic*: an automated EditMode test under `StarHaul/Assets/Tests/EditMode/`,
  built from in-memory fixtures made by factory functions; it reads no file.
- *Integration (data)*: an automated EditMode test that reads the committed
  game data and list files (`StarHaul/Assets/Tests/EditMode/DataValidation/`).
  It reads files, so it is kept apart from the Logic tests and counts as
  Integration.
- *Integration*: an automated PlayMode or player test, or, where named, a
  documented check whose record goes in `production/qa/evidence/`.
- *Performance*: a measurement in a built player against a stated budget.
- *UI*: a retained screenshot in `production/qa/evidence/`.

Tests assert on validation failure *records* (R9: check number, asset, id or
set, field or key), not on message wording, except where a criterion quotes a
message. Criteria marked **(provisional on X)** cannot be written until X's
design doc exists (or, where it says so, is approved) and are not counted as
ready. Criteria 26, 26b, 34, 36, 38, 38b to 38d, 39, 53, 68, 69 and 70 call Session & Authority's
`StartSolo`, `LoadAndWait` or request queue and are provisional on that
design doc's approval (it is In Review).

R1 (what is not game data, including that performance and test budgets are
not tuning) and R6 (no gameplay number in code) are checked by code review
against the control manifest, since "no number in code" cannot be proven by
running the game. R13's join refusal against a peer's fingerprint
arrives with co-op (Tier 2a) and gets its criterion in the co-op design doc.

**Ids, references and validation (R2, R9, R14)**

1. **GIVEN** two definitions in different fixture assets, both with id
   `piece.wall.stick`, **WHEN** validated, **THEN** there is exactly one
   check-2 record, naming both assets. *(Logic; R2, R9)*
2. **GIVEN** definitions with the ids `Ore.Cobalt`, `ore..cobalt`, `ore`,
   `ore.`, `ore._x`, `9ore.x`, `foo.bar` (unknown kind), `ore.a.b.c.d.e.f`
   (7 segments), `ore.cöbalt`, ` ore.cobalt` and a 65-character id (`ore.`
   followed by 61 `a`), **WHEN** validated, **THEN** each gives one check-2
   record; **AND** `ore.cobalt`, `ore.a.b.c.d.e` (6 segments) and a
   64-character id (`ore.` followed by 60 `a`) pass; **AND** the record ids
   `limits.ore` and `limits.holdable` pass while `limits.` gives a check-2
   record; **AND** the later-tier ids `good.alloy`, `boss.titan`,
   `dest.rock.near`, `upgrade.ship.tanks`, `item.seed.rootbulb` and
   `creature.guard.warden` pass, while `seed.rootbulb`, `guard.warden` and
   `valley.spot.rock.07` each give a check-2 record (unknown kind); **AND**
   `layout.valley`, `layout.valley.spot.rock.07` and `layout.rock.near.a`
   pass while `layout.` gives a check-2 record. *(Logic; R2)*
3. **GIVEN** `ore.cobalt` is on the retired list, **WHEN** a definition uses
   that id, **THEN** there is a check-3 record; **AND WHEN** a recipe refers
   to `ore.cobalt`, **THEN** there is a check-5 record for the recipe's
   field. *(Logic; R9, R14)*
4. **GIVEN** a recipe whose input is `material.missing`, **WHEN** validated,
   **THEN** there is a check-5 record naming the recipe and the field;
   **AND GIVEN** a recipe whose output is `piece.wall.stick` while the
   recipe schema expects `ore`, `material` or `item`, **THEN** there is a
   check-5 wrong-kind record. *(Logic; R7, R9)*
5. **GIVEN** a catalog with three unrelated mistakes (a badly formed id, a
   value above its max, an undeclared key), **WHEN** validated, **THEN**
   there are exactly 3 records; **AND GIVEN** a badly formed id `Ore.X` that
   two recipes refer to, **THEN** there is exactly 1 record (no cascade).
   *(Logic; R9)*
6. **GIVEN** a definition missing a field its schema requires, one with a
   field its schema does not declare, one with a field of the wrong type, and
   one with an enum value outside its list, **WHEN** validated, **THEN** each
   gives one check-4 record; **AND GIVEN** a recipe whose `output` field
   holds an id of the wrong kind (`tool.drill.basic` where the schema expects
   `ore`, `material` or `item`), **THEN** one check-5 record. *(Logic; R9)*
7. **GIVEN** a fixture loader that reports one asset as unreadable, **WHEN**
   the catalog loads, **THEN** there is one check-1 record naming the asset,
   the other assets are still validated and their mistakes reported, the
   catalog is Failed, and no exception escapes. *(Logic; R9, States)*
8. **GIVEN** the committed game data, **WHEN** the data validation test
   runs, **THEN** it reports no record. *(Integration (data); R9: this is the test that
   runs on every push)*
9. **GIVEN** a released ids list containing `item.canister` and data with
   neither that definition nor a retired entry for it, **WHEN** the data
   validation test runs, **THEN** it fails naming `item.canister`; **AND
   GIVEN** an empty released ids list, **THEN** that check passes.
   *(Integration (data); R14)*
9b. **GIVEN** a commit whose retired list has one line removed, and another
    whose retired list has one line changed, compared with the parent commit,
    **WHEN** the CI retired-list script runs, **THEN** it fails for both and
    passes for a commit that only appends a line. *(Integration, CI script
    reading git history; R14)*
10. **GIVEN** a catalog with `ore.cobalt` defined and `ore.glint` retired,
    **WHEN** Save & Load asks about `ore.cobalt`, `ore.glint` and
    `ore.nothing`, **THEN** the answers are known, retired and unknown.
    *(Logic; R14)*

**Tuning values (D1, R3, R4, R5)**

11. **GIVEN** a float value 420 with min 120 and max 1200, **WHEN**
    validated, **THEN** it passes, and so do 120 and 1200; 119.9 and 1200.1
    fail; **AND GIVEN** an int `count` with min 0 and max 16, **THEN** 0 and
    16 pass and 17 fails; **AND GIVEN** a float range 0 to 1 with step 0.1,
    **THEN** the value 0.12345678901 (11 decimals) passes. *(Logic; D1
    boundaries)*
12. **GIVEN** one fixture value per case below, **WHEN** validated, **THEN**
    each gives exactly one record, with the check number shown. *(Logic; D1,
    R5; parameterised, one case per line)*

    | Case | Check |
    |---|---|
    | a `share` of type `int`; a `bool` with unit `s`; unit `percent` | 7 (unit not allowed for the type) |
    | NaN; +infinity | 8 |
    | a float range of −1.7 × 10³⁰⁸ to 1.7 × 10³⁰⁸; a float range 0 to `1e20` with no step | 8 (message `magnitude too large`; no exception, no wrapped comparison) |
| min 0, max 10⁸, step 1 with the value 3.14159265359 | 8 (message `too many decimals for this range`; no exception, no wrapped comparison) |
    | a value with 12 decimals (0.123456789012) in a range 0 to 1 | 8 |
    | an `int` range of −2,000,000,000 to 2,000,000,000 with step 3,000,000,000 | 8 (32-bit bound on the step) |
    | an `int` tuning value of 2.5; an `int` definition field of 2.5; an `int` min of 0.5; an `int` step of 0.5 | 4 (type) |
    | an `int` value of 3,000,000,000 | 8 |
    | a `share` with max 1.2; a `share` with min −0.1; a `count` with min −1; a `multiplier` with min 0; an `hz` with min 0 | 8 (unit's allowed range) |
    | a float range of 0 to 0.00000005 with no step | 8 (message `range too narrow; write a step`) |
    | min 10 with max 5; step 0; step −1; step greater than max − min; step 10⁻¹⁰; a min of 0.1234567891 (10 decimals) | 8 |
    | a range of 0 to 1 with step 10⁻⁶ (1,000,000 steps); a range of 0 to 1 with step 10⁻⁵ (exactly 100,000 steps) | passes (no record; no step-count cap in D1) |
    | a float pinned at min = max = 0.5 with no step | passes (no `range too narrow` record) |
    | the tokens `.5`, `5.`, `+5`, and `1e3` as an `int` | 4 (malformed token) |
    | a `bool` with a min | 8 |
13. **GIVEN** min = max = 5 with no step, **WHEN** validated, **THEN** it
    passes and the panel model marks it read-only; **AND GIVEN** the same
    with step 1, **THEN** it fails; **AND GIVEN** no step on an `int` range 0
    to 16, a `float` range 0 to 200, an `int` range 0 to 1 and an `int` range
    0 to 250, **THEN** the effective steps are 1, 2, 1 and 3 (round half up:
    2.5 → 3, not banker's 2) and all pass; **AND GIVEN** a written step equal
    to max − min, **THEN** it passes; **AND GIVEN** a float range 0.1 to 0.4
    with no step, **THEN** it passes with effective step exactly 0.003 (E = 3
    at scale 10³); **AND GIVEN** a float range 0.1 to 0.3 with step 0.2,
    **THEN** it passes. *(Logic; D1, R3)*
14. **GIVEN** one value for every unit in the R5 table, each with an allowed
    type, **WHEN** validated, **THEN** all pass; **AND GIVEN** the units
    `percent` and `ratio`, **THEN** each gives a check-7 record. *(Logic; R5;
    parameterised over the table)*
15. **GIVEN** tuning records with, one per case: no `type`; an `int` with no
    min; one with no max; one with no unit; an `apply` of `later`;
    `provisional` false and an empty rationale; and a set with no `owner`,
    **WHEN** validated, **THEN** each gives exactly one check-4 record (the
    owner-less set gives one record naming the set, not one per key).
    *(Logic; R3, R9)*
16. **GIVEN** the Storms schema declares `interval_min_s` and the set lacks
    it, **WHEN** validated, **THEN** there is a check-6 record whose message
    is `tuning.storms is missing interval_min_s`; **AND GIVEN** the set holds
    an undeclared key `interval_mn_s`, **THEN** a check-6 record names it;
    **AND GIVEN** a key appearing twice in one set, **THEN** a check-6 record;
    **AND GIVEN** `full_pack_slow` in both `tuning.pack` and
    `tuning.player_controller`, **THEN** a check-6 record naming both sets.
    *(Logic; R4, R9)*
17. **GIVEN** a set with the constraint `walk_speed ≤ sprint_speed`, **WHEN**
    walk speed is 7 and sprint speed 6, **THEN** a check-9b record names both
    keys; **AND WHEN** both are 6, **THEN** it passes; **AND GIVEN** each of
    the five operators, **THEN** its equal-values case passes or fails as the
    operator says; **AND GIVEN** a constraint between keys of different units,
    a constraint using `=` between floats, or one naming a key of another set,
    **THEN** each gives one check-9a record and no 9b record. *(Logic; R3,
    R9)*
18. **GIVEN** one value marked `provisional`, **WHEN** validated as a
    release-candidate build, **THEN** there is a check-10 record; **AND WHEN**
    validated as a development build, **THEN** it passes. *(Logic; R3, R9)*

**Formulas D2 to D4**

19. **GIVEN** min 10, max 300, step 5, **WHEN** D2 is applied, **THEN**: from
    45 with n = −1 the result is 40; from 295 with n = +10, 300; from 300 with
    n = +1, 300; from 10 with n = −1, 10; from 47 with n = 0, 45; **AND GIVEN**
    min 0, max 10, step 3, **THEN** from 9 with n = +1 the result is 10 and
    from 10 with n = −1 it is 9; **AND GIVEN** a float range min 0, max 10,
    step 1, **THEN** from 2.5 with n = 0 the result is 3 (ties go up); **AND
    GIVEN** min 0, max 1, step 0.1, **THEN** from 0.15 with n = 0 the result
    is 0.2 (a tie on the integers goes up); **AND GIVEN** min 0,
    max 0.3, step 0.1, **THEN** P has exactly 4 positions, the last exactly
    0.3; **AND GIVEN** a float range 0 to 1 with no step, **THEN** P has 101
    distinct positions and one click up from 0 gives exactly 0.01. *(Logic;
    D2)*
20. **GIVEN** min 0, max 200, step 0.1, starting at 0, **WHEN** D2 is
    applied with n = +1 one thousand times, **THEN** after the third call the
    result equals the double literal 0.3 exactly, after every call k it
    equals `(double)k / 10` exactly, and after the last it equals 100
    exactly. *(Logic; D2: positions are computed, not accumulated)*
21. **GIVEN** `live_step_big_multiplier` 10, **WHEN** a modifier click is
    made, **THEN** n = +10; **AND GIVEN** it is 50, **THEN** n = +50; **AND
    GIVEN** it is 51 or 1, **THEN** `tuning.game_data` fails D1 (check 8).
    *(Logic; D2, Tuning Knobs)*
21b. **GIVEN** the committed game data, **WHEN** the data validation test
    reads `tuning.game_data`, **THEN** it holds exactly one key,
    `live_step_big_multiplier`, an `int` with min 2, max 50 and unit `count`.
    *(Integration (data); Tuning Knobs)*
22. **GIVEN** durations of 3,612.5 s, 0 s, 4,200 s and 3,612.7 s, **WHEN**
    converted by D3, **THEN** the results are exactly 3,612,500 ms, 0 ms and
    4,200,000 ms, and 3,612,700 ms within 10⁻⁶ ms. *(Logic; D3)*
23. **GIVEN** the golden fixture catalog, built in the test by a factory
    function (the expected canonical bytes and the 16-character fingerprint
    literal are constants in the test source, written by hand from D4's
    layout), **WHEN** its canonical bytes and fingerprint are computed,
    **THEN** the bytes equal the constant hex and the fingerprint equals the
    constant literal. *(Logic; D4)*
23b. **GIVEN** the golden fixture catalog and, one per case, a copy with one
    edit, **WHEN** each fingerprint is computed, **THEN** it differs from
    the golden literal for each of: one tuning value; one tuning min; one
    `apply` value; the order of a recipe's inputs; one definition field's
    value; one recipe input's count; one limits record's max; one limits
    record field's `apply`; one added or changed set constraint; one layout
    field (provisional on ADR-0004 for the layout's field list). *(Logic;
    D4; parameterised, one case per row)*
23c. **GIVEN** the same, **WHEN** each fingerprint is computed, **THEN** it
    equals the golden literal for each of: the entries in shuffled order;
    one icon; one rationale; one owner; one provisional flag; an `apply`
    left at its default versus written as `live`; a float written as −0
    versus +0; the same set constraints in another order; one schema author
    default; one in-definition constraint declared in a schema. *(Logic;
    D4; parameterised, one case per row)*
24. **GIVEN** the same golden fixture in the shipped text format (with tricky
    literals: `0.1`, `0.35` and a 17-significant-digit value), **WHEN** an
    IL2CPP Windows player build parses it from text and runs the golden test
    and the AC58 `decimals()` vectors, **THEN** the fingerprint equals the
    editor's literal and every vector gives the editor's result. *(Integration,
    automated player test; D1, D4; provisional on ADR-0004 for the text
    format)*

**Lifecycle, loading and hand-over (States, R8, R10, R11)**

25. **GIVEN** a catalog with one broken value and fake `ISessionHost` and
    `ISaveQueue` that count calls, **WHEN** start-up runs, **THEN** the
    catalog is Failed and both call counts are 0; **AND WHEN**, from Failed,
    a load, a validation, a live change and a reset are each requested,
    **THEN** each is refused and the state is still Failed after each.
    *(Logic; States)*
26. **GIVEN** a valid catalog and fakes that record the catalog's state at
    the moment they are called, **WHEN** start-up runs, **THEN** both
    `StartSolo()` and `LoadAndWait()` see Ready, and one structured start-up
    event carrying the fingerprint is emitted at Ready. *(Logic; States
    ordering, R13)*
26b. **GIVEN** the catalog in each of Unloaded, Loading, Validating and
    Failed, **WHEN** the start-up code's catalog guard is asked whether a
    session may start or a save may load, **THEN** it answers no with an error
    naming the caller; in Ready it answers yes. The real refusal inside
    `StartSolo()` and `LoadAndWait()` is tested by Session & Authority.
    *(Logic; States ordering)*
27. **GIVEN** a development build and a release build, each with one broken
    value, **WHEN** started, **THEN** screenshots show the data error screen
    with its title, fingerprint, problem count, the problem line and exactly
    three actions (copy, open log folder, quit), and the release one also
    shows the "verify the game files" line. The broken release build is made
    by a test build script that bypasses the release step's pre-check (R9
    check 10), never by the real release step. *(UI; UI Requirements 1)*
28. **GIVEN** a development player whose Addressables initialisation is made
    to fail, **WHEN** it starts with one broken value, **THEN** the data error
    screen still appears; **AND WHEN** it starts with valid data, **THEN** the
    catalog reaches Ready. *(Integration, documented check; R11)*
29. **GIVEN** the Simulation assembly named in ADR-0004, **WHEN** an
    architecture test reflects over it, **THEN** no constructor parameter,
    field or property has the catalog type, a `UnityEngine.Object` type or a
    `ScriptableObject` type, and the assembly does not reference the loader
    assembly; every Simulation system's constructor takes its tuning set and
    definitions as parameters. *(Logic; R8, R10, ADR-0001; provisional on ADR-0004 for the assembly names)*
30. **GIVEN** a Ready catalog at revision 1 and a reference held to it,
    **WHEN** a live change makes revision 2, **THEN** the held revision 1
    still reads the old value, and the catalog's rules-view types expose no
    public setter (checked by reflection). *(Logic; R8)*
31. **GIVEN** a definition with display data, **WHEN** the catalog is built,
    **THEN** its rules-view entry carries no display field, and the display
    view returns the display data under the same id. *(Logic; R7, R8)*
32. **GIVEN** the editor in Play Mode with `oxygen_tank_s` 420 in its data
    asset, **WHEN** it is changed live to 600 and Play Mode ends without
    "keep", **THEN**, for the format ADR-0004 chooses:
    - *ScriptableObject*: the in-memory asset object still holds 420 after
      `ExitPlayMode`, **and** after a later `AssetDatabase.SaveAssets()` the
      asset's file is byte-identical to before;
    - *text asset*: the file is byte-identical to before;

    **AND WHEN** the same is done with "keep", **THEN** the file holds 600
    and (for text) the re-imported asset parses to 600. *(Integration,
    EditMode `[UnityTest]` using `EnterPlayMode`/`ExitPlayMode`; R8, R12;
    provisional on ADR-0004 for the format and the write-back)*
33. **GIVEN** MVP content (all sets populated) in an IL2CPP Windows
    development player on the reference machine (ADR-0007) (its CPU, RAM and
    drive are recorded with the evidence), **WHEN** the time from the start of the
    `BeforeSceneLoad` hook to Ready (so the bootstrap scene's own loading is
    counted) is measured over 5 cold starts (each the first launch after a
    reboot), **THEN** the median is at most the 0.5 s test budget (a constant
    in the test, not game data, R1) and no start exceeds 1 s; the test fails
    when either is exceeded. *(Performance; blocks the story that builds
    loading; the release gate treats it as advisory until first measured on the reference machine (ADR-0007); Game Feel; provisional on MVP content existing)*

**Live tuning (R12) and builds (R11)**

34. **GIVEN** the Authority layer's tuning-apply step with a fake Oxygen
    system and a tick stub, and `oxygen_tank_s` 420, **WHEN** a change to
    600 is queued during tick 100, **THEN** the system still has 420 during
    tick 100 and has 600 from tick 101; the oxygen already used is unchanged;
    a structured event records `tuning.oxygen`, `oxygen_tank_s`, 420, 600,
    revision 2; and the fingerprint differs from revision 1's. *(Logic; R12)*
35. **GIVEN** the same, **WHEN** 5000 is typed for `oxygen_tank_s` (max
    1200), **THEN** it is refused with the message `5000 is above max 1200`
    and the revision is unchanged; **AND WHEN** a change would break a
    constraint of the set, **THEN** it is refused with a check-9b record
    naming both keys, the panel message quoting the constraint, and the
    revision unchanged. *(Logic; R12,
    D1, R3)*
36. **GIVEN** two valid changes queued in one tick, **WHEN** the tick starts,
    **THEN** the revision rises by exactly 1; **AND GIVEN** both change the
    same key, **THEN** the later value is in use; **AND GIVEN** walk 5 and
    sprint 6 with the constraint `walk_speed ≤ sprint_speed`, and "sprint →
    5" then "walk → 6" queued in one tick, **THEN** "sprint → 5" applies,
    "walk → 6" is refused with a check-9b record naming both keys, and
    revision 2 holds walk 5 and sprint 5; **AND GIVEN** walk 5, sprint 6 and
    "sprint → 8", "walk → 7", "sprint → 6" in one tick, **THEN** the third is
    refused (walk 7 > sprint 6) and the new revision holds walk 7, sprint 8;
    **AND GIVEN** two queued requests that are both refused, **THEN** the
    revision number and fingerprint are unchanged; **AND** each refused
    request in this criterion writes exactly one structured log event naming
    the set, the key, the requested value and the failure record. *(Logic;
    R12)*
37. **GIVEN** a value marked `apply: next_run`, **WHEN** it is changed live,
    **THEN** it is not applied until the next run-launch event, and in a
    separate case not until the next return-home event (each trigger tested
    alone); **AND GIVEN** walk 5, sprint 8, `walk_speed ≤ sprint_speed`,
    `walk_speed` marked `next_run` and `sprint_speed` marked `live`, "walk →
    7" queued (valid against sprint 8) and then "sprint → 6" applied live
    (valid against walk 5), **WHEN** the run launches, **THEN** "walk → 7" is
    refused with a check-9b record naming both keys and walk stays 5; **AND GIVEN** a held `next_run` change when a join is accepted,
    **THEN** it is discarded and the discard logged; **AND GIVEN** a value
    marked `apply: restart`, **THEN** it is never applied in the session: after 100 ticks, a run
    launch and a return home its value in use is unchanged and the panel
    model's pending flag is true; **AND** each refusal in this criterion
    writes exactly one structured log event with its failure record.
    *(Logic; R3, R12)*
38. **GIVEN** a Ready catalog with `ore.cobalt` `toughness` 40 (`limits.ore`
    1 to 100, `apply: live`) and a fake Mining system, **WHEN** a request
    for 60 is queued during tick 100, **THEN** Mining's definitions show 40
    during tick 100 and 60 from tick 101, the revision rises by exactly 1,
    the fingerprint changes, and one structured event records `ore.cobalt`,
    `toughness`, 40, 60 and the revision. *(Logic; R12 "What can change
    live", step 5)*
38b. **GIVEN** the same, **WHEN** requests name `ore.cobalt` with, one per
    case, its id, a reference field, an enum field, the length of a list
    field, an item's id inside a list, and an undeclared field `foo`,
    **THEN** each is refused with a structure-is-fixed result, logged once,
    and the revision is unchanged. *(Logic; R12; parameterised)*
38c. **GIVEN** the same, **WHEN** 101 is requested for `toughness`, **THEN**
    it is refused with a check-8 record naming `ore.cobalt` and `toughness`;
    **AND GIVEN** `recipe.drill.better` with input 1 count 5 (`limits.recipe`
    `inputs[].count` 1 to 50), **WHEN** count 8 is requested for input index
    1, **THEN** it applies at the next tick, and **WHEN** 0 is requested,
    **THEN** it is refused with a check-8 record naming the recipe, the
    field and index 1. *(Logic; R1, R12)*
38d. **GIVEN** `creature.burrower` with `see_m` 20, `leash_m` 25 and the
    schema constraint `see_m ≤ leash_m`, **WHEN** `see_m → 30` is
    requested, **THEN** it is refused with a check-9b record naming the
    definition and both fields, and the revision is unchanged. *(Logic; R12
    step 2)*
39. **GIVEN** a fake session with two players, **WHEN** a live change is
    requested, **THEN** it is refused; **AND GIVEN** a solo session at
    revision 2 whose fingerprint differs from revision 1's, **WHEN** a join is
    requested, **THEN** it is refused; **AND GIVEN** a session at revision 3
    whose changes were all reset to the loaded values, **THEN** a join is
    accepted for checking; **AND GIVEN** a solo session at revision 1 where a
    join and a live change are queued in that order in one tick, **THEN** the
    join is handled first and the change is then refused. *(Logic; R12, Edge
    Cases)*
40. **GIVEN** a session at revision 3 and a spy save store, **WHEN** a save
    is written, **THEN** the saved model contains no tuning key and no
    revision, and a fingerprint appears at most in `writtenBy`; **AND** a
    load whose `writtenBy` fingerprint differs from the session's gives a
    loaded model field-for-field equal to the same save loaded with a
    matching fingerprint (no rule reads it); **AND WHEN** that save is loaded inside the same
    session, **THEN** the session's live values are unchanged. *(Logic; R12
    step 6)*
40b. **GIVEN** a development build where a value was changed live and not
    kept, **WHEN** the game is restarted, **THEN** the value is back to its
    data asset value. *(Integration, documented check; R12)*
41. **GIVEN** a development build with one value changed live and one
    pending, **WHEN** the panel is opened, **THEN** a screenshot shows each
    value's key, value, unit, range, apply mode and provisional marker, the
    changed value highlighted with its original, the pending marker, the
    revision and the fingerprint marked `modified`. *(UI; UI Requirements 2)*
42. **GIVEN** the release player scripts compiled as a release build would
    compile them (without the development option, for example through
    `PlayerBuildInterface.CompilePlayerScripts` into a temporary folder),
    **WHEN** the output is inspected (by file list, or with a metadata
    reader such as Mono.Cecil, never by loading the assemblies), **THEN** the
    live tuning assembly (the panel and change queue, Define Constraints
    `UNITY_EDITOR || DEVELOPMENT_BUILD`) is absent and no other assembly
    holds a type of it, **and** the compile succeeds (no shipped assembly
    references the live tuning assembly). *(Integration, automated build check; R11;
    provisional on ADR-0004 for the assembly names)*
42b. **GIVEN** a development build with the development-settings live tuning
    toggle off, **WHEN** the panel's toggle key is pressed, **THEN** the
    panel does not open. *(Integration, documented check; R11)*
43. **GIVEN** a release player, **WHEN** a modified tuning data file (in the
    format ADR-0004 chooses) is placed beside the executable and in the
    player's persistent data folder and the game is started, **THEN** the
    logged fingerprint equals that of an unmodified start, and pressing the
    panel's toggle key opens nothing. *(Integration, documented check with
    screenshot; R11, R12; provisional on ADR-0004)*

**Cross-system**

44. **GIVEN** Storms built from a test factory with an interval of 3,000 to
    4,200 s and a seeded generator, **WHEN** the generator returns 0.0 and
    then 1.0, **THEN** the intervals are exactly 3,000,000 and 4,200,000 ms;
    **AND WHEN** it schedules 1,000 storms from a fixed seed, **THEN** every
    interval lies within those bounds; **AND GIVEN** an interval of 3,000.1 to
    4,200 s and the generator returning 0.5, **THEN** the interval is
    3,600,050 ms within 10⁻⁶ ms, not rounded to a whole millisecond (D3).
    *(Logic; R10, D3; provisional on the Storms design doc's approval, and on
    Storms removing its rounding, Open conflicts)*
45. **GIVEN** a live change to the storm interval while the next storm is
    scheduled at 3,500,000 ms, **WHEN** the change is applied, **THEN** that
    storm's time and strength are unchanged and the storm after it is drawn
    from the new range. *(Logic; Edge Cases, ADR-0003; provisional on the
    Storms design doc's approval)*

**Added in revision 2**

46. **GIVEN** the asset values walk 5 and sprint 6 with the constraint
    `walk_speed ≤ sprint_speed`, and live values walk 7 and sprint 8, **WHEN**
    "keep" is used on walk alone, **THEN** it is refused naming the
    constraint and the asset's file is byte-identical to before; **WHEN**
    "keep set" is used, **THEN** both values are written. *(Integration,
    editor test or documented check; R12 step 6; provisional on ADR-0004 for
    the write-back)*
47. **GIVEN** the Authority layer's apply step with fake Player Controller
    and Input readers outside the tick, and Pack's `full_pack_slow` passed to
    Player Controller, **WHEN** a change to `walk_speed`, Input's
    `stick_deadzone` and `full_pack_slow` makes revision n+1, **THEN** each
    reader holds revision n+1's value on its own first update after the
    publish, Player Controller then holds the same `full_pack_slow` that Pack
    holds in revision n+1, and none of them reads the catalog. *(Logic; R10,
    R12 step 3; provisional on Player Controller's approval)*
48. **GIVEN** an EditMode `[UnityTest]` that opens the valley scene (not the
    start-up scene) and turns domain reload off in Enter Play Mode Options,
    **WHEN** it calls `EnterPlayMode` and `ExitPlayMode` twice, **THEN** the
    catalog reaches Ready both times, as a new instance with revision 1, and
    no value from the first session is present in the second; **AND** a test
    object in the valley scene that registers for tuning records that it was
    handed its values only after Ready and read none before; **AND WHEN** the
    test then loads another scene in Single mode, **THEN** the catalog is
    still Ready and the same instance; **AND GIVEN** Play Mode started in the
    bootstrap scene itself, or with the valley and the bootstrap scene both
    open (multi-scene editing, bootstrap not active), **THEN** exactly one
    bootstrap scene is loaded, and after start-up the emptied bootstrap
    scene is unloaded;
    **AND GIVEN** the same with one broken value in data, **THEN** both times
    the data error screen's GameObject is active and its model holds the
    failure records (reached through the bootstrap scene, R11; the look is
    AC27's). The test sets the Enter Play Mode Options it needs and restores
    them in TearDown. *(Integration, EditMode `[UnityTest]`; R8, R11, States)*
49. **GIVEN** a fake loader that counts reads, **WHEN** the catalog loads and
    then three live changes are applied and a set is reset, **THEN** each data
    asset was read exactly once, and the reset set equals revision 1's values.
    *(Logic; R8, R12 step 7, UI Requirements 2)*
50. **GIVEN** the project's data folder, **WHEN** the CI manifest check runs,
    **THEN** it fails if a data asset is missing from the generated list, is
    assigned to an Addressables group, is duplicated into a bundle as an
    implicit dependency (Addressables' duplicate-dependency analysis or the
    build layout report; this keeps rules data out of content updates, R11),
    or if the bootstrap scene is missing from any build profile's scene list,
    and passes otherwise; **AND GIVEN** a content-update build, **THEN** its
    catalog lists no data asset. *(Integration, CI script; R11; provisional
    on ADR-0004; analysis rule and report names unverified for the project's
    Addressables version)*
51. **GIVEN** `ore.glint` on the retired list with the build `0.3.0`, **WHEN**
    a definition uses that id, **THEN** the check-3 record's `retired_in`
    field is `0.3.0`. *(Logic; R14)*
52. **GIVEN** the panel's "reset" for one set with two changed `live` keys,
    **WHEN** it is used, **THEN** the catalog revision rises by exactly one.
    *(Logic; UI Requirements 2)*
53. **GIVEN** the game paused, **WHEN** a live change is queued, **THEN** the
    panel model reports it as "queued (paused)" and it applies on the first
    tick after unpausing. *(Logic; R12 step 3)*
54. **GIVEN** a release-candidate build and one provisional value, **WHEN**
    the build runs (the check in an `IPreprocessBuildWithReport` callback
    throwing `BuildFailedException`, or in the release script before
    `BuildPlayer`), **THEN** it fails before producing a player, naming the
    value. *(Integration, build script; R9
    check 10; provisional on ADR-0004 for how a release-candidate build is
    recognised)*
55. **GIVEN** an unreadable tuning set asset whose owner's schema declares
    five keys, and the generated data asset list mapping that asset to its
    set id, **WHEN** validated, **THEN** there is one check-1 record naming
    the asset and the set, and no check-6 record for that set. *(Logic; R9
    check order)*

**Added in revision 3**

56. **GIVEN** fixtures, one per case, **WHEN** validated, **THEN**: no
    `limits.ore` entry for the ore field `toughness` → one check-6 record;
    an ore with `toughness` above the `limits.ore` max → one check-8 record
    naming the ore and the field; an ore definition writing its own `min` →
    one check-4 record; `stack_max` limited in `limits.holdable` only → no
    record (not a duplicate); a schema type for `toughness` that differs from
    the `limits.ore` type → one check-4 record; a limits record field with a
    `value` → one check-4 record. *(Logic; R1, R9)*
57. **GIVEN** a creature schema with the constraint `see_m ≤ leash_m` and a
    creature with `see_m` 30 and `leash_m` 20, **WHEN** validated, **THEN**
    there is one check-9b record naming the definition and both fields;
    **AND GIVEN** set constraints naming an unknown key, using `=` between
    floats, and joining keys of different units, **THEN** each gives exactly
    one check-9a record and none reaches 9b; **AND GIVEN** a constraint naming
    a key that failed check 6, **THEN** no 9a or 9b record for it. *(Logic;
    R3, R9)*
58. **GIVEN** the text tokens `"0.1"`, `"1e-9"`, `"0.000000001"`, `"1200"`
    and `"0.35"`, **WHEN** `decimals()` is computed from the token, **THEN**
    the results are 1, 9, 9, 0 and 2, and each token parses to the stored
    double; **AND GIVEN** a float range 0 to `1e20`, **THEN** D1 fails the
    magnitude bound (check 8). *(Logic; D1)*
59. **GIVEN** a set whose `live` keys were changed and then reset to their loaded values, **WHEN**
    the reset is applied, **THEN** the panel model reports the fingerprint as
    not modified and it equals revision 1's, though the revision number has
    risen; **AND GIVEN** a definition field changed live and then its
    definition reset, **THEN** the same holds. *(Logic; States, UI
    Requirements 2)*
60. **GIVEN** a set with one `live`, one `next_run` and one `restart` key, each
    changed, **WHEN** the set is reset, **THEN** the `live` key reverts at the
    next tick, the `next_run` key at the next run launch, and the `restart`
    key only loses its pending mark. *(Logic; R12 step 7)*

**Added in revision 4**

61. **GIVEN** a Ready catalog, **WHEN** a live request names
    `limits.ore`/`toughness`, **THEN** it is refused with a limits-are-fixed
    result, the revision is unchanged, and one structured log event records
    the refusal. *(Logic; R1, R12 step 4)*
62. **GIVEN** walk 5, sprint 6, `walk_speed ≤ sprint_speed`, both keys
    `apply: next_run`, **WHEN** "sprint → 8" and then "walk → 7" are
    requested, **THEN** both are held (neither refused); **AND WHEN** the
    run launches, **THEN** one new revision holds walk 7 and sprint 8.
    *(Logic; R12 step 4)*
63. **GIVEN** sprint `live` and walk `next_run`, with walk 7 and sprint 8
    applied (constraint `walk_speed ≤ sprint_speed`, loaded values walk 5,
    sprint 6), **WHEN** the set is reset, **THEN** no request is refused, at
    the next tick sprint is still 8, and at the next run launch walk 5 and
    sprint 6 apply together in one revision. *(Logic; R12 step 7)*
64. **GIVEN** a float range 0 to 1 with step 0.1 and value 0.2, **WHEN** the
    panel model steps up once, **THEN** the request it sends carries the
    scaled integer 3 at scale d = 1 (not a double), D1 accepts it, and
    "keep" on that value writes the text `0.3`. *(Logic; R12 step 1, D1,
    D2)*
65. **GIVEN** the editor and a data asset of the format ADR-0004 chooses,
    **WHEN** a value above its max is saved (ScriptableObject) or written and
    imported (text), **THEN** one check-8 record is reported from the save or
    import callback and the asset's file is still written. *(Integration,
    EditMode test; R8; provisional on ADR-0004)*
66. **GIVEN** a solo session with a spy network transport, **WHEN** a live
    change makes a new revision, **THEN** the transport sends zero messages.
    *(Logic; R10; provisional on the co-op ADR for the transport interface)*

**Added in revision 5**

67. **GIVEN** limits records whose fields have, one per case, `apply:
    next_run`, no `apply`, `apply: later`, and (in `limits.storm`) `apply:
    live`, **WHEN** validated, **THEN** the first passes and each of the
    others gives exactly one check-4 record naming the record and the
    field. *(Logic; R1, R9 check 4)*
68. **GIVEN** `toughness` marked `apply: next_run` in `limits.ore`, **WHEN**
    it is changed live, **THEN** it is not applied at the next tick and is
    applied as one new revision at the next run launch. *(Logic; R12
    step 4)*
69. **GIVEN** `creature.burrower` with `speed` changed live from 4.4 to 5
    and `creature.spitter` with `range_m` changed from 30 to 25, **WHEN**
    the panel resets `creature.burrower`, **THEN** at the next tick burrower
    speed is 4.4 and spitter range is still 25; **AND WHEN** the panel then
    resets the kind `creature`, **THEN** spitter range is 30 and the
    fingerprint equals revision 1's; no reset request is refused. *(Logic;
    R12 step 7)*
70. **GIVEN** a Ready catalog, **WHEN** a live request names `layout.valley`
    or one of its spots, **THEN** it is refused with a layout-is-fixed
    result, logged once, and the revision is unchanged. *(Logic; R1, R12)*
71. **GIVEN** fixture layout records with, one per case, a spot position
    that is NaN, one that is +infinity, one outside the place's
    `limits.layout` bounds, one with 4 decimals, and a numeric layout field
    with no `limits.layout` entry, **WHEN** validated, **THEN** the first
    four each give one check-8 record naming the layout and the field and
    the last gives one check-6 record. *(Logic; R1, R9; provisional on
    ADR-0004 for the layout's field list)*
72. **GIVEN** a float range 0 to 1,000,000 with step 1 (`credits`), **WHEN**
    the panel model builds its grid, **THEN** it has a panel step of 10 and
    100,001 positions, one click up from 0 gives 10, and typing 7 is
    accepted by D1. *(Logic; D1, D2)*
73. **GIVEN** the start-up registry with one registrant added before Ready,
    one added after Ready and one added after Failed, **WHEN** the catalog
    reaches Ready (or, in a second case, Failed), **THEN** the first is
    handed its values at Ready, the second at once on registering, the
    third never; **AND** a registrant destroyed before Ready is never
    handed values; **AND** the registry is empty after the
    `SubsystemRegistration` reset. *(Logic; R8)*
74. **GIVEN** a storm already scheduled with strength `storm.strong`, and a
    development session in which `tuning.storms` and other definitions'
    `live` fields were changed between the forecast and the arrival,
    **WHEN** the storm arrives, **THEN** its strength and every effect value
    equal those shown on the run console's forecast. *(Integration,
    documented check with screenshot; Edge Cases, Player Fantasy;
    provisional on the Storms design doc's approval)*

**Traceability**

| Rule, formula or state | Criteria |
|---|---|
| R1 What is game data, field-limits records (required `apply`, no `live` storm field, list item parts), layout records (checked numbers, restart-only), budgets not data | Code review (control manifest) for "nothing else is data" and for budgets; limits 56, 61, 67; layouts 70, 71 |
| R2 Ids, kinds incl. `limits`, `layout`, `set` and the later-tier kinds, spot ids, shared holdable fields | 1, 2, 6; shared holdable fields in `limits.holdable` 56; `set` records: Home Valley's AC 39 |
| R3 Value record, double floats, apply, constraints (9a/9b), provisional | 13, 15, 17, 18, 20, 35, 37, 57 |
| R4 Tuning sets, one owner | 16 |
| R5 Units | 12, 14 |
| R6 No gameplay number in code | Code review (control manifest) |
| R7 Ids only, display data apart | 4, 31 |
| R8 Catalog, immutable, read once, scene-independent start-up, registration hub, nothing reads tuning before Ready, editor save check | 29, 30, 31, 32, 48, 49, 65, 73 |
| R9 Validation, check order, release-candidate gate, limits `apply`, layout numbers | 1 to 9, 12, 15 to 18, 54 to 57, 67, 71 |
| R10 Systems receive their data, readers outside the Simulation, one process only | 29, 44, 47, 66 |
| R11 Build content only, compile-time gate, bootstrap scene (DontDestroyOnLoad, double-load guard), manifest, remote content | 27, 28, 42, 42b, 43, 48, 50 |
| R12 Live tuning, per-request batch check, refused requests logged, next_run held-batch check, limits and layouts fixed, live definition fields (structure frozen, list item counts live, in-definition constraints, apply per field), stepped requests carry scaled integers, keep (full R9), reset by apply (sets, definitions, kinds) and never refused, queued while paused | 32, 34 to 41, 38b to 38d, 40b, 43, 46, 47, 49, 52, 53, 59 to 64, 68 to 70 |
| R13 Fingerprint shown and logged (MVP part) | 23, 26, 27, 34, 41 |
| R14 Retired and released ids (incl. spot ids); lowering a count limit a save depends on | 3, 9, 9b, 10, 51; the overflow rule is tested in the owner's and Save & Load's design docs |
| D1 (incl. checked arithmetic, magnitude at the value's scale, token grammar, no step-count cap) | 11 to 13, 21, 24, 35, 58, 64, 72 |
| D2 (incl. panel grid coarsening) | 19, 20, 21, 64, 72 |
| D3 | 22, 44 |
| D4 (incl. limits `apply`, definition fields, layouts) | 23, 23b, 23c, 24 |
| States: fingerprint `modified` only when it differs from revision 1 | 59 |
| States: Loading → Failed, Failed terminal | 7, 25 |
| States: Ready before StartSolo / LoadAndWait | 26, 26b |
| States: Ready n → n+1 | 30, 34, 36 |
| Game Feel: load budget | 33 |
| Tuning Knobs: `tuning.game_data` holds one key | 21b |
| States: before Ready, scene objects wait; catalog survives Single scene loads | 48, 73 |
| Edge Cases: an action already started keeps its values; the forecast storm arrives as forecast | 74 (owners' own criteria for their exceptions) |

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Data format and loading: ScriptableObject assets, text (JSON) files, or both; how "keep" writes back in the editor; the assembly split and whether the Simulation may use engine value types; the parser. Becomes **ADR-0004 (game data format)**, verified against Unity 6.3, within the constraints listed under Dependencies (catalog loads without Addressables, fingerprint per D4, read-once immutable values) | technical-director, via `/architecture-decision` | Before the first story that loads data (Milestone A, first sprint) |
| 2 | ~~Systems-index dependencies for the eleven systems that read tuning~~ **Closed (revision 1):** every Simulation system depends on this one implicitly (Dependencies, bidirectional check) | — | — |
| 3 | Live tuning in co-op development sessions (more than one player): host broadcasts changes, or stays solo-only. **Solo-only until decided**; no downstream design doc may assume otherwise | network-programmer, in the co-op ADR | **Before the Tier 2a playtests** |
| 4 | Tuning profiles: named sets of overrides for playtest variants or test fixtures (like the prototype's retest rounds). Whatever is chosen, every override must pass D1 and the set's constraints, and the profile's name must appear in the log and the fingerprint | systems-designer | At the first Milestone A playtest |
| 5 | Which values use `apply: next_run` or `restart` (R3): each owning design doc says when it is written | Each owning system | With each design doc |
| 6 | ~~Shared values with two candidate owners~~ **Decided provisionally (revision 1):** Pack owns `full_pack_slow`, Run Flow owns `safe_radius`, Perception owns the noise values (R4). Reversible when those design docs are written | Those design docs' authors may revise | When the first of each pair is designed |
| 7 | Display text keys and localisation: display names are written in English now; a key scheme for translation is not designed | Menus & Settings / localization | Vertical Slice |
| 8 | **Deferred (revision 3):** exporting live changes from a development player (outside the editor, where "keep" is unavailable) to a file the designer can merge into data | systems-designer with tools-programmer | After a playable build exists |
| 9 | **Designer decision (fourth review):** should *numeric definition fields* (a creature's speed, bite and windup, an ore's toughness, a drill's power, recipe counts) change live, through the same D1, check 9b and queue path, with ids, references, lists and records still frozen and an `apply` per field in its limits record? Today decisions 5 and 16 together put about 25 of the prototype's 75 tuned values, the ones the tension retest turned on, outside the panel. **Recommended: yes** (game-designer and creative-director). Reverses logged decisions, so not applied without the designer. **Decided 2026-11-29 by the designer: yes. Numeric definition fields are live-tunable in development builds under R12's rules (R12, "What can change live"); decisions 5 and 16 are reversed as they bear on live tuning.** | designer | Done |
| 10 | **Designer decision (fourth review):** do layouts (valley spots, asteroid layouts, ship-map and stealth layouts) become a fourth record class in the catalog (neither definition nor tuning; restart-only; fingerprinted, so a layout mismatch blocks a co-op join; spot ids such as `layout.valley.spot.rock.07` covered by R14)? Five written design docs depend on a layout record loaded with the catalog; revision 3 called layouts scene content. **Recommended: yes**, with the baked format in ADR-0004. **Decided 2026-11-29 by the designer: yes. Layouts (Home Valley, Asteroid World, later outposts and planets) are a catalog record class, kind `layout`, restart-only and fingerprinted, so a layout mismatch blocks a co-op join (R1, R2, D4). The baked format is still ADR-0004's (technical-director).** | designer, then technical-director in ADR-0004 | Done (designer); ADR-0004 before Home Valley's first story |
| 11 | **Deferred (fourth review):** a development-only "run with errors" (skip failing sets, block saves, watermark) instead of fail-hard in development builds. Decision 12 already defers it until a playable build exists; not changed | designer | After a playable build exists |
| 12 | **Designer decision (fifth review), save format:** the overflow rule when a count limit a save depends on is lowered (`stack_max`, a container's capacity; live then kept, or in a patch): how a saved stack of 40 loads against a maximum of 20, and whether anything extra is stored. R14 forbids a silent clamp; the rule is Save & Load's with the owning system, and is a save-format change, so it is reported, not applied. **Decided 2026-11-29 by the designer: Save & Load splits the stack at load and the extra goes to the salvage container (no silent clamp, no loss); R14, Save & Load R5, Ore & Item Economy's load rule.** | designer, then Save & Load and Ore & Item Economy | Done |
| 13 | **Scope (fifth review), reported:** move live tuning (R12, the panel, its edge cases and criteria) into its own development-tools design doc after this one is approved, since it has grown into a subsystem (creative-director recommendation). A scope change, so not applied | designer | After approval |

### Decisions taken on the designer's behalf (2026-11-27, autonomous mode)

The designer said on 2026-11-27 to assume agreement and review after a playable
build exists. These were decided for them and are logged in
`production/session-logs/decision-log.md`; each can be reversed:

1. Overview framed as a data layer, kept at design level (no ADR cited there).
2. Player Fantasy is indirect: "The rules hold still" (Pillar 2), with "Every
   loss was fair" (Pillar 3) and "Change a number, play it now" (designer) as
   supporting lines.
3. A broken data value **stops the game from starting** rather than being
   clamped or replaced by a default (R9).
4. An unknown key in a tuning set is an **error**, not a warning (R9).
5. **Live tuning is included**, in development builds and solo sessions only,
   for tuning values only, never definitions (R12). *(Reversed 2026-11-29 by
   the designer, Open Question 9: numeric definition fields are live too.)*
6. Each system is handed only its own tuning set; nothing looks tuning up
   through a global (R10).
7. Renames go through Save & Load migrations; the catalog keeps only a retired
   list so ids are never reused (R14).
8. Release builds read only their own build content; no player-editable data file (R11; wording made exact in revision 1).
9. All durations in data are in seconds, shares are 0 to 1, never percent (R5).
10. The asset format and loading path are left to ADR-0004 (Open Question 1).
11. Prototype values carry over as provisional starting values, assigned to
    owners (Tuning Knobs).

Added in revision 1 (2026-11-27), from the creative-director's rulings in the
first `/design-review`; also logged in the decision log:

12. **No "run anyway"** on failed validation in any build, including
    development; validation reports every problem in one pass instead (R9,
    UI Requirements). Review after a playable build: this may clash with the
    designer's tuning habits.
13. Every tuning value gets an **`apply` field** (`live`, `next_run`,
    `restart`; default `live`) now, before any data exists (R3). Tuning
    profiles stay open (Open Question 4).
14. **Shared values get one owner now**, provisionally: Pack owns
    `full_pack_slow`, Run Flow owns `safe_radius`, Perception owns the noise
    values; no key may appear in two sets (R4). Review after a playable build.
15. The fingerprint hashes bytes, not formatted numbers, and the retired and
    released ids lists are committed files specified now; the co-op join
    check and any retired-list tooling wait for Tier 2a (D4, R13, R14).
16. Numbers that describe one thing live on its definition, not in tuning;
    the prototype's per-creature, per-ore and recipe families move there (R1,
    Tuning Knobs). *(Reversed 2026-11-29 by the designer, Open Question 9, as
    to live tuning: those numbers stay on definitions but are no longer kept
    off the panel.)*
17. There is no catch-all unit; `ratio` is replaced by `level` and `none`,
    each with allowed types and signs (R5).

Added in revision 2 (2026-11-28), from the creative-director's rulings in the
second `/design-review` (both the review recorded in commit c02cc46 and this
session's parallel review); also logged in the decision log:

18. **Fail-hard at start-up stays**; "keep" is the safety valve and checks the
    whole set before it writes (R12 step 6).
19. **Floats are 64-bit doubles** from parse onward (R3); D2 works on a
    scaled-integer grid (D2); D4's byte layout is fully specified (D4).
20. **A live revision is re-checked as a whole**; a later request that breaks
    a constraint with earlier ones is refused (R12 step 3).
21. **Live tuning reaches Input and Player Controller** through the same
    published revision, in the frame it arrives (R10).
22. **Live tuning is gated at compile time**; `live_tuning_enabled` is only an
    extra off-switch (R11, Tuning Knobs).
23. **Joins are refused by fingerprint**, not by revision number (R12).
24. **Start-up runs from any scene**, with domain reload on or off (R8).
25. **Definition-field ranges live in a per-kind limits set** (R1, added by
    the parallel review session and kept), with typed non-numeric fields and
    in-definition constraints in the schema (R9).
26. **Ore & Item Economy owns the four holdable fields** on every holdable
    kind (R2); the unit `hz` is added (R5).
27. Deferred as recommended: a development-only storm reschedule action
    (Dependencies, ADR-0004 list), validating assets when saved in the editor,
    and dev-only out-of-range live edits.

Added in revision 3 (2026-11-28), from the creative-director's rulings in the
third `/design-review`; also logged in the decision log:

28. **(a) Limits are not tuning sets**: field-limits records `limits.<kind>`
    and the shared `limits.holdable` (Ore & Item Economy), min/max/step/unit/
    type per field, no value, restart-only, fingerprinted (R1, R2, R9, D4).
29. **(b) Units**: degrees are the only angle unit (`deg`, `deg_per_s`,
    `deg_per_px`), `m_per_s2` added, no size unit; performance and test
    budgets are not game data (R1, R5).
30. **(c) Data holds only within-set constraints**; rules across sets or
    systems are owner-written CI tests, possibly advisory; the runtime catalog
    only passes or fails; valley layout spots are scene content (R2, R3, R9;
    the layout part is reopened as Open Question 10 in revision 4).
31. **(d) `live_tuning_enabled` and `catalog_load_budget_s` leave the
    catalog**: a compile-time gate plus a dev setting, and a 0.5 s test budget;
    `tuning.game_data` keeps only `live_step_big_multiplier` (R11, Tuning
    Knobs).
32. **(e) A save carries no tuning and no revision**; a fingerprint in
    `writtenBy` is a diagnostic no rule reads (R12 step 6).
33. **(f) Open conflicts are flagged to owners** in Dependencies, not edited
    in their docs.
34. **B1 Scaled-integer arithmetic**: `decimals()` from the text token,
    int64 scaled integers for D1 and D2, default float step at d0 + 2, a 2⁵³
    magnitude bound, "range too narrow" blamed on the range (D1, D2).
35. **B5 Bootstrap**: a `BeforeSceneLoad` hook loads a bootstrap scene that
    references the data list and error screen; no Addressables, no
    `Resources` (R11).
36. Validating a data asset when it is saved in the editor is no longer
    deferred (decision 27): it is added as a convenience, never blocking the
    save (R8).
37. **B6 Live batches**: each request checked against the accepted ones before
    it; `next_run` re-checked when applied and discarded on join; reset
    follows each key's `apply` (R12).
38. Deferred: exporting changes from development players (Open Question 8);
    co-op live tuning must be decided before the Tier 2a playtests (Open
    Question 3).

Added in revision 4 (2026-11-29), from the creative-director's rulings in the
fourth `/design-review`, under the designer's standing approval; also in the
review log:

39. **Checked arithmetic** in D1: building and rescaling scaled integers
    stops with `magnitude too large` on overflow or past 2⁵³; the value is
    compared at its own scale with the bound applied there, and D2's grid
    stays at the range's scale. (The creative-director suggested capping a
    value at d + 2 decimals instead; the bound at the value's scale was
    chosen because it keeps the 11-decimal rule and fixes the same overflow.)
40. **Nothing in a scene reads tuning before Ready**; scene objects register
    and are handed values at Ready. The bootstrap's roots live in
    `DontDestroyOnLoad`, with a double-load guard and statics reset at
    `SubsystemRegistration` (R8, R11, States).
41. **The editor check runs per format**: on save for ScriptableObjects, on
    import for text; "keep" runs the full R9 and re-imports text (R8, R12).
42. **R2 gains `good` (holdable), `boss`, `dest` and `upgrade`**; wardens are
    `creature.guard.*`; seeds, crops and meals are `item.*`. The renames in
    sibling docs are flagged, not made here.
43. **Held `next_run` changes are checked with each other in place**, and
    applied in order as one revision; a reset is never refused, and `live`
    keys wait for a `next_run` partner when reverting alone would break a
    constraint (R12).
44. A stepped panel value travels as an exact scaled integer, so "keep"
    writes exact text (R12 step 1).
45. Set constraints are fingerprinted; in-definition constraints (schema
    code) are not (D4).
46. Reported to the designer, not applied: live-tunable numeric definition
    fields (Open Question 9) and a layout record class (Open Question 10).
    Deferred: development-only "run with errors" (Open Question 11) and
    moving implementation detail into ADR-0004 once it exists (Dependencies).

Decided by the designer (2026-11-29):

47. **Numeric definition fields are live-tunable** in development builds
    under R12's rules; ids, references, enums and lists stay frozen (R12;
    Open Question 9). Reverses decisions 5 and 16 as they bear on live
    tuning.
48. **Layouts are a catalog record class**, kind `layout`, restart-only and
    fingerprinted; a layout mismatch blocks a co-op join (R1, R2, D4; Open
    Question 10).

Added in revision 5 (2026-11-29), from the creative-director's rulings in the
fifth `/design-review`, under the designer's standing approval; also in the
review log:

49. **`apply` on a limits field is required, with no default** (check 4), so
    no definition field goes live without its owner choosing (R1, R9, D4).
50. **A `storm` field may never be `live`**: a kind scheduled ahead or saved
    by id keeps its numbers until the next run, so the forecast storm
    arrives as forecast (R1, check 4, Player Fantasy).
51. **An action already started keeps the values it started with**, for
    tuning values and definition fields; owners may state exceptions
    (Edge Cases).
52. **A list's shape is frozen, the numbers in its items are live**: a
    recipe input's count is addressed by definition, field and index, and
    limited once per kind, field and part (`inputs[].count`) (R1, R9, R12).
53. **Layout numbers are checked here** (units `m`/`deg`, at most 3
    decimals, D1 against `limits.layout`, check 8); the encoding reuses
    D4's byte rules and its field list is ADR-0004's (R1, D4).
54. **The 100,000-step cap leaves D1**: the panel coarsens its own grid, so a
    display limit never stops start-up (D1, D2).
55. **Definitions reset per definition and per kind**, never refused, so a
    reset restores revision 1's fingerprint (R12 step 7).
56. **Lowering a count limit a save depends on needs the owner's overflow
    rule, agreed with Save & Load**; this document only states the
    requirement (R14). The rule itself is a save-format decision, reported
    to the designer.
57. Pack's cross-set checks are its CI tests, not runtime warnings (R3).
    The gated live-tuning assembly references the core, never the reverse;
    the panel is built in code; the registration hub is a static registry
    (R8, R11).

Decided by the designer (2026-11-29, round 2):

58. **A lowered count limit splits the saved stack at load**; the extra goes
    to the salvage container, never clamped or lost (R14; Save & Load R5;
    Open Question 12).
59. **A `set` kind** holds named lists of piece and tool ids with counts,
    owned by Home Valley (`set.rebuild`, `set.onboarding`), so validators
    read the rebuild and onboarding sets instead of hardcoding ids (R2).

# Combat: movesets and hit zones

*Draft 2026-12-06, from: "give specific movesets for each enemy and each weapon, just like Dark and Darker
combat; precision hitboxes that deal more damage to the head and less to the limbs".
Decided: all 16 weapons from Reference A; head 1.5x, limbs 0.6x; hit zones work both ways; walls stop swings.*

All numbers below are starting values that live in config assets, not code. Damage is before zone
multipliers. Times are seconds: windup / active / recovery.

## 1. Hit zones

Every body, player and enemy alike, has zones:

| Zone | Damage | Shape on a person |
|---|---|---|
| Head | **1.5x** | sphere at the top, about 0.24 m across |
| Torso | 1.0x | capsule from hips to shoulders |
| Arms | **0.6x** | a capsule down each side of the torso |
| Legs | **0.6x** | a capsule for each leg, hips to feet |

- **Rigged models** (bandit, hound, any later models) hang the zones on their bones, so they move with
  each animation. **Placeholder bodies** (skeleton, ghoul, cultist, Grave Knight) use the same zones,
  set by their height.
- The hound is a four-legged body: its head 1.5x, body 1x, legs 0.6x.
- A hit lands on the **first zone the weapon touches**. Each swing hits each target at most once.
- Armour reduces damage after the zone multiplier. The mace ignores half of it.
- **The player has zones too.** Crouching under a head-height slash makes it miss, and backing off a
  thrust makes it fall short. Taking a hit in the head costs 1.5x.

## 2. How a swing works

A swing is no longer a cone. It is **the weapon's blade traced along a path**, from the hand to the
tip, checked every frame (with sub-steps, so fast swings can't skip through a target):

| Path | Shape | Good for | Weakness |
|---|---|---|---|
| **Slash** (right-to-left or left-to-right) | a wide flat arc at chest height | hitting two enemies | stopped by side walls; crouching ducks it |
| **Diagonal** | an arc tilted 45° | the default cut | catches corners |
| **Overhead** | top-down arc, centre line | head hits, heavy damage | narrow: misses a sidestep |
| **Thrust** | straight jab forward | corridors (rarely hits walls), long reach | narrow, one target |
| **Sweep low** | flat arc at knee height | legs, hounds | low damage (limbs) |

- **Walls stop swings.** If the blade meets a wall, pillar or door before it finishes, the swing stops
  with a clang and a short stagger (0.35 s, the combo resets). This makes wide slashes bad in
  corridors and thrusts good there.
- What you see follows what hits: the weapon in your hands travels the same path the hit check uses.
- LMB chains the weapon's combo (press again in the window for the next attack). RMB is the weapon's
  second action (block, aim, shield, reload) as listed below. Dodge still cancels any attack before
  its active part.

## 3. Weapons

### Fighter (stamina)

| Weapon | Reach | LMB combo | RMB | Notes |
|---|---|---|---|---|
| **Longsword** | 2.4 m | Diagonal R→L 22 (0.35/0.18/0.35) · Diagonal L→R 24 · Overhead 36 (0.55/0.2/0.5) | block | all-round |
| **Greatsword** | 2.8 m | Slash R→L 34 (0.6/0.25/0.6) · Slash L→R 34 · Overhead 52 (0.85/0.25/0.75) | block (more chip damage) | two hands, slow; hits two enemies; bounces in corridors |
| **Mace** | 1.9 m | Overhead 28 (0.45/0.18/0.45) · Diagonal 26 · Overhead 40 | block | ignores half of armour; staggers skeletons and the Grave Knight more easily |
| **Axe and shield** | 2.0 m | Diagonal R→L 26 (0.45/0.2/0.45) · Overhead 34 | raise shield: blocks the front fully, low chip; **LMB while raised = shield bash** 8, staggers (0.25/0.12/0.4) | slowest moving while the shield is up |

### Ranger (stamina, arrows)

| Weapon | Reach | LMB | RMB | Notes |
|---|---|---|---|---|
| **Longbow** | arrows | hold to draw, release to loose (as now, 18–60 by draw) | aim (zoom, steadier) | arrows hit zones: a full-draw headshot is 90 |
| **Crossbow** | bolts | fire at once, 55 | aim | 2.2 s reload after each shot, walk only while reloading |
| **Twin hunting knives** | 1.6 m | Slash L 9 (0.2/0.12/0.2) · Slash R 9 · Slash L 10 · Double thrust 2 x 8 | block (weak) | fastest melee; each knife can hit in the double thrust |
| **Spear** | 3.0 m | Thrust 20 (0.35/0.18/0.4) · Thrust 20 · Sweep low 16 (0.5/0.25/0.5) | block | longest reach; thrusts never bounce; the low sweep trips hounds |

### Rogue (stamina)

| Weapon | Reach | LMB | RMB | Notes |
|---|---|---|---|---|
| **Daggers** | 1.8 m | Slash 12 (0.18/0.12/0.2) · Slash 12 · Thrust 20 | block (weak) | backstab and ambush apply (as now) |
| **Short sword** | 2.1 m | Diagonal 16 (0.28/0.15/0.3) · Diagonal 16 · Thrust 24 | block | between daggers and longsword |
| **Throwing knives** | thrown | throw a knife, 14 (0.25 s between) | aim | 6 on the belt; pick them back up from bodies and the floor; head 1.5x |
| **Hand crossbow** | bolts | fire 26 | aim | 1.4 s reload; one hand, so you can run while reloading |

### Wizard (mana)

| Weapon | Reach | LMB | RMB | Notes |
|---|---|---|---|---|
| **Staff** | 2.8 m | Slash 18 (0.4/0.2/0.45) · Overhead 26 | block | spells cast as now (Q/E) |
| **Wand** | bolt | magic bolt 10, 4 mana, every 0.45 s | aim | fast, straight, hits zones |
| **Ritual dagger** | 1.7 m | Thrust 12 (0.2/0.12/0.25) · Slash 12 | block (weak) | each hit restores 6 mana |
| **Spell orb** | orb | slow orb 22, 10 mana, bursts 1.5 m on impact (0.6/–/0.5) | aim | the burst hits every zone it touches at 1x |

## 4. Enemies

Every enemy picks from its moveset by distance and what you're doing. Each attack has its own tell
(the body tint and a pose that differs per attack) so you can read what's coming.

| Enemy | Attacks (damage, windup) | Tells and counters |
|---|---|---|
| **Bandit cutthroat** (short sword) | Diagonal slash 14 (0.5) · Double slash 10 + 10 (0.6) · Lunge thrust 18 from 3 m (0.75) | the lunge steps in: back off or sidestep; the double slash punishes blocking with low stamina |
| **Skeleton warrior** (sword and shield) | Overhead chop 18 (0.8) · Slash 14 (0.6) · Shield bash 8 + stagger (0.4, only when you block) | blocks with its shield often; hit round the shield or use a mace; sidestep the chop |
| **Ghoul** (claws) | Swipe left / right 10 each (0.35) · Flurry 3 x 7 (0.7) · Pounce into the grab (as now) | fast and low; weak to fire; dodge the pounce sideways |
| **Dire hound** (jaws) | Bite 10 at leg height (0.35) · Leap bite 14 at chest height from 4 m (0.55) | low body: low sweeps and overheads hit it; it bites legs (0.6x) unless it leaps |
| **Cultist** (caster) | Lightning bolt (as now, 0.9) · Hex: a slow 30% for 3 s (1.2) · Dagger stab 10 when you're close (0.5) | interrupt the hex by hitting it; close in fast |
| **Grave Knight** (greatsword, elite) | Overhead slam 40 (1.1) · Wide slash 34 (1.0) · Long thrust 30 from 3.2 m (0.9) · Combo slash-slash-slam (below half health) | armour halves damage (except the mace's half); slow tells: dodge through; the slash is at head height, so crouch it |

Enemy attacks trace real paths too: a bandit's slash at your head height misses if you crouch, and an
overhead you sidestep hits nothing.

## 5. Models

*(As planned on 2026-12-06; all of them have models since.)* Twelve weapons have no model yet: the greatsword, mace, axe, shield, crossbow, hunting knives, spear,
short sword, throwing knives, hand crossbow, wand, ritual dagger and spell orb. Each gets a greybox
stand-in (built from simple shapes, shaped and sized right) so it plays now. Real models come later
from a list for you to find (CC-BY or CC0 only, since the repo is public).

### In the player's hands (2026-12-29)

All 16 are shown by models now, held by the player's own arms. What hits has not changed: damage, times and paths are those above.

- **At rest** each weapon has its own place before the eyes, in the hand or hands that hold it. It hangs a little behind when the
  head turns, moves with each step and with the breath, and a heavy one is slower to follow.
- **RMB** raises it to guard; a shield comes up before the body and is pushed out to bash.
- **A blow** is drawn back, falls into its path, runs on a little and comes home. Hits are traced as before, along a straight arm
  (the left one for a left knife) and the blade on from it. The tip that is drawn is where that blade's tip is; only at the edges
  of the picture it falls some centimetres short. The hand goes a shorter way, so that it stays in sight: nothing is hit with it.
- **A hit** holds the weapon for a moment (0.05 s, taken off its recovery: the blow as a whole takes no longer); a wall throws it back.
- **Twin knives** strike in turn: the left one from the left, the right one from the right.
- **The longbow** is drawn by its string: the hand lets go, fetches an arrow and lays it on. **Crossbows** are loaded in the reload
  time: the string is pulled back, a bolt fetched and laid in the groove. **A throwing knife** leaves the hand, which comes
  back with the next. **The wand** is flicked, **the orb** hovers over the open palm and is pushed forward.
- **A skill** moves the hands as well: what is thrown or pushed goes forward, what lies on the ground down, a ward or a cry up; a whirlwind
  swings the weapon all the way across. What the skill does, and when, is unchanged.

Where the hands are on each weapon is in its own asset (`Held > Hands`), how it sways and is lit in `HandsConfig`.

## 6. Build order

1. **Hit zones and blade paths** (pure, tested math), and hits carrying their zone and point.
2. **Player swings trace the blade**, with wall stops; the four weapons held today switch over.
3. **Enemy zones** (on the bandit's and hound's bones, set by height on the others), the **enemy
   movesets** with traced attacks, and zones on the player.
4. **The remaining 12 weapons**: their data, stand-in models, and their own mechanics (crossbow
   reload, thrown knives, shield bash, wand and orb bolts, mana on hit). The shop and stash need a
   way to choose a class's weapon.
5. Evidence (screenshots of each zone hit and each weapon) and a tuning pass.

## 7. Acceptance

- A head hit does 1.5x and a limb hit 0.6x, for players and enemies, shown on the damage number.
- Each of the 16 weapons and 6 enemies plays its own moveset, as listed above.
- A wide slash in a corridor hits the wall and stops; a thrust in the same corridor does not.
- Crouching makes a head-height slash miss; sidestepping makes an overhead miss.
- Every enemy attack has a tell you can read before it lands.

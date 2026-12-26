# Gravelight: Economy (build step 7)

The first tuning pass for gold in and gold out. These numbers are on paper, not from playtests;
the first playtests should check them. Every value lives in a config asset (paths below),
so tuning means editing those assets, not code.

## Design targets

- **One good raid buys one unlock.** A successful raid that clears about half the manor should pay for
  one skill or perk (150–200 gold) with some left over for tools.
- **A death stings but doesn't end the run.** A death costs the carried gear (about 135–210 gold
  to replace) plus that raid's loot. It never costs unlocks or banked gold.
- **Unlocking a whole class takes several raids.** Three skills and three perks per class cost 1,075–1,275
  gold, which is about 2–3 good raids per class and 9–10 across all four classes. That is enough progression for a
  one-map first build.
- **Stronger picks cost more** (designer, 2026-11-30). See the unlock price table below.
- **A first visit can buy something** (designer, 2026-11-30): a new stash starts with 150 gold.
- **Nobody gets stuck.** A broke player with no weapon gets a free loaner from the quartermaster. Tools
  and ammo come along only as far as the stash holds them; only the weapon is required to raid.

## Gold in, per raid

Source: `RaidConfig` (chests), `LootConfig` (interactions), `ShopConfig` (treasure prices).

| Source | Per raid | Average |
|---|---|---|
| Chests: 6 of 9 spots hold one, 25–70 gold each | 6 × 47.5 | 285 |
| Chest treasure: 35% chance per chest, sold for 50–110 (average 77) | 6 × 0.35 × 77 | 162 |
| Cursed relic (anyone): 120–200 | | 160 |
| **Common total, full clear** | | **≈ 600** |

Class-only loot on top of that (averages):

| Class | Interactions | Average |
|---|---|---|
| Rogue | safe 80–160, pickpocket 15–40 | 148 |
| Ranger | trapped coffer 60–110, three hidden mechanisms 50–100 | 310 |
| Wizard | alchemist's seal 70–130, ritual skulls 70–130 | 200 |
| Fighter | puzzle box 60–120, and the winch: a free way into the treasury | 90 + easy treasury |

A full clear is about **700–900 gold**. A realistic raid (half the manor, then out before the
bells) is about **400–550 gold**.

### Free loot (designer, 2026-12-03)

- **Barrels** can be searched by anyone for free, once a raid. 35% are empty; the rest
  hold 1 to 6 gold (`RaidConfig.BarrelGold`, `BarrelEmptyChance`). The manor's eight
  barrels together average about 18 gold, less than one chest, so they are a small
  reward for looking around and never a reason to skip the locks.
- **Loose treasure** lies in the open and is simply picked up. Each map places more
  spots than it fills: 4 are filled per raid (`RaidConfig.ActiveLooseTreasures`).
  Sale prices (`ShopConfig.Treasures`): bone dice 8, iron-bound tankard 15, bronze bell 30,
  silver goblet 40, ancient coin 50, silver chalice 60, illuminated book 70,
  gold candlestick 75, jeweled ring 90, pearl necklace 95, sapphire brooch 110,
  golden idol 140. The dearest ones sit deepest (treasury, reliquary).

## Gold out

| Cost | Price | Why |
|---|---|---|
| Skill unlock | 150–300 | See the unlock price table: stronger skills cost more. A middle skill is about one good raid. |
| Perk unlock | 125–250 | Perks are smaller boosts, priced by strength the same way. |
| Replacement weapon | 80 (90 for the longbow) | Under a fifth of a raid, so dying with your only weapon is painful but survivable. |
| 3 lockpicks | 30 | Lockpicks break; a raid uses 1–3. |
| 20 arrows | 25 | The ranger's ammo. |
| Holy water | 25 | Makes the cursed relic safer. |
| Disarm kit / pry bar | 40 / 35 | The ranger's tools, lost on death. |
| 3 reagents / 3 ritual candles | 30 / 30 | The wizard's consumables. |
| Legendary relic | 220 | Opens the warded vault (250–400, average 325), so a successful vault returns about 100 profit. Losing the relic on a death is the risk. It was 350 at first, which made the vault lose money on average; I lowered it in this pass. |

**Cost of a death** = the weapon (80) + 3 lockpicks (30) + holy water (25), plus class tools
(ranger +75, wizard +60), so **135–210 gold** of gear plus everything found that raid.

## Unlock prices (`ShopConfig.SkillPrices`, `PerkPrices`)

Each class's two starting skills and two starting perks are free, including Vanish and Blink. The rest are
priced by how much they change a fight:

| Class | Skills | Perks | Whole class |
|---|---|---|---|
| Fighter | Battle Cry 150, Charge 200, Whirlwind Cleave 250 | Bulwark 125, Heavy Hitter 175, Second Wind 200 | 1,100 |
| Ranger | Snare Trap 150, Hunter's Mark 200, Wolf Companion 300 | Tracker 125, Light Step 150, Scavenger 175 | 1,100 |
| Rogue | Caltrops 150, Poisoned Blades 200, Shadowstep 250 | Light Fingers 125, Fleet Foot 150, Escape Artist 200 | 1,075 |
| Wizard | Frost Nova 200, Arcane Ward 200, Chain Lightning 300 | Arcane Sight 125, Elemental Attunement 200, Spell Echo 250 | 1,275 |

Starting gold is 150: enough for the cheapest skill, or a perk plus tools, on the first shop visit.

## The bells

At 15 minutes (`RaidConfig.BellTime`) the bells toll and two dire hounds are let loose at the
gatehouse, hunting by scent. They push the player toward an exit without a hard timer. The HUD
counts down to the bells.

## Randomized raids

- **Chests:** `ActiveChests` (6) of the 9 chest spots hold a chest each raid.
- **Enemies:** each enemy turns up with `EnemyChance` (75%), and every room keeps at least
  `MinEnemiesPerRoom` (1). Sleepers (the pickpocket targets) and the Grave Knight always appear.
  Everyone else stands up to `EnemyJitter` (1.5 m) from their usual spot.
- **Exits:** 2 of the 4 exits are open, chosen at random, as before.
- **Replays:** each raid logs its seed. `RaidSession.SetSeed` replays a reported raid exactly.

## Open questions for the designer

1. ~~**The treasury is fighter-only in practice.**~~ **Resolved (designer, 2026-11-30):** the warded vault is the
   end-game vault any class can open. A locked **postern door** (Master lock, any class with a lockpick)
   now leads from the Library into the Treasury beside the portcullis. The fighter's winch stays the
   quick, pick-free way in.
2. ~~**Starting gold**~~ **Resolved (designer, 2026-11-30):** new stashes start with 150 gold.
3. ~~**Unlock prices are flat.**~~ **Resolved (designer, 2026-11-30):** stronger picks cost more; see the table above.

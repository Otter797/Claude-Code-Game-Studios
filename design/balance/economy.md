# Gravelight: Economy (build step 7)

The first tuning pass for gold in and gold out. These numbers are on paper, not from playtests;
the first playtests should check them. Every value lives in a config asset (paths below),
so tuning means editing those assets, not code.

## Design targets

- **One good raid buys one unlock.** A successful raid that clears about half the manor should pay for
  one skill or perk (150–200 gold) with some left over for tools.
- **A death stings but doesn't end the run.** A death costs the carried gear (about 135–210 gold
  to replace) plus that raid's loot. It never costs unlocks or banked gold.
- **Unlocking a whole class takes several raids.** Three skills and three perks per class cost 1,050 gold,
  which is about 2–3 good raids per class and 8–10 across all four classes. That is enough progression for a
  one-map first build.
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
| Fighter | puzzle box 60–120, plus the treasury behind the portcullis (its chests and the vault) | 90 + treasury |

A full clear is about **700–900 gold**. A realistic raid (half the manor, then out before the
bells) is about **400–550 gold**.

## Gold out

| Cost | Price | Why |
|---|---|---|
| Skill unlock | 200 | One good raid. Skills change how a class plays, so they cost more than perks. |
| Perk unlock | 150 | Perks are smaller boosts. |
| Replacement weapon | 80 (90 for the longbow) | Under a fifth of a raid, so dying with your only weapon is painful but survivable. |
| 3 lockpicks | 30 | Lockpicks break; a raid uses 1–3. |
| 20 arrows | 25 | The ranger's ammo. |
| Holy water | 25 | Makes the cursed relic safer. |
| Disarm kit / pry bar | 40 / 35 | The ranger's tools, lost on death. |
| 3 reagents / 3 ritual candles | 30 / 30 | The wizard's consumables. |
| Legendary relic | 220 | Opens the warded vault (250–400, average 325), so a successful vault returns about 100 profit. Losing the relic on a death is the risk. It was 350 at first, which made the vault lose money on average; I lowered it in this pass. |

**Cost of a death** = the weapon (80) + 3 lockpicks (30) + holy water (25), plus class tools
(ranger +75, wizard +60), so **135–210 gold** of gear plus everything found that raid.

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

1. **The treasury is fighter-only in practice.** The warded vault is meant to be open to anyone with a legendary relic, but it sits
   behind the portcullis, and only a fighter can work the winch. Should another class get in another way
   (a key, a second door), or is the treasury the fighter's payoff?
2. **Starting gold** is 0. Give a first-timer something to spend (say 150) so the shop matters on day one?
3. **Unlock prices are flat.** Should strong picks (Vanish, Blink, Volley) cost more than weaker ones?

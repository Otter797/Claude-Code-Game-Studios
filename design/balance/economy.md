# Gravelight: Economy (build step 7)

The first tuning pass for gold in and gold out. These numbers are on paper, not from playtests;
the first playtests should check them. Every value lives in a config asset (paths below),
so tuning means editing those assets, not code.

## Design targets

- **One good raid buys one unlock.** A successful raid that clears about half the manor should pay for
  one skill or perk (150–200 gold) with some left over for tools.
- **A death stings but doesn't end the run.** A death costs the carried gear (about 135–210 gold
  to replace, and what was worn: 100 for a set of leather, 480 for a set of plate) plus that raid's loot. It never
  costs unlocks or banked gold.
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

### What fits in the bag (designer, 2026-12-31: "more like Tarkov or Dark and Darker")

Before, everything found was carried at once, however much it was. Now it has to fit in the bag.

- **The bag has 9 by 5 places** (`RaidConfig.BagColumns`, `BagRows`) for what is brought and what is found.
  Coins need no room. A thing takes as much room as it is big (`RaidConfig.ItemSizes`): a ring 1, a goblet 2,
  a book 4, the golden idol 6. Supplies of a kind share one block; every treasure has its own.
- **A hoard is worth what it was worth before.** A random part of its gold, `RaidConfig.FindsShare` (25 to 85%),
  becomes treasures that fetch as much; the rest stays coins. At most `MostFinds` (5) things, and nothing that fetches
  less than a tenth of what the whole hoard is worth, so a rich one is not full of trifles.
- **The cursed relic is now what its altar is worth**: it fetches 140 (`ShopConfig.Treasures`), the rest of the
  altar's 120 to 200 gold lies there in coins. It was worth nothing by itself before.
- **New: now and then a supply in a chest** (`SupplyChance`, 20%): one or two lockpicks, up to six arrows, or one
  holy water, candle, reagent or disarm kit.
- **What is put down stays in the raid**, in a sack on the floor.

How much room a raid's loot needs, from 6,000 raids rolled on paper with these numbers (the class's gear takes 5 to 13 places):

| Class | Free places | Half the map: places needed | does not fit | All of it: places needed | does not fit |
|---|---|---|---|---|---|
| Fighter (with the vault) | 39 | 29 | 17% of raids | 58 | 99% |
| Rogue | 40 | 27 | 9% | 54 | 94% |
| Ranger | 32 | 34 | 52% | 67 | 100% |
| Wizard | 37 | 28 | 19% | 57 | 99% |

So a short raid seldom has to choose, and clearing the map always does. What has to stay behind then is worth about 60 to 180
gold when the worst for its room is left first: a full clear earns less than before, and a second raid pays more than a longer one.

| Treasure | Fetches | Places | Gold for each place |
|---|---|---|---|
| Sapphire brooch | 110 | 1 | 110 |
| Jeweled ring | 90 | 1 | 90 |
| Ancient coin | 50 | 1 | 50 |
| Pearl necklace | 95 | 2 | 48 |
| Cursed relic | 140 | 4 | 35 |
| Silver chalice | 60 | 2 | 30 |
| Golden idol | 140 | 6 | 23 |
| Silver goblet | 40 | 2 | 20 |
| Gold candlestick | 75 | 4 | 19 |
| Illuminated book | 70 | 4 | 18 |
| Bronze bell | 30 | 2 | 15 |
| Bone dice | 8 | 1 | 8 |
| Iron-bound tankard | 15 | 4 | 4 |

### Armour (designer, 2026-12-31: "Do it all")

Pieces for head, body, hands and feet, in leather, mail or plate. Values: `ArmourConfig.Pieces`; prices: `ShopConfig.Items`.

- **A piece protects what it covers and nothing else**, from blows and arrows, not from fire, frost, lightning or poison.
  What it stops comes off before the perks count.
- **Heavier is slower and is heard from farther.** At 3.6 m/s on foot and with a bandit's 3.4 m/s behind, leather gets away,
  mail just keeps level, and plate has to fight. Enemies notice someone in full plate from 30% farther.
- **Who wears what** (`ClassConfig.HeaviestArmour`): the fighter everything, the ranger up to mail, the rogue and the wizard leather.
- **It is lost on a death like everything else.** New stashes, and once every stash from before, get one set of leather.

| Set | Stops | Slows | Walks, m/s | Heard | Costs (head, body, hands, feet) | The fence pays |
|---|---|---|---|---|---|---|
| Leather | 15% | 2% | 3.53 | as without | 20 + 45 + 15 + 20 = 100 | 45 |
| Mail | 25% | 6% | 3.38 | 15% farther | 50 + 110 + 40 + 50 = 250 | 100 |
| Plate | 40% | 12% | 3.17 | 30% farther | 90 + 220 + 70 + 100 = 480 | 195 |

How many blows to the body it takes to fell someone (100 health, hardest to weakest blow, without perks):

| Enemy | Nothing worn | Leather | Mail | Plate |
|---|---|---|---|---|
| Bandit, 10–18 | 6–10 | 7–12 | 8–14 | 10–17 |
| Skeleton, 8–18 | 6–13 | 7–15 | 8–17 | 10–21 |
| Ghoul, 7–10 | 10–15 | 12–17 | 14–20 | 17–24 |
| Dire hound, 10–14 | 8–10 | 9–12 | 10–14 | 12–17 |
| Thief, 7–14 | 8–15 | 9–17 | 10–20 | 12–24 |
| Grave Knight, 28–40 | 3–4 | 3–5 | 4–5 | 5–6 |

So leather forgives about one blow more, and plate about two in three more than nothing worn. A set of leather costs a quarter of
what a realistic raid brings in, mail half of it, plate all of it: whoever wears plate every time has to get out with it at least every
second time.

**Found:** every chest holds a piece with a chance of 12% (`ArmourConfig.ChestChance`), so less than one a raid; of ten pieces six are leather,
three mail and one plate (`Often`). Mott gives two fifths of the new price (`ShopConfig.ArmourSellsFor`), so that adds about 14 gold
to a full clear. It needs room: 4 places, a body piece 6.

## Gold out

| Cost | Price | Why |
|---|---|---|
| Skill unlock | 150–300 | See the unlock price table: stronger skills cost more. A middle skill is about one good raid. |
| Perk unlock | 125–250 | Perks are smaller boosts, priced by strength the same way. |
| Replacement weapon | 80 (90 for the longbow) | Under a fifth of a raid, so dying with your only weapon is painful but survivable. |
| A set of armour | 100 leather, 250 mail, 480 plate | See "Armour" above. Nobody needs it to raid. |
| 3 lockpicks | 30 | Lockpicks break; a raid uses 1–3. |
| 20 arrows | 25 | The ranger's ammo. |
| Holy water | 25 | Makes the cursed relic safer. |
| Disarm kit / pry bar | 40 / 35 | The ranger's tools, lost on death. |
| 3 reagents / 3 ritual candles | 30 / 30 | The wizard's consumables. |
| Legendary relic | 220 | Opens the warded vault (250–400, average 325), so a successful vault returns about 100 profit. Losing the relic on a death is the risk. It was 350 at first, which made the vault lose money on average; I lowered it in this pass. |

**Cost of a death** = the weapon (80) + 3 lockpicks (30) + holy water (25), plus class tools
(ranger +75, wizard +60), so **135–210 gold** of gear plus what was worn (100 to 480) and everything found that raid.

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

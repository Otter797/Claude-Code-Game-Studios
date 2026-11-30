# Gravelight: Model Shopping List

Everything the first build (one map, Ashford Manor, all 4 classes) needs to look
highly realistic in Unity HDRP. Design source: `design/game-brief.md`.

## What to look for in every model

- **Format:** FBX (preferred) or a Unity package. Avoid models that only come as .blend or .max.
- **Textures:** PBR, metallic/roughness or HDRP-ready (albedo, normal, mask map). 2K is fine for props and 4K for hero assets (weapons in hand, enemies, the elite).
- **Characters:** rigged to a **Humanoid** skeleton so Unity can retarget animations (Mixamo-compatible rigs work).
- **Polycount:** LODs included is a big plus. Aim for under 60k triangles per character at LOD0 and under 20k per weapon.
- **Licence:** commercial use allowed if you might ever sell the game. Note each model's licence when you download it.
- **Good sources:** Fab (includes the free Quixel Megascans library), the Unity Asset Store (filter for HDRP), Sketchfab (downloadable and CC-BY or paid), Mixamo (free animations), and Polyhaven (free textures and HDRIs).

**Priority:** **P1** is needed for build step 1 (fighter vs. bandits in a greybox room). **P2** covers the rest of the first build. **P3** is nice to have; placeholders work.

---

## 1. Player characters

First-person means you mostly see **arms and hands**. A full body is still needed for your shadow, for looking down, and for the class-select screen.

| # | Model | Notes | Priority |
|---|---|---|---|
| 1.1 | First-person arms, armored (gauntlets, mail sleeves) | Fighter | P1 |
| 1.2 | First-person arms, leather bracers and fingerless gloves | Ranger | P2 |
| 1.3 | First-person arms, dark wrapped leather, bare fingers | Rogue | P2 |
| 1.4 | First-person arms, robed sleeves, rings | Wizard | P2 |
| 1.5 | Full-body Fighter: plate and mail knight | Humanoid rig | P2 |
| 1.6 | Full-body Ranger: hooded, leather, quiver | Humanoid rig | P2 |
| 1.7 | Full-body Rogue: hooded, dark leathers, mask | Humanoid rig | P2 |
| 1.8 | Full-body Wizard: robes, hood or hat | Humanoid rig | P2 |

Tip: a single **modular medieval character pack** with interchangeable armor sets can cover 1.5–1.8, and a **first-person arms pack** often includes several glove and sleeve variants that cover 1.1–1.4.

## 2. Weapons (held in first person, so these need to look great up close)

| # | Model | Class | Priority |
|---|---|---|---|
| 2.1 | Longsword | Fighter | P1 |
| 2.2 | Greatsword (two-handed) | Fighter | P2 |
| 2.3 | Flanged mace | Fighter | P2 |
| 2.4 | Bearded axe | Fighter | P2 |
| 2.5 | Heater or kite shield | Fighter | P1 |
| 2.6 | Longbow + arrow | Ranger | P2 |
| 2.7 | Crossbow + bolt | Ranger | P2 |
| 2.8 | Hunting knife (×2, or one mirrored) | Ranger | P2 |
| 2.9 | Spear | Ranger | P2 |
| 2.10 | Quiver | Ranger | P3 |
| 2.11 | Dagger (pair) | Rogue | P2 |
| 2.12 | Short sword | Rogue | P2 |
| 2.13 | Throwing knife | Rogue | P2 |
| 2.14 | Hand crossbow | Rogue | P2 |
| 2.15 | Wizard staff (carved wood, crystal head) | Wizard | P2 |
| 2.16 | Wand | Wizard | P2 |
| 2.17 | Ritual dagger (curved, ornate) | Wizard | P2 |
| 2.18 | Spell orb / focus crystal | Wizard | P2 |

## 3. Enemies (rigged, Humanoid where possible)

| # | Model | Notes | Priority |
|---|---|---|---|
| 3.1 | Bandit cutthroat | Ragged leathers and hood, a few variants or colours if possible | P1 |
| 3.2 | Cultist | Robed and masked, casts spells | P2 |
| 3.3 | Skeleton warrior | Holds a shield and rusted sword | P2 |
| 3.4 | Ghoul | Gaunt and hunched; may need a custom rig | P2 |
| 3.5 | Dire hound / wolf | Quadruped with its own animations (run, bite, lunge, sniff, die) | P2 |
| 3.6 | Grave Knight (elite) | Large, heavily armored undead knight with a huge weapon | P2 |
| 3.7 | Wolf companion | The ranger's skill; can reuse 3.5 with a different texture | P3 |

## 4. Animations

Mixamo covers most humanoid animations for free. You need:

- **Enemies (each humanoid):** idle, walk, run, strafe, attack ×2–3, block, hit reaction, stagger, knockdown and get-up, death ×2, plus cast for the cultist and grab and lunge for the ghoul.
- **First-person arms:** usually come with the arms pack or a weapon animation pack: idle, swing combos per weapon type, block, bow draw and release, crossbow reload, spell cast, interact or pick up, lockpick pose. **This is the hardest set to find.** A pack that sells "first-person melee animations" plus "first-person bow" is ideal. If none fits, I can build simple procedural swings in code.
- **Hound:** see 3.5.

## 5. Loot and interactable objects (the heart of the game)

| # | Model | Used by | Priority |
|---|---|---|---|
| 5.1 | Wooden treasure chest (lid separate, so it can open) | Lockpicking | P1 |
| 5.2 | Iron-banded strongbox | Lockpicking | P2 |
| 5.3 | Lockable wooden door (door separate from the frame) | Lockpicking | P2 |
| 5.4 | Padlock + lockpick + tension wrench (close-up detail) | Lockpicking minigame | P1 |
| 5.5 | Old iron wall safe or floor safe with a separate dial and door | Safe cracking | P2 |
| 5.6 | Framed oil paintings, several, with the frame able to swing open | Hidden mechanisms | P2 |
| 5.7 | Bookshelf (can be a moving secret door), wall sconce lever, loose stone | Hidden mechanisms | P2 |
| 5.8 | Ritual skulls: human skulls, candles, altar or bone shrine | Ritual skulls | P2 |
| 5.9 | Alchemy table: flasks, bottles, mortar and pestle, wax-sealed coffer | Alchemist's seal | P2 |
| 5.10 | Ornate reliquary or puzzle box with separate moving parts | Puzzle box | P2 |
| 5.11 | Portcullis + winch / windlass with chains | Winch & portcullis | P2 |
| 5.12 | Rune-carved stone vault door + glowing rune stones | Warded rune vault | P2 |
| 5.13 | Cursed idol on an altar (gold or obsidian) | Cursed relic | P2 |
| 5.14 | Tripwire, pressure plate, dart-trap wall, swinging blade | Trap disarming | P2 |
| 5.15 | Sleeping or sitting enemy pose; coin purse and keys on a belt | Pickpocketing (reuses 3.1 with animations) | P3 |

## 6. Treasure and items

| # | Model | Priority |
|---|---|---|
| 6.1 | Gold coins (pile + single coin) | P1 |
| 6.2 | Coin purse | P1 |
| 6.3 | Gems (several cuts and colours) | P2 |
| 6.4 | Goblets, chalices, jewelled crown, necklace, rings | P2 |
| 6.5 | Legendary objects for rune vaults (e.g. an ancient sigil, a crystal heart, a crown key): 2–3 distinctive items | P2 |
| 6.6 | Disarm kit (leather roll of tools) | P2 |
| 6.7 | Pry bar | P2 |
| 6.8 | Reagent bottles and herbs | P2 |
| 6.9 | Ritual candles | P2 |
| 6.10 | Holy water flask | P2 |
| 6.11 | Health potion, mana potion | P2 |
| 6.12 | Bandages | P3 |

## 7. Environment: Ashford Manor

A **modular medieval castle or manor interior kit** covers most of this. Megascans has excellent free medieval surfaces and props.

| # | Model | Priority |
|---|---|---|
| 7.1 | Modular stone walls, floors, ceilings, arches, stairs, pillars (interior) | P1 (greybox until then) |
| 7.2 | Modular manor exterior: facade, windows, roof, gatehouse, garden walls | P2 |
| 7.3 | Crypt / cellar kit: vaulted stone, alcoves, sarcophagi, ossuary bones | P2 |
| 7.4 | Chapel set: pews, altar, stained-glass window | P2 |
| 7.5 | Great hall props: long table, chairs, chandelier, fireplace, banners, tapestries | P2 |
| 7.6 | Library props: bookshelves, books, desks, scrolls, lecterns | P2 |
| 7.7 | Servants' wing: beds, chests of drawers, kitchen props, barrels, crates | P2 |
| 7.8 | Lighting props: candles, candelabras, torches, wall sconces, lanterns | P1 |
| 7.9 | Clutter: cobwebs, rubble, broken furniture, bones, rugs, rotting food | P3 |
| 7.10 | Dead garden: bare trees, dead hedges, overgrown well, gravestones, iron fence | P2 |
| 7.11 | Ground textures and decals: wet stone, moss, mud, blood, scorch marks | P2 |
| 7.12 | Exit markers: gate, cellar hatch, rope ladder, glowing waystone | P2 |
| 7.13 | Stash / hub room: armor stands, weapon racks, a locked strongroom, merchant table | P2 |

## 8. Effects and sky (often free, optional to source)

- Night-sky HDRI with moonlight (Polyhaven): P2
- Fire, embers, smoke, magic, blood and dust VFX: I can make these in Unity's VFX Graph, but a VFX pack speeds things up (P3)

## 9. Audio (not models, but needed for realism)

I'll give you a full sound list later. The big items: footsteps on stone and wood, weapon swings and impacts, bowstrings, spell sounds, enemy voices, lock clicks and the safe dial, creaking doors, ambient wind and dripping, and music.

---

**Minimum to start (all P1):** 1.1, 2.1, 2.5, 3.1 with Mixamo animations, 5.1, 5.4, 6.1, 6.2, 7.1, 7.8. Everything else can wait until the fighting feels right.

When you've got them, put them in a folder on your PC (for example `Downloads/Gravelight-models/`) and tell the Unity session which number each file is.

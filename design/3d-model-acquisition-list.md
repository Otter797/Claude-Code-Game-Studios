# 3D Model Acquisition List

Your to-do list for finding Gravelight's models, in the order they will improve the game most.
Tick each one off as you get it. The full specs (format, polycount, licence) are in
[model-list.md](model-list.md); the numbers in brackets point there.

**How to hand them over:** drop the files in the project or a folder such as
`Downloads/Gravelight-models/`, and tell me the number. FBX or glTF both work; glTF imports through
glTFast, like the wolf and the safe. Note each model's licence: CC-BY models need a line in
[CREDITS.md](../CREDITS.md), and I add it when I wire the model in.

## Have

- [x] Dire hound: "Animated Wolf" by emptypen2477, CC-BY (3.5)
- [x] Strongbox safe: "Old iron safe" by Kirilllucas, CC-BY (5.5)
- [x] A spare grey wolf, "Grey Wolf Rebuilt" by kenchoo, CC-BY, in Downloads. It could become the ranger's Wolf Companion (3.7); not wired in yet.
- [x] Longsword (2.1): in the game as the player's sword and the bandit, skeleton and Grave Knight blades
- [x] Kite shield (2.5): on the skeleton and the Grave Knight
- [x] Treasure chest (5.1): all lockable chests, with its own opening lid and gold
- [x] Wall torch, lantern, candlestick (7.8): wall torches, exit lanterns, loot candles
- [x] Postern door (5.3), portcullis and winch (5.11, from the city gate)
- [x] Alchemy table (5.9), ritual skulls (5.8)
- [x] Barrels and a crate: room dressing
- [x] Two modular dungeon kits (7.1): imported; the undercity uses both (Modular Dungeon for rooms, Underground Dungeon Kit for tunnels). Ashford Manor's walls and floors are clad with the Underground Dungeon Kit

## Get next: on screen every raid

- [x] Bandit cutthroat (3.1): in the game as "Medieval Civilian 3" by Leonardo Carvalho (Sketchfab Standard licence, already Mixamo-rigged) with six Mixamo sword-and-shield animations and the longsword in hand. The Viking was dropped: its bent right arm broke the Mixamo auto-rig.
- [ ] First-person arms (1.1): downloaded 2026-12-04, A1-d for fighter and ranger, A1-c for rogue and wizard; not wired in yet
- [ ] Modular stone interior: walls, floors, ceilings, pillars, arches (7.1)

## Get next: loose treasure items (in the game as gold greybox shapes)

Each lies in the open on a crate or the floor and is picked up with F. They are small,
so low-poly is fine: about 500 to 3,000 triangles each, one material. The model goes in
the item's `Model` slot in `RaidConfig.LooseTreasures`; `Height` there sets its size.

- [x] Bone dice, a pair (about 5 cm)
- [x] Pewter tankard (16 cm): the model is a wooden mug with bands of iron, so in game it is the "Iron-bound tankard"
- [x] Bronze hand bell (14 cm)
- [x] Ancient coin, or a small stack (3 cm)
- [x] Silver goblet (18 cm)
- [x] Silver chalice, wider and richer than the goblet (22 cm)
- [x] Illuminated book, closed, with clasps (8 cm thick)
- [x] Gold candlestick (30 cm). Not the wooden one already in the game.
- [x] Jeweled ring (3 cm)
- [x] Pearl necklace, lying coiled (4 cm high)
- [x] Ruby brooch (4 cm): the model's stones are blue, so in game it is the "Sapphire brooch"
- [x] Golden idol, a small statue (26 cm)

Also for the searchable barrels:

- [ ] A barrel with a loose or missing lid, so a searched barrel can look opened (optional)

## Then: the other enemies

- [ ] Cultist, robed and masked (3.2)
- [ ] Skeleton warrior with shield and sword (3.3)
- [ ] Ghoul, gaunt and hunched (3.4)
- [ ] Grave Knight, large armored undead with a huge weapon (3.6)

## Then: the other classes' hands and weapons

- [ ] Rogue arms (1.3), daggers (2.11)
- [ ] Wizard arms (1.4), staff (2.15)
- [ ] Ranger arms (1.2), longbow and arrow (2.6)

## Then: loot and rooms

- [ ] Paintings with swinging frames (5.6), bookshelf, lever, loose stone (5.7)
- [ ] Puzzle box / reliquary (5.10)
- [ ] Portcullis and winch (5.11), a heavy wooden door for the treasury postern (5.3)
- [ ] Rune-carved vault door (5.12), cursed idol (5.13), traps (5.14)
- [ ] Gold coins and coin purse (6.1, 6.2), gems (6.3). The treasure items (6.4) are listed one by one above.
- [ ] Room sets: great hall (7.5), library (7.6), servants' wing (7.7), crypt (7.3), chapel (7.4)

## Later (nice to have)

- [ ] Full-body class models for shadows and the stash screen (1.5 to 1.8)
- [ ] The remaining weapons (2.2 to 2.4, 2.7 to 2.10, 2.12 to 2.14, 2.16 to 2.18)
- [ ] Manor exterior and dead garden (7.2, 7.10), clutter (7.9), stash room (7.13)
- [ ] Night-sky HDRI (section 8)

---

# Texture list: a medieval city

Textures (surface materials) for building a whole medieval city, as opposed to the one manor.
A city is a new map, and the brief keeps "more than one map" out of the first build, so treat this
as the shopping list for the next one.

**What to look for in every texture**

- **Tileable PBR material sets**, not single images: base colour (albedo), normal, roughness (or a
  mask map), ambient occlusion and height.
- **Resolution:** 2K is enough for most; 4K for ground and walls the player stands close to.
- **Free sources with safe licences:** Poly Haven and ambientCG (both CC0, no credit needed), and
  Megascans through Fab. Note the licence of anything else.
- Several variants of the common ones (three stone walls, two cobbles) matter more than one perfect
  one: repetition is what makes a city look fake.

## Get first: the surfaces that cover most of the screen

- [ ] Cobblestone street, 2 variants (worn main road, rough back alley)
- [ ] Packed dirt and mud road, with a wet/puddle variant
- [ ] Rough stone wall (rubble masonry), 2 variants
- [ ] Cut stone blocks (ashlar) for rich buildings, the keep and city walls
- [ ] Plaster / wattle-and-daub, 3 variants (clean, stained, crumbling to show the lath)
- [ ] Dark timber beams for half-timbered houses (plain and weathered)
- [ ] Wooden planks for floors, doors, shutters and carts (new, old, rotten)
- [ ] Clay roof tiles
- [ ] Slate roof tiles
- [ ] Thatch roofing
- [ ] Wooden roof shingles

## Then: districts and landmarks

- [ ] City wall and tower stone: large weathered blocks, plus a mossy base variant
- [ ] Brick, 2 variants (red, and old soot-darkened)
- [ ] Flagstone paving for squares, the market and church floors
- [ ] Church and cathedral stone: pale limestone, plus carved trim
- [ ] Stained glass, 3 or 4 designs, and plain leaded window glass
- [ ] Marble or polished stone for the rich quarter and the keep interior
- [ ] Castle interior: whitewashed stone, painted plaster
- [ ] Dock wood: wet, salt-stained planks and pilings
- [ ] Sewer and cellar: slimy brick, wet stone, rusted grate
- [ ] Stable and farm: straw, hay, manure-soiled dirt

## Then: ground and nature

- [ ] Grass (short and trampled) and a grass-to-dirt blend
- [ ] Gravel and sand for yards and the riverbank
- [ ] River and harbour water (normal map and foam)
- [ ] Tree bark (oak, birch) and leaf/branch cards
- [ ] Ivy and moss for walls
- [ ] Forest floor: leaves, roots, mud

## Then: metal, cloth and trim

- [ ] Wrought iron: dark, pitted (gates, hinges, bars, lanterns)
- [ ] Rusted iron and chain
- [ ] Bronze and tarnished copper (bells, statues, roofs gone green)
- [ ] Gold leaf and brass trim
- [ ] Rough cloth and canvas (market awnings, sacks, tents)
- [ ] Fine fabric: velvet, brocade, embroidered banners in 3 or 4 colours
- [ ] Leather (worn and tooled)
- [ ] Rope and woven wicker

## Then: decals, the layer that makes it look lived in

Decals are transparent overlays placed on top of the surfaces above.

- [ ] Dirt, grime and soot streaks under windows and chimneys
- [ ] Water stains, leaks and damp patches
- [ ] Moss and lichen patches
- [ ] Cracks and broken plaster
- [ ] Puddles and mud splashes
- [ ] Blood (fresh and dried), scorch marks
- [ ] Wheel ruts and footprints
- [ ] Painted shop signs, heraldry, guild marks and notices
- [ ] Chalk marks and graffiti (thieves' signs suit the game)

## Sky and light

- [ ] Night-sky HDRI with moon (already on the model list, section 8)
- [ ] Overcast day HDRI and a sunset HDRI, if the city is ever shown by day
- [ ] Light cookies: window shapes, lantern patterns, tree-leaf shadows

**Rough count:** about 45 tileable materials and 25 decals cover a convincing city. The first block
(11 items) is enough to block out streets and houses.

---

# Free model suggestions (searched 2026-12-01)

Candidates for the model list above, top to bottom. Licences and details come from search listings,
not from opening every page: **check the licence on each page before downloading.** "CC-BY" means
free for commercial use with a credit line (I add it to CREDITS.md); "CC0" needs no credit.
Avoid anything marked NC (non-commercial) or ND (no changes).

An honest caveat: free *realistic, rigged* characters are rare. Props and weapons are easy to find;
for the bandit, cultist and ghoul the realistic options are thin, and a paid pack or Mixamo may be
the practical route.

## Get next

- **Bandit (3.1):** no realistic free rigged bandit turned up.
  - [Mixamo](https://www.mixamo.com) (free with an Adobe account, royalty-free for games): pick a
    rough-looking humanoid character and download it with idle, walk, run, attack, hit and death
    animations. Best practical option.
  - [Viking/Medieval Game Character](https://sketchfab.com/3d-models/vikingmedieval-game-character-a9e99a47d2a24957ab6c08c9e57ad48c) by CGenesis, CC-BY, rigged; a viking, but passes for a brigand.
  - [Rogue Outfit](https://sketchfab.com/3d-models/rogue-outfit-477f807ae58740c9a6c060abc3db2235) by LucasPresoto, CC-BY; rig not confirmed.
  - Second search, 2026-12-03 (still no free, realistic, rigged *and* animated bandit):
    - The Viking above is confirmed on its page: CC-BY 4.0, free download, rigged, PBR, 68.9k triangles, **no animations**. Pair it with Mixamo animations. Best look for the brick manor.
    - [Fantasy Bandit](https://cgtrader.com/free-3d-models/character/man/fantasy-bandit) on CGTrader: free, rigged, with idle, walk, run, hit, two attacks and two deaths; OBJ/DAE, royalty-free licence (not CC); a reviewer reported missing textures. Page not opened.
    - [Animated Defender AKA Brigand](https://opengameart.org/node/13021) on OpenGameArt, CC-BY 3.0: walk, run, two attacks, idle, sleep, die; old low-poly look. Page not opened.
    - [Cloaked Assassin](https://sketchfab.com/3d-models/cloaked-assassin-1c3a03b47c624628852602a27cb650f2): full sword animation set, but 1.4k triangles and no free download or licence on the page. Probably paid.
    - Paid: [3D Medieval Bandit pack](https://itch.io/game-assets/newest/released/tag-animation/tag-characters/tag-medieval) on itch.io, $2.99, rigged with five animations; [Mercenary](https://sketchfab.com/3d-models/mercenary-09e7e5e9d2144e0e9884ac74969ad794) by Slayver, PBR, Sketchfab store.
    - Ruled out: Stylized Medieval Character Pack (non-commercial), Bobrito Bandito (cartoon), 7 Piece Bandit Armor (MetaHuman clothing only).
- **Fighter first-person arms (1.1):** nothing free and medieval.
  - [FPS arms (rigged only)](https://opengameart.org/content/fps-arms-rigged-only) by para, CC0; bare arms.
  - [Medieval Glove](https://sketchfab.com/3d-models/medieval-glove-db46d2149f7546afbbd959de6090fdf3) by Flenehens, to dress them; licence to check.
  - Paid if you want it done: Ironbelly "Medieval FP Arms" on Fab.
- **Longsword (2.1):**
  - [Medieval Longsword, Realistic Game-Ready Asset](https://sketchfab.com/3d-models/medieval-longsword-realistic-game-ready-asset-e249d41c42e7488fb50b4fbce608870a) by mbvisuals1, CC-BY, 4K PBR, 602 triangles. First choice.
  - [Longsword](https://sketchfab.com/3d-models/longsword-34f01f2301064fa086dce7fd26b2f9fe) by Schwermy, CC-BY, FBX with full PBR maps, about 2k triangles.
- **Shield (2.5):**
  - [Medieval Kite Shield](https://sketchfab.com/3d-models/medieval-kite-shield-ef454e3700a7462eb27af245e685529a) by iedalton, CC-BY, PBR, worn steel and wood.
  - [Medieval Wood Heater Shield](https://sketchfab.com/3d-models/medieval-wood-heater-shield-2a3aba2c1ef041168fab0c595e2e5882) by iedalton, CC-BY, PBR.
- **Treasure chest (5.1):**
  - [Medieval Treasure Chest, animated](https://sketchfab.com/3d-models/medieval-treasure-chest-animated-719d7c1639a64cdebb878fdf1ce26dcf) by Theo Kain, CC-BY, grimy 15th-century look, about 1.8k triangles, opens.
  - [Treasure Chest, Game Ready](https://sketchfab.com/3d-models/treasure-chest-game-ready-3d-model-ceec8fbb57614ab9986ebb77b298ae2a) by jonas_hilschmann, CC-BY, PBR, optional open/close animation.
  - [Poly Haven treasure chest](https://polyhaven.com/a/treasure_chest), CC0, very detailed (103k triangles), pirate style.
- **Torches and lighting (7.8):**
  - [Medieval Wall Torch](https://sketchfab.com/3d-models/medieval-wall-torch-77db436da2844cbfb4dde0bb9b396835) by Kigha, CC-BY, PBR, 1.7k triangles. First choice for the wall torches.
  - Poly Haven, all CC0: [Wooden Lantern 01](https://polyhaven.com/a/wooden_lantern_01), [Wooden Candlestick](https://polyhaven.com/a/wooden_candlestick), [Lantern Chandelier 01](https://polyhaven.com/a/lantern_chandelier_01).
- **Stone interior kit (7.1):**
  - [Medieval Underground Dungeon, Modular Asset Kit](https://sketchfab.com/3d-models/medieval-underground-dungeon-modular-asset-kit-4cf57713a01a443b988f5a9ef5c1eda0) by Andrew Jepson, CC-BY.
  - [Modular Dungeon](https://sketchfab.com/3d-models/modular-dungeon-c4d0cbde62b748caa58e40699477f8cd) by DJMaesen, CC-BY, snaps to a 1 m grid, 4K maps.
  - [Medieval castle modular kits (interior)](https://sketchfab.com/3d-models/medieval-castle-modular-kits-interior-bde29c804d6247c59d29a2ade11e69bc) by Pedram Ashoori, CC-BY, light.
  - Stylized, not realistic, but complete and CC0: [KayKit Dungeon Remastered](https://kaylousberg.itch.io/kaykit-dungeon-remastered).

## The other enemies

- **Cultist (3.2):**
  - [Hooded Monk](https://sketchfab.com/3d-models/hooded-monk-3d-model-e2cd13635f78459581edde8f2c0d79bb) by soysascha, CC-BY; rig not confirmed (Mixamo can auto-rig a humanoid).
  - [PBR Shadowkin Mage (Rigged)](https://sketchfab.com/3d-models/pbr-shadowkin-mage-rigged-7aab96637055455297d158584b1602cd) by Ferocious Industries, CC-BY, rigged humanoid; Japanese-inspired look.
- **Skeleton warrior (3.3):**
  - [Skeleton animated](https://sketchfab.com/3d-models/skeleton-animated-9210377c7a514cf6b48a31b9d3991ff3) by danielmclogan, CC-BY, animated skeleton warrior.
  - [Skeleton Warrior, Animated Low-Poly Enemy](https://sketchfab.com/3d-models/skeleton-warrior-animated-low-poly-enemy-dfeb342871204ecba0ae25f48c487738) by Arsyuta777, CC-BY, idle/walk/attack; stylized.
  - Stylized CC0 fallback: [KayKit Skeletons](https://kaylousberg.itch.io/kaykit-skeletons).
- **Ghoul (3.4):** nothing suitable found. Try Mixamo's zombie-type characters, or search Sketchfab for "ghoul rigged" with the downloadable and CC-BY filters.
- **Grave Knight (3.6):**
  - [Medieval Knight Armor (Low-poly / Rigged)](https://sketchfab.com/3d-models/medieval-knight-armor-low-poly-rigged-428913948904425e8daec81eea9aa287) by INKXO, CC-BY, PBR, rigged; check the licence, another INKXO pack is non-commercial.
  - [Medieval Armor](https://sketchfab.com/3d-models/medieval-armor-dbcd31e6a64f4c4d9567af998e5e2451) by Mitro123, CC-BY, 14th-century plate, heavy (101k triangles), rig not confirmed.

## The other classes

- **Rogue daggers (2.11):** [Ornate Fantasy Dagger](https://sketchfab.com/3d-models/ornate-fantasy-dagger-4464620eb2b245c4bd502d5bbf1ea41e) by FrieDev, CC-BY, game-ready. [DirgeBlade](https://sketchfab.com/3d-models/dirgeblade-4e5a7a001dbc450e85af5817c15eed29) by Aniket P, 4K PBR, licence to check.
- **Wizard staff (2.15):** [Mage Staff (game ready asset)](https://sketchfab.com/3d-models/mage-staff-game-ready-asset-e69f6628ec6242b880c893b9da0b9d6c) by Pixel Life, CC-BY, PBR; hand-painted look. [wizard staff](https://sketchfab.com/3d-models/wizard-staff-f35dadbddca94c16a7e0bf41f65e7d65) by Kabir, CC-BY.
- **Ranger longbow (2.6):** no realistic free longbow found. Search Sketchfab for "longbow" or "recurve bow" with the downloadable and CC-BY filters.
- **Rogue, wizard and ranger arms (1.2 to 1.4):** same answer as the fighter's arms: the CC0 FPS arms, re-dressed.

## Loot and rooms

- **Ritual skulls (5.8):** [Human Skull](https://sketchfab.com/3d-models/human-skull-c1502aad23804c3db52f8c7d8c13e07e) by Incg5764, low-poly with 2K PBR. [Human skull FREE](https://sketchfab.com/3d-models/human-skull-free-7081b32caeda47b5a0ef4d039f244b6e) by roxyjungle, CC-BY, photo-scanned, 88k triangles.
- **Alchemy table (5.9):** [Alchemy Table, game model](https://sketchfab.com/3d-models/alchemy-table-game-model-ecc545e35e7c4d5dba91f94b98ba95b5) by Marcin Cecot, CC-BY, 1.6k triangles, 2K PBR. [Realistic potions](https://sketchfab.com/3d-models/realistic-potions-ea64e2adedd14dbea7ffc0599b7a5c4e) by czarnyxhd, CC-BY.
- **Portcullis and winch (5.11):** [Medieval City Gate](https://sketchfab.com/3d-models/medieval-city-gate-e379d065c2674a5db7c437eef98e2a23) by Daan van Leeuwen, CC-BY, 4.1k triangles, with a portcullis that raises. [Castle Portcullis](https://sketchfab.com/3d-models/castle-portcullis-33eaedccd4e54f4d979520ddef356a31) by MOJackal, CC-BY, heavy (96k triangles).
- **Postern door (5.3):** [Medieval Wooden Door](https://sketchfab.com/3d-models/medieval-wooden-door-411a4caf3d3649d898dd5d6afcb3c36d) by conkin, CC-BY, realistic, 2K PBR, low-poly. [Old Medieval Church Door](https://sketchfab.com/3d-models/old-medieval-church-door-431d218d33b04fcca4028bf4dc32c6c6) by 3DHelga, CC-BY, iron-bound with a padlock, heavy (108k triangles).
- **Gold and treasure (6.1 to 6.4):** [Coin](https://sketchfab.com/3d-models/coin-4d1caeb6fdf84cfbb1c5f0c5a63e7b03) by Monther, CC-BY, PBR. [Pile Of Coins](https://sketchfab.com/3d-models/pile-of-coins-57696781b083431685ff74889156d371) by SebastianSosnowski, CC-BY, 88k triangles.
- **Barrels, crates and room dressing (7.5 to 7.7):** Poly Haven, CC0 and realistic: [Wooden Barrels 01](https://polyhaven.com/a/wooden_barrels_01), [Wooden Crate 01](https://polyhaven.com/a/wooden_crate_01). [Medieval Table PBR](https://sketchfab.com/3d-models/medieval-table-pbr-1fa7a1b3ea1c439c94bfda93be4c700a) by Dudzy, CC-BY.
- **Nothing found yet for:** paintings with swinging frames (5.6), bookshelf (5.7), puzzle box (5.10), rune vault door (5.12), cursed idol (5.13), traps (5.14), great hall, library, crypt and chapel sets. The stand-ins I built stay until you find these.

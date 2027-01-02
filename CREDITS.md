# Gravelight: Credits

## Third-party models (CC-BY-4.0)

**Changed (2026-12-26), every .glb model named on this page:** on the way into the game its pictures are packed for the graphics
card, and those larger than 2048 pixels are halved, by `Assets/Gravelight/Editor/ModelImport/PackedGlbImporter.cs`. The downloaded
files themselves are unchanged.

- "Animated Wolf" (https://sketchfab.com/3d-models/animated-wolf-0d82257ee1454f87a05458980e43f1b2)
  by emptypen2477 (https://sketchfab.com/emptypen2477), licensed under CC-BY-4.0
  (http://creativecommons.org/licenses/by/4.0/). Used for the dire hound and the ranger's wolf.
  **Changed (2026-12-25):** the game draws the fur through a cut-out made from the model's own fur picture
  (`Assets/Gravelight/Textures/Enemies/hound_fur_cut.png`, material `Assets/Gravelight/Materials/Enemies/Hound_Fur.mat`,
  both made by `Assets/Gravelight/Editor/HoundFur.cs`): each fur card is clear but for its tuft of strands. The
  download has no cut-out, so each card drew as a solid plate. The downloaded files are unchanged.
- "Old iron safe" (https://sketchfab.com/3d-models/old-iron-safe-8f5ed6f1b2f0400f8630349e7b484a99)
  by Kirilllucas (https://sketchfab.com/Kirill_Rostovtsev), licensed under CC-BY-4.0
  (http://creativecommons.org/licenses/by/4.0/).
  **Not used since 2026-12-28:** a safe of its kind is centuries younger than this house. The strongbox in the maps is our own,
  made in code by `Assets/Gravelight/Editor/Strongbox.cs`. The downloaded files are unchanged.

- "Medieval Longsword - Realistic Game-Ready Asset" (https://sketchfab.com/3d-models/medieval-longsword-realistic-game-ready-asset-e249d41c42e7488fb50b4fbce608870a)
  by mbvisuals1, CC-BY-4.0. Used for the player's sword and enemy swords.
- "Medieval Kite Shield" (https://sketchfab.com/3d-models/medieval-kite-shield-ef454e3700a7462eb27af245e685529a)
  by iedalton, CC-BY-4.0. Used for the skeleton's and the Grave Knight's shields.
- "Medieval Treasure Chest - animated" (https://sketchfab.com/3d-models/medieval-treasure-chest-animated-719d7c1639a64cdebb878fdf1ce26dcf)
  by Theo Kain, CC-BY-4.0. Used for the lockable chests.
- "Medieval Wall Torch" (https://sketchfab.com/3d-models/medieval-wall-torch-77db436da2844cbfb4dde0bb9b396835)
  by Kigha, CC-BY-4.0. Used for the wall torches.
- "Medieval Wooden Door" (https://sketchfab.com/3d-models/medieval-wooden-door-411a4caf3d3649d898dd5d6afcb3c36d)
  by conkin, CC-BY-4.0. Used for the treasury postern door.
  **Changed (2026-12-25):** the game shows a leaf cut from it to fill its doorway: turned to its mirror image, drawn out
  to the doorway's width, without its round head and its hinge pins (`postern_leaf.prefab` in
  `Assets/Gravelight/Models/Decor/Made/`, made by `Assets/Gravelight/Editor/PosternLeaf.cs`); the downloaded file itself is unchanged.
- "Medieval City Gate" (https://sketchfab.com/3d-models/medieval-city-gate-e379d065c2674a5db7c437eef98e2a23)
  by Daan van Leeuwen, CC-BY-4.0. Its grate is the portcullis. (Its winch part stands in for the
  fighter's winch only where `winch.glb`, listed below, is missing.)
- "Alchemy Table - game model" (https://sketchfab.com/3d-models/alchemy-table-game-model-ecc545e35e7c4d5dba91f94b98ba95b5)
  by Marcin Cecot, CC-BY-4.0. Used under the alchemist's seal.
- "Human skull FREE" (https://sketchfab.com/3d-models/human-skull-free-7081b32caeda47b5a0ef4d039f244b6e)
  by roxyjungle, CC-BY-4.0. Stands in for the ritual skulls only where the altar table, `sacrifice_table.glb` further down,
  is missing: that has skulls of its own.
- "Medieval Underground Dungeon - Modular Asset Kit" (https://sketchfab.com/3d-models/medieval-underground-dungeon-modular-asset-kit-4cf57713a01a443b988f5a9ef5c1eda0)
  by Andrew Jepson, CC-BY-4.0. Used for the Undercity's tunnels.
  **Changed (2026-12-26):** only its shapes are shown, in stone from the scanned surfaces listed further down
  (`Assets/Gravelight/Editor/UndercityStone.cs`); the downloaded file itself is unchanged.
- "Modular Dungeon" (https://sketchfab.com/3d-models/modular-dungeon-c4d0cbde62b748caa58e40699477f8cd)
  by DJMaesen, CC-BY-4.0. Used for the Undercity's rooms.
  **Changed (2026-12-26):** only its shapes are shown, each room in a stone of its own, made in the same way. The walls of a room are
  drawn in two parts, by which way they look, and its free pillars have a jacket of stone of our own; the downloaded file itself is
  unchanged.
- Loose treasures (batch 1, chosen 2026-12-04), each CC-BY-4.0, by Sketchfab user:
  - "Old Dice | Maya Study" (https://sketchfab.com/3d-models/e2fafbbc4b454125866f7568b6b880f4) by mark-peters: bone dice.
    **Changed (2026-12-25):** its grey is shown tinted to the colour of bone (`bone_dice_True.mat` in
    `Assets/Gravelight/Materials/Treasures/`, made by `Assets/Gravelight/Editor/TrueColours.cs`); the downloaded file itself is unchanged.
  - "Medieval Tankard" (https://sketchfab.com/3d-models/d95203038a9841d1b6f87b28c2e347aa) by Kigha: iron-bound tankard.
    **Changed (2026-12-25):** its maker left the drink one flat violet. The game shows it with ale and foam painted over that
    in copies of its pictures (`pewter_tankard_Ale.mat` in `Assets/Gravelight/Materials/Treasures/`, made by
    `Assets/Gravelight/Editor/TankardAle.cs`); the downloaded file itself is unchanged.
  - "Hand Bell" (https://sketchfab.com/3d-models/15e050f94f7c401c88d203d66493921c) by YieldingMist206: bronze bell.
    **Changed (2026-12-25):** its metal, painted as blue-grey iron, is shown as bronze in copies of its picture
    (`bronze_bell_True.mat` in `Assets/Gravelight/Materials/Treasures/`, made by `Assets/Gravelight/Editor/TrueColours.cs`);
    the downloaded file itself is unchanged.
  - "Fantasy Designed Coins - (Gold, Silver, Copper)" (https://sketchfab.com/3d-models/71a3526b3403419f97717865afb27a41) by Kigha: ancient coins.
  - "Decretive Medieval Goblet (Free)" (https://sketchfab.com/3d-models/090a0d261897437a9aa4776b040edc40) by wolfgar74: silver goblet.
    **Changed (2026-12-25):** its dull brown, marked as no metal in the file, is shown as tarnished silver in copies of its
    pictures (`silver_goblet_True.mat`, in the same folder and made by the same script); the downloaded file itself is unchanged.
  - "Gold Chalice (game ready asset)" (https://sketchfab.com/3d-models/f6eb9d3174064b88a28b660b991cb0c1) by apariciosilva3D: silver chalice (recoloured).
  - "Elder grimoire" (https://sketchfab.com/3d-models/11b0a3ac1f5b487f873fdf957ab0b038) by madziam: illuminated book.
  - "Ornate Antique Candlestick" (https://sketchfab.com/3d-models/cb0da4f8de694e1a9a3f58911f218a1c) by avatrass: gold candlestick.
  - "Gold Ancient Ring Green Gem Stone (game-ready)" (https://sketchfab.com/3d-models/913eef8fe39646be94faa9fdd3626ea8) by delandi: jeweled ring.
    **Changed (2026-12-25):** its band, marked see-through in the file, is drawn solid (`jeweled_ring_lambert1_Solid.mat` in
    `Assets/Gravelight/Materials/Treasures/`); the downloaded file itself is unchanged.
  - "Pearl Necklace" (https://sketchfab.com/3d-models/badddc19523f4dc08344e8da5b143dae) by C.U.V: pearl necklace.
  - "Brooch - large ruby emeralds gold" (https://sketchfab.com/3d-models/1f51096857cb46c5a2bd1ef8bc2c1803) by Magicmix: sapphire brooch.
    **Changed (2026-12-26):** its gold, in facets in the file, is shaded smoothly on the way into the game
    (`Assets/Gravelight/Editor/ModelImport/Smoothing.cs`); the downloaded file itself is unchanged.
  - "Game ready, antique bronze idol" (https://sketchfab.com/3d-models/d2115ac19bb846c5a0ef5a18be12b1be) by SFMAT4: golden idol.
    **Changed (2026-12-25):** its old bronze and green patina are shown as worn gold in copies of its pictures
    (`golden_idol_True.mat` in `Assets/Gravelight/Materials/Treasures/`, made by `Assets/Gravelight/Editor/TrueColours.cs`);
    the downloaded file itself is unchanged.
- Gear and relics (chosen 2026-12-05), each CC-BY-4.0, by Sketchfab user. Photographed for the
  inventory pictures in `Assets/Gravelight/Icons/Items/`:
  - "Dagger (game-ready)" (https://sketchfab.com/3d-models/dagger-game-ready-7fb4219b990d474abcfd83478d608be5) by Delandi: daggers.
    **Not used since 2026-12-29:** the rogue's daggers are the Ornate Medieval Dagger (below), in the hand and in the picture.
  - "Wizard Staff" (https://sketchfab.com/3d-models/wizard-staff-58f829b40e2a4054a1b5bcaa1b12add3) by Gw1p: staff.
  - "Wooden Bow Free" (https://sketchfab.com/3d-models/wooden-bow-free-a762abcffc27478caf19dfaac086485d) by Red_Ilya: longbow.
    **Changed (2026-12-29):** the bow in the ranger's hands is a copy with a second shape, its string drawn and its limbs bent
    (`held_longbow.prefab`, made by `Assets/Gravelight/Editor/WeaponModels.cs` in `Assets/Gravelight/Models/Decor/Made/`); the downloaded file itself is unchanged.
  - "Quiver and Arrows" (https://sketchfab.com/3d-models/quiver-and-arrows-078aa762143e4c399edcf4529e76340e) by Finley Searle: arrows.
  - "Lockpick set" (https://sketchfab.com/3d-models/lockpick-set-5708718ee0834e458d07c605be20d137) by Leiona Chung: lockpick.
  - "PBR Crowbar Game Ready" (https://sketchfab.com/3d-models/pbr-crowbar-game-ready-7be0661092ae444882d19814e5de2853) by Eric Wallbank: pry bar (recoloured).
  - "Well Used Pliers" (https://sketchfab.com/3d-models/well-used-pliers-a3a6436253c244cca0c280b9b4026c4b) by Arthur Krut: disarm kit (recoloured).
  - "Potion Flask" (https://sketchfab.com/3d-models/potion-flask-598809e9ebab4dad8b26c456e7271b76) by Incg5764: holy water; without its cork (taken off by `HeldFlask.cs`) also the flask that is poured over the cursed relic.
    **Changed (2026-12-25):** the purple potion in it is photographed as clear water; the downloaded file itself is unchanged.
  - "Pestle And Mortar" (https://sketchfab.com/3d-models/pestle-and-mortar-923082ddddf64fbe8b2548e5819bad53) by FlukierJupiter: reagents.
  - "Candles" (https://sketchfab.com/3d-models/candles-92bb9f59fd9046b1beb9dca6b21489e2) by thegraphicsgeek: ritual candles.
  - "The Golden Amulet Of The Sacred Few" (https://sketchfab.com/3d-models/the-golden-amulet-of-the-sacred-few-5b4f10d2575648f19c1722a9d6b1f539) by Trockk: legendary relic (recoloured: its flat orange is photographed as gold), and in the player's hand at a warded vault, in gold, with glass set in its gaps and a cord to hold it by.
  - "Cursed Skull" (https://sketchfab.com/3d-models/cursed-skull-39dab1f41dd54b95a3a7da715e86285e) by Nick Scott: cursed relic, and the idol on the cursed relic's altar.

The two dungeon kits are not in this repository (210 MB and 94 MB; see `.gitignore`). Download the
glTF/.glb of each from the links above and save it as
`Assets/Gravelight/Models/UndergroundDungeonKit/UndergroundDungeonKit.glb` and
`Assets/Gravelight/Models/ModularDungeon/ModularDungeon.glb`. Without them the Undercity's rooms and
tunnels are missing.

The licences of the models above are as listed on their Sketchfab pages when they were chosen
(2026-12-01; the treasures 2026-12-04; gear and relics 2026-12-05); the .glb downloads carry no licence file. The wolf and safe have theirs next to the
model in `Assets/Gravelight/Models/`.

## Furniture, decor, props and weapons (step 35, chosen 2026-12-06)

Each of these is CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/) as listed on its Sketchfab page on
2026-12-06, downloaded as the 1K-texture .glb into `Assets/Gravelight/Models/Decor/<file>.glb`. Packs are used
a part at a time and every model is scaled to fit; some are not placed in a map yet.

- `armour.glb`: "Medieval Armour" (https://sketchfab.com/3d-models/4dde0658a7f04d91b92b64a33901ceb5) by NE14ABJ (https://sketchfab.com/NE14ABJ).
  **Changed (2026-12-23):** the armour stands in the maps are a copy with the arms lowered to the sides (the model
  holds them out). `Assets/Gravelight/Editor/ArmourPose.cs` makes the copy, saved in `Assets/Gravelight/Models/Decor/Posed/`;
  the downloaded file itself is unchanged.
  **Changed (2026-12-25):** the cape's two materials, marked see-through in the file, are cut out by their picture instead
  (`ArmourCapeFront_Cut.mat`, `ArmourCapeBack_Cut.mat`), so its torn edges stay and the armour no longer shows through it.
  **Changed (2027-01-01):** the pictures of the great helm, the steel cuirass and the steel greaves that lie in the bag
  (`Assets/Gravelight/Icons/Items/`) are photographs of parts cut out of that copy, taken by `Assets/Gravelight/Editor/Wardrobe.cs`.
- `arrow.glb`: "CC0 - Wooden Arrow" (https://sketchfab.com/3d-models/cab3cc4e956e469db3b9e431110fbbcd) by plaggy (https://sketchfab.com/plaggy).
  **Changed (2026-12-25):** the arrows that bows let fly, a volley's and the crossbows' bolts are copies of it, turned to point
  along their flight and given a steel head; the bolt is shorter and stouter. `Assets/Gravelight/Editor/FlightModels.cs` makes
  the copies, saved in `Assets/Gravelight/Models/Decor/Made/`; the downloaded file itself is unchanged.
- `bearded_axe.glb`: "Worn Bearded Axe" (https://sketchfab.com/3d-models/7fd0b45db9c847a5beb5248256363ea5) by wadej71499 (https://sketchfab.com/wadej71499).
- `bed.glb`: "Wooden Bed" (https://sketchfab.com/3d-models/d87c066434b44927b6e864ee354d4f46) by FlukierJupiter (https://sketchfab.com/FlukierJupiter).
- `blacksmith.glb`: "Asset Pack - Blacksmith Equipment" (https://sketchfab.com/3d-models/0f358eaab21d4e70836ad855de34c423) by MikeFarrant (https://sketchfab.com/MikeFarrant).
  **Changed (2026-12-25):** the forge's embers glow brighter (`Forge_Lit.mat`); the downloaded file itself is unchanged.
- `bomb.glb`: "CC0 - Bomb" (https://sketchfab.com/3d-models/d0ea548218ee47ce97e195d2f199a9de) by plaggy (https://sketchfab.com/plaggy).
- `bookcases.glb`: "Wooden Bookcases with Books" (https://sketchfab.com/3d-models/d0618ac16b2a4a87b9b6c7d5e6765626) by mtcollings (https://sketchfab.com/mtcollings).
- `books.glb`: "Elegan old book pack" (https://sketchfab.com/3d-models/4cc9ecf0531b463dada8262851ca87f8) by boglarka4 (https://sketchfab.com/boglarka4).
  **Changed (2026-12-23):** the library's book piles are its single books laid flat and stacked by
  `Assets/Gravelight/Editor/BookPiles.cs`, saved in `Assets/Gravelight/Models/Decor/Made/`; the downloaded file itself is unchanged.
- `bricks_pile.glb`: "Bricks Pile 02" (https://sketchfab.com/3d-models/f6e69df7b0a1473498e551a81a942d81) by RandomScan (https://sketchfab.com/RandomScan).
  **Not placed since 2026-12-23:** the scan stands on its own pale patch of ground, so no map uses it; rubble is the
  stone heap made from Rock Moss Set 02 (below). The decor catalogue still lists it, set into the floor.
- `caltrop.glb`: "Military caltrop - 8k textures, fbx, obj" (https://sketchfab.com/3d-models/e248102df0c64fde97e5647ddb5ab823) by SarahC (https://sketchfab.com/SarahC).
- `candelabra.glb`: "Medieval Candelabra (Free Download)" (https://sketchfab.com/3d-models/a3467b35348244b6a26897d46f218f86) by neversleep (https://sketchfab.com/neversleep).
  **Changed (2026-12-25):** the picture its flames were made for is not in the file, so they drew as white blocks. The game
  uses a copy with our own flames in their place (`candelabra_lit.prefab`, made by `Assets/Gravelight/Editor/CandleFlames.cs`
  in `Assets/Gravelight/Models/Decor/Made/`); the downloaded file itself is unchanged.
- `candles_pack.glb`: "Candles Asset Pack" (https://sketchfab.com/3d-models/56a68205dae649a388c6e3ba04145a9e) by emarshall (https://sketchfab.com/emarshall).
- `carpet.glb`: "Old Persian Carpet_14_MB" (https://sketchfab.com/3d-models/08fee343183d4287a9ac8269ec4e97c5) by ahmagh2e (https://sketchfab.com/ahmagh2e).
  Also hung on a wall, unchanged, as the Undercity's "Old tapestry" (2026-12-23).
  **Changed (2026-12-25):** on the manor's floors lies a copy pressed flat, its folds most of all (`carpet_flat.prefab`, made
  by `Assets/Gravelight/Editor/FlatCarpet.cs` in `Assets/Gravelight/Models/Decor/Made/`); the downloaded file itself is unchanged.
- `cauldron.glb`: "Cauldron" (https://sketchfab.com/3d-models/969634fbc14f40feb263409aa3c3ed5d) by DarrenMcnerney3D (https://sketchfab.com/DarrenMcnerney3D).
- `chair.glb`: "Medieval Chair" (https://sketchfab.com/3d-models/a22b2efd6a5d46e0a32f69d41575f38c) by Seth7Santos (https://sketchfab.com/Seth7Santos).
- `chandelier.glb`: "Medieval Chandelier" (https://sketchfab.com/3d-models/dd8b8bd637b5420badb323d5ec82a948) by Kevin.Popescu (https://sketchfab.com/Kevin.Popescu).
  **Changed (2026-12-25):** its flames and lit wax glow brighter (`fire_Lit.mat`, `Chandelier_SHD_Lit.mat`); the downloaded
  file itself is unchanged.
- `chapel_altar.glb`: "Altar" (https://sketchfab.com/3d-models/29ebc65093eb4ca2ba1ef18ad007ef3b) by jeremy.diederich (https://sketchfab.com/jeremy.diederich).
  **Not used since 2026-12-25:** it is a round floor with benches and a cross. The altar in the maps is our own, made in code
  by `Assets/Gravelight/Editor/StoneAltar.cs` (its shape and its pictures of stone and linen).
- `coffins.glb`: "Wooden Coffins (Free)" (https://sketchfab.com/3d-models/23f49c5ab417455a9d8fca828919354e) by Shaddy (https://sketchfab.com/Shaddy).
- `coin_pile.glb`: "Pile of Coins (3)" (https://sketchfab.com/3d-models/8c7efafa0470436688b67c90a5b423fb) by SebastianSosnowski (https://sketchfab.com/SebastianSosnowski).
- `crossbow.glb`: "Medieval Crossbow" (https://sketchfab.com/3d-models/cc36ed347db340d59bd2ec7b06ae0d63) by iedalton (https://sketchfab.com/iedalton).
  **Changed (2026-12-29):** the one in the player's hands is a copy with a second shape, its string drawn and its bow bent
  (`held_crossbow.prefab`, made by `Assets/Gravelight/Editor/WeaponModels.cs` in `Assets/Gravelight/Models/Decor/Made/`); the downloaded file itself is unchanged.
- `crystal_ball.glb`: "Crystal Ball" (https://sketchfab.com/3d-models/23e1b3d8c0f843e0960c673d932712f2) by Yanez-Designs (https://sketchfab.com/Yanez-Designs).
- `cultist.glb`: "Cultist Tpose" (https://sketchfab.com/3d-models/4ed6ff150848409b99ef64f6d61310a9) by bumstrum (https://sketchfab.com/bumstrum).
  **Changed (2026-12-29):** the gloved arms that the player sees as their own are cut out of it, smoothed, and their sleeves drawn out
  (`gloves_*.asset` in `Assets/Gravelight/Models/Arms/`, made by `Assets/Gravelight/Editor/ArmsModel.cs`); the downloaded file itself is unchanged.
  **Changed (2027-01-01):** the leather gloves, mail gauntlets and steel gauntlets of the armour are built on those arms: cuffs, straps, rings
  and plates of our own over them (`leather_gloves_*.asset`, `mail_gauntlets_*.asset`, `steel_gauntlets_*.asset`, made by
  `Assets/Gravelight/Editor/Gauntlets.cs`). The pictures of the three pairs, of the mail hauberk and of the mail chausses in the bag are
  photographs of them and of its clothes, covered with our own mail (`Assets/Gravelight/Editor/Wardrobe.cs`).
- `dungeon_props.glb`: "Modular Dungeon Props" (https://sketchfab.com/3d-models/62ccabc4e78b4822ac8c5af74fe9c66a) by just_polygons (https://sketchfab.com/just_polygons).
- `fireplace.glb`: "Medieval Fireplace (Free)" (https://sketchfab.com/3d-models/36b73510064943d2b7a08918339dfb99) by wolfgar74 (https://sketchfab.com/wolfgar74). Changed: its logs are drawn
  charred, with embers glowing in their cracks (`Hearth_Logs.mat`), and lie on a bed of our own embers under our own flames, both made
  by `Assets/Gravelight/Editor/HearthFire.cs`; the downloaded file itself is unchanged.
- `ghoul.glb`: "Ghoul" (https://sketchfab.com/3d-models/f37f43b23fd541df8a2926571acfce70) by bumstrum (https://sketchfab.com/bumstrum).
- `gravestones.glb`: "gravestone pack" (https://sketchfab.com/3d-models/915174119a454fa7b2573a9e3bddac8b) by Tardis121 (https://sketchfab.com/Tardis121).
- `hand_crossbow.glb`: "Medieval Crossbow (Game Model)" (https://sketchfab.com/3d-models/697aa7fee7894ad2aa0e87ebc1b9d631) by makivic (https://sketchfab.com/makivic).
  **Changed (2026-12-29):** the one in the player's hand is a copy with a second shape, its string drawn and its bow bent
  (`held_hand_crossbow.prefab`, made by `WeaponModels.cs` like the crossbow's); the downloaded file itself is unchanged.
- `iron_chest.glb`: "Medieval Chest" (https://sketchfab.com/3d-models/037b03a3e0274279be4b93b7c7cedf01) by aiv (https://sketchfab.com/aiv).
- `lectern.glb`: "lectern" (https://sketchfab.com/3d-models/17562d27f70b4b4a834cd778cd5e6c06) by distant_voices (https://sketchfab.com/distant_voices).
- `mace_iedalton.glb`: "Medieval One Handed Mace" (https://sketchfab.com/3d-models/112423ffd5ba441f80dcca5083dc4f71) by iedalton (https://sketchfab.com/iedalton).
- `old_chest.glb`: "Old wooden chest" (https://sketchfab.com/3d-models/45f93c78e5174036801bfb535c139ac7) by Tim0 (https://sketchfab.com/Tim0).
  **Changed (2026-12-25):** the trapped coffer is a copy that opens: its lid is cut off along the seam and hollowed, a way in is
  cut through the board under it, and what was cut is lined with wood from the chest's own picture (`trap_coffer.prefab`, made by
  `Assets/Gravelight/Editor/TrapCoffer.cs` in `Assets/Gravelight/Models/Decor/Made/`); the downloaded file itself is unchanged.
- `ornate_container.glb`: "Small ornate container" (https://sketchfab.com/3d-models/0957c16d627644c8bc97ff19f42493ff) by Peter.Nox (https://sketchfab.com/Peter.Nox).
  **Changed (2026-12-25):** the puzzle box is a copy cut into the bowl and its lid, with the lid put on until the box is solved
  (`puzzle_box.prefab`, made by `Assets/Gravelight/Editor/PuzzleBox.cs`, in the same folder); the downloaded file itself is unchanged.
- `parchment.glb`: "Rolled Parchment" (https://sketchfab.com/3d-models/90df513fa91e42d8a2c56801ddac97fd) by heledahn (https://sketchfab.com/heledahn).
- `pedestal.glb`: "Antique Classical Pedestal Stands Type B" (https://sketchfab.com/3d-models/5a0f90d0aefe47118791be3dd7bbdcfa) by Mad_Lobster_Workshop (https://sketchfab.com/Mad_Lobster_Workshop).
- `pew.glb`: "Church bench 2" (https://sketchfab.com/3d-models/5ff95fc42d3643dc870f8958fd3fed2d) by dwelfster (https://sketchfab.com/dwelfster).
- `rat.glb`: "Rat Animated" (https://sketchfab.com/3d-models/cba5c3b8a946499083b4adfbb6d568b8) by Shintokin (https://sketchfab.com/Shintokin).
- `ritual_dagger.glb`: "Ritual Dagger" (https://sketchfab.com/3d-models/5fdb36e9a21b4cffb77f0ec82ecb373f) by normalmapenjoyer (https://sketchfab.com/normalmapenjoyer).
- `roman_altar.glb`: "Roman Small Antique Altar" (https://sketchfab.com/3d-models/ac096adbc8c7402a97f64e7767d2d5f1) by Helley (https://sketchfab.com/Helley).
  **Changed (2026-12-25):** under the cursed relic its marble is shown darker, as if by age and candle smoke (`Altar_OldMarble.mat` in
  `Assets/Gravelight/Materials/Decor/`, made by `Assets/Gravelight/Editor/DecorAssets.cs`); the downloaded file itself is unchanged.
- `round_shield.glb`: "Medieval Shield" (https://sketchfab.com/3d-models/b98b8f64d935415aab0fe9b70074511f) by CGArtem (https://sketchfab.com/CGArtem).
  **Changed (2026-12-29):** the player's own has an iron handle on its back, made in code (`held_shield.prefab`, made by
  `Assets/Gravelight/Editor/WeaponModels.cs` in `Assets/Gravelight/Models/Decor/Made/`); the downloaded file itself is unchanged.
- `sack.glb`: "Sack_v2" (https://sketchfab.com/3d-models/74f60f70effb486faf645519b3dae1a9) by thedrone (https://sketchfab.com/thedrone).
- `sacrifice_table.glb`: "Sacrifice Table" (https://sketchfab.com/3d-models/99d4eff5fe0544b9bf22b7a0b69cb169) by DivyeSh.PanchAl (https://sketchfab.com/DivyeSh.PanchAl).
  **Changed (2026-12-26):** its skulls and its jaw are also stacked, with long bones of our own, into the bone walls under the
  city and lie about on the floors there (`bone_wall`, `bones_loose` in `Assets/Gravelight/Models/Decor/Made/`). For that the
  blood was taken off their picture and the bone darkened with age (`bones_old_*.png`), by `Assets/Gravelight/Editor/OldBones.cs`
  and `BoneWall.cs`. On the way into the game the shading of its skulls is closed where the file has it cut, from the brow to
  the nape (`Assets/Gravelight/Editor/ModelImport/Smoothing.cs`). The downloaded file itself is unchanged.
- `seax.glb`: "Seax Sword" (https://sketchfab.com/3d-models/06c33a65b47e409b84c607b1e79c63a1) by iedalton (https://sketchfab.com/iedalton).
- `sewer_kit.glb`: "Sewer" (https://sketchfab.com/3d-models/111adce13a9941eab89e83eb0f311ed4) by bumstrum (https://sketchfab.com/bumstrum).
- `short_sword.glb`: "Anglo-Saxon Short Sword" (https://sketchfab.com/3d-models/fc3d98bfa527439c8cc8d5afe0467fef) by iedalton (https://sketchfab.com/iedalton).
- `skeleton_lord.glb`: "Skeleton Lord" (https://sketchfab.com/3d-models/a3f7b44275cf4c489ad62c535268ac16) by bumstrum (https://sketchfab.com/bumstrum).
- `spear.glb`: "Medieval Spear" (https://sketchfab.com/3d-models/f61070945153418fa11c4abae286b292) by iedalton (https://sketchfab.com/iedalton).
- `stelae_knight.glb`: "Stelae knight" (https://sketchfab.com/3d-models/0a795ae613f2496e955974ca37bf1e94) by muru (https://sketchfab.com/muru).
- `stone_caskets.glb`: "Crumbling Stone Caskets (Unity, UE4)" (https://sketchfab.com/3d-models/73717d8ca4c44fd994c7c21583f39aae) by toomanydemons (https://sketchfab.com/toomanydemons).
  **Changed (2026-12-25):** the file is three tombs in one mesh. `Assets/Gravelight/Editor/StoneTombs.cs` cuts it into
  three, saved in `Assets/Gravelight/Models/Decor/Made/`; the downloaded file itself is unchanged.
- `study_props.glb`: "6 Medieval Fantasy Study Props" (https://sketchfab.com/3d-models/3aaefdd3ea0f4b31954ce74a2142b92b) by adpatt (https://sketchfab.com/adpatt).
  **Changed (2026-12-25):** the hourglass is a copy whose bulbs are a part of their own and of clear glass
  (`Assets/Gravelight/Editor/Glassware.cs`); the candle stand is a copy with our own flames on its wicks
  (`Assets/Gravelight/Editor/CandleFlames.cs`); the candle stand, the globe and the scales, marked see-through in the file,
  are drawn solid (`Candle_Stand_Solid.mat`, `standardSurface1_Solid.mat`, `Old_Scale_Solid.mat`). The downloaded file itself
  is unchanged.
- `tavern_props.glb`: "Free Tavern props" (https://sketchfab.com/3d-models/5d9c1f41b21f482e8e9050c6801bfc20) by michael_grodkowski (https://sketchfab.com/michael_grodkowski).
  **Changed (2026-12-25):** the jug, mug, plate and bottle, marked see-through in the file, are drawn solid
  (`Small_Props2_Solid.mat`, `SmallProps_Solid.mat`); the downloaded file itself is unchanged.
- `throne.glb`: "Throne" (https://sketchfab.com/3d-models/bfc6d2989bb0411d9572733d35c3e6d1) by Folkeir (https://sketchfab.com/Folkeir).
- `throwing_knife.glb`: "Throwing Knife" (https://sketchfab.com/3d-models/8e47c2ff42894aa1bac12af46d08aced) by Ericwallbank (https://sketchfab.com/Ericwallbank).
  **Not used since 2026-12-29:** the knives that are thrown are our own, made in code (below).
- `wand.glb`: "Bloody Wizard Wand" (https://sketchfab.com/3d-models/be18e1bc036944e08ede31b0d812f666) by muhammet.gndl (https://sketchfab.com/muhammet.gndl).
- `war_banner.glb`: "War Banner" (https://sketchfab.com/3d-models/daa954221277419c90262ca44b1fb62b) by iceboxX708 (https://sketchfab.com/iceboxX708).
  **Changed (2026-12-25):** its cloth and the earth it stands in, marked see-through in the file, are cut out by their picture
  instead (`Ghost_of_WAR_Pole_Cloth_MAT_Cut.mat`, `Ghost_of_WAR_Base_MAT_Cut.mat`), so its torn edges stay and the pole no
  longer shows through the cloth; the downloaded file itself is unchanged.
- `wardrobe.glb`: "Antique Wardrobe" (https://sketchfab.com/3d-models/d9892e64d3194bc3843be84ecf589b1c) by DarrenMcnerney3D (https://sketchfab.com/DarrenMcnerney3D).
- `wash_tub.glb`: "Medieval Balia" (https://sketchfab.com/3d-models/8a41d7f323724d1a8462976c6c91ec08) by blazejjura95 (https://sketchfab.com/blazejjura95).
- `weapon_rack.glb`: "Weapon Rack with Spears" (https://sketchfab.com/3d-models/048a4482c3e848b5851aa7c8b9b7fa16) by matthewbenjamin (https://sketchfab.com/matthewbenjamin).
  **Changed (2026-12-26):** its wood is shown stained dark and its spearheads dull, by materials of our own; the downloaded file
  itself is unchanged.
- `webs.glb`: "Webs" (https://sketchfab.com/3d-models/e53c614374d64b33b5bacc602f2f7550) by Logan_S (https://sketchfab.com/Logan_S).
- `winch.glb`: "Medieval winch" (https://sketchfab.com/3d-models/77b949bf6ce84b588489c4700a812a26) by zmodpix (https://sketchfab.com/zmodpix). Also the fighter's winch.
- `writing_desk.glb`: "Medieval Writing Desk" (https://sketchfab.com/3d-models/0982348984ad4126a90ace26be1d7300) by ArtDmitriyK (https://sketchfab.com/ArtDmitriyK).
- `zweihander.glb`: "Zweihänder sword" (https://sketchfab.com/3d-models/a5dbfd4e49c44e1e8fac6652e064042b) by Lisov1k (https://sketchfab.com/Lisov1k).

The changed materials named above are in `Assets/Gravelight/Materials/Decor/`, made from the models' own by
`Assets/Gravelight/Editor/ModelMaterials.cs` and `Assets/Gravelight/Editor/DecorAssets.cs`.

Two of the models by plaggy (`bomb`, `arrow`) are declared CC0 in their descriptions; they are credited here all the same.

From Poly Haven (https://polyhaven.com), CC0 (public domain), glTF with 1K textures (2K for the weapons) in
`Assets/Gravelight/Models/DecorPH/`. Credit isn't required; it's given with thanks:

- **Wooden Table 01** by Ethan Place (https://polyhaven.com/a/WoodenTable_01).
- **Wooden Table 02** by Fran Calvente (https://polyhaven.com/a/WoodenTable_02).
- **Wooden Table 03** by Gabriel Radić (https://polyhaven.com/a/WoodenTable_03).
- **Brass Goblets** by Tina (https://polyhaven.com/a/brass_goblets).
- **Jug 01** by Kuutti Siitonen (https://polyhaven.com/a/jug_01).
- **Fancy Picture Frame 01** by Rob Tuytel, Rico Cilliers (https://polyhaven.com/a/fancy_picture_frame_01). A part of its
  landscape, the road over the hill, hangs in a frame of our own as well (`Painting_Hill.mat`; see Paintings).
- **Hanging Picture Frame 01** by James Ray Cock (https://polyhaven.com/a/hanging_picture_frame_01),
  **Hanging Picture Frame 02** by James Ray Cock (https://polyhaven.com/a/hanging_picture_frame_02) and
  **Hanging Picture Frame 03** by James Ray Cock (https://polyhaven.com/a/hanging_picture_frame_03): in the project, but no
  longer shown (frames of today, with glass; since 2026-12-26 the pictures hang in our own).
- **Marble Bust 01** by Rico Cilliers (https://polyhaven.com/a/marble_bust_01).
- **Gothic Statue** by Benny Weimer (https://polyhaven.com/a/gothic_statue).
- **Gothic Cabinet 01** by Kirill Sannikov (https://polyhaven.com/a/GothicCabinet_01).
- **Painted Wooden Cabinet** by Kirill Sannikov (https://polyhaven.com/a/painted_wooden_cabinet).
  **Changed (2026-12-25):** its paint is shown stained oak brown (`Cabinet_OakStain.mat`); the downloaded file itself is unchanged.
- **Painted Wooden Cabinet 02** by Kirill Sannikov (https://polyhaven.com/a/painted_wooden_cabinet_02).
- **Painted Wooden Table** by Kirill Sannikov (https://polyhaven.com/a/painted_wooden_table).
  **Changed (2026-12-25):** its pale blue paint is shown stained oak brown (`Table_OakStain.mat`); the downloaded file itself is unchanged.
- **Painted Wooden Chair 01** by Kuutti Siitonen (https://polyhaven.com/a/painted_wooden_chair_01).
  **Changed (2026-12-25):** its clean white paint is shown stained oak brown (`Chair_OakStain.mat`, the chair's own
  material with a brown colour over its picture, made by `Assets/Gravelight/Editor/DecorAssets.cs`); the downloaded
  files themselves are unchanged.
- **Painted Wooden Bench** by Kirill Sannikov (https://polyhaven.com/a/painted_wooden_bench).
- **Painted Wooden Stool** by Kirill Sannikov (https://polyhaven.com/a/painted_wooden_stool).
  **Changed (2026-12-25):** its paint is shown stained oak brown (`Stool_OakStain.mat`); the downloaded file itself is unchanged.
- **Painted Wooden Shelves** by Kirill Sannikov (https://polyhaven.com/a/painted_wooden_shelves).
- **Painted Wooden Nightstand** by Kirill Sannikov (https://polyhaven.com/a/painted_wooden_nightstand).
- **Gothic Bed 01** by Kirill Sannikov (https://polyhaven.com/a/GothicBed_01).
- **Brass Pot 01** by Rico Cilliers (https://polyhaven.com/a/brass_pot_01).
- **Brass Pot 02** by Rico Cilliers (https://polyhaven.com/a/brass_pot_02).
- **Brass Pan 01** by Rico Cilliers (https://polyhaven.com/a/brass_pan_01).
- **Ceramic Pot** by Aron Łyczek (https://polyhaven.com/a/ceramic_pot).
- **Wooden Bucket 01** by James Ray Cock (https://polyhaven.com/a/wooden_bucket_01).
- **Wooden Bucket 02** by James Ray Cock (https://polyhaven.com/a/wooden_bucket_02).
- **Wooden Broom** by Balen (https://polyhaven.com/a/wooden_broom).
  **Changed (2026-12-25):** its bristles, marked see-through in the file, are drawn solid (`wooden_broom_bristles_Solid.mat`);
  the downloaded files themselves are unchanged.
- **Wine Barrel 01** by James Ray Cock (https://polyhaven.com/a/wine_barrel_01).
- **Barrel_01** by Jorge Camacho (https://polyhaven.com/a/Barrel_01).
- **Barrel 03** by Serhii Khromov (https://polyhaven.com/a/barrel_03).
- **Wooden Crate 02** by James Ray Cock, Jurita Burger (https://polyhaven.com/a/wooden_crate_02).
- **Large Castle Door** by Tina (https://polyhaven.com/a/large_castle_door). Also the warded vault's door.
- **Ornate Medieval Mace** by Ulan Cabanilla (https://polyhaven.com/a/ornate_medieval_mace).
- **Ornate Medieval Dagger** by Sofia Pahaoja (https://polyhaven.com/a/ornate_medieval_dagger). Without its scabbard also the rogue's own dagger.
- **Ornate War Hammer** by James Ray Cock, Ulan Cabanilla (https://polyhaven.com/a/ornate_war_hammer).
- **Antique Estoc** by James Ray Cock, Ulan Cabanilla (https://polyhaven.com/a/antique_estoc).
- **Kite Shield** by Ulan Cabanilla (https://polyhaven.com/a/kite_shield).
- **Modular Industrial Pipes 01** by Jorge Camacho (https://polyhaven.com/a/modular_industrial_pipes_01).
- **Water Manhole Cover** by Raunox (https://polyhaven.com/a/water_manhole_cover).
- **Wooden Bookshelf Worn** by Ulan Cabanilla (https://polyhaven.com/a/wooden_bookshelf_worn).

Added 2026-12-14 to fill out the manor and the Undercity (same source, licence and folder):

- **Treasure Chest** by Rico Cilliers (https://polyhaven.com/a/treasure_chest).
- **Wooden Crate 01** by James Ray Cock (https://polyhaven.com/a/wooden_crate_01).
- **Wooden Lantern 01** by James Ray Cock (https://polyhaven.com/a/wooden_lantern_01).
  **Changed (2026-12-25):** its panes drew as black boards. They are shown as glass with the dust of their own picture
  (`Lantern_Glass.mat` and `Made/wooden_lantern_glass.png`, made by `Assets/Gravelight/Editor/Glassware.cs`); the
  downloaded files themselves are unchanged.
  **Changed (2026-12-26):** the lanterns that burn beside the casks and on the basin under the city are a copy with a flame of
  ours on its candle's wick (`lantern_lit.prefab` in `Assets/Gravelight/Models/Decor/Made/`, made by
  `Assets/Gravelight/Editor/CandleFlames.cs`).
- **Wooden Candlestick** by Josh Dean (https://polyhaven.com/a/wooden_candlestick). Not used since 2026-12-25: the candle by every
  find is a turned wooden one of our own, made in code by `Assets/Gravelight/Editor/Candles.cs`.
- **Brass Candleholders** by Tina (https://polyhaven.com/a/brass_candleholders).
  **Changed (2026-12-25):** its flames are painted on black. They are shown with the black cleared away
  (`brass_candleholders_flame_Clear.mat` and `Made/brass_candleholders_flame.png`, made by
  `Assets/Gravelight/Editor/ModelMaterials.cs`); the downloaded files themselves are unchanged.
- **Wicker Basket 02** by Kuutti Siitonen (https://polyhaven.com/a/wicker_basket_02).
- **Wooden Bowl 01** by Oliver Harries (https://polyhaven.com/a/wooden_bowl_01).
- **Wooden Bowl 02** by Kuutti Siitonen (https://polyhaven.com/a/wooden_bowl_02).
- **Carved Wooden Plate** by Jan Martens (https://polyhaven.com/a/carved_wooden_plate).
- **Wooden Spoon** by Ronnie Barter (https://polyhaven.com/a/wooden_spoon).
- **Wooden Cutting Board** by Kuutti Siitonen (https://polyhaven.com/a/wooden_cutting_board).
- **Antique Ceramic Vase 01** by James Ray Cock (https://polyhaven.com/a/antique_ceramic_vase_01).
- **Hatchet** by James Ray Cock, Ulan Cabanilla (https://polyhaven.com/a/hatchet). Not used since 2026-12-25: it is a camper's,
  of today. A Wooden Axe lies in its place.
- **Wooden Axe** by Ulan Cabanilla (https://polyhaven.com/a/wooden_axe).
- **Wooden Axe 03** by Ulan Cabanilla (https://polyhaven.com/a/wooden_axe_03).
- **Spinning Wheel 01** by Sofia Pahaoja (https://polyhaven.com/a/spinning_wheel_01).
- **Wooden Stool 02** by Kuutti Siitonen (https://polyhaven.com/a/wooden_stool_02).
- **Folding Wooden Stool** by Ulan Cabanilla (https://polyhaven.com/a/folding_wooden_stool).
- **Wooden Chair 01** by Jake Mobley (https://polyhaven.com/a/WoodenChair_01).
- **Vintage Wooden Drawer 01** by James Ray Cock (https://polyhaven.com/a/vintage_wooden_drawer_01).
- **Gothic Coffee Table** by Ulan Cabanilla (https://polyhaven.com/a/gothic_coffee_table).
- **Ornate Mirror 01** by James Ray Cock (https://polyhaven.com/a/ornate_mirror_01).
  **Changed (2026-12-23):** its 1k roughness and normal maps carry compression blocks over the glass, which drew as a
  blocky reflection. `Assets/Gravelight/Editor/MirrorGlass.cs` writes cleaned copies (one smoothness and no tilt across
  the glass; the frame as it was) to `Assets/Gravelight/Models/Decor/Made/`, used by
  `Assets/Gravelight/Materials/Decor/Mirror_Old.mat`; the downloaded files themselves are unchanged.
- **Horse Statue 01** by Rico Cilliers (https://polyhaven.com/a/horse_statue_01).
- **Rock Moss Set 01** by Kless Gyzen (https://polyhaven.com/a/rock_moss_set_01).
  **Changed (2026-12-23):** the set is a row of rocks to pick from. The game's loose rocks are its rocks sized,
  turned and scattered by `Assets/Gravelight/Editor/StoneHeap.cs` into
  `Assets/Gravelight/Models/Decor/Made/rocks_moss_a.prefab`; the downloaded files themselves are unchanged.
- **Rock Moss Set 02** by Kless Gyzen (https://polyhaven.com/a/rock_moss_set_02).
  **Changed (2026-12-23):** its separate rocks are sized, turned and let down by
  `Assets/Gravelight/Editor/StoneHeap.cs` into two prefabs in `Assets/Gravelight/Models/Decor/Made/`:
  `stone_heap.prefab` (a heap: rubble, and the Undercity's "Loose stones") and `rocks_moss_b.prefab` (loose rocks
  lying apart); the downloaded files themselves are unchanged.
- **Stone 01** by Dario Barresi, Rico Cilliers (https://polyhaven.com/a/stone_01).
- **Boulder 01** by Rico Cilliers (https://polyhaven.com/a/boulder_01).
- **Tree Stump 01** by Rob Tuytel (https://polyhaven.com/a/tree_stump_01). Not placed since 2026-12-25: it stands on its own patch
  of forest floor. The yard's chopping block is our own, made in code by `Assets/Gravelight/Editor/ChoppingBlock.cs`.
- **Large Iron Gate** by Josh Dean (https://polyhaven.com/a/large_iron_gate).
- **Street Rat** by Sean Buckley (https://polyhaven.com/a/street_rat).

Scanned surfaces from Poly Haven (https://polyhaven.com), CC0 (public domain), 2K colour, normal and
AO/rough/metal maps in `Assets/Gravelight/Textures/Scans/`: the townhouse's plaster, boards and frame, the
gatehouse's cobbles and stone, and the walls and floors of the Undercity's rooms and tunnels, each in its own tint
(`Assets/Gravelight/Editor/UndercityStone.cs`). Credit isn't required; it's given with thanks:

- **Castle Brick 07** by Rob Tuytel (https://polyhaven.com/a/castle_brick_07): the Smugglers' Cache.
- **Cobblestone Floor 08** by Rob Tuytel (https://polyhaven.com/a/cobblestone_floor_08): the streets and the Sewer Gate.
- **Dirt Floor** by eye-candy.xyz (https://polyhaven.com/a/dirt_floor): the Smugglers' Cache, the Ossuary and the Catacombs.
- **Monastery Stone Floor** by Amal Kumar (https://polyhaven.com/a/monastery_stone_floor). Also what the flagstones of the
  house are cut from (`flagstones/`, by `Assets/Gravelight/Editor/Flagstones.cs`).
- **Mossy Stone Wall** by Amal Kumar (https://polyhaven.com/a/mossy_stone_wall): the tunnels, the Sewer Gate and the Flooded Vault.
- **Old Stone Wall** by Charlotte Baglioni (https://polyhaven.com/a/old_stone_wall): the city's stone walls, the Old Cells and the Ossuary.
- **Old Wooden Floor 02** by Charlotte Baglioni, Jenelle van Heerden (https://polyhaven.com/a/old_wooden_floor_02). Not used
  since 2026-12-28.
- **Plastered Wall 04** by Rob Tuytel (https://polyhaven.com/a/plastered_wall_04).
- **Rock Wall 08** by Amal Kumar (https://polyhaven.com/a/rock_wall_08): the manor's crypt, chapel and treasury, the Undercroft and the Reliquary.
- **White Plaster Rough 02** by Rob Tuytel (https://polyhaven.com/a/white_plaster_rough_02): the Cistern.

The city beyond the gatehouse yard (same source and licence): its roofs, back walls and night sky.

- **Roof Slates 02** by Rob Tuytel (https://polyhaven.com/a/roof_slates_02).
- **Thatch Roof Angled** by Rob Tuytel, Dimitrios Savva (https://polyhaven.com/a/thatch_roof_angled).
- **Weathered Planks** by Dario Barresi, Dimitrios Savva (https://polyhaven.com/a/weathered_planks).
- **Rogland Moonlit Night** (HDRI sky, 2K, `Assets/Gravelight/Textures/Sky/`) by Greg Zaal (https://polyhaven.com/a/rogland_moonlit_night).

Three of the bumstrum models above are now enemy bodies, copied to `Assets/Gravelight/Models/Enemies/`:
Skeleton Lord (the skeleton and the Grave Knight), Ghoul and Cultist Tpose. Their animations are the bandit's
Mixamo clips, retargeted onto their skeletons.

## Effects

- **VFX image sequences and flipbooks** by Unity Labs Paris (https://unity.com/blog/engine-platform/free-vfx-image-sequences-flipbooks),
  CC0. WispySmoke01-03, DiscSmoke01, FireBall01-04, Explosion00 and Explosion02 in `Assets/Gravelight/Textures/Vfx/`:
  the smoke bomb's cloud, the fireball and its burst. Credit isn't required; it's given with thanks.
- The flames of torches, candles and lanterns (`flame_torch_8x4.png`, `flame_candle_8x4.png` and `flame_candle_still.png` in the
  same folder) are our own, painted in code by `Assets/Gravelight/Editor/FlameSheet.cs`.
- The ice of the wizard's frost nova and the frost under it, the ranger's snare trap, and the splashes of blood and crumbs of
  bone on the floor are our own, made in code by `IceShards.cs`, `JawTrap.cs` and `Splats.cs` in `Assets/Gravelight/Editor/`.

## Third-party models (CC0, no credit required)

From Poly Haven (https://polyhaven.com, CC0): Wooden Lantern 01, Wooden Candlestick,
Wooden Crate 01, Wooden Barrels 01. Used for exit lanterns, loot candles and room dressing.

## Third-party models (Sketchfab Standard licence)

- "Medieval Civilian 3" (https://sketchfab.com/3d-models/medieval-civilian-3-d99ca22f06134e8dab28fdfa75d87f31)
  by Leonardo Carvalho (https://sketchfab.com/livrosparacriancas), Sketchfab Standard licence
  (https://sketchfab.com/licenses). Used for the bandit. This licence allows use inside the game
  but not sharing the source file, so `Assets/Gravelight/Models/MedievalCivilian/` is in
  `.gitignore` and is not part of this repository. Without it the bandit shows its greybox shapes;
  with your own copy of the model and the six Mixamo files in place, run
  Gravelight > Models > Build Bandit Model.
  **Changed (2026-12-25):** the hair, beard, moustache and eyelashes are cut out by their pictures (they drew as solid
  plates), and the skin's and eyes' shine is taken down from that of polished metal. `Assets/Gravelight/Editor/BanditModel.cs`
  writes these repaired materials beside the bandit's prefab in `Assets/Gravelight/Prefabs/Enemies/`, which is in `.gitignore`
  too: they hold the model's own pictures, so they are not shared either.

## Models made with an AI generator

- **Thief** (`Assets/Gravelight/Models/Enemies/Thief/`): made for this game with Rodin by Hyper3D (https://hyper3d.ai).
  Hyper3D's terms (https://hyper3d.ai/legal/terms, section 5b, read on 26 December 2026) do not limit the use of models made
  with Rodin. Commercial use depends on the plan a model was made on, so this repository's own licence does not cover him.
  `Thief_mask.png` is packed from his metallic and roughness pictures by `Assets/Gravelight/Editor/ThiefImport.cs`.
  His dagger moves are from Adobe Mixamo and are not part of this repository.
  The arms that the player sees as their own without gloves are cut out of him (`bracers_*.asset` in
  `Assets/Gravelight/Models/Arms/`, made by `Assets/Gravelight/Editor/ArmsModel.cs`). The pictures of the leather jerkin and the
  leather boots in the bag are photographs of his clothes, taken by `Assets/Gravelight/Editor/Wardrobe.cs`.

## Animations

The bandit's idle, walk, run, slash, impact and death are from Adobe Mixamo (https://www.mixamo.com),
free for use in games, retargeted to the model by `Assets/Gravelight/Editor/BanditModel.cs`.

## Music

- **Medieval: The Old Tower Inn** (loop version) by RandomMind, from OpenGameArt
  (https://opengameart.org/content/medieval-the-old-tower-inn), CC0 1.0 (public domain).
  The hub's tavern music: `Assets/Gravelight/Audio/Music/the_old_tower_inn_loop.wav`.
  Credit isn't required; it's given with thanks.

## Interface art

- **Flare windows** by Blarumyrran, from OpenGameArt (https://opengameart.org/content/flare-windows),
  CC0 (public domain). Commissioned for the Flare RPG engine. Its stone window frame and stone texture
  (recoloured from blue-grey to warm) make the panels on the screen during a raid:
  `Assets/Gravelight/Resources/UI/Flare/` (`window.png`, `tekstuur.png`, `window_glow.png`).
  Credit isn't required; it's given with thanks.
- **Flare buttons** by Blarumyrran, from OpenGameArt (https://opengameart.org/content/flare-buttons),
  CC0 (public domain). Turned grey so each button's colour tints it; the long buttons:
  `Assets/Gravelight/Resources/UI/Flare/buttons.png`. Credit isn't required; it's given with thanks.

## Textures

From Poly Haven (https://polyhaven.com), CC0 (public domain), 2K colour, normal (OpenGL) and
AO/roughness/metal maps in `Assets/Gravelight/Textures/Ceilings/`. Credit isn't required; it's given with thanks.
- **Dark Wooden Planks** by Amal Kumar (https://polyhaven.com/a/dark_wooden_planks): the ceiling boards, what the wooden floors
  are made from (`../Scans/oak_floor/`, by `Assets/Gravelight/Editor/FloorBoards.cs`), and
  what the hewn oak of beams, frames and our own furniture is made from (`hewn_oak_*`, by `Assets/Gravelight/Editor/HewnOak.cs`).
- **Castle Wall Slates** by Rob Tuytel (https://polyhaven.com/a/castle_wall_slates): the stone of the vaults and of the Catacombs, its odd bright
  stones evened out (`castle_wall_slates_even_*`, by `Assets/Gravelight/Editor/VaultSlates.cs`).

## Paintings

The portraits in the manor are paintings of the fifteenth and sixteenth centuries in the Metropolitan Museum of Art, New York.
The painters died about five hundred years ago, so the paintings are in the public domain; the museum has released its photographs
of four of them under CC0, and Wikimedia Commons lists that of the first as public domain. Downloaded from Wikimedia Commons on
2026-12-26. Credit isn't required; it's given with thanks.

- `red_hat.jpg`: **Dieric Bouts**, Portrait of a Man, about 1470 (14.40.644)
  (https://commons.wikimedia.org/wiki/File:Dieric_Bouts_-_Portrait_of_a_Man,_ca._1470,_14.40.644,_DP-14975-001.jpg).
- `lady.jpg`: **Antonio or Piero del Pollaiuolo**, Portrait of a Woman, about 1480 (50.135.3)
  (https://commons.wikimedia.org/wiki/File:Portrait_of_a_Woman_MET_DT1381.jpg).
- `old_man.jpg`: **Hans Memling**, Portrait of an Old Man, about 1475 (14.40.648)
  (https://commons.wikimedia.org/wiki/File:Portrait_of_an_Old_Man_MET_DP336526.jpg).
- `prayer_book.jpg`: **Quinten Massijs**, Portrait of a Woman, about 1520 (32.100.47)
  (https://commons.wikimedia.org/wiki/File:Portrait_of_a_Woman_MET_DT1461.jpg).
- `at_prayer.jpg`: **Hugo van der Goes**, Portrait of a Man, about 1475 (29.100.15)
  (https://commons.wikimedia.org/wiki/File:Portrait_of_a_Man_MET_DP347299.jpg).

**Changed (2026-12-26):** in `Assets/Gravelight/Textures/Portraits/` they are 1536 dots high and cut to the painted surface, without
the bare edges of the panels and, of the lady, without the painted window frame round her. The last one is an oval panel: a dark
board with a gilt ring is painted round it. The game shows them a little browner, as under old varnish, and larger than they are.
Their frames are our own (`Assets/Gravelight/Editor/PictureFrames.cs`).

## Fonts

- **IM FELL English** (roman and small capitals) by Igino Marini (https://iginomarini.com), from
  Google Fonts (https://github.com/google/fonts), SIL Open Font License 1.1, which ships with them:
  `Assets/Gravelight/Resources/UI/Fonts/` (`IMFeENrm28P.ttf`, `IMFeENsc28P.ttf`, `IM_Fell_OFL.txt`).
  "IM FELL" is a Reserved Font Name: the fonts are used unmodified.

## Art made in code

The ward that is burnt into the vault's doors is drawn by `Assets/Gravelight/Editor/WardAssets.cs`, after the figure in
`Assets/Gravelight/Runtime/Loot/WardFigure.cs` (its six signs are runes of the old Germanic alphabet), and the glass and the cord of
the relic that one touches it with are made by `HeldRelic.cs`. The candle that is offered to the ritual skulls is made by
`Candles.cs`, the winch's catch and the caps on its spokes by `WinchCatch.cs`,
the puzzle box's enamelled rings and the gold in it by `PuzzleLid.cs`, the alchemist's jars, what is in them and the dish by
`AlchemyTable.cs`, and the signs on them by `AlchemySigns.cs`; the sleepers' purse and its strap by `BeltPurse.cs`. The alchemist's seal
is drawn by `SigilAssets.cs`,
the timber exit doorway is built by the map builder, and the soft glow of the wizard's spell orb
(`Assets/Gravelight/Textures/Vfx/glow_soft.png`) is drawn by `Assets/Gravelight/Editor/DecorAssets.cs`
(no third-party sources).

Furniture and fittings of our own, shapes and pictures, saved in `Assets/Gravelight/Models/Decor/Made/` and made by the files
named here in `Assets/Gravelight/Editor/`: the oak tables and benches (`OakFurniture.cs`), candles (`Candles.cs`), the house's arms and
the cloths and shields that bear them (`HouseArms.cs`, `WallCloth.cs`, `HouseShield.cs`; the two swords behind the shield are the
Antique Estoc above), firewood (`Firewood.cs`), the strongbox with its lock (`Strongbox.cs`), and under the city the long bones
(`OldBones.cs`), the cell (`CellCage.cs`), the drains, the basin and the puddles (`WaterWorks.cs`) and the lying casks
(`CaskRack.cs`). So are the trapped coffer's cords (`TrapCord.cs`), its slow match and its pot of powder (`TrapFuse.cs`), and the
shears that one works on it with (`SpringShears.cs`). The wood on them is the hewn oak named under Textures; nothing else in them is
from a third party. The lock that one works on the screen is shown with photographs of that strongbox
(`Assets/Gravelight/Textures/Locks/`, taken by `LockPictures.cs`). The lock that one picks, with its pick and wrench, is photographed in the same way (`ChestLock.cs`): shapes, iron, brass and steel are
ours, and its boards and the wrench's handle are that hewn oak. The throwing knives are ours too (`WeaponModels.cs`).

Of the armour that one can wear, the leather cap and the hood of mail are ours (`Wardrobe.cs`), and so is what is laid over the gloves
on the player's own hands: cuffs, straps, sleeves of mail and plates (`Gauntlets.cs`, `ArmourPen.cs`). The mail, the steel, the leather and
the brass that they are shown in are painted by `ArmourCloth.cs` (`Assets/Gravelight/Textures/Armour/`). The other pieces, and the gloves
under it all, are cut from models named above: the suit of armour, the cultist's clothes and the thief's.

What lies behind the ways out, and the city round the manor, are our own as well: their shapes are built with the maps by
`WaysOut.cs`, `WaysOutside.cs`, `BareTree.cs`, `CityBuilder.cs` and `ExitIron.cs` in `Assets/Gravelight/Runtime/Game/`. The
pictures are made in `Assets/Gravelight/Editor/`: the city's skyline (`FarCity.cs`, a photograph of the game's own houses), the
night over the drain (`NightBeyond.cs`), the leaded windows (`LeadedGlass.cs`), and the panes of the exits' lanterns
(`ExitGlass.cs`). Their stone, wood, earth and plaster are those named under Textures, and what stands about there is furniture
named above.

## Placeholder audio

Synthesized by `tools/audio/gen_sfx.py` (no third-party sources).

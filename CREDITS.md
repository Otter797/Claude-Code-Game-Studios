# Gravelight: Credits

## Third-party models (CC-BY-4.0)

- "Animated Wolf" (https://sketchfab.com/3d-models/animated-wolf-0d82257ee1454f87a05458980e43f1b2)
  by emptypen2477 (https://sketchfab.com/emptypen2477), licensed under CC-BY-4.0
  (http://creativecommons.org/licenses/by/4.0/). Used for the dire hound.
- "Old iron safe" (https://sketchfab.com/3d-models/old-iron-safe-8f5ed6f1b2f0400f8630349e7b484a99)
  by Kirilllucas (https://sketchfab.com/Kirill_Rostovtsev), licensed under CC-BY-4.0
  (http://creativecommons.org/licenses/by/4.0/). Used for the strongbox safe.

- "Medieval Longsword - Realistic Game-Ready Asset" (https://sketchfab.com/3d-models/medieval-longsword-realistic-game-ready-asset-e249d41c42e7488fb50b4fbce608870a)
  by mbvisuals1, CC-BY-4.0. Used for the player's sword and enemy swords.
- "Medieval Kite Shield" (https://sketchfab.com/3d-models/medieval-kite-shield-ef454e3700a7462eb27af245e685529a)
  by iedalton, CC-BY-4.0. Used for the skeleton's shield.
- "Medieval Treasure Chest - animated" (https://sketchfab.com/3d-models/medieval-treasure-chest-animated-719d7c1639a64cdebb878fdf1ce26dcf)
  by Theo Kain, CC-BY-4.0. Used for the lockable chests.
- "Medieval Wall Torch" (https://sketchfab.com/3d-models/medieval-wall-torch-77db436da2844cbfb4dde0bb9b396835)
  by Kigha, CC-BY-4.0. Used for the wall torches.
- "Medieval Wooden Door" (https://sketchfab.com/3d-models/medieval-wooden-door-411a4caf3d3649d898dd5d6afcb3c36d)
  by conkin, CC-BY-4.0. Used for the treasury postern door.
- "Medieval City Gate" (https://sketchfab.com/3d-models/medieval-city-gate-e379d065c2674a5db7c437eef98e2a23)
  by Daan van Leeuwen, CC-BY-4.0. Its grate is the portcullis and its winch the fighter's winch.
- "Alchemy Table - game model" (https://sketchfab.com/3d-models/alchemy-table-game-model-ecc545e35e7c4d5dba91f94b98ba95b5)
  by Marcin Cecot, CC-BY-4.0. Used under the alchemist's seal.
- "Human skull FREE" (https://sketchfab.com/3d-models/human-skull-free-7081b32caeda47b5a0ef4d039f244b6e)
  by roxyjungle, CC-BY-4.0. Used for the ritual skulls.
- "Medieval Underground Dungeon - Modular Asset Kit" (https://sketchfab.com/3d-models/medieval-underground-dungeon-modular-asset-kit-4cf57713a01a443b988f5a9ef5c1eda0)
  by Andrew Jepson, CC-BY-4.0. Used for the manor's brick walls and floors and the Undercity tunnels.
- "Modular Dungeon" (https://sketchfab.com/3d-models/modular-dungeon-c4d0cbde62b748caa58e40699477f8cd)
  by DJMaesen, CC-BY-4.0. Used for the Undercity's rooms.

The two dungeon kits are not in this repository (210 MB and 94 MB; see `.gitignore`). Download the
glTF/.glb of each from the links above and save it as
`Assets/Gravelight/Models/UndergroundDungeonKit/UndergroundDungeonKit.glb` and
`Assets/Gravelight/Models/ModularDungeon/ModularDungeon.glb`. Without them the manor's brick
cladding and the Undercity's rooms and tunnels are missing.

The licences of the twelve models above are as listed on their Sketchfab pages when they were chosen
(2026-12-01); the .glb downloads carry no licence file. The wolf and safe have theirs next to the
model in `Assets/Gravelight/Models/`.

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

## Animations

The bandit's idle, walk, run, slash, impact and death are from Adobe Mixamo (https://www.mixamo.com),
free for use in games, retargeted to the model by `Assets/Gravelight/Editor/BanditModel.cs`.

## Placeholder audio

Synthesized by `tools/audio/gen_sfx.py` (no third-party sources).

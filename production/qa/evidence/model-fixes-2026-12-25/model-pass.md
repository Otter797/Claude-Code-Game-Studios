# Model pass, 25 December 2026

Task: "Fix all the modelz". Every model the game draws was photographed on a lit stage and in its place in both maps, and
looked at: 7 kinds of enemy, 16 held weapons, 124 pieces of furniture and dressing, the treasures, chests and puzzles, the
exits, the fires, every spell and shot, and the house itself. Before and after pictures are beside this file.

Pictures: `1-enemies.jpg` to `9-great-hall.jpg` by subject, `10-late-finds.jpg` for what was found on the last day.

## What was wrong and is fixed

**Enemies**
- Hound: its fur was drawn as grey plates, like shingles. Each plate is now cut to its tuft of hair, and the black specks along the back are gone. The ranger's wolf wears the same fur.
- Bandit: hair, lashes and eyes were drawn as solid sheets.
- Thief: the dagger sits in the fist by its grip, the left hand is closed, the wrap round the thumbs no longer stands off.
- Weapons and shields no longer float beside the hands that hold them.

**Furniture and dressing**
- Many pieces were drawn half see-through or with holes, or with solid sheets where they should be cut out (webs, banner fringes, mirrors, glass). All materials were gone through; 284 are in use.
- Wrong sizes: pews (half as big now, sixteen of them), chairs, mugs, forge, workbench, desk.
- Things on tables and shelves now rest on the real surface. Carpets lie flat. Armour stands face the right way.
- Built new in code: the chapel's altar, a chopping block with a medieval axe (it was a scanned stump with a modern hatchet), the paper of the clues, trap cords, a jaw trap.
- Lantern panes, the hourglass and bottles are clear glass. The tankard has ale in it.

**Loot and exits**
- Warded vault, puzzle box, alchemist's seal, trapped coffer, cursed relic, shrine steps: missing, floating or half-sunk parts put right.
- The safe has an inside. The bookcase opens as a door. The treasury door fills its doorway, hangs on its hinge side and opens 90 degrees (it was 100).
- Six treasures got their true colours: bronze bell, silver goblet, gilded idol, bone dice, gold relic, holy water.
- Three pieces did not change when you used them. I had missed these until the last day. The puzzle box stood open before it was solved: it is shut now, and its lid lies beside it once solved. The cursed relic stayed on its altar after you took it: it is gone now. The trapped coffer never opened: disarming it cuts its cords and its lid swings up, over an inside lined with boards. In the manor it stands 22 cm further into the room, or its lid would have gone into the wall.
- Four pieces burned plain white in the light beside them: the wide painting in the Great Hall, the relic's altar, the dial of the safe and the bone die. The painting has old brown varnish, the marble is dark with age, the safe is worn dull. The glass over the paintings laid a pale mist on them, and that is gone.
- The small light over each loose treasure is a third as bright as it was. It lit the ground under small things like sunlight, so the coins and the die were hard to make out. Treasures can still be found by it in a dark room.

**Fires**
- Torches burned the wall behind them white. Their light now stands out in the room, and the flames are drawn so that they show against a bright wall.
- Candelabra, chandelier, candle stands and forge now burn and give a little light. They were dark.

**Spells and shots**
- Plain spheres, sticks and boxes were still standing in for: arrows, bolts, thrown knives, wand and orb shots, the cultist's bolt, frost, lightning, blood, bone splinters, the snare. All have real shapes now.
- Lightning starts at the staff's head and stays on it. I had said earlier that it already did. That was wrong: it came out of the air beside the staff.
- The snare shuts on the ankle of every kind of enemy. The arrow volley falls round whoever you aim at, and hurts as its arrows land.

**The house**
- **The vaults of the crypt, chapel and treasury and the deep coffers of the library and gallery are back.** They had been hidden since the city was built round the manor: the storey added on top closed every room with a flat lid.
- The grain of every beam, rail, lintel and brace runs along it. It ran across most of them.
- Where two surfaces lay in the same plane they flickered through each other (362 places), and hairline gaps let light through (166). None are left where a player can see them.
- Light no longer comes through walls. Seven torches cast no shadows and lit the room behind them, which drew bright dashes along the timbers. The Great Hall's east side had no torch of its own and has one now.
- A street lantern shone through the yard wall for a moment now and then and lit whoever stood there. The manor asks for up to 166 shadow pictures at once, the limit was 128, and Unity leaves out what is over the limit without a word. The limit is 256 now, on all three quality levels.
- So many shadows cost time: drawing all of them anew took up to a quarter of each frame. Torches now keep their shadows, and only 12 of the up to 162 pictures are drawn anew each frame, those with people in them first. A moving enemy's shadow still keeps up with them. This saves 1 to 2.6 ms a frame. It uses 128 MB of graphics memory at High Fidelity (it was 32) and 32 MB on the two lower levels.

**The Undercity**
- Torches, tapestry, vault, shrine, altar and chests hung or stood about 35 cm in front of the brick. They are on it now.

## Found on the way

- **The player could fall through the floor** when a frame took longer than about 0.15 s: about 1 time in 16 when set down on such a frame. The ranger's wolf could too (1 in 65). Both now move through long frames in short steps. I saw it only in the picture tours, 3 times in about 1,000 views, never in a real raid.
- **The game could crash as it closed.** Unity keeps a file of graphics states from start to start, and a start from that file can crash as the game closes. Nothing is lost. (Corrected on 26 December: I first wrote that two builds taking turns were the cause. The file is not used at all any more since then; see fuller-rooms.md of that day.)
- The settings called "lumens" for torches and candles are really candela, about 12.6 times brighter than the name says. The light over the treasures was too bright for that reason and is lower now. The others are as they were; it matters when somebody tunes them.
- The spell orb is so short that it kept the reach of the weapon held before it. It made no difference in play, because the orb only shoots. It has its own reach now.
- Messages called an item by its internal id. The brooch has blue stones and is called "Sapphire brooch" in the inventory, but the message when you found or sold it said "ruby brooch". Every message uses the shown name now.
- The importer for glTF models has faults of its own (solid parts drawn see-through, glass lost). They are worked around in our code. Nothing was reported to its makers.

## Decisions I made that you may want to look at

- Fires are slightly warmer and softer. Rooms are about as bright as before; walls behind torches are no longer white.
- Stains on some painted furniture (chair, stool, cabinet, table) so that it fits the manor. The dark red bench and shelves and the pale blue-green nightstand and tall cabinet are as they came.
- A third tomb in the crypt, and small lights on candle pieces and the forge: these go beyond a repair.
- The light over loose treasures is a third as bright. If they are too hard to spot now, it is one number: `TreasureGlintLumens` in `RaidConfig`.
- The Great Hall's wide painting, the relic's altar and the safe are darker or duller than their makers painted them.
- The strongbox moved 30 cm, the manor's trapped coffer 22 cm, the candle stand by the treasury door moved into the library's corner, the banner turned and moved.
- The files `ManorBuilder.cs`, `ManorCeilings.cs`, `CityBuilder.cs`, `ArenaBuilder.cs` and `ManorLighting.cs` were changed. Other sessions had worked on them.

## Known, left as it is

- Rooms are still fairly empty.
- The thief is a heavy model (344,000 vertices) and I do not know its licence, so it stays out of every commit.
- All hung paintings are cuts of one public-domain landscape.
- Opened hidden caches show a bare wall. The "pewter" tankard is a wooden mug. The strongbox is a dial safe.
- The ghoul's feet end in points. There is a small dark gap under the bandit's right arm, seen from behind.
- The barrel's prompt still says "Search the barrel" just after it was searched. Arrows vanish when they hit someone.

## Checks

- **Tests:** 842 of 842 pass (645 in the editor, 197 in play). Each new test for a fault was first seen failing: on the old models, on the old code, or on code broken on purpose.
- **Tours:** all 13 picture tours of the built game ended cleanly, 285 pictures, no errors. I looked at all of them as small pictures on overview sheets, and at the doubtful ones in full size. After the last change (the item names) I built the game again and repeated four of the tours.
- **Frame times:** measured in turn with the build from before this pass, four runs each, on a PC that was busy with two other Unity editors. Averaged over the eight rooms both builds needed 15.0 ms a frame. All rooms in one run: 15.0 ms before, 15.7 ms now, and the slow frames got a little faster (24.9 ms before, 22.5 ms now). That is no difference I can tell from chance. It has not been repeated on a calm PC.
- **Closing the game:** the new build closed cleanly every time. The old one crashed as it closed in all four runs, for the reason given above.

Not checked:
- Nobody has played a whole raid by hand on this build. The tours look and use things, they do not play.
- Only this PC, with its graphics card, at 1920 x 1080.
- Raids are random, so not every kind of enemy was met in every tour. Every kind was looked at on the lit stage.

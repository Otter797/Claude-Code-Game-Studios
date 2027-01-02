# What is on the screen during a raid, and the page at its end

The second part of "redo the UI and main menus and inventory to be more like tarkov or dark and darker" (the user, 2026-12-31): the last
two places that had the old look. Everything stands small and quiet at the edges, and what is not needed is not there. The drawings, the
frames and the words are the game's own; nothing was downloaded. All pictures here are from the built game.

- [just-in.jpg](just-in.jpg): the raid begins. The room's name stands at the upper left and goes by itself; the clock and the ways out at
  the upper right.
- [a-lock.jpg](a-lock.jpg): what can be done with the thing before you, with its key, what kind of lock it is and how many tries are left.
- [too-many.jpg](too-many.jpg): the warning when more enemies are on you than you can hold off, and the edges when little health is left.
- [vanished.jpg](vanished.jpg): the edges while nobody sees you.
- [riddle.jpg](riddle.jpg): the hints of the locks and riddles, each key in a frame.
- [got-out.jpg](got-out.jpg) and [died.jpg](died.jpg): the page at the end.

## What is done differently

- Health, and mana for those who have it, are two thin bars at the lower left. The two skills stand in the middle below, each with its key
  and a line that fills while it cools down.
- Gold, treasures and arrows stand at the lower right, a number and a word each. They were in one long line of text with the clock.
- "Engaged: 0 / 3 fair" is gone. When too many are on you it says "Overwhelmed", how many there are and what it does to you.
- The ways out that are open are told when the raid starts, bright for a while, then dim, and bright again when the bells ring.
- The page at the end tells the place, who or what killed you, the time inside, how many enemies fell and what the finds would fetch, and
  lays out what was found, what was brought and what was used up. A death is seen for 1.2 seconds before the page comes. It can be left
  after a moment, so that a key pressed in the fight does not close it, and it leads to the raid page.
- Time inside stands still while the game is paused.
- The edges for little health and for Vanish were loud red and blue; both are darker now (`HudConfig`, `VanishConfig`).

How strong the enemies are, what things are worth and what a raid risks are as they were.

## How it is made

- `RaidScreen` (what is seen), `RaidSession.Display` (what is told), `CombatHud` (health, skills, blows and warnings, tuned in `HudConfig`).
- `EndScreen` (what is seen), `RaidSession.End` (the account, made before the finds go to the stash or are lost).
- `MenuKit.Keys` and `KeysOnPicture`: keys in frames, for every hint. `KeyRow` lays such a row out again when the size of the window
  changes: on small screens its words ran into each other.
- `RaidScreenShotsDirector` (`--raid-screen-shots <folder>`): takes these pictures.

## Tests

`RaidScreenTests`, `EndScreenTests`, `HintKeysTests` and `RaidEndTests`, 37 in all. 33 places were broken on purpose, and each test was seen
failing at least once. All tests of the game pass on this state: 1,303 in the editor and 440 in the running game.

One older test measured wrongly and was mended: `SealWorkTests` called a finger that brushes over the lid of a jar 25 mm deep in it. It
takes the shortest way out now, and still fails when the arm is sent straight through the jars.

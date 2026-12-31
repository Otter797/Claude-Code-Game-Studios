# The ward of the rune vault is broken on its own doors

It was a dark panel with six numbered signs over the room. Now the player stands before the vault's doors, a candle in the left hand and the
relic in the right one, and the runes light up in the wood itself. Pictures from the game: [before-after.jpg](before-after.jpg) (left before,
right after) and [a-game.jpg](a-game.jpg) (a rune is shown, it is touched, a ring breaks, the last round, the doors are open, a wrong rune).

- **Watch.** The runes light up one after another, each with its own note, and throw their light on the wood.
- **Touch them in the same order.** The mouse moves the relic; the rune on whose side of the ward it is begins to glow, and the left button
  touches it. How many are done stands beside the rune that was touched. Clicks that are faster than the hand are remembered.
- **After each round** a ring of the ward breaks and goes out in smoke, first the outer one, then the inner one. With the last round all that
  is left goes, the relic burns out, the player steps back, and the doors swing open before it pays.
- **A wrong rune:** the ward flares up and throws the player back, hurt. It is whole again, and the relic is not used up.
- **Not changed:** that anyone can do it who has a relic, how many runes and rounds there are, how long each is shown, what it pays, and how
  much a wrong one hurts.
- **Made here:** the ward's picture, the glass and the cord of the relic, and three sounds (`tools/audio/gen_sfx.py`). The relic is the amulet
  that is in the game already (see CREDITS.md). Nothing was downloaded.

**A fault that is mended with it:** in the game's own maps no minigame made a sound, and neither did the picking of a lock. What plays the
sounds looked for the minigames once, when it started, and there the raid makes them only after that. Now it looks for them until they are
there (`GameAudio.cs`). The tests had not shown it, for in the arenas that they build themselves nobody had listened.

**And another one:** who began a minigame right after coming into a room had the room's name on the screen for as long as it went on. It goes
now as soon as one begins (`RaidSession.cs`).

How the ward lies on the doors: `WardRig.cs` measures their front once, when a raid begins (less than 0.1 s), and lays the figure over panels,
ledges and nails. It ends at the frames of the barred windows, and swings with the leaf that it is on. What the figure looks like is all in
`WardFigure.cs`.

To try it, start the game with `--try-loot RuneVault`: the fighter stands before the manor's vault with a relic, and a few seconds after that
is open before the undercity's, and round again. Nothing of that is saved.

Tests: `WardRigTests` (every rune is whole on the doors, it lies on the wood and not over the windows, who stands before it sees it the right
way round, once open its doors stand as those of a vault that was never warded, nothing of the relic floats), `WardWorkTests` (each rune has
its own note, the relic's point touches the rune that is meant, the count can be read beside each of them, clicks are remembered, a wrong rune,
leaving, a blow, and for all four classes that the end of the sleeve is never seen), `GameAudioTests` (the lock is heard) and `LootTryTests`
(both maps' vaults can be tried, and the room's name goes). Each was seen failing on something broken
on purpose, or on the fault itself.

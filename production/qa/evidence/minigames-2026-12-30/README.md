# The minigames are played on the things themselves

Each of them was a dark panel with words and numbers over the room. Now the eyes go up to the thing, and the player's own hands work on it.
What each of them takes, how hard it is, what it pays and what a mistake costs are as they were. Everything new in them is made in code or by
`tools/audio/gen_sfx.py`; nothing was downloaded. To try one: `--try-loot <name>`, which goes round all that there are in both maps and saves
nothing.

## Ritual skulls (`--try-loot RitualSkulls`)

[skulls.jpg](skulls.jpg): one is chosen, the candle stands on it, it was the wrong one, it was the right one.

- The four skulls stand in a row on their table. They whisper one after another, each with a voice of its own, and what they said stays under
  them. A click hurries them. What the note in the room says about how many lie is at the top of the screen.
- The mouse moves the lit candle along the row, the left button sets it on the skull under it. The number keys choose as well.
- A moment passes, then it shows. In the right one the flame leaps up, and burns on when one has left. On any other it turns cold and eats up
  the candle; all of them flash, it bites, and they whisper anew. The stump stays, and the next candle stands on that.
- Whoever turns away before it shows is bitten all the same.
- Tests: `SkullsWorkTests`, `LootTryTests` (both maps, and that it is heard). Seven things were broken on purpose, and each was noticed.

On screens that are narrower than 16:9 as much is seen across as on a wide one, so that no skull and nothing they say is out of the picture;
and the help line is at the foot of the screen whatever its shape (on very wide ones it was below it).

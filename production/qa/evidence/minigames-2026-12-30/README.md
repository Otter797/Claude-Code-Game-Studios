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

## Winch (`--try-loot Winch`)

[winch.jpg](winch.jpg): a spoke lifts the catch, none is under it, a haul, the gate is up.

- A hand is on a spoke at each end of the wheel, and the weight of the gate rocks it. An iron catch lies across the spokes on the left: a spoke
  that comes under it lifts it, it gleams and ticks. Whoever hauls then turns the wheel on by a spoke, and the catch holds it there.
- At any other moment nothing holds it: the spokes tear out of the hands, and the gate drops.
- The gate is in view on the right and goes up with every haul. Whoever lets go lets it fall shut.
- The time that one has and how fast it comes round are as they were on the bar. The hands need a second for the next spokes, in which a click
  does nothing.
- Tests: `WinchWorkTests`, `LootTryTests` (the manor; the catacombs have no winch). Seven things were broken on purpose; five were noticed at
  once, one after its test was made sharper, and one (where the arms come from) makes no difference at the winch.

## Puzzle box (`--try-loot PuzzleBox`)

[puzzle-box.jpg](puzzle-box.jpg): a ring is chosen, it is pushed round and another one goes along, all suns at the mark, the box is open.

- Its lid is three rings about a garnet, one higher than the other, each with a sun, a moon, a star, an eye, a key and a crown in gilt and enamel.
  The ground under each sun is red. The mark is the pointer with the small stone on the far side.
- The mouse lays a fingertip on a ring; a click pushes that round by a sign, space (or shift) pushes it back. The numbers still work. Clicks that
  come while it turns are remembered, and then it goes faster.
- As before each ring drags the next one along: the outer the middle one, that the inner one, and that the outer one.
- A sun at the mark gleams and is heard. When all three are there the lid springs open on its hinge, and one sees the gold before it is taken.
- New: whoever leaves finds the rings as they left them. Before, the box was shuffled anew each time.
- Tests: `PuzzleWorkTests`, `LootTryTests` (both maps), `LootPieceTests` (the lid lies on its bowl, and only the suns are red), `LootPuzzleTests`
  (the box is never open from the start). Nine of ten things that were broken on purpose were noticed; the tenth (where the arm comes from)
  makes no difference here.

## Alchemist's seal (`--try-loot AlchemistSeal`)

[alchemists-seal.jpg](alchemists-seal.jpg): a jar on its way to the dish, one is poured, a wrong mixture, the right one.

- Five painted jars stand in a bow before the glowing seal, each with the old sign of what is in it: salt, ember, mercury, bone ash and
  wormwood. An iron dish stands in the middle of the seal.
- The mouse moves the hand along the jars; the left button (or a number key) takes one, pours from it into the dish and puts it back. The sign
  of what was poured lights up in the seal. Clicks that come meanwhile are remembered, and then it goes faster.
- What the note in the room says is at the top of the screen, and under that what is in the dish.
- After three a moment passes, then it shows. The right mixture catches fire, the seal burns out and gold lies in the dish. A wrong one boils
  over in a green fume that stings, and one can mix anew for as long as there are reagents.
- Whoever leaves before the third loses what is in the dish; whoever leaves after it has it decided all the same.
- Tests: `SealWorkTests` (also that the sleeve goes over the jars and not through them), `LootTryTests` (both maps, and that it is heard),
  `LootPieceTests` (all of it stands on the wood, none over the table's edge). Eleven things that were broken on purpose were noticed.

## For all of them

On screens that are narrower than 16:9 as much is seen across as on a wide one, where it matters (so that no skull and nothing they say is out of the picture);
and the help line is at the foot of the screen whatever its shape (on very wide ones it was below it).

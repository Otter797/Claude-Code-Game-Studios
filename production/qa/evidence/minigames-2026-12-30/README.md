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

## Cursed relic (`--try-loot CursedRelic`)

[cursed-relic.jpg](cursed-relic.jpg): holy water is poured over it, it is held upright, it twists to the right, it twists to the left (undercity).

- The skull's sockets glow violet on its altar, and it stands in the light of the player's candle, which is set down beside it.
- Whoever has holy water in the pack pours a flask of it over the skull first: it hisses and steams, and the curse then bites less than half as hard.
- Both hands take it between them, and from then on it bites, all the while it is held. It twists to one side and the other; the mouse holds it
  upright, and one sees by its lean which way it has to go. Upright it is quiet, its heart beats slowly and it rises off the altar; leaning
  over it trembles, smokes, cries out and beats faster, and nothing is won.
- After five seconds held upright the curse lets go: the glow goes out, and they take it to themselves. The altar is empty then.
- Whoever lets go before that sees it fall back to its place and rock there; what was won and the holy water are gone, the curse is not.
- The curse begins to bite when the hands are on it, about a second after it is begun (before, it did so at once).
- Tests: `RelicWorkTests` (also that the hands stay on it and not in it, and no sleeve is in the altar or ends in the picture, for all four
  classes), `LootTryTests` (both maps, and that it is heard), `LootPieceTests` (the glow is right before its sockets). Fifteen things that were
  broken on purpose were noticed, one of them only after its test was made stricter.

## Pickpocketing (`--try-loot Pickpocket`)

[pickpocket.jpg](pickpocket.jpg): a sleeper on their feet, the purse swings over the hand that waits for it, the hand has closed on it, the
dagger goes to its cord (manor).

- A purse of tan leather hangs from the sleeper's belt behind them, on a strap with a ring. Under the thief's eyes it swings from side to side;
  the open hand waits below its path, where it has to be caught, and the other hand has the dagger ready.
- Closed as the purse swings over it, the hand has it: the dagger goes through the cord, and the hand takes the purse away. The strap and the ring
  stay on the belt, and they sleep on.
- Closed at any other moment the hand knocks it aside, and they wake up. There is one try, as before.
- Whoever backs off wakes nobody and may try again. When something else wakes the sleeper meanwhile, the hands are taken back.
- The sleepers look asleep now: the head is bowed and nods slowly, and the point of their sword is on the floor. Woken, they take it up.
- The strap is laid along the body by feeling for its skin, so that it fits whatever model the sleepers have. In their first nod the purse
  learns how near the body comes to it, and from then on it is never in it, neither while they nod nor as it swings. Nothing of it is saved
  in their model.
- Tests: `PurseWorkTests` (also that the blade does not go into the sleeper, that the purse brushes neither the hand nor the blade while it
  swings, and that a sleeper who is killed keeps it on them), `LootTryTests` (both maps, and that it is heard), `LootPieceTests` (its model is as
  the game takes it to be). Nineteen things that were broken on purpose were noticed.

## For all of them

On screens that are narrower than 16:9 as much is seen across as on a wide one, where it matters (so that no skull and nothing they say is out of the picture);
and the help line is at the foot of the screen whatever its shape (on very wide ones it was below it).

No words lie on other words, on the help line or on the health bar, on a common, an old and a very wide screen, and there is always room for a
message: `MinigameWordsTests`, for all nine that are played on the thing itself. It was needed: the first skull's words lay under the line that
counts one's enemies, which is out of the way now unless there is one, and the middle jar's name on the help line; it stands beside its jar now.
(In the pictures of the skulls and the seal here they are still where they were.)

The purse is hung on in about 9 ms when a raid begins, takes 0.6 ms a frame through the sleeper's first nod, and next to nothing after that.

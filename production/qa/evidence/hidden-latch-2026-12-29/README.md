# The hidden latch is felt for on the thing itself

It was a dark panel with nine numbered squares over the room. Now the player leans in to the picture, the tapestry, the bookcase or the heap
of stones, a candle in the left hand, and feels along it with the bare right one. Pictures from the game:
[before-after.jpg](before-after.jpg) (left before, right after), [five-places.jpg](five-places.jpg) (each kind of hiding place) and
[opens.jpg](opens.jpg) (the catch springs).

- **Feel along it** with the mouse. The fingertips lie on what is really there: the frame, a fold of the cloth, the backs of the books, each
  stone.
- **Watch the flame.** From a forearm's length on it leans to the catch, the more the nearer the hand is.
- **Press** with the left button. Far from the catch the thing is solid; the nearer it is, the more it gives, and close by iron rattles in
  it. One word stays where it was pressed. Of a heap only the stone gives that is pressed.
- **On the catch** it springs ajar with a clack and some dust, the player steps back, and it swings open before their eyes; then it pays.
- **Where the catch is:** in the frame of a portrait, under the cloth of the tapestry, in one of the books, in one of the stones. It is
  another place in each raid, and stays there when one leaves and comes back.
- **Not changed:** that only the ranger can do it, that a nailed frame needs a pry bar, how long a press takes, what it pays, and that it
  cannot fail.
- **Made here:** six sounds (`tools/audio/gen_sfx.py`). Nothing was downloaded.

How the hand lies on things: `TouchField.cs` measures the front of a thing from the shapes that one sees, once, when the search begins (about
0.03 s), and `FeelingHand.cs` lays the fingers on it. Neither knows anything of latches.

To try them, start the game with `--try-loot HiddenMechanism`: the ranger stands before the first one, and a few seconds after that is open
before the next, through both maps and round again. A part of a name after it (`--try-loot HiddenMechanism "Loose stones"`) is always the
same one. Nothing of that is saved.

Tests: `TouchFieldTests` (what is in front is felt, a fingertip lies against an edge and not in it, the hand stays on the thing),
`LatchRigTests` (on all five: the catch is where the hand gets to, it gives where it is pressed and comes back, once open it stands as it
always did), `LatchWorkTests` (the skin of the hand lies on the frame and not in it, the nearer the more it gives and the flame leans, a click
is remembered, the catch, leaving, a blow), `LootPuzzleTests` and `LootTryTests`. Each was seen failing on something broken on purpose.

# The trapped chest is played on the chest itself

It was a dark panel with a list of coloured words over the room. Now the player leans in to the coffer, a candle in one hand and a pair of
shears in the other. Pictures from the game: [before-after.jpg](before-after.jpg) (left before, right after), [moments.jpg](moments.jpg)
(above the right cord, below a wrong one).

- **Choose a cord** with the mouse or the keys 1 to 4. Its number stands over it, and the chosen one is golden.
- **Feel it** with the left button: the shears take hold of it and pull. A tight cord hardly gives; the slack one comes out from the wood and
  hangs crooked from then on. What is known of a cord is written by its number.
- **Cut it** with Space. The right one: an iron cover falls on the powder, the match goes out, the lid rises. A wrong one: the fire runs along
  the match into the powder, and it goes off.
- **The clock is a slow match** on the coffer's ledge that burns down to a pot of black powder. It begins once the eyes are at the chest.
- **A blow** tears the player away from it; if a cord was cut already, that counts.
- **Not changed:** the rules, the time there is, the harm it does, what it pays, that only the ranger can do it, and the kit it uses up.
- **Made here:** the match and the pot (`TrapFuse.cs`), the shears (`SpringShears.cs`) and seven sounds (`tools/audio/gen_sfx.py`). Nothing
  was downloaded.

What leans in, holds the tool and gives way when it is over (`CloseUp.cs`) knows nothing of traps: the other minigames can use it.

To try it at once, start the game with `--try-loot TrappedChest`: the ranger stands before the chest with tools enough and nobody about, and
again a few seconds after it is over. Nothing of that is saved. The other minigames can be tried in the same way (`LootTryDirector.cs`).

Tests: `TrapWorkTests` (the cords are counted as they are seen, only feeling one tells, a click is remembered while the hand is busy, the
right cut, the wrong cut, the match, leaving, a blow) and `TrapMatchTests` (the match lies on the ledge and ends in the powder, the pot is
strapped to the wood, the shears open and shut), and `LootTryTests` for the trying. Each was seen failing on something broken on purpose.

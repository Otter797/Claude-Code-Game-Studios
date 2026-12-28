# The strongbox is a medieval one

In the Portrait Gallery, and in the jailer's cell under the city, stood a steel safe, and its lock was shown on the screen as a steel
door with a maker's plate. Pictures from the built game: [before-after.jpg](before-after.jpg) (left before, right after).

- **Now:** an oak chest bound in iron, a metre wide and 80 cm high, that stands on the ends of its corner boards. Its lock is a brass dial
  with Roman numerals, turned by a handle with four arms.
- **When it is cracked, its lid lifts** and shows the lock on its underside, with the six bolts that held it. Inside is a till at one end.
- **The lock on the screen is a photograph of that same box.** Turning it, feeling for the click, the numbers, the sounds and the reward are
  as they were.
- **Made here** (`Strongbox.cs`, `LockPictures.cs`): shapes, iron and brass in code, the wood from the scan that the oak tables show.
  Nothing was downloaded. The old safe's model is still in the project, unused.
- **Not changed:** where the strongboxes stand, who can open them, and what is in them.

Tests: `LootPieceTests` (it has an inside and is not seen through, what stops one is as large as what one sees, its lock on the screen is
its own), `MadeFurnitureTests`, `SafeLockTests` (its light does not turn with the dial), `BesideAFlameTests` (no mirror for its candle),
and `OpenedLidTests` (its lid does not go into the wall). Each was seen failing on a strongbox that was broken on purpose.

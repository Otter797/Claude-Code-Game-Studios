# The lockpicking screen shows a real lock

It comes up at every locked chest and at the locked back door, and was a flat yellow disc with two plain sticks. Pictures from the built
game: [before-after.jpg](before-after.jpg) (left before, right after; the last pair is the strongbox's dial).

- **Now:** an iron plate nailed on oak boards, and in it a brass rose with a keyhole cut through it. The rose turns as the lock gives.
- **The pick** is a twisted steel rod with a ring to hold it by, and **the wrench** a steel bar in an oak handle. Both throw a shadow.
- **The pick stays in the keyhole** however far the lock has turned. Before, the hole moved away from it.
- **While the pick is forced**, only the pick, the rose and the wrench shake. Before, the whole lock did.
- **The boards fade softly into the dark**, and the room behind does not show through. The strongbox's screen does the same now.
- **Not changed:** the controls, the difficulty, the sounds, and what a broken pick costs.
- **Made here** (`ChestLock.cs`, shown by `LockpickView.cs`): shapes, iron, brass and steel in code, the wood from the scan that the oak
  tables show. Nothing was downloaded.

Mended on the way: the ring round the strongbox's dial was drawn inside out, so that only its shadow was seen. Now the ring itself is there,
in the room and on the lock's screen.

Tests: `LockpickViewTests` (the pick points where it is held and stays in the hole, what turns and what does not, where the shadows fall, the
light does not lie on what is cut into the brass, every picture is there), `FadedEdgesTests` (the fade), and `LootPieceTests` (the
strongbox's ring, on the box and on its photograph). Each was seen failing on something broken: on purpose, or as it was before.

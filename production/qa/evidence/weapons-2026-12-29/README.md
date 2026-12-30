# The player's weapons, and how they are held and used

Pictures from the built game: [before-after.jpg](before-after.jpg) (left before, right after), [moments.jpg](moments.jpg) (each weapon
at rest and in use) and [skills.jpg](skills.jpg) (what some skills do to the hands).

- **The player has arms.** Sleeves and bracers for fighter, ranger and rogue, gloves for the wizard. Before, weapons hung in the air.
  Fingers close round each handle, and the arms follow through every move.
- **A blow** is drawn back, falls into its path, runs on and comes home. While it can hurt, the tip that one sees is the tip that hits.
- **A hit** holds the weapon for a moment, and a wall throws it back.
- **Twin knives** strike in turn. **A shield** is held by a handle on its back and pushed out to bash.
- **The longbow** is drawn by its string, and the next arrow is fetched and laid on. **Crossbows** are loaded by hand in their reload time.
  **A thrown knife** leaves the hand, which comes back with the next. **Staff, wand and orb** are used with a gesture.
- **Skills** move the hands as well; a whirlwind swings the weapon all the way across.
- **All of them** hang behind a little when the head turns, move with each step and breath, and are lit so that steel reads as steel in
  the dark. That light falls on the hands and the weapon only, not on the room.
- **New models:** the rogue's dagger (also in its item picture) and the throwing knife.
- **Not changed:** damage, reach, times, controls. The hand goes a shorter way than the straight arm that hits are traced with, to stay in
  sight; at the edges of the picture the tip that is drawn is some centimetres short of the one that hits.

Tests: `SwingMotionTests` (the tip is on the rules' path and where hits are traced, the hand stays in sight, nothing jumps, the left hand is
the right one's mirror image), `WeaponHandsTests` (each of the 16 has arms and a handle where each hand is; strings come back as far as the
hand), `HandsOnWeaponsTests` (in the running game, the fingers stay round the handle through blows, draws, reloads, throws and skills),
`WeaponTests` (the tip that is drawn is the one that hits; close in, a short weapon cuts with its blade and not with the hand). Each was seen failing on something broken: on purpose, or as it was before.

To take the pictures again: `Gravelight.exe --weapon-moves <folder>`, and `--weapon-only longsword,skills` for some of them.

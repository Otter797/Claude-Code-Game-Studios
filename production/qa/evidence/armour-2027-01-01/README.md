# Armour for head, body, hands and feet

The fourth and last part of "redo the UI and main menus and inventory to be more like tarkov or dark and darker" (the user, 2026-12-31;
"Do it all"): what one wears. Twelve pieces, in leather, mail and plate. Nothing was downloaded: the pieces are cut out of models that
the game has already, or built in code (see `CREDITS.md`). All pictures here are from the built game.

- [in-leather.jpg](in-leather.jpg): the stash, in the set of leather that everyone begins with.
- [in-plate.jpg](in-plate.jpg): the same fighter in full plate, and what that costs them.
- [what-a-piece-does.jpg](what-a-piece-does.jpg): a piece that is pointed at says what it stops, what it weighs and what it fetches.
- [too-heavy.jpg](too-heavy.jpg): a rogue wants the cuirass.
- [character.jpg](character.jpg): what each class can wear stands on its page.
- [raid-page.jpg](raid-page.jpg): what one goes in, before the raid begins.
- [the-armourer.jpg](the-armourer.jpg): Hedda, the sixth merchant, sells it.
- [mott-buys-it.jpg](mott-buys-it.jpg): and Mott buys it, second hand.
- [leather-on-the-hands.jpg](leather-on-the-hands.jpg), [mail-on-the-hands.jpg](mail-on-the-hands.jpg),
  [steel-on-the-hands.jpg](steel-on-the-hands.jpg): gloves and gauntlets are seen on the player's own hands.
- [in-the-bag-page.jpg](in-the-bag-page.jpg): what is worn, on the bag page of a raid.
- [in-a-chest.jpg](in-a-chest.jpg), [swapped.jpg](swapped.jpg): a better piece in a chest, and the old one left there for it.
- [got-out.jpg](got-out.jpg): the page at the end of the raid.

## How it is played

- On the stash page there is a place for each part of the body. A click on a piece in the stash puts it on, a click on its place takes it
  off; it can be dragged as well. What is worn needs no room in the bag.
- A piece protects the part that it covers, from blows and arrows, not from fire, frost, lightning or poison. Heavier ones protect better,
  but slow their wearer down and are heard from farther away: whoever goes in full plate cannot outrun a bandit.
- The fighter wears everything, the ranger leather and mail, the rogue and the wizard leather.
- In a raid a piece that was found goes on by dragging it to its place, with `E`, or with the right button. What was worn then lies where
  the new one lay.
- It is lost on a death, like all that is brought.

Each class keeps a choice of its own. Every stash, new or old, gets one set of leather.

The figures in the menus keep their own clothes: those are part of their models. Whoever wears no gloves sees their bare hands now, the wizard too,
who had gloves on all the time before.

## What changes in the balance

The numbers and why they are so stand in `design/balance/economy.md` ("Armour"). In short: leather forgives about one blow more, plate about two in
three more; a set of leather costs 100 gold, of mail 250, of plate 480, where a realistic raid brings in 400 to 550.

## How it is made

- `Outfit` (what is worn, and what that does to a blow, to the pace and to the noise), without Unity; `ArmourConfig` (the pieces and their
  numbers); `RaidSession.Armour` (dressing between raids and in one); `WornPlaces` (the four places, the same on every page).
- The gloves on the hands are built over the gloved arms that the game had: `Gauntlets`, `ArmourPen` (bands, cuffs, plates, straps), `ArmourCloth`
  (mail, steel, leather and brass, painted in code). The pictures in the bag are photographs, taken by `Wardrobe` and `ManorKitSheet`.
- Eight sounds of its own (`tools/audio/gen_sfx.py`, the set `armour`): a blow on leather, mail or plate, steps in mail and in plate, and
  each of the three being put on.
- `ArmourShotsDirector` (`--armour-shots <folder>`): takes these pictures. `--weapon-moves` has a `--wearing <glove>` for the hands.

## Tests

`OutfitTests`, `ArmourConfigTests` and `ArmourTests` are new; `RaidBagTests`, `GameAudioTests`, `HandsOnWeaponsTests` and `SealWorkTests` have
new cases. 86 places were broken on purpose, and each new test was seen failing at least once. All tests of the game pass on this state:
1,397 in the editor and 495 in the running game. The 118 tests of the locks and riddles that are worked on by hand were played in each of the
three pairs of gloves as well. Every weapon was filmed in all the gloves that its class can wear (sixteen in leather, eight in mail, four in steel),
and the hands were looked at picture by picture.

Nobody has listened to the eight sounds yet; they were only measured to be as loud as the ones they play beside.

Three faults came to light that were there before, and are mended:

- Whoever owned only one of a weapon and took it along had it in the bag, but stood in the raid with the class's own weapon in hand: the stash
  had just given it out and was asked whether it still has one (`RaidSession.WeaponOf`).
- The greatsword and the spear were not shown in the weapon's place on the stash page and the raid page: they are five cells long and the place
  has four (`ItemGrid`).
- At the seal the forearm went 1.8 cm into a jar while it poured from one into another. Only the wizard's arms had been tested there, and those were
  others than the other three classes have. It goes higher over the jars now (`SealWork.ShoulderAtDish`).

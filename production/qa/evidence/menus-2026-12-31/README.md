# The menus, the stash and the bag in a new look

The user asked for them "to be more like tarkov or dark and darker": one's own figure in a dark, torch-lit place, few words, everything one
owns as blocks in a grid. The drawings, the colours, the frames and the words are the game's own; nothing was taken from either game and
nothing was downloaded. All pictures here are from the built game.

- [home.jpg](home.jpg): the main menu. Behind it is a corner of the map itself, and in it a figure of the chosen class with the weapon it
  brings. The arrows beside its name, A and D or the arrow keys change the class.
- [raid.jpg](raid.jpg): where to raid, each place with its picture, and what is brought.
- [stash.jpg](stash.jpg): the figure, its weapon and its bag on the left, the stash on the right.
- [character.jpg](character.jpg): class, skills and perks; what is not known yet has its price.
- [merchants.jpg](merchants.jpg): a merchant and his wares beside the stash.
- [settings.jpg](settings.jpg): the settings, and the same page as the pause menu of a raid.
- [bag-in-a-raid.jpg](bag-in-a-raid.jpg): what was brought and what has been found, with Tab.

## What is done differently

- The game opens on the main menu. After a raid, or a journey to the other map, it opens on the raid page. Esc leads back to the main menu.
- Enter starts a raid from the raid page only. It used to do so from every page, even with the settings open over it.
- N no longer throws the stash away. That is "Start again" in the settings now, and it asks twice; so does giving up a raid.
- A click moves one of a thing, a right click or a click with Shift all of them. "Sort" puts the stash in order.
- The stash has 14 rows; it had 8.
- A short message ("Lockpick ×3 bought.") stands beside the gold, where it covers nothing.
- The tile under a treasure shows what it is worth: grey, green, blue, purple, orange (`ShopConfig.WorthTiers`).
- Treasure and other classes' weapons lie in the stash in full light and can be moved about there; a click on one says why it stays.

Prices, kits, what fits in the bag and what a raid risks are as they were.

## How it is made

- `HubStage`: the place, the figure and its two lights, and a camera of its own. The page pushes the picture aside, not the camera, so nothing
  can come between. Where the figure stands is set for each map in `RaidConfig.Maps`, who it is for each class in `ClassConfig.Figure`. Without
  the model files that may not be shared, the weapon turns there alone, as before.
- `MenuKit` and `MenuArt`: colours, words, panels, places, buttons and frames for every page, all drawn in code.
- `HomeScreen`, `HubScreens`, `CharacterScreen`, `ShopScreen`, `PauseMenu`, `InventoryScreen`: the pages. They only show; `RaidSession` decides.

## Tests

`MenuTests` (what the keys start, the figure and what it holds, moving things about, where a short message stands, words on whole pixels, the
dark behind the pause menu, what is asked for twice), `MenuPlacesTests` (nothing stands before the figure in either map as it is built) and
one in `UiSkinTests` (a dark veil thins out without an edge). Twenty things were broken on purpose, and each was noticed.

## Since then

What is on the screen during a raid and the page at its end: see [raid-screen-2026-12-31](../raid-screen-2026-12-31/README.md).

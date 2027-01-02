# What is found has to fit in the bag

The third part of "redo the UI and main menus and inventory to be more like tarkov or dark and darker" (the user, 2026-12-31; "Do it all"):
chests open as a grid that things are taken from, and only what has room in the bag comes along. The drawings, the frames and the words
are the game's own; nothing was downloaded. All pictures here are from the built game.

- [looking-through-it.jpg](looking-through-it.jpg): a chest was just opened. What is in it comes to light one thing after another.
- [no-room.jpg](no-room.jpg): all was taken that had room, the dearest first; two things have to stay, or others make room for them.
- [a-sack.jpg](a-sack.jpg): what was put down lies on the floor in a sack, and can be looked into again.
- [no-room-for-it.jpg](no-room-for-it.jpg): loose treasure tells before it is taken that it has no room, and how big it is.
- [a-hoard.jpg](a-hoard.jpg): the vault. One of the idols in the bag was laid on its side to make it fit.
- [in-the-stash.jpg](in-the-stash.jpg): what was brought home.

## How it is played

- A chest, a strongbox or any other riddle that was opened shows what is in it after its lid has opened, beside the bag. A click takes a
  thing out, dragging lays it on a certain place, `R` turns it on its side, `F` takes all. The world goes on meanwhile, and a blow closes
  the page. What was left in it can be looked into again.
- `Tab` opens the bag anywhere. What is put out of it then lies on the floor in a sack and stays in the raid.
- A purse and the cursed relic come straight into the bag, and so does what is in a barrel. What has no room there falls before the feet;
  the relic is not tried without room for it.
- The bag is packed in a raid as it was packed in the stash.

## What changes in the balance

A hoard is worth what it was worth before: a part of its gold is now treasure of the same worth, which needs room. What a raid's loot
needs, from 6,000 raids rolled on paper, stands in `design/balance/economy.md` ("What fits in the bag"). In short: half the map fits most
times, all of it never does.

## How it is made

- `GridStore` (things in a grid), `RaidBag` (the bag: what is carried and where it lies), `LootBox` and `FindRoll` (what is in a thing), all
  without Unity; `RaidSession.Bag` (taking out, putting down), `InventoryScreen` (the page), `GroundSack` (the sack).
- Sizes, prices and chances stand in `RaidConfig`, `LootConfig` and `ShopConfig`.
- The treasures' pictures were taken again from their models, each in the shape of its place in the bag (`ManorKitSheet.RenderIcons`).
- Two sounds of its own, for a thing that comes to light and for the bag (`tools/audio/gen_sfx.py`, the set `bag`).
- `BagShotsDirector` (`--bag-shots <folder>`): takes these pictures.

## Tests

`GridStoreTests`, `LootBoxTests`, `RaidBagTests` and `BagPageTests` are new; `ItemLayoutTests`, `ItemIconTests`, `HintKeysTests` and
`GameAudioTests` have new cases. 58 places were broken on purpose, and each new test was seen failing at least once (but for one case of
`HintKeysTests`, which says that nothing moves where there is room enough). All tests of the game pass on this state: 1,362 in the
editor and 460 in the running game.

The older tests of the locks and riddles take all there is at once and leave gold as gold (`TakesAllAtOnce`, `FindsShare` 0), so that
what they check is what it was; the page with the finds has tests of its own.

One fault came to light that was there before: a lockpick that the computer moves (only in tests and tours) was told where it is a frame
late and could swing past its place for ever. It is told at once now.

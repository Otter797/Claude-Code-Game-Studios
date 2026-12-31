# Where the hands hold weapons

The user, after the first pictures of the new menus: "Fix where the hands hold weapons". They did not say whose hands, so all were looked
at: those of the figures in the menus, of the enemies, and the player's own.

- [before-and-now.jpg](before-and-now.jpg): eight hands, each before and now.
- [menu-figures.jpg](menu-figures.jpg): the four figures in the menus with each of their four weapons, the hand close up.
- [crossbow-reload.jpg](crossbow-reload.jpg): a crossbow and a hand crossbow while they are loaded, from the built game.

The first two were filmed in Unity in more light than the game has, so that the hands can be seen.

## What was wrong

- **The figures in the menus.** Every weapon was put where the figure's own one had been. The ranger held the bow by its string, the
  wizard's staff, wand and dagger went through the back of the hand, and the orb had swallowed it.
- **The enemies.** The fingers of every model were bent by the same angles. The thief's fingertips came out of the back of his own hand and
  the cultist's dagger went through the edge of his. The two dead knights had their shields on the forearm and an empty hand beside them.
- **The player's own hands** were right but for the two crossbows: the fingers lay across the top of the stock.

## How it is done now

- `HandsFit` measures the hands of a model when it is built: the bones, how long they are, how thick the fingers and the palm. `BodyHands` on
  the model keeps that, and tells where a handle of some thickness lies in the fist and how the fingers and the thumb close on it.
- The enemies' clips get their closed hands from there, and their weapons sit where the fist is. A shield has a strap on its back that the
  hand holds; it is made in code.
- `HubStage` asks the same of the figure in the menus: a weapon is held by its handle, a bow by its wood, one of a pair in each hand, and an
  orb floats over the open palm.
- At a crossbow the hand comes from the right, its thumb over the stock and its fingers beneath it, at the trigger. While it loads, the hand
  turns bit by bit and never flips over.
- Both maps hold copies of the enemies from when they were built. Those have been brought up to date. Whoever builds the models anew builds
  the maps again after that; a test tells when that was forgotten.

## Tests

- `EnemyGripTests`: in every clip of every enemy, each finger lies round the handle, neither in it nor off it, and the thumb over it.
- `EnemyShieldTests`: every enemy in both maps holds its things where its model does.
- `MenuFigureTests` (new) and `MenuTests`: each figure with each of its weapons, a pair, the bow, the orb, the shield only with the axe.
- `HandsOnWeaponsTests`: the hand at a crossbow's trigger, and how fast it turns while it loads.

Each was seen failing: with the old clips, with the old maps, with the old hold of the crossbows, and with five things broken on purpose.

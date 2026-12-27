# The hearths burn

The fireplaces of the Great Hall and of the Servants' Wing stood cold and black. Now each has a fire. Pictures from the built game:
[before-after.jpg](before-after.jpg) (above the Great Hall, below the Servants' Wing).

- **Fire:** three broad moving flames with several tongues each, over charred logs whose cracks glow, on a bed of ash and hot coals.
  All of it is made in code (`HearthFire.cs`, `FlameSheet.Hearth`); nothing was downloaded.
- **Light:** it stands among the flames and leaves only by the fireplace's mouth. Whatever stands before it throws a shadow. A faint
  second light stands for what the floor throws back, so that the chimney does not stay black over a blaze.
- **Servants' Wing:** the cauldron stood right before the mouth and hid the fire. It now stands beside it.
- **Silent**, like the torches since the playtest of 2026-12-04.

Tests: `HearthFireTests` (each seen failing with its part broken on purpose), and `FlamePictureTests` now covers the new flame too.

# The walls beside the torches are no longer washed out

The wall behind a torch and the ceiling over it were so bright that their stones turned pale. Pictures from the built game:
[before-after.jpg](before-after.jpg) (left before, right after; crypt, library, treasury, and the ossuary in the undercity).

- **Why:** a torch's light stands an arm's length or two before its wall. In the manor that wall got about eight times the light that
  the floor gets, in the undercity nearly five times.
- **Now:** the light shines through a picture that is darker towards its own wall and the ceiling (`TorchShade.cs`), just enough to
  keep both under a limit (`TorchWallLux`: 75 lux in the manor, 50 in the undercity, where the stone is paler). Every torch on both
  maps has it. All torches of a map share one picture.
- **The rooms are not darker:** everything else gets the light it always got. In 20 views of both maps the part that is burnt out went
  from 5.0% to 0.8% of the picture; the floors changed by 1 step of 255 in the typical view.
- **Not changed:** the street and yard lanterns, and the spots right beside candles.

Tests: `FireLightTests` (wall and ceiling by a torch, the rest of the room, and every torch on both maps), seen failing with the light
turned the wrong way and on the maps from before.

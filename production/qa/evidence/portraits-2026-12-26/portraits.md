# Portraits and yellower torchlight, 26 December 2026

Task: the designer's "yes" to downloading five portraits and to switching both maps to the yellower torchlight. It follows
`production/qa/evidence/fuller-rooms-2026-12-26/`.

Pictures beside this file, all taken in the finished game: `1-portraits.jpg`, `2-torchlight-manor.jpg` and
`3-torchlight-undercity.jpg` (before and after), `4-shadow-edges.jpg` (before and after).

## The portraits

Every painting in the manor used to be a part of one landscape. Now there are people on the walls:

| Painting | Painter | Where it hangs |
|---|---|---|
| An old man | Hans Memling, about 1475 | Portrait Gallery |
| A lady in profile | Antonio or Piero del Pollaiuolo, about 1480 | Portrait Gallery, in front of the hole in the wall |
| A woman with a prayer book | Quinten Massijs, about 1520 | Portrait Gallery |
| A man in a red hat | Dieric Bouts, about 1470 | Portrait Gallery, on the wall opposite |
| A man at prayer | Hugo van der Goes, about 1475 | Great Hall: this is the "nailed portrait" |

- **Source:** Wikimedia Commons, public domain. `CREDITS.md` lists each one with its link.
- **Frames:** dark oak with a gilt edge, made in code (`PictureFrames.cs`), each cut to the size of its painting. Before, most of them
  were modern poster frames with glass.
- **The landscape** still hangs in three places: in such a frame in the gallery and in the hall, and in its own carved gilt frame on the
  gallery's other wall.
- **The nailed portrait** now shows why it won't come off: two iron bands hold it to the wall. It used to show a landscape.
- **Banners:** two of the house in the gallery and one of the chapel, where other poster frames hung.
- **Candle stands:** three more in the gallery, beside the portraits, so that the faces can be seen.

## The light

Torches burn yellow now, like the candles, on both maps. The old light was so red that browns came out the colour of blood.

- **Strength:** 640 lumens, was 720. At the old strength the yellower light left twice as many burnt-out spots.
- **Lanterns** in the yard and the street follow the torches: the same colour, and weaker by the same share.
- The glow of the forge stays red. It is embers.
- **Brightness**, on a scale to 255, over the same views before and after:

| Map | before | now | nearly white before | now |
|---|---|---|---|---|
| Manor, 22 views | 41.6 | 44.2 | 0.32 % | 0.43 % |
| Undercity, 30 views | 41.9 | 44.3 | 0.24 % | 0.35 % |

## Shadow edges

The shadows of torches had edges like a comb, most of all under banners and picture frames. A fire is no point, so its shadow has a
soft edge; at the least softness now set, the dots of the shadow picture no longer show.

## Found on the way

- The nailed portrait was built only when it was missing, so changes to it never reached the map. It is built every time now.
- About 30 materials of stone and wood changed on disk with every other run, though nothing looked different. Unity keeps a second copy
  of their colour, and ours was old. It is renewed now wherever a material is tinted, and a test reads the files.
- The test that looks for pictures sunk into their walls knew the pictures by name and missed the new ones. It takes them from the
  manor's own list now.
- One test failed now and then: "the lightning comes out of the staff's head". In the game it always does. The test compared the staff
  with a bolt drawn one frame earlier; it now looks at both as they were drawn, and asks for 1 cm where it had asked for 6.

## Known, left as it is

- The landscape in the gallery hangs in the shadow of a post and is dim.
- Walls right beside a torch or a street lantern are nearly white.
- I still do not know the thief's licence, so it stays out of every commit.

## Checks

All on 26 December 2026, with the last build of the day.

- **Tests:** 907 of 907 edit-mode tests and 213 of 213 play-mode tests pass. In the first two full runs one play-mode test failed each time;
  both causes are above.
- **Seen failing first:** 21 of the 24 new test cases for frames, light, shadows and materials failed on the old maps or files, or with
  something broken on purpose.
- **In the game:** 14 picture tours, one of them a fight, and a raid through each map played on foot by a script. No errors in any.
  - Manor: 6 chests and one door opened, out with 488 gold.
  - Undercity: 6 chests opened, out with 376 gold.
- **Speed** at 1920 x 1080 on High Fidelity, the middle of three runs, old and new game in turn:

| | average per picture | 95 % of pictures under |
|---|---|---|
| Manor before the furnishing | 8.93 ms | 12.25 ms |
| Manor now | 9.11 ms | 12.21 ms |
| Undercity now | 5.84 ms | 7.89 ms |

Other programs were open on the PC. Whenever one of them started something, whichever version of the game was running stuttered. Leaving
out the rooms in which that happened, the manor takes 8.88 ms before the furnishing and 8.95 ms now, which is no difference that counts.

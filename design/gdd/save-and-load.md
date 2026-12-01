# Save & Load

> **Status**: Approved (narrow lean re-review 2026-11-29: APPROVED; the designer's round 2 decisions applied, Open Questions 17 and 18 decided; ADR amendments for the note fields and the write path stay with the technical-director as story-readiness gates: Open Questions 9 and 13)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (ADR-0015 sync: R8 and Edge Cases (Starting over), New game archives by one `Directory.Move` of `current/`; Open Questions 1 and 13 decided); 2026-11-30 (ADR-0007 accepted: AC 25 and the Fast target now name the reference machine (ADR-0007); Open Questions 14: machine named by ADR-0007, measurement at the first save story); 2026-11-30 (designer's architecture decisions: R7, a play-time note when a storm passes during a run (cross-GDD S5); Open Questions 9 and 11 point to the drafted ADR-0003 amendment, ADR-0013 (Proposed); Open Questions 14 answered, reference machine in ADR-0007 (Proposed)); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C10: Ore & Item Economy and Home Valley upstream, Home Valley downstream row removed; Open Questions 15 corrected; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-29 (narrow re-review: the stale over-cap Edge Case brought in line with R5's split, Status; earlier: revision 2 after the re-review: R7's note rules and the rebuilt launch save, R3's required write-path outcomes, Editor lock release, stale text after the format decisions, acceptance criteria 26, 42 and 47 to 52; earlier the same day: four save-format decisions approved by the designer: the run flag on the play-time note, the salvage part, profileSeed and 64-bit clock fields in format 1, and the format 2 launched list)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 3 (Bright world, real stakes), Pillar 5 (Home is the scoreboard)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 3 is served by rules: leaving a run is a death (R4, from ADR-0002), backups are never offered (R10), New game carries nothing over (R8), and a backup restored by hand still holds the marker (Edge Cases). Pillar 5 by R2 and R3 (every home change saved, materials and piece together) and R5 (unknown content removed with a copy kept, never lost for good). Pillar 2 by the saved storm schedule (R2 `clock`). No anti-pillar crossed; Pillars 1 and 4 do not apply. Looked hardest for a softened loss: none found. **Superseded by the design review of 2026-11-29**, which found one: mid-run, backup 1 is the pre-launch save with no run marker, and the game loads it by itself when the main file is missing or unreadable (Edge Cases, degenerate strategies; Open Questions 9). That hole is closed by R7 (the play-time note's run fields, decided by the designer 2026-11-29, and the rebuilt launch save, revision 2).

## Summary

Save & Load keeps one save per installation: the home, stashes, what the
player carries at home, the storm clock, the valley's gather spots, statistics
and the run marker, in one versioned JSON document written in the background
after every home change (ADR-0002, ADR-0003). This doc decides what the
document holds and who owns each part, what the player is told in every load
outcome, how content the game no longer knows is removed with a copy kept, and
how New game archives the old save. The home is never lost to a crash or a
patch, and a run's loss can never be undone by quitting.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Session & Authority, Game Data & Tuning`

## Overview

Save & Load keeps the player's game between sessions: the home they built,
what is in each stash, what they carry at home, the storm clock and schedule,
the valley's gather spots, their statistics, and the run marker that makes
quitting a run count as a death. It is one save document per installation,
written by a single background writer after every change at home and at the
run's start and end, kept safe by an atomic replace, three backups and a
pre-migration copy, and upgraded by numbered migrations when the game changes.

Most of how it works is already decided by two accepted ADRs: ADR-0002 (one
human-readable, versioned file, written only by the host at safe points,
leaving a run is a death) and ADR-0003 (the home and storm clock in the same
document, saved after every home change by a background writer, the play-time
note). This doc does not repeat their mechanics; it decides what those ADRs
left to the design: what the document holds and who owns each part, what the
player is told in every load outcome, what happens to content the game no
longer knows, how a player starts over, and the values the store runs on.
Session & Authority already decides *when* a snapshot is taken, how waited
writes and failed home saves are shown, and the "Saving…" indicator (its R10,
F3, F5); this doc does not repeat those either.

The player mostly never sees it. It exists so that the home is never lost to a
crash or an update (Pillar 5: the home is the scoreboard, and a scoreboard
that can vanish means nothing) and so that a loss on a run cannot be undone by
quitting or reloading (Pillar 3: the stakes are real).

## Player Fantasy

**Framing:** Indirect. The player experiences what the save guarantees, not
the save itself; the few moments it speaks are when something went wrong.

**Creative-direction lens applied** (`lens-creative-director.md`, in-session,
no agent spawned). Three candidate framings:

1. **"It's all still there."** Anchor moment: starting the game a week later
   and the title screen shows your own valley, your home standing, the stash
   lit through the window, exactly as you left it. Pillar 5: *"Wealth is
   something you see and walk through, not a number."* Asks of the design:
   nothing at home is ever lost to a crash or a patch; loading is fast and
   silent when nothing went wrong.
2. **"What's lost is lost."** Anchor moment: you quit mid-run with a full pack
   to dodge a death, and the next start tells you plainly the run was not
   finished and what you carried is gone. Pillar 3: *"Debating softening a loss
   to match the art or keeping the sting, this pillar picks the sting."* Asks of
   the design: no reload, no backup as an undo, no way to tell a crash from a
   quit.
3. **"Pick up where you left off, anywhere."** Anchor moment: resuming a run
   after closing the game. Rejected: it contradicts ADR-0002 ("a run cannot be
   resumed") and Pillar 3.

**Chosen (autonomous, recommended):** framings 1 and 2 together, as two sides
of one promise. Framing 3 is a pillar clash, not a style choice.

> *The game keeps its promises in both directions. What you built and stored
> at home is never lost to a crash, a power cut or an update: start the game
> and it is all still there, without a word. And what you risked on a run
> stays risked: quitting does not save your pack. The save is trustworthy
> because it is honest both ways.*

What it serves:

- **Pillar 5.** Every home action is saved within a moment of happening, with
  the materials and the piece in the same write (ADR-0003, Decision 12), so the
  home survives anything short of losing the disk.
- **Pillar 3.** Leaving a run is a death (ADR-0002, Decision 4); backups are
  never restore points (ADR-0002, Decision 8). This doc adds: starting over
  never brings back a lost run's items either (R8).
- **Pillar 2, indirectly.** The storm schedule is saved, so a forecast storm
  cannot be rerolled by reloading (ADR-0003, Decision 5).

## Detailed Design

### Core Rules

**Specialist lenses applied before drafting** (in-session, no agents spawned).
Routing row: **Foundation/Infrastructure** (`Persistence` category):
`systems-designer` (primary), `gameplay-programmer` (feasibility),
`engine-programmer` (engine integration).

- **systems-designer.** The ADRs settle the write path; the open design is the
  edges: content the catalog no longer knows, starting over, what each load
  result tells the player, and who owns each part of the document so two
  systems never write the same thing. *Warning:* "drop what we don't know"
  silently loses a player's items; "refuse to load" bricks their save. Both
  are wrong alone.
- **gameplay-programmer.** Each owning system should map its own part of the
  save model to and from data, and Save & Load should only frame and version
  it; otherwise this system becomes a dumping ground that knows every other
  system. Piece ids must come from a saved counter, or a reload reuses them.
- **engine-programmer.** The serializer and the per-user save folder are NOT
  SOURCEABLE from `docs/engine-reference/unity/` (ADR-0002, Engine
  Compatibility); this doc must not assume a library or a path. Keep the file
  size small enough that a 2,000-piece home's write is well within the
  background writer's budget.

**Tensions found and how they were settled** (autonomous mode: the recommended
option, logged; the designer reviews at the first playable):

| Tension | Options | Chosen |
|---|---|---|
| A loaded save holds an id the catalog does not know, or one it retired, with no migration for it | A: refuse to load · B: drop those entries silently · C: drop them, keep an untouched copy of the file outside the rotation, and tell the player what was removed | **C.** The save still loads; nothing is lost for good, because the copy can be repaired by hand or by a later migration |
| How a player starts over | A: no way in the MVP · B: a "New game" that deletes the save · C: a "New game" that archives the current save, never deleted by the game, and starts a fresh profile | **C.** Deleting a save needs the player's explicit confirmation; archiving needs none, and an archived save can be restored by hand |
| Who maps each part of the save | A: Save & Load knows every system's data · B: each owning system maps its own part; Save & Load frames, versions and checks ids | **B.** Each system stays testable alone; Save & Load stays small |

---

**R1. One document, one profile.** There is one save per installation (ADR-0002,
Decision 8): a single JSON document with `formatVersion` at the top
(ADR-0002, Decision 3), written and read only on the host by the background
writer (ADR-0003, Decision 10). The play-time note is a second, tiny file
(ADR-0003, Decision 8). Numbers are written culture-invariant (a decimal point, never a comma, whatever
the Windows language) and 64-bit integers are written without loss above 2^53
as plain JSON integer literals (never as strings), identically under every
Windows culture, and read back as 64-bit integers, never through a double
(decided 2026-11-29, Open Questions 17); every clock
value in the save and the note is an integer count of milliseconds, and a
reader compares clocks as numbers, never as text. Keys of keyed parts (piece ids, plot ids)
are invariant decimal strings, and the reader reports a duplicate key as an
inconsistent file rather than keeping the last value. Settings and key bindings are not in the save (ADR-0002,
out of scope; Game Data & Tuning: "settings are not game data"); Menus &
Settings and Input store them.

**R2. What the document holds, and who owns each part.** Format version 1
(ADR-0003, Decision 14) has these top-level parts; format version 2 (Alpha,
R6) adds `ship` and `farm` and two fields, marked *(v2)*; format version 3
(Full Vision, R6) adds `market` and one field, marked *(v3)*. *Owner* is the system whose
design doc decides the part's fields and meaning and which maps it to and from
the save model; Save & Load owns the document's framing, the part names,
`formatVersion`, migrations and the id checks (R5).

| Part | Contents | Owner |
|---|---|---|
| `formatVersion` | Integer, 1 in the first release; 2 from Alpha; 3 from Full Vision (R6) | Save & Load |
| `writtenBy` | The build's version string and catalog fingerprint (Game Data & Tuning, R13) when written; for diagnostics only, never read by rules | Save & Load |
| `profileId` | The player's identity (Session & Authority, R2) | Session & Authority |
| `profileSeed` | A 64-bit integer drawn once when the profile is created and never changed; the seed for Run Flow's run seed (its F1) and for Storms' generator at a new game (Storms R2) | Save & Load (read by Run Flow and Storms) |
| `clock` | Play-time clock (`playTimeMs`, 64-bit integer milliseconds); `previousStormAtMs` (when the last storm was due; 0 in a new game) and `nextStormAtMs`, both 64-bit integer milliseconds; next storm's strength; the storm generator's state (ADR-0003, Decisions 4 and 5) | Storms |
| `home` | Structures (stable integer id, anchor, grid), pieces (stable integer id, type id, structure and cell, rotation, condition; no piece has a free position, Building R2; an edge piece's place is its cell plus one edge, N, E, S or W, in Building R2's one canonical form), and the **next piece id** and **next structure id** counters (`nextPieceId`, `nextStructureId`) so neither id is ever reused (ADR-0003, Decision 2; structure ids and the edge form decided 2026-11-29 by the designer, in format 1 before the freeze, so no migration) | Building |
| `containers` | Keyed by piece id; each a list of slots of id and count in slot order (Ore & Item Economy, Interactions; ADR-0003, Decision 3) | Stash (container contents format: Ore & Item Economy) |
| `carried` | The pack's slots and the carried tools, at home only (ADR-0003, Decision 3); gear joins it from Tier 1a | Pack, Tools & Gear |
| `valley` | Non-full gather spots: spot id, remaining, regrow time (Home Valley, R8) | Home Valley |
| `recipes` | Unlocked recipe ids (ADR-0002, Decision 1) | Crafting |
| `stats` | Best haul, total haul, runs started, extractions, deaths, abandoned runs, storms weathered (64-bit counters; Ore & Item Economy: haul statistics are 64-bit); *(v2)* `bestHaulByDestination`, best haul keyed by destination id; *(v3)* `bossesBeaten`, keyed by boss id: count and first play time | Run Flow (storms weathered: Storms; best haul by destination: Ship & Destination Map; bosses beaten: Melee Combat & Bosses) |
| `runMarker` | Absent at home; during a run, everything carried at launch (ADR-0002, Decision 4; ADR-0003, Decision 3); *(v2)* `destination`, the destination id launched to | Run Flow (destination: Ship & Destination Map) |
| `ship` *(v2)* | `tier` (integer), `destination` (the last destination id launched to), `launched` (destination ids launched to at least once) (Ship & Destination Map, R11) | Ship & Destination Map |
| `market` *(v3)* | Keyed by holdable id, for each id with saturation above 0: `saturation` (units) and `updatedAtMs` (64-bit, Storms' clock) (Market & Trading, R9) | Market & Trading |
| `salvage` | A list of slots (id and count, unlimited length) holding items R5 could place nowhere; empty in normal play. It is an Ore & Item Economy container (its R4) with the save-only rules: unlimited slots, take-only, never a source for costs. Shown at home as a salvage crate beside the primary arrival point that can only be emptied, never filled (Stash's take rules) | Save & Load (crate presentation: Stash) |
| `farm` *(v2)* | `plots`, keyed by plot piece id: crop id and `plantedAtMs` (64-bit, on Storms' clock) for each planted plot; `fed`, a meal id or none (Farming, R12) | Farming |

A part whose owner has no data yet is written empty, never left out, so a
reader can tell "nothing" from "missing". The one exception is `runMarker`,
whose absence is its meaning (at home); every other part is always present. Every item, tool and piece is named
by its stable catalog id (ADR-0002, Decision 3). No part may hold the same
item as another (ADR-0003, Decision 3: "every item is saved in exactly one
place").

**R3. Save points and the write path.** Unchanged from ADR-0003, Decisions 9
to 13, and driven by Session & Authority (its R10): every successful home
action and storm resolution at home is a snapshot handed to the queue without
waiting; run start, run end, abandoned-run resolution and migration are waited
for. Session & Authority shows "Saving…", "Unsaved changes" and the blocking
notice. This system's part is the store behind the queue: the temporary file,
flush, single atomic replace, three backups shifted down first, the lock file,
retrying a replace that another program blocks (R9), and never leaving the main
file absent (ADR-0002, Decision 6). How that is achieved on Windows, where no
file replace is guaranteed atomic, is open (Open Questions 13), but these
**outcomes are required** whatever the mechanism (revision 2):

1. **The newest complete snapshot always loads.** After a failure at any step
   of a write, the next load finds the newest complete snapshot, whether it
   is the main file or the temporary file: when the main file is missing, a
   leftover temporary file that parses and is consistent is promoted to main
   instead of deleted (an older or unparseable temporary file is still
   deleted). Without this, a failed replace on the run-start write leaves the
   marker only in the temporary file and backup 1 (the pre-launch save) loads.
   This narrows ADR-0002, Decision 6's "deleted, never loaded" and needs that
   ADR revised (Open Questions 13).
2. **Backups rotate once per successful replace**, never on a retry, so
   repeated failed writes never wear backup 3 away.
3. **The first write** (no main file yet) has its own path to a complete main
   file and leaves no state in which the load finds nothing.
4. **The note** (R7) is written the same way (its own temporary file, then
   replace) and shares R9's retry budget; a failed note write is logged only,
   and never puts the store in Failed write or shows "Unsaved changes".

The writer calls no engine API: the save folder path, the build version and
the catalog fingerprint (`writtenBy`) are captured on the main thread when the
store opens and passed in.

The **lock** is a file in the save folder held open exclusively by the store
for its whole life (Loading to Closed, including Refused, since R8 can write
from there). The operating system releases it when the process ends, so a
crash never leaves a stale lock; a lock file that exists but is not held is
not a lock. Opening the lock is retried within R9's budget, so a scanner or
indexer holding the lock file for a moment is not read as a second copy of
the game. In the Unity Editor, where the process outlives Play Mode, the store
closes and releases the lock when Play Mode exits and on
`Application.quitting`, and its static state is reset when Play Mode starts
(Play Mode may skip the domain reload), so the next Play Mode never refuses
itself as "already running". The Editor and a built player use the same
folder, so running both at once refuses the second (expected). Log lines from
the writer are queued to the main thread.

**R4. Loading, and what the player is told.** At start-up the Authority layer
calls `LoadAndWait()` (ADR-0003, Decision 15). The store returns one of ADR-0002's
results, each with one player-facing outcome (wording is placeholder for
`/ux-design`; the meaning is fixed):

| Result | What happens | What the player sees |
|---|---|---|
| **New** (no save, no backup) | A new profile; the first save is written at the first save point | Nothing: the game starts in the valley |
| **Loaded** | Play continues | Nothing |
| **Loaded, run abandoned** (a run marker was found, or R7 rebuilt one) | Session & Authority resolves it (Resolving): storms that passed are applied, everything carried at launch is lost, the marker is cleared, the result written and waited for; then the note is written with `onRun` false (R7) | A notice before play, stating fact, not blame: "Your last run ended without returning home (the game was closed, crashed or lost power). What you carried was lost: [names]." One button: OK. When R7 shows the run did end but the save of its end was lost: "Your last run's result couldn't be recovered from the backup. What you took on it was lost: [names]." OK |
| **Loaded from backup** (main file missing, unreadable, or inconsistent: two pieces sharing an id) | The newest readable, consistent backup is loaded and becomes the main file at the next save point | A notice: "Your save couldn't be read, so the most recent backup was loaded. The last few things you did may be missing." OK |
| **Loaded with removed content** (R5) | Unknown or retired entries removed; an untouched copy kept | A notice naming what was removed by display name (a retired id keeps its display name in the catalog; an unknown id shows as "Unrecognised item", "Unrecognised piece" and so on, with its count), and saying a copy of the old save was kept. No ids or file paths in the text; ids go to the log. Buttons: OK, Open save folder |
| **Migrated** | Older format upgraded; the pre-migration copy kept (ADR-0002, Decision 7) | Nothing, unless another result above also applies |
| **Refused: newer version** | Session enters Refused; nothing written | "This save was made by a newer version of Star Haul. Update the game to play it." Buttons: Quit, Open save folder |
| **Refused: locked** | Another running copy holds the store | "Star Haul is already running." Quit |
| **Refused: unreadable** (main and every backup unreadable, or a migration failed) | Nothing written; the files are left as they are | "Your save couldn't be read." Buttons: Quit, Open save folder, Start a new game (R8: the unreadable files are archived first) |

When more than one notice applies, they are shown one after another, before
the player can move, in this fixed order (not the table's): **Loaded from
backup**, then **Loaded with removed content**, then **Loaded, run abandoned**.
This follows the load's own order: the file is chosen, then the note is
read and R7 decides whether a run marker is present or rebuilt, then the ids
are checked (R5), then the marker is resolved.

**R5. Content the game no longer knows.** After migrations, every id in the
document is checked against the catalog (Game Data & Tuning, R14: *known*,
*retired* or *unknown*):

- **Known**: kept.
- **Retired or unknown**: handled per field, as below. Every catalog id the
  document holds is in this table; a part added later must add its row. Every
  unit removed here is posted to Ore & Item Economy's **removed-at-load
  sink** (its R10).

| Field | Retired or unknown id |
|---|---|
| Item stack in a `containers` slot | Removed |
| Pack slot or tool slot in `carried` (gear slot from Tier 1a) | Removed; the slot is empty |
| Item in `runMarker` | Removed from the marker and listed (it is lost with the abandoned run anyway) |
| `recipes` entry | Removed |
| Item stack in `salvage` | Removed and listed (salvage holds only what R5 already placed) |
| `clock.nextStormStrength` (a `storm.*` id) | Becomes the normal strength (Storms R3); the time is kept |
| Piece type in `home` | The piece is removed with its container; see below |
| *(v2)* `ship.destination` | Becomes `dest_default` (= `dest.rock.near`, Ship & Destination Map) |
| *(v2)* `ship.launched` entry | Dropped |
| *(v2)* `runMarker.destination` | Becomes `dest_default` |
| *(v2)* `stats.bestHaulByDestination` key | Dropped |
| *(v2)* crop in a `farm.plots` entry | The plot is emptied |
| *(v2)* meal in `farm.fed` | Becomes none |
| *(v3)* `stats.bossesBeaten` key | Dropped |
| *(v3)* `market` key | Dropped |

  **Not catalog ids, so not checked here:** gather spot ids in `valley` (`layout.valley.spot.*`) are
  layout ids; a spot the layout no longer has is dropped and logged by Home
  Valley's own rule (Home Valley, Edge Cases), with no notice and no copy. A
  `farm.plots` entry whose piece is not in `home` is dropped the same way
  (a consistency rule, not an id check).

  **A removed piece's items.** The container's known items are moved, stack by
  stack in slot order, into other containers in ascending piece id, each by
  Ore & Item Economy's `Add` order (partial stacks first, then empty slots)
  and only where that container accepts the kind; then, only if there is no
  run marker (neither found nor rebuilt by R7), into `carried`'s pack, where
  the pack accepts it; whatever remains goes to the `salvage` part (R2), the
  Ore & Item Economy container with the fixed container id `salvage` (its R4),
  appended after its last slot and split into slots of the item's `stack_max`
  (its stack scale is 1, so every slot keeps the cap rule), never destroyed, and the notice says the items are waiting in the salvage crate
  (Open Questions 10, decided 2026-11-29). A known container piece whose type now has fewer slots keeps
  its first slots; the stacks beyond are moved the same way.

  **A lowered count limit** (decided 2026-11-29, Game Data & Tuning Open
  Question 12). When a slot in `containers` or `carried` holds more of a
  known id than its cap in that container now allows (Ore & Item Economy F2:
  the item's `stack_max` × the container's stack scale; a release lowered
  `stack_max`, Game Data & Tuning R14), the stack is split at load: the slot
  keeps the cap and the extra goes to `salvage`, appended after its last slot
  in slots of the item's `stack_max`, like a removed piece's items above; an
  over-cap `salvage` slot is split the same way in place. It is never clamped silently and never lost; nothing is posted to
  any sink, and no recovered copy is needed (no id was removed). A notice in
  the removed-content notice's place in R4's order (joined to it when both
  apply) says: "Some stacks were larger than the game now allows. The extra
  is waiting in the salvage crate." OK. The split runs with R5,
  after migrations and before an abandoned run is resolved. R5 removes only
  the piece itself: pieces left without support are not removed here
  (Building runs its support rule once after load and drops them: Building,
  Edge Cases).

  **Order and the copy.** R5 runs after migrations and R7's check, and before
  an abandoned run is resolved. Units placed in `salvage` are not posted to
  any sink; only units removed (retired or unknown ids) go to the
  removed-at-load sink. Before anything is removed, the file as loaded (after
  migration) is copied to `save.recovered-<n>.json` (the lowest unused n),
  which sits outside the backup rotation and is never deleted by the game.
  The notice lists each removed entry and count (R4); the log lists the ids.
- This should be rare: Game Data & Tuning's validation fails a build that drops
  a previously released id without retiring it, and fails a build that retires
  an id a save can hold without a migration step that maps or removes it
  (Game Data & Tuning R14). R5 is the safety net for
  when that discipline slips.

**R6. Migrations.** As ADR-0002, Decision 7: one pure step per format change
(`N → N+1`) on the neutral document type, a stored sample save for every
released format version, the pre-migration copy kept. This doc adds:

- **A migration is required** when a release removes or renames a saved id,
  changes a part's shape, or adds a part whose absence older code cannot treat
  as empty. Adding a new id (a new piece, ore or recipe) needs no migration.
- **A migration that throws** is a Refused: unreadable result. The original
  file is untouched; nothing is written.
- **Format version 2 (Alpha; approved by the designer, 2026-11-29).** Adds
  the `ship` and `farm` parts, `stats.bestHaulByDestination` and
  `runMarker.destination` (R2), for Ship & Destination Map and Farming. The
  `1 → 2` step writes `ship` as tier 1, destination `dest.rock.near`, and
  `launched` = [`dest.rock.near`] if `stats.runsStarted` > 0, else empty
  (decided 2026-11-29); `farm` as no plots and `fed` none;
  `bestHaulByDestination` as `{ dest.rock.near: stats.bestHaul }` (format 1
  had only that asteroid) if `stats.runsStarted` > 0, else empty, matching
  `launched` (decided 2026-11-29, Open Questions 18); and, if a run marker is present, its
  `destination` as `dest.rock.near`. A version 1 sample save is stored for
  the step's test (ADR-0002, Decision 7). Ship tier and planting times only
  ever come from the save, never from the scene.
- **Format version 3 (Full Vision; approved by the designer, 2026-11-29).**
  Adds `stats.bossesBeaten` and the `market` part (R2), for Melee Combat &
  Bosses and Market & Trading. The `2 → 3` step writes both empty. A version
  2 sample save is stored for the step's test. A version 1 save runs `1 → 2`
  then `2 → 3`.
- **Format version 1 is frozen** at the first save story. Building has
  settled free-standing pieces (Building R2: no piece has a free position,
  closing ADR-0003, Decision 14's open point); Home Valley's spot entries are
  already in (Home Valley, R8). The schema decisions in Open Questions 9 to
  11 were taken on 2026-11-29 and are in format 1 above (`profileSeed`,
  `previousStormAtMs`, integer clocks, `salvage`, the note's run fields),
  and R1's form for 64-bit integers (plain JSON integers, Open Questions 17)
  on the same day.

**R7. The play-time note.** As ADR-0003, Decision 8: written every
`note_interval_s` of play (Session & Authority asks, at home and on a run) and
once on an orderly quit; holds a note format version, the profile id, the
clock, `onRun` (true from the run's start until its end is written) and
`launchClockMs` (the clock at the last run's start). On load, the later clock
wins (F1).

**When the run fields change (revision 2).** Besides the periodic notes, the
store writes a note at once (queued straight after, never before):

- after the **run-start** write (the one holding the marker, in which
  `BeginRun` has also raised `stats.runsStarted` by 1, Run Flow R4; a
  cancelled launch's marker-free write puts it back) succeeds:
  `onRun` true, `launchClockMs` = that write's clock. A failed run-start write
  leaves the note as it was, so a launch that never happened is never read as
  a run;
- after the **run-end** write succeeds: `onRun` false;
- after an **abandoned-run resolution** write (R4, Resolving) succeeds:
  `onRun` false.

Also **when a storm passes during a run** (the clock reaches `nextStormAtMs`
on a run, Storms' Passed state): Session & Authority requests a note on that
tick (its R7), so the note never lags "Storm hit home" on the run HUD
(decided 2026-11-30 by the designer, cross-GDD S5). It uses the fields above;
nothing is added to the note.

`launchClockMs` keeps the last run's value until the next launch. A note is
inconsistent, and not usable, if any clock in it is negative or its
`launchClockMs` is later than its own clock. Every build reads every note
format version ever released (a stored sample note per version, as R6 does
for saves), so a patch between a crash and the next start cannot make the
note unreadable and reopen the hole.

**Closing the backup hole (decided 2026-11-29; procedure revision 2).** After
the file is chosen and migrated and before R5, the store compares the note
with `save.clock` **as read from the file** (before F1):

| Note (usable, same profile) | Loaded save | Result |
|---|---|---|
| `onRun` true, `launchClockMs` ≥ `save.clock` | No marker (a backup or older file from before the launch) | **The launch save is rebuilt**: a run marker is made from the loaded `carried` (pack and tools), `carried` is emptied and `stats.runsStarted` += 1, which is what the lost run-start write held (Run Flow, launch step 6). The load then returns Loaded, run abandoned and Session & Authority resolves it on its normal Resolving path (abandoned run counted, death sink, storms, waited write). The store writes no other statistic |
| `onRun` false, `launchClockMs` ≥ `save.clock` | Has a marker (backup 1 is the run-start save; the save of the run's end was lost) | The run ended but its result is gone. It resolves as an abandoned run, like any marker (Pillar 3: a result the game cannot prove is not given back), with the second notice wording in R4 instead of the blaming one (a backup written later in the run, if any, gets the first wording; the outcome is the same) |
| Anything else (`onRun` false and no marker; `launchClockMs` < `save.clock`; no usable note) | Either | No change: a marker present is resolved as usual, no marker means none |

Because R5 runs after this check, a rebuilt marker counts as "a run marker"
for R5's pack step, so home items are never routed into a pack that is about
to be lost. The resolution's own note (`onRun` false) stops the same run
being rebuilt twice. One window is accepted: a crash between the resolution
write and that note makes the next start rebuild an empty marker and count
the run twice; no item is lost, since `carried` is already empty.

**What is not covered, and accepted:** deleting or hand-editing both the main
file and the note (or restoring an old note) can still give back a pack; that
is the same class as restoring a backup by hand (Edge Cases): the player's own
disk, never offered by the game. A deleted or corrupt main file **alone**
never gives back a run's pack.

The note's added fields need ADR-0003, Decision 8 amended before the first
note story (Open Questions 9).

**R8. Starting over.** Menus & Settings offers **New game** at the title screen
(and the unreadable-save screen offers **Start a new game**). After a
confirmation ("Your home, stash and statistics will be archived and can't be
played again from inside the game. Start a new game?", with Cancel as the
default button), the store moves the main save, its backups, its note, its
`save.recovered-*` and pre-migration copies into an archive folder named for
the date and time, never deleted by the game, and starts a New profile.
**Decided 2026-11-30 by ADR-0015 (D7):** all of these files live in the save
folder's `current/` folder, and the archive is **one `Directory.Move` of
`current/`** to `archive/<date_time>/` (a single rename on the same volume),
after which an empty `current/` is created; the lock file sits outside
`current/`, so the move never touches it (Edge Cases, Starting over). A notice then says the
old game was archived (buttons: OK, Open save folder; no path in the text). Nothing from the archived
save carries over: not items, not statistics, not a lost run's contents. There
is no in-game way to switch back (one profile, ADR-0002, Decision 8); a player
can restore an archive by hand. During a run, New game is not offered (the
pause menu has Quit instead).

**R9. Values the store runs on.** The store is tuned by `tuning.save_and_load`
(Tuning Knobs): the note interval, and how many times and how long apart a
blocked file operation is retried before the write is reported as failed to
Session & Authority (which then applies its own retry delays, its F3). The
retry count and delay are one budget **per write**, shared by every file
operation in it (the backup shifts and the replace), not per operation. The
size budget a test checks with a generated large home (F3) is a test budget,
not tuning (Game Data & Tuning, R1). The backup count is fixed at 3 by
ADR-0002 and is not tuning.

**R10. What the save never holds.** Run state other than the clock (seams,
creatures, oxygen, the pack during a run: ADR-0002, Decision 1; ADR-0003,
Decision 8), the player's position (Home Valley, R8; Player Controller, R9),
tuning values or revisions (Game Data & Tuning), settings and key bindings
(R1), and anything that lets a backup or archive be used as an undo inside the
game.

### States and Transitions

The store's own states (the session's states are Session & Authority's; this
table is what the writer is doing):

| State | Meaning |
|---|---|
| **Closed** | No store open (no session, or a client-only process, which never opens it) |
| **Loading** | `LoadAndWait` running: lock, read (promoting a complete temporary file if the main is missing, R3), fall back to backups, migrate, read the note and apply R7's check, check ids (R5) |
| **Idle** | Open and locked, nothing to write |
| **Writing** | One snapshot or note being written; at most one main snapshot and one note waiting (ADR-0003, Decision 10) |
| **Failed write** | The last write failed; the next request tries again with the whole model; reported to Session & Authority |
| **Draining** | Orderly quit: writing what waits and a final note, then Closed |
| **Refused** | Load refused (newer version, locked, unreadable); nothing will be written, except R8's archive if the player starts a new game from the unreadable screen (the lock stays held; a Refused: locked process holds no lock) |

| From | To | Trigger |
|---|---|---|
| Closed | Loading | The host's Authority layer calls `LoadAndWait` |
| Loading | Idle | A load result other than Refused |
| Loading | Refused | Newer version, locked, or unreadable |
| Idle | Writing | A snapshot or note arrives |
| Writing | Idle | The write succeeded and nothing waits |
| Writing | Writing | The write finished and another snapshot or note waits |
| Writing | Failed write | The write failed after R9's per-write retry budget |
| Failed write | Writing | The next snapshot or note arrives (a retry with the whole model) |
| Idle, Writing, Failed write | Draining | Orderly quit |
| Draining | Closed | Queue empty and the final note written, or the bounded wait ran out |
| Refused | Closed | The player quits, or starts a new game (R8), which archives the files and goes to Loading for a New profile |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | In | `LoadAndWait`, `Request`, `RequestAndWait`, `NotePlayTime`, `Drain`; it is the store's only caller and owns waiting, "Saving…" and failure notices | ADR-0003 fixes it; Session & Authority calls it |
| Session & Authority (2) | Out | Load results (R4), write results, the removed-content and archive details | Save & Load |
| Game Data & Tuning (1) | In | Id lookup (known, retired, unknown), `tuning.save_and_load`, the catalog fingerprint for `writtenBy` | Game Data & Tuning |
| Building (11) | Both | The `home` part, including the next piece id and next structure id | Building (contents) |
| Stash (12), Ore & Item Economy (4) | Both | The `containers` part; slot format id and count | Stash; Economy owns the slot format |
| Pack (8), Tools & Gear (9) | Both | The `carried` part at home | Their owners |
| Home Valley (5) | Both | The `valley` part | Home Valley |
| Crafting (13) | Both | The `recipes` part | Crafting |
| Storms (14) | Both | The `clock` part | Storms |
| Run Flow (22) | Both | `stats` and `runMarker`; the run hooks of ADR-0002 | Run Flow |
| Menus & Settings (27) | In | New game (R8); Open save folder; the notices' screens | Menus & Settings (UI) |

## Formulas

**Systems-designer lens applied** (`lens-systems-designer.md`, in-session):
every variable put at its minimum, its maximum and 0. No feedback loops: the
store reacts to the game and never changes it.

### F1. Clock on load

The `loaded_clock` formula is defined as:

`clock = note_ok ∧ note.clock > save.clock ? note.clock : save.clock`, where
`note_ok = note readable ∧ note.version known ∧ note.profileId = save.profileId`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| save.clock | int, 64-bit, `ms` | 0 and up | calculated (the loaded save's `clock` part) | Clock at the last main save |
| note.clock | int, 64-bit, `ms` | 0 and up | calculated (the play-time note) | Clock at the last note |
| note_ok | bool | — | calculated | Whether the note may be used |
| clock | int, 64-bit, `ms` | 0 and up | calculated | The clock the session starts with |

**Output Range:** never earlier than the main save's clock, so play time never
runs backwards (ADR-0003, Decision 8).
**Boundaries:** no note, an unreadable note, a note from another profile or of
an unknown version: `save.clock`. A note equal to the save: `save.clock`. A
new profile: 0.
**Example:** save written at 1,800,000 ms (30 min), note at 2,712,000 ms after
15 more minutes on a run that crashed: clock = **2,712,000 ms**, and storms due
before then resolve on load.

### F2. Most a crash can lose

The `crash_loss_bound` formula is defined as:

`lost_play_time ≤ note_interval_s + waited_write_timeout_s` while writes
succeed, and `lost_home_actions ≤ actions in the snapshot being written +
actions in the snapshot waiting`

A note can wait in the queue behind a waited write (at most
`waited_write_timeout_s`), and Session & Authority stamps the note when it is
requested, so the bound adds that wait. While writes keep failing (a full
disk) there is no bound; Session & Authority's blocking notice (its R10) is
the guard.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| note_interval_s | float, `s` | 5 to 120 | data file (`tuning.save_and_load`) | Play time between notes |
| waited_write_timeout_s | float, `s` | 5 to 30 | data file (Session & Authority) | Longest a note can wait behind a waited write |
| lost_play_time | float, `s` | 0 to `note_interval_s + waited_write_timeout_s` | calculated | Storm-clock time a crash can lose |
| lost_home_actions | int, `count` | 0 and up (in practice 0 to 2 frames' worth) | calculated | Home actions a crash can undo, always as whole actions |

**Output Range:** usually at most 30 s of clock time with MVP values, at most
40 s if the note was queued behind a waited write (30 + Session & Authority's
10 s). Storms come that much later, never earlier; crops (Farming R12) and
market recovery (Market & Trading R9) run on the same clock and are delayed
by the same amount. Small either way. At home a crash undoes at
most the last frame or two of actions, each whole, never half (ADR-0003,
Decision 12).
**Boundaries:** `note_interval_s` = 0 would write a note every tick, wasting
the writer; the minimum 5 s (Session & Authority assumes it: "at most one note
per 150 ticks"). At 120 s a crash could hand back two minutes of storm time.
**Example:** a crash 25 s after the last note on a run: 25 s of play time is
lost; the run is resolved as abandoned on the next start.

### F3. Save size

The `save_size_bytes` formula is defined as:

`size = s0 + P × b_piece + K × b_slot + V × b_spot`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| s0 | int, bytes | about 2,000 | constant (measured at the first save story) | Fixed parts: version, profile, clock, stats, recipes, carried |
| P | int, `count` | 0 to 2,000 (ADR-0003's test size) and beyond | calculated | Pieces in the home |
| b_piece | int, bytes | about 110 | constant (estimate: id, type id, three-number cell, rotation, condition, indented) | Bytes per piece |
| K | int, `count` | 0 and up | calculated | Filled container slots across all containers |
| b_slot | int, bytes | about 45 | constant (estimate) | Bytes per filled slot |
| V | int, `count` | 0 to 48 | calculated | Non-full gather spots (Home Valley) |
| b_spot | int, bytes | about 70 | constant (estimate) | Bytes per spot entry |
| size_budget_kb | int, KB | 1,024 | test constant (not tuning: Game Data & Tuning, R1) | Budget the size test checks |

**Output Range:** about 2 KB for a new profile; about 262 KB for the test home.
Must stay under `size_budget_kb` (1,024 KB) for the generated 2,000-piece test
home with full stashes; a test fails if it does not.
**Boundaries:** P = 0 gives about 2 KB. The formula has no upper bound by
itself; a home far beyond 2,000 pieces grows linearly and the budget test is
the guard. The constants are estimates until the serializer is chosen.
**Format versions 2 and 3** add parts the formula leaves out: `ship`
(`launched` grows with destinations), `farm.plots`, `bestHaulByDestination`,
`bossesBeaten` and `market` (up to one entry per holdable id). Each is small
next to `home`, but the budget test's generated save must fill every part to
its largest plausible size for the format being tested, not only the home,
and record the measured size per part.
**Example:** 2,000 pieces, 40 stashes with 24 filled slots each (960 slots),
48 non-full spots: 2,000 + 220,000 + 43,200 + 3,360 = **268,560 bytes
(about 262 KB)**, a quarter of the budget.

### F4. Blocked-replace retries

The `replace_retry_time` formula is defined as:

`t_retry = replace_retry_count × replace_retry_delay_s`, with the constraint
`t_retry < waited_write_timeout_s / 2`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| replace_retry_count | int, `count` | 0 to 4 | data file | Extra tries in one write when another program blocks a file operation (shared by the backup shifts and the replace, R9) |
| replace_retry_delay_s | float, `s` | 0.05 to 0.5 | data file | Wait between those tries |
| waited_write_timeout_s | float, `s` | 5 to 30 | data file (Session & Authority) | Its time limit for a waited write |
| t_retry | float, `s` | 0 to 2 | calculated | Longest a single write spends retrying blocked file operations, all operations together |

**Output Range:** 0.6 s with MVP values (3 × 0.2 s), well inside Session &
Authority's 10 s.
**Boundaries:** count 0: a blocked operation fails the write at once and
Session & Authority's slower retries (its F3) take over. At the caps, 4 × 0.5
= 2.0 s, still under half of `waited_write_timeout_s`'s minimum of 5 s (2.5
s), so no pair inside the ranges can break the constraint. Because the budget is per write (R9), a write with four
file operations (three backup shifts and the replace) still spends at most
`t_retry`. The constraint spans two tuning sets, so it is an owner-written CI
test (Game Data & Tuning, R3), not catalog validation; the test fails a pair
that breaks it.
**Example:** an antivirus scan holds the file for 0.3 s: the first retry at
0.2 s fails, the second at 0.4 s succeeds; the write reports success.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included. Write-path cases already decided by ADR-0002 and ADR-0003
(a crash mid-write, a full queue, a failed marker write, quit) are not
repeated; they are tested through those ADRs' verification items.

**Loading**

- **If the main file is missing but backups exist**: the newest readable
  backup loads (Loaded from backup, R4). It becomes the main file at the next
  save point by the normal replace.
- **If the main file is newer-version and a backup is older and readable**:
  Refused: newer version. Backups are never used to get around a newer save
  (ADR-0002: "never overwritten or migrated").
- **If a temporary file is left over from a crash**: with a readable main
  file, deleted, never loaded (ADR-0002, Decision 6). With the main file
  missing, a temporary file that parses and is consistent is the newest
  complete save and is promoted to main (R3, outcome 1; the mechanism and the
  ADR revision are Open Questions 13).
- **If an abandoned run's marker is found in a backup** (the main file was
  unreadable): both notices show, backup first (R4); the run is resolved as
  abandoned. During a run, backup 1 is the pre-launch save with no marker;
  R7 rebuilds the marker from the note. After a run ended, backup 1 is the
  run-start save with a marker; R7's second row resolves it with the
  "result couldn't be recovered" wording.
- **If the note is newer than the save but from another profile** (an archive
  restored by hand, a new game started): ignored (F1).
- **If the save names a piece whose container entry is missing**, or a
  container whose piece is missing (a hand-edited or corrupted save): a piece
  that should hold a container gets an empty one; a container with no piece is
  removed and its known items go where R5 sends them; both are listed in the
  removed-content notice and the file is copied first.
- **If the next piece id is not above every saved id**: it is raised above
  the largest saved id and one line is logged.
- **If two pieces in the save share an id**: the file is inconsistent and is
  treated like an unreadable one: the newest readable, consistent backup
  loads (Loaded from backup, R4); with none, Refused: unreadable.
- **If an item's count in a slot is above what the slot holds** (a patch lowered
  `stack_max`): split at load; the slot keeps its cap and the extra goes to
  `salvage` (R5, a lowered count limit), so no over-cap slot ever comes from
  a save (Ore & Item Economy, Edge Cases). A carried container whose `slots`
  were lowered keeps the stacks beyond its last index as Economy's overflow
  slots; a container piece's are moved out by R5.
- **If a part is missing from the document** (a hand edit): treated as empty,
  logged, and written back complete at the next save point.

**Content changes**

- **If a retired id has a migration that maps it to a new id**: the migration
  runs first and R5 never sees the old id.
- **If a release adds a new piece, ore or recipe**: no migration (R6).
- **If the removed content would leave a piece's materials unaccounted for**:
  nothing is refunded. R5 removes; it never invents items. A refund for
  retired content belongs in a deliberate migration, written with the
  release that retires it.
- **If R5 removes the player's only drill and hammer**: the player rebuilds from
  valley materials (Home Valley, rebuild guarantee). The notice says what was
  removed.

**Starting over**

- **If the player chooses New game and the archive move fails** (a program
  holds a file): nothing is changed, the old game stays, and the player is told
  the new game could not be started. A half-archived state never exists: the
  archive is one directory move of `current/` (ADR-0015 D7, decided
  2026-11-30), which either happens whole or not at all; a failed move is
  retried within R9's budget and then reported. The writer is idle and holds
  no file inside `current/` at that moment.
- **If the game stops after the move and before the new `current/` exists**:
  it starts as New, which is what the player asked for (ADR-0015 D7).
- **If the player chooses New game twice in one minute**: each archive folder's
  name includes seconds, and a clash adds a number; none is overwritten.
- **If the player restores an archive by hand while the game is closed**: it is
  just a save; it loads normally.

**Files and disk**

- **If the disk is full**: the write fails; Session & Authority shows "Unsaved
  changes" and, after its count, the blocking notice (its R10). The main file
  is never touched by a failed write.
- **If the save folder is in a cloud-synced or antivirus-scanned place that
  holds the file**: R9's quick retries, then Session & Authority's slower ones.
- **If a second copy of the game starts while one is running**: the lock file
  refuses it (Refused: locked).
- **If a client-only process (co-op guest, later) starts**: it never opens the
  store (ADR-0002, Decision 6).

**Degenerate strategies checked**

- **Killing the game to escape a death**: the marker resolves as abandoned;
  the carried items are lost (ADR-0002).
- **Restoring a backup by hand to recover a lost run**: possible outside the
  game and accepted (it is the player's disk); the game never offers it.
- **Deleting or corrupting the main file mid-run to recover the pack:
  closed by R7.** During a run backup 1 is the pre-launch save (no marker,
  the pack in `carried`); the note shows `onRun` with a launch clock at or
  after that save's, so the launch save is rebuilt and the run resolves as
  abandoned. The same holds for a genuinely corrupt main file.
- **Deleting the main file after a death to get the launch kit back**: backup
  1 is the run-start save with its marker and the note shows the run ended;
  R7 still resolves it as a loss (the result cannot be proved), so there is
  no gain.
- **Deleting or editing both the main file and the note**: can give back a
  pack; accepted as the same class as restoring a backup by hand (R7).
- **Deleting the note at home**: the clock falls back to the last home save
  (F1), at most `note_interval_s` plus a storm interval; it delays a storm a
  little and loses idle time. Low gain; recorded with Open Questions 15.
- **Starting a new game to get a fresh storm schedule**: also resets the home
  and stash; no gain.
- **Reloading to reroll a storm**: impossible; the schedule and generator state
  are saved (ADR-0003, Decision 5).

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Session & Authority (2) | Hard | Its only caller; owns snapshot timing, waited writes, "Saving…", failure notices (its R10) | Approved |
| Game Data & Tuning (1) | Hard | Id lookup and retired list (its R14); `tuning.save_and_load`; catalog fingerprint (R13) | Approved |
| Ore & Item Economy (4) | Hard | The slot shape of every container and of `carried` (id and count in slot order; Economy owns the slot format, this doc the framing) | Approved |
| Home Valley (5) | Hard | The `valley` part: the shape of its non-full spot entries (its R8) | Approved |
| Stash (12) | Soft | The salvage crate's presentation and take rules (Stash R11) | Approved |
| ADR-0002, ADR-0003 | Hard | The format, write path, run marker, home and clock, note | Accepted |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Building (11) | Hard | The `home` part saved and loaded; the next piece id and next structure id kept | Designed: its Interactions row names the `home` part, `nextPieceId` and `nextStructureId`, matching |
| Stash (12) | Hard | The `containers` part | Designed: its Interactions row matches |
| Storms (14) | Hard | The `clock` part; F1 on load; `stats.stormsWeathered` | Designed: matches (its R2 holds `previousStormAtMs` and seeds from `profileSeed`, Open Questions 11 closed) |
| Run Flow (22) | Hard | `stats` and `runMarker`; run hooks; what the abandoned-run notice lists (the notice itself is this doc's, UI Requirements 4) | Designed: matches (its F1 reads `profileSeed`); R7's rebuilt launch save adds `runsStarted` += 1 for it, to be noted in Run Flow (re-review cross-doc) |
| Pack (8), Tools & Gear (9) | Hard | The `carried` part at home | Designed: both name this doc's R2 as matching |
| Crafting (13) | Hard (its own Dependencies table says Hard) | The `recipes` part | Designed: matches |
| Menus & Settings (27) | Hard (its own table says Hard) | New game, Open save folder, the load notices | Designed: matches; its unreadable-save row has Open save folder |
| Ship & Destination Map (30) | Hard | *(v2)* The `ship` part, `runMarker.destination`, `stats.bestHaulByDestination` | Designed: its R11 matches this doc's R2 |
| Farming (31) | Hard | *(v2)* The `farm` part | Designed: its R12 matches this doc's R2 |
| Melee Combat & Bosses (34) | Hard | *(v3)* `stats.bossesBeaten` | Designed: its R14 matches this doc's R2 |
| Market & Trading (35) | Hard | *(v3)* The `market` part | Designed: its R9 matches this doc's R2 |

Bidirectional check: Session & Authority lists "Save & Load (7) | Hard | Its
only caller", matching. Game Data & Tuning lists "Save & Load (7) | Hard | Id
lookup and retired list; `tuning.save_and_load`", matching. Ore & Item Economy
names Save & Load as owner of the container format; this doc says the slot
format (id and count in slot order) is Economy's and the framing is Save &
Load's, which agrees with Economy's Interactions row. Home Valley names Save &
Load for its spot entries, matching (its own Dependencies row for this doc
still reads "Not written: provisional", Open Questions 12). Building, Stash,
Storms, Run Flow, Pack, Tools & Gear, Crafting and Menus & Settings are now
written and each lists Save & Load as a hard dependency, matching (checked at
the design review, 2026-11-29). The systems index lists Building, Stash,
Storms and Run Flow as depending on Save & Load, matching; since 2026-11-30
(cross-GDD review C10) it also lists Pack, Tools & Gear and Crafting as
dependents, and Save & Load as depending on Ore & Item Economy and Home Valley,
whose shapes it stores without either calling it (upstream rows above).

## Tuning Knobs

### This system's tuning set: `tuning.save_and_load`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `note_interval_s` | float | 30 | 5 | 120 | 1 | s | live | Many tiny writes (harmless but busy) | A crash gives back more storm time | ADR-0003's "about 30 seconds" |
| `replace_retry_count` | int | 3 | 0 | 4 | 1 | count | live | A momentary lock fails the write | Long stalls before reporting | Covers antivirus and cloud-sync blips; one budget per write (R9) |
| `replace_retry_delay_s` | float | 0.2 | 0.05 | 0.5 | 0.05 | s | live | Retries finish before the lock clears | Long stalls | With count 3, 0.6 s in all |

**Constraint:** `replace_retry_count × replace_retry_delay_s <
waited_write_timeout_s / 2` (F4), across this set and Session & Authority's.
It spans two sets, so it is an owner-written CI test (Game Data & Tuning, R3),
not a catalog constraint. With the caps above (4 and 0.5 s) and Session &
Authority's minimum of 5 s it holds for every pair in range; the test guards
a later change to any of the three ranges.

**Test budget, not tuning:** `size_budget_kb` = 1,024 KB, four times F3's
estimate for the 2,000-piece test home, is a constant of the size test (Game
Data & Tuning, R1). Too low fails a reasonable large home; too high hides a
bloated format.

**Not knobs:** the backup count (3) and the pre-migration rule are fixed by
ADR-0002; the snapshot and waiting behaviour, the "Saving…" delay, retry delays
and the failed-save block count are Session & Authority's
(`saving_indicator_delay_s`, `retry_base_s`, `retry_cap_s`,
`home_save_fail_block_count`, `waited_write_timeout_s`).

## Visual/Audio Requirements

Optional for a `Persistence` system; kept short. The save has no world
presence. Its notices (R4, R8) use the home screens' slate panel over the live
valley (art bible, Section 7, Home screens), plain text, no colour coding: a
loss notice is not magenta (magenta is for living threat only, art bible,
principle 2), and nothing is shown by colour alone. A short, neutral UI sound
when a notice opens; no alarm sound, since nothing is in danger at that moment.
"Saving…" and "Unsaved changes" are Session & Authority's (its F5, R10).

## Game Feel

- **Silent when nothing went wrong.** Loaded, New and Migrated show nothing;
  the title screen shows the player's own valley (Home Valley, R9) as soon as
  the load completes.
- **Fast.** `LoadAndWait()` for the 2,000-piece test save (read, migrate,
  check ids, build the save model; not spawning the pieces in the scene)
  completes in under 1 s on the reference machine (ADR-0007),
  measured at the first save story with the real serializer. Home saves never hitch a frame (ADR-0003's 1 ms snapshot
  budget is Session & Authority's and the snapshot's, not the writer's).
- **Plain-spoken when something did.** Every notice says what happened, what
  was lost if anything, and what the player can do, in one or two sentences,
  with no error codes on screen (codes go to the log).

## UI Requirements

- **Load notices** (R4): loaded from backup, removed content (with the list
  by display name; OK and Open save folder), abandoned run (with the names of
  what was carried). Each a modal panel, shown before the player can move, in
  R4's fixed order. No ids, codes or file paths in any notice's text.
- **Archived notice** (R8): after New game, says the old game was archived;
  OK and Open save folder.
- **Refused screens** (R4): newer version (Quit, Open save folder), locked
  (Quit), unreadable (Quit, Open save folder, Start a new game).
- **New game** (R8) on the title screen, with its confirmation (Cancel is the
  default button); not offered during a run.
- **Open save folder** opens the folder in the system's file browser; the
  folder path is shown as text too, for players who cannot open it.

> 📌 **UX Flag — Save & Load**: This system has UI requirements. In Phase 4
> (Pre-Production), run `/ux-design` to create a UX spec for each screen or
> HUD element this system contributes to **before** writing epics: the load
> notices and refused screens, and New game's confirmation, with Menus &
> Settings. Stories that reference UI should cite `design/ux/[screen].md`, not
> the GDD directly.

## Cross-References

| This doc | References | Mechanic, value or rule | Where |
|---|---|---|---|
| R1 to R10 | ADR-0002 | One versioned JSON file, host only, safe points, atomic replace, three backups, pre-migration copy, leaving a run is a death, one profile, backups never restore points | [adr-0002-persistence.md](../../docs/architecture/adr-0002-persistence.md) |
| R2, R3, R7, F1, F2 | ADR-0003 | Home and clock in format 1, containers keyed by piece id, `carried`, background writer, waited writes, play-time note, save points, loading through the writer | [adr-0003-home-and-storm-persistence.md](../../docs/architecture/adr-0003-home-and-storm-persistence.md) |
| R3, R4, F4, Tuning Knobs | Session & Authority | Only caller (R10), waited writes and their retries (F3), "Saving…" (F5), failed home saves, states Loading, Resolving, Refused | [session-and-authority.md](session-and-authority.md) |
| R5, R9 | Game Data & Tuning | Id lookup known, retired, unknown (R14); validation of dropped ids; fingerprint (R13); settings are not game data | [game-data-and-tuning.md](game-data-and-tuning.md) |
| R2, Edge Cases | Ore & Item Economy | Container slot format; 64-bit haul statistics; overflow slots | [ore-and-item-economy.md](ore-and-item-economy.md) |
| R2, R10 | Home Valley | The `valley` part (R8); position not saved | [home-valley.md](home-valley.md) |
| R10 | Player Controller | Position never saved (R9) | [player-controller.md](player-controller.md) |
| Player Fantasy | Game concept | Pillars 3 and 5; Technical Risks: save migration | [game-concept.md](game-concept.md) |

## Acceptance Criteria

**QA-lead lens applied** (`lens-qa-lead.md`; and the qa-lead's design review,
2026-11-29). Write-path guarantees already listed as ADR-0002 and ADR-0003
verification items (atomic replace, crash safety, quit) are not restated; the
first save story runs them. Story types: **Logic** (EditMode, against the
neutral document, the in-memory file fake and an injected clock, ADR-0002;
deterministic, no wall-clock timing), **Integration**, **UI** and **Visual**
(retained screenshot), **Performance** (outside the CI pass/fail suite). Gaps
fixed in the first draft: no criterion for the next piece id; no boundary
test for F4's constraint. Gaps fixed at the design review: criteria 31 to 41.
Criteria for Open Questions 9 to 11 and 16: 42 to 46. Added at the re-review
(revision 2): 47 to 52, and 1, 12, 26 and 42 to 45 rewritten. Added for the
designer's decisions of 2026-11-29 (round 2): 53 and 54; 44 and 46
rewritten.

**Document (R1, R2, R10)**

1. **GIVEN** an at-home model at format N with a home, two containers, carried
   items, valley spots, recipes, stats, a non-zero `profileSeed` and one
   `salvage` slot, **WHEN** it is saved and loaded, **THEN** every part
   round-trips equal, every R2 part for format N other than `runMarker` is
   present (12 at v1, 14 at v2, 15 at v3) with parts that have no data
   written empty, and `runMarker` is absent. *(Logic)*
2. **GIVEN** a saved document, **WHEN** it is searched, **THEN** it holds no
   player position, no tuning values, no settings, no pack during a run, and
   no seam, creature or oxygen state. *(Logic)*
3. **GIVEN** a home whose highest piece id is 812 and next piece id 813,
   **WHEN** it is saved, loaded, and a piece placed, **THEN** the new piece's id
   is 813; **AND GIVEN** a save whose next piece id is 500 with a piece 812,
   **THEN** after load the next id is 813 and one log line is written.
   *(Logic)*
4. **GIVEN** a model during a run, **WHEN** it is saved, **THEN** `carried` is
   empty and every launch item appears only in `runMarker`; **AND GIVEN** a
   model at home, **THEN** `runMarker` is absent and every carried item
   appears only in `carried`. *(Logic)*

**Loading (R4)**

5. **GIVEN** no save, **WHEN** the game starts, **THEN** result New, no notice,
   the player in the valley. *(Integration)*
6. **GIVEN** a save with a run marker listing a drill and 3 ore, **WHEN** the
   game starts, **THEN** the abandoned-run notice lists the drill and 3 ore,
   neither is in the loaded model, the marker is gone, and the Resolving write
   completed before the session entered Playing. *(Integration with Session &
   Authority)*
7. **GIVEN** an unreadable main file and a readable backup 1, **WHEN** the game
   starts, **THEN** backup 1 loads, the backup notice shows, and after the next
   home action the main file is readable and matches the model; **AND GIVEN**
   backup 1 also unreadable and backup 2 readable, **THEN** backup 2 loads.
   *(Logic + Integration)*
8. **GIVEN** a main file with `formatVersion` 99, **WHEN** the store loads,
   **THEN** the result is Refused: newer version and every file's bytes are
   unchanged after the store closes *(Logic)*; **AND WHEN** the game starts
   with that file, **THEN** the newer-version screen shows Quit and Open save
   folder *(UI)*.
9. **GIVEN** main and all backups unreadable, **WHEN** the store loads,
   **THEN** the result is Refused: unreadable and no file is changed unless
   Start a new game is chosen *(Logic)*; **AND WHEN** the game starts, **THEN**
   the unreadable screen shows Quit, Open save folder and Start a new game
   *(UI)*.
10. **GIVEN** a backup that loads holding both an unknown item and a run
    marker, **THEN** the notices show in order: backup, removed content,
    abandoned run. *(Logic)*

**Removed content (R5)**

11. **GIVEN** a save with a container holding `ore.ochre` × 10 and an unknown id
    `ore.glint` × 4, **WHEN** it loads, **THEN** the container holds the ochre
    only, a file `save.recovered-1.json` identical to the loaded document
    exists, the notice lists "Unrecognised item × 4" with no id or path in
    its text, and the log names `ore.glint`. *(Logic)*
12. **GIVEN** a save with a piece of retired type holding a container with
    `material.rock` × 20, and one other stash with room, **WHEN** it loads,
    **THEN** the piece and its container are gone, the other stash gained 20
    rock, and the notice lists the piece; **AND GIVEN** no other container
    has room and no run marker, **THEN** the rock goes to the pack; **AND
    GIVEN** the pack is also full, **THEN** all 20 rock are in `salvage`,
    none destroyed, the removed-at-load sink received none of them, and the
    notice says they wait in the salvage crate; **AND GIVEN** a run marker
    is present, **THEN** the pack is skipped and the rock goes straight to
    `salvage`. *(Logic)*
13. **GIVEN** a retired id that has a migration mapping it to a new id, **WHEN**
    the save loads, **THEN** the new id is present and no removed-content
    notice shows. *(Logic)*

**Migrations (R6)**

14. **GIVEN** a stored sample save of every released format version, **WHEN**
    each loads, **THEN** it migrates to the current version and the
    pre-migration copy for its version exists unchanged. *(Logic)*
15. **GIVEN** a test migration that throws, **WHEN** the save loads, **THEN**
    the result is Refused: unreadable and the original file is byte-for-byte
    unchanged. *(Logic)*

**Note and clock (R7, F1, F2)**

16. **GIVEN** save clock 1,800,000 ms and a note for the same profile at
    2,712,000 ms, **THEN** the loaded clock is 2,712,000; **AND GIVEN** the note
    is from another profile, or of unknown version, or unreadable, or at
    1,700,000, or equal to the save at 1,800,000, or there is no note, **THEN**
    it is 1,800,000; **AND GIVEN** a New profile, **THEN** it is 0. *(Logic)*
17. **GIVEN** an injected clock, a run in progress, `note_interval_s` 30 and a
    note written at clock T, **WHEN** the store is dropped without an orderly
    quit at T + 25 s, and separately at T + 29.9 s, and reloaded, **THEN** the
    loaded clock is T both times (never ahead of the time played, never more
    than 30 s behind) and the run resolves as abandoned. *(Logic)*

**Starting over (R8)**

18. **GIVEN** a save with a home and stats, a recovered copy and a
    pre-migration copy, **WHEN** New game is confirmed, **THEN** an archive
    folder holds the main save, its backups, note and both copies, the
    game starts as New with empty stats, and nothing from the old save is in
    the new model. *(Integration)*
19. **GIVEN** a file in the save folder held open by another program, **WHEN**
    New game is confirmed, **THEN** the old save is untouched, the player is
    told the new game could not start, and no partial archive is left.
    *(Integration)*
20. **GIVEN** a run in progress, **WHEN** the pause menu opens, **THEN** New
    game is not offered. *(Integration)*

**Store values (R9, F3, F4)**

21. **GIVEN** a generated home of 2,000 pieces, 40 stashes of 24 full slots and
    48 non-full spots, **WHEN** saved, **THEN** the file is under 1,024 KB, and
    the measured size is recorded against F3's estimate; at format 2 and 3 the
    generated save also fills every added part to its largest plausible size
    (F3). *(Logic; the size test)*
22. **GIVEN** a file fake that blocks the replace on the first 2 attempts,
    with `replace_retry_count` 3 and `replace_retry_delay_s` 0.2, **WHEN** a
    home save runs, **THEN** there are 3 attempts, the delays requested are
    [0.2, 0.2], it succeeds and no failure is reported; **AND GIVEN** a fake
    that blocks every attempt, **THEN** there are exactly 4 attempts, the
    delays total 0.6 s and one failure goes to Session & Authority; **AND
    GIVEN** a fake that blocks one backup shift twice and then the replace
    twice, **THEN** the write fails after 3 retries in total (one budget per
    write, R9). *(Logic)*
23. **GIVEN** Save & Load's tuning-constraint CI test (not catalog
    validation), **WHEN** run on the range maxima, count 4 and delay 0.5,
    with `waited_write_timeout_s` at its minimum 5, **THEN** it passes (2.0 <
    2.5); **AND WHEN** run on 3 and 0.2 with 10, **THEN** it passes; **AND
    WHEN** run on a fixture outside the ranges, count 10 and delay 0.5 with
    10 (5 = 10 / 2, the strict boundary), **THEN** it fails naming F4.
    *(Logic)*

**Visual and feel**

24. **GIVEN** each screen in turn (the three load notices, the archived
    notice, the newer-version, locked and unreadable screens, and New game's
    confirmation), **WHEN** shown at 1920 × 1080, **THEN** a retained
    screenshot shows plain text on the slate panel over the valley, no
    magenta, no id, code or file path in the text, and the buttons R4, R8 and
    UI Requirements list. *(Visual)*
25. **GIVEN** the 2,000-piece test save at the previous format version on
    the reference machine (ADR-0007), **WHEN** `LoadAndWait()` runs 5
    times on a warm cache, **THEN** the median is under 1,000 ms (read,
    migrate, check ids, build the model; scene spawning excluded), measured
    in a built player, not the Editor. *(Performance; not in the CI suite.
    The machine is named by ADR-0007; measured at the first save story.)*

**Format version 2 (Alpha)**

26. **GIVEN** the stored version 1 sample save with `stats.bestHaul` 590,
    `stats.runsStarted` 4 and a run marker, **WHEN** loaded by an Alpha build,
    **THEN** it is Migrated to version 2 with `ship` tier 1 and destination
    `dest.rock.near`, `launched` = [`dest.rock.near`], an empty `farm` with `fed` none, `bestHaulByDestination`
    `{ dest.rock.near: 590 }`, the marker's destination `dest.rock.near`, and
    the pre-migration copy kept. *(Logic)*
27. **GIVEN** a version 2 save with ship tier 2, a planted glowcap and fed
    broth, **WHEN** written and read back, **THEN** every field is equal.
    *(Logic)*
28. **GIVEN** a version 2 save whose `ship.destination` and one planted crop
    are retired ids, **WHEN** loaded, **THEN** the destination is
    `dest.rock.near`, that plot is empty, the recovered copy is written and
    the notice names both. *(Logic)*

**Format version 3 (Full Vision)**

29. **GIVEN** the stored version 2 sample save, **WHEN** loaded by a Full
    Vision build, **THEN** it is Migrated to version 3 with an empty
    `stats.bossesBeaten` and an empty `market`, and the pre-migration copy
    kept; **AND GIVEN** the version 1 sample, **THEN** both steps run in order
    and the result equals migrating its version 2 form. *(Logic)*
30. **GIVEN** a version 3 save with `boss.titan` beaten twice and stew
    saturation 6 at 3,000,000 ms, **WHEN** written and read back, **THEN**
    every field is equal. *(Logic)*

**Added at the design review (2026-11-29)**

31. **GIVEN** a v3 save with `ship.launched` [a retired id, `dest.rock.near`],
    `farm.fed` a retired meal, a `farm.plots` entry whose piece is not in
    `home`, a retired `runMarker.destination`, a retired
    `bestHaulByDestination` key, a retired `clock.nextStormStrength`, and
    `market` and `bossesBeaten` entries with unknown ids, **WHEN** loaded,
    **THEN** `launched` is [`dest.rock.near`], `fed` is none, the plot entry
    is dropped, the marker's destination is `dest.rock.near`, the key is
    dropped, the next storm is normal at the same time, the market and boss
    entries are dropped, exactly one recovered copy exists, and the notice
    lists each removed entry. *(Logic)*
32. **GIVEN** a save whose `valley` names a spot id the layout no longer has,
    **WHEN** loaded, **THEN** that entry is dropped and logged, no
    removed-content notice shows and no recovered copy is written. *(Logic)*
33. **GIVEN** a main file with two pieces of id 40 and a readable, consistent
    backup 1, **WHEN** loaded, **THEN** backup 1 loads with the backup notice;
    **AND GIVEN** no readable backup, **THEN** the result is Refused:
    unreadable and no file changes. *(Logic)*
34. **GIVEN** a main file at `formatVersion` 99 and backup 1 at the current
    version, **WHEN** loaded, **THEN** the result is Refused: newer version and
    backup 1 is neither loaded nor changed. *(Logic)*
35. **GIVEN** a store opened by instance A, **WHEN** instance B opens the same
    folder, **THEN** B gets Refused: locked and writes nothing, and A's next
    save succeeds *(Integration)*; **AND GIVEN** A's process is killed, **WHEN**
    B opens the folder, **THEN** it loads normally (no stale lock)
    *(Integration)*; the locked screen shows only Quit *(UI)*.
36. **GIVEN** a valid main file and a stray temporary file, **WHEN** loaded,
    **THEN** the main file loads and the temporary file is deleted. *(Logic)*
37. **GIVEN** a stash piece with no container entry and a container keyed to a
    missing piece holding `material.rock` × 5, **WHEN** loaded, **THEN** the
    piece has an empty container, the rock follows R5's routing, a recovered
    copy is written first, and the notice lists both. *(Logic)*
38. **GIVEN** a document without `valley`, **WHEN** loaded, **THEN** it loads
    with no non-full spots, one log line is written, and the next save holds
    `valley`. *(Logic)*
39. **GIVEN** an injected clock at 1,234,000 ms, 10 s after the last note,
    **WHEN** the store drains on an orderly quit, **THEN** the note holds
    1,234,000 and the profile id. *(Logic)*
40. **GIVEN** a fixed clock, **WHEN** New game is confirmed twice within the
    same second, **THEN** two distinct, complete archive folders exist and
    neither was overwritten. *(Logic)*
41. **GIVEN** `save.recovered-1.json` exists, **WHEN** R5 removes content again,
    **THEN** `save.recovered-2.json` is written and `-1` is byte-for-byte
    unchanged; **AND GIVEN** a container type whose slot count dropped from 24
    to 16 holding 20 filled slots, **THEN** slots 17 to 20 are moved by R5's
    routing. *(Logic)*

**Decided 2026-11-29 (Open Questions 9, 10, 11, 16)**

42. **GIVEN** a run in progress with the note usable, same profile, `onRun`
    true and `launchClockMs` 1,800,000, **WHEN** the main file is deleted and
    the game loads backup 1 (clock 1,800,000, the realistic equal case, no
    marker, `runsStarted` 3, a drill and 6 ore in `carried`), **THEN** the
    backup notice shows, then the abandoned-run notice listing the drill and
    6 ore by display name; the drill and ore are posted to Economy's death
    sink; `runsStarted` is 4 and `abandonedRuns` rose by exactly 1 (so Run
    Flow's next run seed is `hash64(profileSeed, 4)`, not the abandoned
    run's); the loaded clock follows F1; the resolution write completed
    before the session entered Playing; and the note then reads `onRun`
    false. *(Logic + Integration with Session & Authority)*
43. **GIVEN** all containers full, the pack full and a retired piece type
    whose container holds `ore.ochre` × 7, **WHEN** loaded, **THEN**
    `salvage` holds ochre × 7, every unit is in exactly one part (R2) and the
    removed-at-load sink received nothing *(Logic)*; **AND WHEN** the player
    is at home, **THEN** a retained screenshot shows the salvage crate beside
    the primary arrival point *(UI)*.
44. **GIVEN** a test whose SetUp sets `CultureInfo.CurrentCulture`,
    `CurrentUICulture` and `CultureInfo.DefaultThreadCurrentCulture` to
    `de-DE` (restored in TearDown), and a save with `playTimeMs`
    9,007,199,254,740,993 (above 2^53), **WHEN** written through the real
    writer thread and read back, **THEN** the file's `playTimeMs` token is
    exactly `9007199254740993` as a plain JSON integer (no quotes, no
    separator, R1), identical to the token written under `en-US`, and the
    value reads back equal. *(Logic)*
45. **GIVEN** an injected random source returning S =
    0x8000000000000001, **WHEN** a new profile is created, saved, migrated
    and loaded from a backup, **THEN** `profileSeed` = S each time; **AND
    WHEN** New game is confirmed, **THEN** the source is drawn again for the
    new profile. Run Flow and Storms each test their own derivation from it.
    *(Logic)*
46. **GIVEN** a version 1 save with `stats.runsStarted` 3, **WHEN** migrated
    to version 2, **THEN** `ship.launched` is [`dest.rock.near`]; **AND
    GIVEN** `runsStarted` 0 and no marker, **THEN** `launched` and
    `bestHaulByDestination` are both empty. *(Logic)*

**Added at the re-review (revision 2)**

47. Each case starts from a usable note for the same profile. **(a)** `onRun`
    true, `launchClockMs` 1,800,000, and the main file holds a marker:
    the normal abandoned path runs, `runsStarted` is unchanged and
    `abandonedRuns` rises by exactly 1. **(b)** `onRun` false and backup 1
    at 1,790,000 with no marker loads: only the backup notice, `carried`
    kept. **(c)** `onRun` true, `launchClockMs` 1,700,000, save clock
    1,790,000, no marker: no resolution. **(d)** No note, or a note from
    another profile, or of an unknown version, or with `launchClockMs`
    above its own clock: the backup loads with no abandoned-run notice.
    **(e)** `onRun` false, `launchClockMs` 1,800,000, and backup 1 at
    1,800,000 holding a marker: resolved as abandoned with the "result
    couldn't be recovered" wording. **(f)** After AC 42's resolution, the
    store is dropped before any further note and reloaded: no item is lost
    a second time. *(Logic)*
48. **GIVEN** a file fake where the run-start write fails, **WHEN** the
    next note is written, **THEN** it still reads `onRun` false; **AND GIVEN**
    the run-start write succeeds, **THEN** a note with `onRun` true and that
    write's clock is written before any other note; **AND GIVEN** the
    run-end write succeeds, **THEN** the next note reads `onRun` false.
    *(Logic)*
49. **GIVEN** a file fake that fails the replace of a run-start write after
    the temporary file is complete, leaving no main file, **WHEN** the store
    loads, **THEN** the temporary file is promoted, its marker is found and
    the run resolves as abandoned; **AND GIVEN** a temporary file that does
    not parse and no main file, **THEN** it is deleted and backup 1 loads.
    *(Logic)*
50. **GIVEN** a file fake that blocks the replace on every attempt for three
    writes in a row, then lets the fourth through, **THEN** the backups were
    rotated exactly once (on the fourth write) and backup 3 is the save from
    before the first failure; **AND GIVEN** no main file and no backups (the
    first write), **WHEN** a save runs, **THEN** a readable main file exists
    and no load in between finds nothing. *(Logic)*
51. **GIVEN** the Editor with Enter Play Mode Options skipping the domain
    reload, **WHEN** Play Mode is entered, exited and entered again, **THEN**
    the second entry loads normally and is not Refused: locked.
    *(Integration)*
52. **GIVEN** a write that failed, **WHEN** the next snapshot arrives,
    **THEN** the whole model is written and success is reported; **AND
    GIVEN** `replace_retry_count` 0 and a blocked replace, **THEN** one
    attempt, no delay, and one failure reported; **AND GIVEN** a note write
    that fails, **THEN** the store does not enter Failed write and no
    "Unsaved changes" is reported. *(Logic)*

**Added for the designer's decisions (2026-11-29, round 2)**

53. **GIVEN** a save whose stash slot (scale 10) holds `material.rock` × 150
    and whose pack slot (scale 1) holds `material.rock` × 15, and a fixture
    catalog that lowered rock's `stack_max` from 20 to 10, **WHEN** loaded,
    **THEN** the stash slot holds 100 and the pack slot 10, `salvage` gains
    five slots of rock × 10 and one of rock × 5, the total rock count equals
    the saved count (165), no sink
    received any unit, no recovered copy is written, and the over-limit
    notice (R5) is shown once. *(Logic)*
54. **GIVEN** a save holding `stats.runsStarted` 0, `stats.bestHaul` 0 and
    no marker, **WHEN** migrated `1 → 2`, **THEN** `bestHaulByDestination`
    is `{}` (no `dest.rock.near` key), matching `launched`. *(Logic)*

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | The serializer and the per-user save folder are NOT SOURCEABLE from `docs/engine-reference/unity/` (ADR-0002, Engine Compatibility). F3's byte estimates and AC 25's load time depend on the serializer chosen. **Decided 2026-11-30 by ADR-0015:** save folder `Application.persistentDataPath + "/Saves"`, read once on the main thread (D1); serializer = ADR-0004's strict reader plus a streaming writer, no package (D5). | unity-specialist, lead-programmer | Done |
| 2 | ~~Building must settle free-standing pieces and its condition values before format version 1 is frozen (ADR-0003, Decision 14).~~ **Resolved:** Building R2 (no piece has a free position; every piece has a structure and a cell) and R7 (condition an integer from 0 to `storm_hp` − 1). | Building (11) | Done |
| 3 | The systems index's Depends On rows for Home Valley (5), Pack (8), Tools & Gear (9) and Crafting (13) do not list Save & Load, though each owns a part of the save (R2). Add them, or record why not. | `/map-systems` (producer) | Next systems-index update |
| 4 | Cloud saves (Steam Cloud) are out of scope (ADR-0002, ADR-0003). With cloud sync, a second machine's newer save could meet this one's; the lock and newer-version rules do not cover two machines. A stale cloud copy from before a run could also replace the save that holds the run marker; R7 covers that only if the note is not replaced too. | technical-director | Before a Steam release |
| 5 | Removed-content handling (R5) moves a removed piece's items into another container. Should it instead refuse to load and point at the copy, for a hand-made build? Kept as R5 for players. Review recommendation (game-designer): refuse in development builds (a loud failure), keep R5 in release builds. Decides R5's code path, so answer before the first save story. | Designer | First save story |
| 6 | ~~Statistics in `stats` are a first guess.~~ **Resolved by Run Flow** (its OQ5): runs started, extractions, deaths, abandoned runs, best haul, total haul, plus Storms' storms weathered, which is R2's list. Run Flow also asks for `profile_seed` (Open Questions 11). | Run Flow (22), Storms (14) | Done |
| 7 | ADR-0002's registry entries (`persistent_profile`, `run_state_saved`) and ADR-0003's revisions live in `docs/registry/architecture.yaml`; this doc's R2 ownership table should be reflected there when the architecture registry is next updated. | technical-director | Next `/architecture-review` |
| 8 | Format versions 2 and 3's parts (R2, R6) should be reflected in `docs/registry/architecture.yaml` with item 7. | technical-director | Next `/architecture-review` |
| 9 | **Schema decision (BLOCKING): the backup-1 hole.** Mid-run, backup 1 is the pre-launch save (no marker, pack and tools in `carried`); a missing or corrupt main file makes the game load it and return the pack (Edge Cases, degenerate strategies). Review recommendation: the play-time note (R7) also records an `onRun` flag and the run's launch clock; on load, if the note shows a run that started after the loaded save's clock and the loaded save has no marker, resolve it as an abandoned run against the loaded `carried`. Changes the note's format; check whether the note's contents are fixed by ADR-0003, Decision 8 (if so, an ADR revision too). **Decided 2026-11-29 by the designer: the note records `onRun` and `launchClockMs` and the load resolves the hole (R7). ADR-0003, Decision 8 needs the note fields added (technical-director).** The design part is done; **the ADR amendment is still open** (ADR-0003 says the note holds only a version, the profile id and the clock): a story-readiness gate for the first note story, not a blocker of this doc. **2026-11-30: the designer approved recording the note fields in an ADR-0003 amendment; drafted as ADR-0013 (Proposed). This closes when the designer accepts it.** | Designer (done); technical-director (ADR) | Before the first note story |
| 10 | **Schema decision (BLOCKING): R5's "else lost".** The Overview promises the home is never lost to an update, but R5 destroys a removed piece's items when no container or pack slot has room. Review recommendation (creative-director): no refunds in R5 (it never invents items), but make it lossless: overflow goes to a holding place in the save (for example a `salvage` part the home shows as a crate) instead of being destroyed. Also, Game Data & Tuning validation should fail a build that retires an id without a migration (now only "should"). **Decided 2026-11-29 by the designer: overflow goes to the `salvage` part and crate (R2, R5); Game Data & Tuning R14 now fails a retirement without a migration.** | Designer; Game Data & Tuning (1) | Done |
| 11 | **Schema decision (BLOCKING): version 1 fields and number types.** (a) Run Flow F1 needs a saved `profile_seed` (its OQ5), and Storms R2 seeds its generator "once when a new game starts" from an unnamed source: one saved `profileSeed` in v1 can serve both. (b) Storms F1 marks `previousStormAtMs` as "saved", but the `clock` part does not hold it: add it, or Storms says it is never stored. (c) The clock is a 64-bit integer in Storms R1 but a double in this doc's F1 and Session & Authority's F4; choose 64-bit integer milliseconds everywhere. (d) The neutral document type must hold 64-bit integers without loss above 2^53 and write numbers culture-invariantly (a German-locale Windows must not write `1,5`); add a sample-save test with a value above 2^53 and one run under a non-English culture. Cheap before the freeze, a migration after it. **Decided 2026-11-29 by the designer: (a) `profileSeed` in format 1; (b) `previousStormAtMs` in `clock`; (c) 64-bit integer milliseconds everywhere (Session & Authority F2 revised); (d) culture-invariant, lossless numbers (R1, a new acceptance criterion).** 2026-11-30: recorded in the drafted ADR-0003 amendment, ADR-0013 (Proposed). | Designer; Run Flow (22), Storms (14), Session & Authority (2) | Done |
| 12 | **Closed (2026-11-29).** Building now runs its support rule once after load (pieces left unsupported by R5 fall, their items placed by R5, salvage last); Menus & Settings' unreadable-save row has Open save folder; Home Valley's Dependencies row is current. | Building (11), Menus & Settings (27), Home Valley (5) | Done |
| 13 | **Write path on Windows (technical-director; may revise ADR-0002).** (a) No Windows file replace is guaranteed atomic (`ReplaceFile` has a failure mode that leaves no main file, and fails when no main exists yet), so ADR-0002 Decision 6's "the main file is never absent" needs a stated mechanism, or becomes "always recoverable": promote a parseable temp file when the main is missing, instead of deleting it. (b) Backups are shifted before the replace, so each retried write shifts again and wears away backup 3; rotate once per successful replace. (c) `LoadAndWait` at start-up (ADR-0003, Decision 15) takes the lock before the process knows whether it will host, but ADR-0002 Decision 6 says only a hosting process opens the store; a second instance joining as a guest on the same machine would be refused. Say what the title screen may read without the lock. (d) New game's archive as copy-then-remove is not atomic; a live `current/` folder moved in one directory move would be. (e) The drain's bounded wait has no value or owner. **Revision 2:** the required outcomes of (a) and (b), the first-write path and the note's write are now stated in R3 (outcomes 1 to 4) with criteria 49, 50 and 52, and the Editor's Play Mode lock release in R3 with criterion 51; what stays open is the mechanism, ADR-0002's revision (temp promotion narrows Decision 6), (c), (d) and (e). If (d)'s single directory move is adopted, the lock file must sit outside the moved folder. **Decided 2026-11-30 by ADR-0015:** (a) temp promotion by reconcile, "always recoverable" (D4); (b) rotation once per successful replace (D2); (c) the store is opened only once the process has decided to host, and the title screen reads nothing in `Saves/` (D7); (d) one `Directory.Move` of `current/`, lock outside it (D7, R8); (e) the bounded waits are Session & Authority's (D8). The Windows file operations still pass ADR-0015's spike W1–W9 before the first save story. | technical-director | Done |
| 14 | The reference machine for AC 25's load time is not named anywhere (`project.yaml` performance). **Decided 2026-11-30 by the designer: the designer's PC (Intel Core i9-10850K, NVIDIA GeForce RTX 5060 Ti, 64 GB RAM, Windows 11 Pro) is the single reference machine, named by ADR-0007 (Accepted 2026-11-30); AC 25 is measured on it at the first save story.** | technical-director | Done |
| 15 | F1 has no upper limit on the clock: a corrupt note with a matching profile and a huge clock would jump the play-time clock far ahead at load (one `AdvanceTo` resolves at most one storm, Storms F1 and R6, so the effect is a clock jump, not thousands of storms; corrected 2026-11-30, cross-GDD review Info). A cap must not break a player idling at home (storm resolutions at home are saved, so a genuine gap is at most one storm interval plus `note_interval_s`). | Storms (14); systems-designer | Before the first save story |
| 16 | The `1 → 2` migration writes `ship.launched` empty, so a version 1 player who has flown sees the Near Rock as new and its best-haul line stays hidden (Ship R11). Review recommendation: `launched` = [`dest.rock.near`] when `stats.runsStarted` > 0. A change to the approved format 2 migration, so the designer's call. **Decided 2026-11-29 by the designer: `launched` = [`dest.rock.near`] when `stats.runsStarted` > 0 (R6).** | Designer; Ship & Destination Map (30) | Done |
| 17 | **Format decision (BLOCKING before format 1 freezes): how 64-bit integers are written.** R1 allows two forms ("as JSON strings if the serializer cannot hold them as numbers"), so readers, AC 2, AC 44 and the frozen sample saves cannot know which to expect. Re-review recommendation (unity-specialist, creative-director): JSON integer literals, written and parsed culture-invariant, with the neutral document type keeping 64-bit integers apart from doubles (a double loses precision above 2^53); this favours ADR-0003's hand-written writer over the neutral document, since `JsonUtility` holds no dictionaries and the writer may call no engine API (Open Questions 1). A save-format change, so the designer's call, not applied. **Decided 2026-11-29 by the designer: plain JSON integers, identical under every Windows culture, never strings (R1, AC 44). F3's estimates assumed no strings, so they are unchanged.** The serializer choice stays with Open Questions 1. | Designer; technical-director | Done |
| 18 | Re-review (game-designer, systems-designer), not applied: the `1 → 2` migration writes `bestHaulByDestination` = { `dest.rock.near`: 0 } when `runsStarted` = 0; empty would match `launched`. A change to the approved format 2 migration, so the designer's call. **Decided 2026-11-29 by the designer: `{ dest.rock.near: stats.bestHaul }` only when `stats.runsStarted` > 0, else empty (R6, AC 46, AC 54).** | Designer | Done |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Overview framed technically, with the player promise, citing ADR-0002 and
   ADR-0003.
2. Player Fantasy: "It's all still there" and "What's lost is lost" as one
   promise.
3. **Unknown or retired ids at load are removed, an untouched copy is kept, and
   the player is told** (not refused, not silent). *Major.*
4. **New game archives the current save** rather than deleting it; no in-game
   way back. *Major.*
5. Each owning system maps its own part of the save; Save & Load frames,
   versions and checks ids.
6. Eleven top-level parts in format version 1 (R2), including a next piece id
   and `writtenBy` for diagnostics. *(Now thirteen with `profileSeed` and
   `salvage`, 2026-11-29; twelve besides `runMarker`.)*
7. Every load outcome has one fixed player-facing result (R4), shown in a set
   order.
8. A migration that throws refuses the load and touches nothing.
9. Note interval 30 s; blocked-replace retries 3 × 0.2 s; size budget 1 MB.
10. New game is not offered during a run.
11. Removed pieces' known items go to another container, then the pack, then
    are lost and listed. *(Superseded 2026-11-29: the rest goes to `salvage`,
    never destroyed, Open Questions 10.)*
12. Settings and key bindings stay out of the save.

### Decisions taken at the design review (2026-11-29, autonomous mode)

Taken under the designer's standing approval, each the recommended option;
schema changes, ADR changes and sibling-doc edits were not applied (Open
Questions 9 to 16).

1. Verdict NEEDS REVISION; in-doc fixes applied in this pass.
2. Notices show in a fixed order: backup, removed content, abandoned run
   (the load's own order), matching Edge Cases and AC 10.
3. Notices name content by display name, never by id or path; the
   removed-content and archived notices get an Open save folder button.
4. The abandoned-run notice states the fact (closed, crashed or lost power)
   rather than blaming the player. Crash still counts as quit.
5. R5 is a table of every id-bearing field; gather spot ids are layout ids
   and stay with Home Valley; a retired storm strength becomes normal; items
   are routed in ascending piece id; R5 runs before abandoned-run resolution.
6. A file with duplicate piece ids is inconsistent and falls back to a backup
   through R4's Loaded from backup row.
7. The blocked-operation retry budget is per write, shared by the backup
   shifts and the replace; the cross-set constraint is an owner CI test.
8. `size_budget_kb` is a test constant, not tuning.
9. F2's bound adds a note queued behind a waited write; crops and market
   recovery are delayed by a lost clock too.
10. New game archives the recovered and pre-migration copies too, by the
    copy-then-remove procedure; its confirmation defaults to Cancel.
11. The lock is held open for the store's life, so a crash leaves no stale
    lock.
12. Acceptance criteria made deterministic (injected clock, file fake);
    criteria 31 to 41 added.

### Decisions taken at the re-review (2026-11-29, autonomous mode, revision 2)

Taken under the designer's standing approval, each the recommended option
unless noted; save-format changes were not applied (Open Questions 17, 18).

1. Verdict NEEDS REVISION; in-doc fixes applied in this pass.
2. R7: the note's run fields change only after the matching write succeeds
   (run start: `onRun` true; run end and abandoned-run resolution: `onRun`
   false); the check uses the file's clock before F1 and runs before R5.
3. R7: when the hole is found, the store rebuilds the lost launch save
   (marker from `carried`, `carried` emptied, `runsStarted` += 1) and
   Session & Authority resolves it on its normal path; the store writes no
   other statistic (creative-director, endorsing game-designer).
4. **Not the creative-director's recommendation** (confirmed by the designer
   on 2026-11-29, decision 3 below): after a run ended, a
   backup holding that run's marker (the save of the end was lost) resolves
   as a loss with non-blaming wording, rather than returning the launch kit.
   Returning it would let a player who died delete the main file to get the
   kit back (Pillar 3 picks the sting).
5. Accepted residues: deleting or editing both the main file and the note;
   a crash between the resolution write and its note (counted twice, no item
   lost); deleting the note at home (Open Questions 15).
6. R3 states the write path's required outcomes (temp promotion, rotation
   once per successful replace, the first write, the note's write) and the
   Editor lock release; the mechanism stays with Open Questions 13.
7. Lock open retried within R9's budget; duplicate keys are inconsistent;
   engine values captured on the main thread.
8. New game's removal order: copies, note and backups first, main file last;
   stop on any failure.
9. R5 places by Economy's `Add` order and each container's accepted kinds;
   salvage units are not sunk.
10. Criteria 1, 12, 26, 42 to 46 rewritten; 47 to 52 added; AC 25 gated on
    Open Questions 14.

### Decisions by the designer (2026-11-29, round 2)

1. **64-bit integers are plain JSON integers**, written identically under
   every Windows culture, never strings (R1; Open Questions 17).
2. **The `1 → 2` step writes `bestHaulByDestination` only when
   `stats.runsStarted` > 0**, else empty, matching `launched` (R6; Open
   Questions 18).
3. **Confirmed as the designer's decision:** after a run ended, a backup
   holding that run's marker (the save of the end was lost) resolves as a
   loss with the non-blaming wording (R4, R7; re-review decision 4 above).
4. **A lowered count limit splits the saved stack at load**; the extra goes
   to `salvage`, never clamped or lost (R5; Game Data & Tuning Open
   Question 12).

# Session & Authority

> **Status**: Approved (lean narrow re-review 2026-11-29, verdict APPROVED; revision 4 resolved all fourth-review blockers)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-27 (run in-session by `/design-system` as a checklist, no agent spawned; autonomous mode). Senior review in `/design-review` 2026-11-28 (twice) and 2026-11-29 (twice): NEEDS REVISION, see `design/gdd/reviews/session-and-authority-review-log.md`
> **Author**: designer + Claude (design-system, autonomous mode)
> **Last Updated**: 2026-12-01 (UX conflict note: open item 11 (failed-save dialog buttons) resolved in Home HUD & Panels, Menus & Settings and ADR-0009); 2026-12-01 (ADR-0011 sync, designer confirmed its choices: R9 no NavMeshAgent is used; Open Questions 1's NavMeshAgent drift item closed by ADR-0011 D1); 2026-12-01 (architecture review sync, designer approved: R9 frame order matches ADR-0014 D2, the host reads the owner's report and NetworkTransform is display-only (NGO 2.14.0 applies it in `PreLateUpdate`, spike S1-bis); AC 76 updated; R4, R8 and Open Questions 1 cite ADR-0014 instead of "the ADR-0001 amendment"); 2026-11-30 (ADR-0005/0008/0014 sync: R6 tick entry and tick order, R9 frame placement, `tick_rate_hz` 30 no longer provisional; Open Questions 1 decided); 2026-11-30 (ADR-0007 accepted: Game Feel and AC 1 now name the reference machine (ADR-0007)); 2026-11-30 (designer's architecture decision 4: R6, a same-tick bite and suffocation, the bite is the cause of death; R7 and F4, a play-time note when a storm passes during a run, cross-GDD S5); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C6: `tick_rate_hz` rationale uses current timings; Tools & Gear downstream; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-29 (revision 4, after the fourth `/design-review`: end intents, held uses ended on state changes, Keep playing on the home waited-write notice, frame order, disclosure from launch; earlier the same day F2 became 64-bit integer ms per Save & Load)
> **Last Verified**: 2026-11-29 (lean re-review: open conflicts 1 to 10 checked applied in their owners' docs; 11 flagged)
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes), Pillar 5 (Home is the scoreboard); co-op designed in (concept, Technical Risks)

## Summary

Session & Authority starts and runs every play session, a real host with one
player in solo play, and is the one place every change to game state passes
through: it takes each action as a request, has the rules check it, applies or
refuses it with a reason, and publishes the result. It also runs the fixed
Simulation tick and the play-time clock storms are scheduled on, handles pause,
decides when to save and when to wait for a save, and carries out the start-up,
run-start and run-end sequences the persistence ADRs fix. Players never see it;
they get a solo game with no network friction and a world that never disagrees
with itself or loses what they built.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `Game Data & Tuning` · Category: `Core`

## Overview

Session & Authority is the referee every change to Star Haul's game state
passes through. When the player presses Play, it starts a *session*: a host
with one player in solo play, the same host with friends in co-op later. From
then until the player quits, it does four jobs. It **takes requests**: every
action that changes the game (place a wall, repair the home, move ore into the
stash, launch a run, mine a seam) arrives as a request, is checked by the
rules, and is either applied or refused with a reason. It **keeps time**: it
runs the Simulation's tick at a fixed rate, advances the play-time clock that
storms are scheduled on, and stops everything when the game is paused. It
**decides when to save and when to wait**: after each change at home it hands a
snapshot to the save queue, and at the few moments that must not be lost (run
start, run end, an abandoned run found at start-up) it holds the game in a
short "saving" state until the write is confirmed. And it **runs the session's
lifecycle**: start-up, loading the save, home, runs, and quitting. It owns no
game rule itself; the rules live in the systems it calls. The player never
sees it, and in solo play they must not be able to tell a session was started
at all. Without it there would be no single truth for co-op to share, no
guarantee that an action and its cost are saved together, and no one place
that knows whether the game may accept an action right now.

## Player Fantasy

**Indirect: the player feels what this system guarantees.**

**You never notice the host.** The moment this system serves is the first one:
the player presses Play and is standing in their valley, with no network
prompt, no firewall dialog, no lobby and no wait they can feel. Solo play is a
real host with one player (ADR-0001), but it plays like an ordinary
single-player game. Co-op, when it comes, is the same game with more people in
it, not a different mode with different rules.

Two supporting lines follow:

- **The world agrees with itself.** A wall is placed or it is not; ore is in
  the pack or in the stash, never both and never neither. When a request is
  refused, the player is told why ("not enough sticks", "saving…"). Pillar 2
  asks that danger is *"always readable"*; that includes the game's own state.
  Pausing stops everything, so nothing harms the player while they are not
  looking, and a solo release build that loses focus pauses itself.
- **Nothing you did is lost to the save.** Every action at home is saved with
  its cost in one step, so a crash undoes at most the last action or two as a
  whole (ADR-0003), unless "Unsaved changes" is showing, in which case it
  undoes everything since the last good save. The home really is the scoreboard (Pillar 5) because the
  game never quietly loses a piece of it: if saving starts failing, the player
  sees "Unsaved changes" until a save succeeds. And the sting stays real
  (Pillar 3): **an unfinished run is an unbanked run.** Quitting or crashing
  from launch until the run is banked costs what was carried, exactly as
  dying would (ADR-0002). That includes a crash in Launching Run after the
  marker lands, and a launch that was cancelled but whose marker-free write
  keeps failing, followed by a quit or a crash: the packed items are lost
  though no run was played. A
  quit is the player's choice and they are told before they make it; a crash
  is not a danger of the game, so the rule is disclosed plainly (before the
  first run, and in the abandoned-run notice when they return) rather than
  dramatised. This document owns that disclosure (UI Requirements 8).
  Two rare exceptions lose a finished extraction too: the player's disk
  refuses the run-end write and the player chooses to quit while it retries
  (the Quit option says so in those words before they choose), or the game
  crashes in the second or so between extracting and the run-end write
  landing (covered by the same disclosure).

What this asks of the rest of the design: every system that changes state does
so through a request this system can check, and every refusal has a reason the
player can read.

## Detailed Design

### Core Rules

Specialist lenses applied before drafting (Foundation/Infrastructure row):
`systems-designer` (primary), `gameplay-programmer` and `engine-programmer`
(supporting); the systems index also names `network-programmer` and
`technical-director` for this system, whose concerns are already fixed by
ADR-0001 and ADR-0003. The systems-designer asked for a closed state list and
an explicit rule for every request in every state; the gameplay-programmer
asked for a fixed-step tick so results do not depend on frame rate, and for
refusals the player can read; the engine-programmer warned that three choices
ADR-0001 deferred (tick source, seam replication, the home-to-run scene
change) must stay out of this document. Where the lenses disagreed (queue
requests during a save, or refuse them), the choice was taken for the designer
and is listed in Open Questions.

**Layers this system lives in.** Following ADR-0001: the *Simulation* holds the
rules and is plain C#; the *Authority* layer is this system's networked part,
which receives requests, asks the Simulation, applies results and publishes
state; *Presentation* shows state and raises requests. A rule never lives in
this system: "may the player place this wall?" is Building's question; "may
the game accept any home action right now?" is this system's.

**R1. One session, one host.** Every play session is a host-authoritative
session (ADR-0001). Solo play starts a host with exactly one player through
`ISessionHost.StartSolo()`, using the single-player transport, so no socket is
opened and no firewall prompt appears. There is no offline code path: solo goes
through exactly the request and state paths co-op will use. Joining (Tier 2a)
is out of scope here and needs the co-op ADR.

**R2. Player identity.** Each player in a session has a `playerId`, a
Simulation-owned identity that outlives a network connection (ADR-0001). In
solo play the one player's id is the profile's player id from the save. The
network client id is never used as an identity in rules or saves.

**R3. Every player-made state change is a request.** Anything a player does
that changes game state reaches the Simulation as a request: the player id,
the *intent* (place piece, remove piece, repair all, gather, stash move,
craft, launch run, mine, pick up, drop, extract, and any intent a later design
doc adds), its arguments, and a sequence number. Changes the Simulation makes
on its own each tick (oxygen draining, creatures moving, storms resolving)
are not requests; they are host-internal, and are published the same way
(R8). Each intent is owned by the system whose rule decides it; this system
owns the request's envelope and its handling. Two more intents come from
outside play and share the same queue: a **live tuning change** (development
builds and solo sessions only, Game Data & Tuning R12) and, from Tier 2a, a
**join**. Requests are handled in arrival order. Live tuning changes are not
applied when handled: they are queued and applied at the first tick in At
Home or In Run, each checked against the changes accepted before it (Game
Data & Tuning R12). So the tick still batches tuning, and a home request
queued after a tuning change is checked against the old tuning.

An intent that does not exist in the current milestone (for example *launch
run* in Milestone A, R14) is **Malformed**.

**Sequence numbers.** Each player's client numbers its requests with a 32-bit
unsigned number that starts at 1 for each session and rises by one per
request. It never wraps within a session (four billion requests is far
beyond any session) and resets with each new session. The host keeps the
**last-handled number per connection**, reset to 0 when that connection
joins (so a Tier 2a reconnect starts again at 1). Every handled request
advances it, refusals included. A request whose number is not higher is
refused as **Duplicate** (a resend or a stale request). A Duplicate refusal
is logged and gets **no second result**: the original request already got
its one result (R4 step 6). "Arrival order" means the order the host
receives requests, which is guaranteed per client only. Requests travel on a
**reliable, ordered** channel and clients never resend, so a Duplicate is
logged as a bug, not an expected event; the check stays as a guard. A
request's result and the change list it produced travel on the same ordered
channel. The wire format is the co-op ADR's. Sequence numbers and the
Duplicate check apply to **player intents only**: a live tuning change (from
the host's own console) and a join carry no sequence number and are ordered
by arrival alone.

**The player id is bound on the host.** The host fills in a request's
`playerId` from the connection it arrived on; an id the client sends is
ignored, and a connection with no player in the session is refused as
**Unknown player**.

Movement and looking are not requests: they are owned by the player's own
client (ADR-0001), and the host trusts the reported position for range
checks, an accepted shortcut to revisit before networked melee. The host
reads the **latest received** position, never the interpolated one.

**The frozen flag.** This system publishes **one frozen flag** with its
**reason** (*Paused*, *Saving*, *Launching Run*, *Ending Run*, or *Not in
play* for Starting, Loading, Resolving and Stopping). It is set in exactly
the R5 cells where movement is *Frozen*: Starting, Loading, Resolving,
Stopping, Launching Run, Ending Run, and At Home or In Run while paused. At
Home with a waited write pending is **not** frozen (decision 26, amending
decision 18): the player may walk and look while every state-changing
request is refused with "Saving…", since moving changes nothing that is
saved. Player Controller reads only that flag and its reason, never the
session state or the paused flag directly (player-controller.md R10). For a
remote client the flag is advisory: it arrives late and the host does not
enforce it (Open Questions 7).

**The on-a-run flag.** Beside the frozen flag this system publishes an
**on-a-run flag**: true in Launching Run, In Run and Ending Run, false in
Starting, Loading, Resolving, At Home and Stopping. No flag is published in
Off and Refused (there is no session). Player Controller reads it, never the
session state, for what differs on a run (Player Controller R5).

**R4. How a request is handled.** Network handlers on the host only put
incoming requests in the queue; they never handle one directly (a request from
the host's own player can arrive immediately, mid-frame). Once per rendered
frame, before that frame's ticks (F1), and **whether or not any tick runs this
frame**, the host drains the queue, so a request made while paused or saving
still gets its refusal at once. The drain handles only the requests present
when it starts; a request enqueued during the drain (the host's own player,
mid-frame) waits for the next frame's drain. A change applied in a drain
takes effect from the **change tick**: the first simulation tick that runs
after that drain (Tools & Gear R6 times equips from it).

1. Requests are taken in the order they arrived.
2. The **checks** run in this order, and the first that applies gives the
   reason: **Unknown player** → **Duplicate** → **Malformed** → **Saving** →
   **Paused** → the R5 cell for the current session state. A refused request
   stops here. **End intents** (R5) take Unknown player, Duplicate and
   Malformed like any request, use and advance the sequence number, and skip
   Saving, Paused and the R5 cell.
3. Otherwise the owning system's `Try…` method is called with the request. It
   returns either *accepted*, with the list of what changed, or *refused*,
   with a reason the owning system defines (for example Building's "not enough
   materials"). If it throws, the request is refused with **Internal error**
   (Edge Cases).
4. An accepted change is applied, the **model revision** rises by one, and
   the change list, stamped with it, is published to every client's
   Presentation (R8).
5. If the intent is a home action, a save point follows (R10).
6. The requesting player receives exactly one result for each request,
   matched by its sequence number (a Duplicate gets none, R3). A refusal goes
   only to that player. Each accepted result carries the model revision it
   produced. Every refusal reaches the client, shown or not, so a client that
   predicted the intent (the hotbar outline for a select, Tools & Gear R5)
   reverts to the last published state; the owning system's client side owns
   the revert.
7. The request's sequence number becomes the connection's last-handled
   number, whatever the outcome (R3).

If a request changes the session state (a launch accepted), the rest of the
queue is handled against the new state (so the requests behind a launch are
refused with Saving) and **no tick runs in that frame**. That frame's pending
home save point is **dropped**: the launch's marker snapshot (R12) is taken
after every change of the frame, so it covers them, and no non-waited
snapshot holding the marker is ever handed to the queue. In a frame with no
state change, the frame's ticks run after the drain (F1).

**Two revision streams, never mixed.** The *model revision* counts accepted
**discrete** changes to game state that travel as change lists, including
tick-driven ones (a storm resolving, run end); it is saved with the model.
Continuous replicated values (oxygen, creature positions) never raise it; if
they need a stamp they carry the tick number, and a gap in them never asks
for a full state. The *catalog revision* counts live tuning changes (Game
Data & Tuning R12); it is never saved and never moves the model revision.
Change lists travel on a reliable, ordered channel; a view that sees a gap in
model revisions, or has just loaded a scene, asks for the full state.

**Full-state resync.** The ask for the full state is **not an intent**: it
skips the sequence-number checks and R5, and is served in every state with a
session (including Launching Run and Ending Run while their scene loads).
The host builds the full state at drain time, between ticks, stamped with the
model revision and the catalog revision it was taken at. While it is on its
way, the view buffers incoming change lists; when it arrives, the view
applies it, drops buffered lists at or below the stamp and applies the rest
in order. A full state may be larger than one message; it is split into
numbered chunks of at most `full_state_chunk_bytes` (ADR-0014 D4, R8). An ask from a connection with no
player in the session is ignored and logged. At most one full state is in
flight per connection: a further ask while one is on its way joins it.
Continuous values (oxygen, positions) appear in a full state only as their
latest value and are never buffered.

The host never trusts a result a client supplies: a client says what it wants,
never what happened.

**R5. The session check.** Whether an intent may be accepted depends only on
the session state (States and Transitions), the *paused* flag and, in At
Home, whether a *waited write is pending* (the retry after a failed
marker-free write, R12). Off and Refused have no session, so no request can
arrive in them. The full check order is R4 step 2: Unknown player →
Duplicate → Malformed → **Saving** → **Paused** → the cell below. The Saving
and Paused precedence applies to **player intents only**; a live tuning
change and a join follow their own row.

| Intent class | Starting, Loading, Resolving, Stopping | At Home | Launching Run, Ending Run, or At Home with a waited write pending | In Run |
|---|---|---|---|---|
| Home action (place, remove, upgrade, repair, gather, stash move, craft, discard) | Refused: Not now | Accepted for checking, unless paused (Refused: Paused) | Refused: Saving | Refused: Wrong place |
| Launch run | Refused: Not now | Accepted for checking, unless paused (Refused: Paused) | Refused: Saving | Refused: Wrong place |
| Run action (mine, pick up, drop, use, extract) | Refused: Not now | Refused: Wrong place | Refused: Saving | Accepted for checking, unless paused (Refused: Paused) |
| Select (choosing a tool slot, Tools & Gear R5) | Refused: Not now | Accepted for checking, unless paused (Refused: Paused) | Refused: Saving, **not shown** (the client reverts its outline, R4 step 6) | Accepted for checking, unless paused (Refused: Paused) |
| End intent (release of a held action) | Accepted as a no-op by this system | Accepted, even if paused | Accepted, even while Saving | Accepted, even if paused |
| Live tuning change (development builds, solo only) | Refused: Not now | Queued; applied at the next tick in At Home or In Run (Game Data & Tuning R12) | Queued; applied at the next tick in At Home or In Run | Queued; applied at the next tick in At Home or In Run |
| Join (Tier 2a) | Refused: Not now | Accepted for checking by the co-op rules; refused if the catalog fingerprint differs from revision 1's (Game Data & Tuning R12) | Refused: Saving | Per the co-op ADR |
| Movement, look (not a request) | Frozen | Allowed unless paused (Frozen) | Frozen in Launching Run and Ending Run; at home with a waited write pending, allowed unless paused (decision 26) | Allowed unless paused (Frozen) |

**End intents** (the end of a held action, such as releasing Use Tool:
Tools & Gear R6) are accepted in every state with a session, including while
Paused or Saving, once they pass Unknown player, Duplicate and Malformed (R4
step 2). Whether an intent is an end intent is a flag the owning system
declares on the intent type, never guessed from its name. In Starting,
Loading, Resolving and Stopping this system answers "accepted, no-op"
itself without calling `Try…` (the owning system may not be built yet). An
end intent never triggers a save point. Where nothing is running it is a
no-op: accepted with an empty change list, model revision unchanged. An end
that stops a running use may publish a change list but changes nothing that
is saved.

**Held uses end on every state change.** On every session-state transition
(a launch accepted mid-repair, a death or extraction mid-drill moving to
Ending Run, entering Stopping), and when a player's connection leaves, the
host ends every running held use of the affected players before the new
state's cells apply, and clears any press waiting on the host for an equip to
finish (Tools & Gear's `pendingBegin`, its R6); the owning system publishes
its **"use ended"** event for each ended use in the change list (Tools &
Gear R8.5). An end intent that arrives afterwards is a no-op. So a
release is never lost and no use is left running, whether or not the client
sends it.

**Session controls are not intents.** Pause, unpause and quit come from the
local Input and Menus & Settings on the host (R9, R13); they are not in the
R5 table and carry no sequence number, like the full-state ask (R4). Any
player intent not in the table is **Malformed** (R3). A live tuning change is
queued in the Saving conditions because the queue survives the write and the
next tick applies it; in Starting, Loading, Resolving and Stopping there is
no next tick in play to apply it to, so it is refused. Queued while paused,
it waits for the first tick after unpausing.

A live tuning change in a release build, or in a session with more than one
player, is refused in every state with **Not now** and logged; it never
reaches the catalog. "Frozen" in the last row is exactly where the frozen
flag is set (R3).

Session refusal reasons are a closed list owned here: **Not now**, **Paused**,
**Saving**, **Wrong place**, **Unknown player**, **Malformed** (arguments that
fail basic checks, such as an id the catalog does not know), **Duplicate** (a
sequence number already handled, R3) and **Internal error** (the owning rule
threw). An owning system may return its own refusal reasons once a request
passes the session check (for example Gathering's Busy, Too far and Malformed
for an unknown spot); those are owned and worded by that system, not added to
this list. **Each owning system decides which of its own reasons are shown**
(Gathering, for example, logs Busy and Malformed-for-a-spot without a
message: gathering.md, refusal table). Of this list, only "Saving…" and Wrong
place ("Can't do that here") are shown to the player (UI Requirements 1), and
Saving not for a select (above); the others mean a bug or an impossible input
and go to the log. Requests refused while saving are not queued for later: the player sees
"Saving…" and acts again when it clears. Queuing them would let an action land
after a state the player did not see.

**R6. The fixed tick.** The Simulation advances in fixed steps of
`1 / tick_rate_hz` seconds (formula F1), never by the frame's length, so every
rule gives the same result at any frame rate. Ticks run only in At Home and In
Run, and only while not paused and no waited write is pending. Long frames are
caught up by running several ticks, up to the cap F1 derives; time beyond that
is dropped, not owed. F1 measures frames in real, unscaled time, never the
engine's scaled frame time: `frame_dt_s` is the difference of successive
`Time.realtimeSinceStartupAsDouble` readings (a double, unlike
`Time.unscaledDeltaTime`). The tick runs from a **per-frame entry that comes
after network receive** (a frame update, or a PlayerLoop entry placed after
Netcode's receive step; Netcode is expected to receive in EarlyUpdate, which
would make a plain Update qualify, to be verified against the installed
package) and runs F1 there. **Decided 2026-11-30 by ADR-0005 (D1), recorded
as ADR-0001's amendment by ADR-0014 (D1):** the entry is one custom PlayerLoop
system at the head of `Update`, after Netcode's `EarlyUpdate` receive, which
runs a fixed frame pipeline; F1 runs in its `Ticks` slot (Open Questions 1).
Netcode's network tick and the
engine's FixedUpdate are ruled out: neither can follow F1 (each has its own
step and catch-up rule). The tick and pause stay independent of the engine's
time scale and of Netcode's network time (which does not pause).
Within a run tick, Player Controller's published position and flags come
first, then Mining, then Perception, then Creature AI (Perception R11,
Creature AI R11); where the other systems sit is fixed by the tick-order
ADR, **ADR-0005 (D3, decided 2026-11-30)**: its T0–T11 order in a run tick
and H2–H5 at home is the order. One result is already decided (2026-11-30, by the designer): when a bite
and suffocation land in the same tick, the bite is the cause of death
(Health & Damage, Edge Cases), so creature damage is applied before Oxygen
and Health & Damage's rate step, or the ADR's cause rule says the bite wins.

**R7. The play-time clock.** The storm clock (owned by Storms, ADR-0003)
advances by exactly one tick's length per tick (formula F2), so it counts only
time spent playing: not the main menu, not loading, not saving waits, not
pause, not while closed. This system feeds the ticks; it never reads the wall
clock and never depends on the engine's time scale. At home, after each tick,
it calls Storms' `AdvanceTo(playTime)`; if any storm resolved, that is a save
point (R10). It also calls `AdvanceTo` once on entering At Home (from Loading,
Resolving or Ending Run), before the first request is taken, so a storm that
fell due while the game was closed lands before the player can act, and
nothing can be carried out of the home ahead of it. During a run it does not call `AdvanceTo` (ADR-0003); the clock
still advances so the run HUD can warn of the next storm. Every
`note_interval_s` of play time (Save & Load's tuning value, about 30 s) it asks
the save queue to write the play-time note (formula F4), at home and in runs.
It also asks for a note at once on the tick a storm passes during a run (the
clock reaches `nextStormAtMs`, Storms' Passed state), so the note never lags
"Storm hit home" (decided 2026-11-30 by the designer, cross-GDD S5); F4's
interval then counts from that note.

**R8. Publishing state.** Presentation on every client, the host's own
included, learns about game state only from what this system publishes:
replicated values and change lists, each carrying the revision number of the
model it came from, so a view can apply changes in order without rebuilding
everything. Built pieces are published as data, never one networked object
each (ADR-0003). How seams and the home are replicated is decided by
ADR-0014 (D2, D4): seams, pieces, creatures and containers are published data
read through one mirror on every peer, never a networked object each. Perception's
per-creature `stir_step` is replicated to every client, since each
client shows the stir cues (Perception R8).

**R9. Pause.** In solo play the player can pause from the pause menu, and the
game pauses itself when its window loses focus (**auto-pause**, a player
setting owned by Menus & Settings: default **on in release builds**, **off in
the editor and development builds**, where a developer switching windows
should not stop the game). Auto-pause opens the pause menu, exactly as if the
player had paused. The project's **Run In Background** player setting is on
(`Application.runInBackground = true`), so the player loop keeps running
without focus (a host must keep pumping the network, and with auto-pause off
the game must keep going); auto-pause is driven by
`OnApplicationFocus(false)`, and by `OnApplicationPause(true)` for a
minimised exclusive-fullscreen window.

**System modals pause.** In solo play, any modal this system raises (a quit
confirmation, the blocking failed-save notice, a waited-write failure
notice) sets the paused flag while it is open; closing it restores the
paused state from before it opened. So no creature, oxygen or storm moves
while the player reads a dialog.

Pause stops the tick: oxygen, creatures, hunters,
mining, the storm clock, everything, both at home and during a run. Pause is
an explicit state this system passes to the Simulation (ADR-0003), never a
change of the engine's time scale for the Simulation. While paused, requests
are refused with "Paused" and movement is frozen.

**Nothing moves while paused.** Creatures and every other rule-driven body
move inside the Simulation tick; players move once per frame on their own
client (Player Controller) and stop through the published frozen flag. So a
paused frame shows exactly the world as it stood. These are rules, not
guidance:

- **Rules read physics only through queries and triggers** (raycasts,
  overlaps, trigger contacts), never through Rigidbody dynamics.
- **The host steps physics inside the tick.** `Physics.simulationMode` is
  `SimulationMode.Script`; each tick calls `Physics.SyncTransforms()` before
  its world queries and steps physics once with `tick_dt_s`
  (`Physics.Simulate`, or `PhysicsScene.Simulate` for each scene if scenes
  load with a local physics scene). A frame with no tick only syncs
  transforms, never steps. Presentation-only Rigidbodies (debris) are not
  used, since script-mode stepping would move them at the tick rate.
  Trigger callbacks fire inside `Simulate`, mid-tick, so they only queue
  events; the next tick's rules consume them, and no rule code runs inside a
  callback. `simulationMode` is project-wide, so clients never step and get
  no trigger callbacks: Presentation must not rely on them.
- **Players move with a CharacterController**; there is no
  NetworkRigidbody. Each owner writes a **movement report** (position, yaw,
  pitch, sprinting/moving flags) once per frame after its `Move`, and the
  host's tick reads **that report's latest received value**, never a
  NetworkTransform's transform (ADR-0014 D2). An owner-authoritative
  NetworkTransform also replicates position and yaw, **for remote
  Presentation only**; rules never read it, so where NGO applies it does not
  affect the tick. **Frame order, on every peer:** network receive (NGO's
  `EarlyUpdate`) → frame `Physics.SyncTransforms()` → the owner's
  `CharacterController.Move` and report → the tick (host only:
  `SyncTransforms` → world queries → rules → `Simulate`). So `Move` sweeps
  against colliders as the last tick left them (an accepted one-tick lag),
  and the tick's queries see the host's own player at this frame's position
  and each remote player at its latest received report (likely one frame
  behind in co-op, accepted, ADR-0014 D2). NGO 2.14.0 applies a remote
  NetworkTransform's received state in `PreLateUpdate`, **after** the tick
  entry (spike S1-bis), so a remote player's displayed body may lag its
  report by a frame; that is display only. The frame sync runs on every
  peer, not only the host, so a client's `Move` never sweeps against stale
  colliders. The placement is **decided 2026-11-30 by ADR-0005** (the frame
  pipeline's `FrameSync`, `LocalMovement` and `Ticks` slots, P3–P7),
  **ADR-0008** (D2: where physics is synced and stepped) and **ADR-0014**
  (D1 tick entry, D2 the report); the measured co-op lag is ADR-0014
  Verification 7. Solo is unaffected: the host owns its only player.
- **Creatures move by NavMesh queries** (path and sample) with their movement
  integrated by the tick. No NavMeshAgent is used, not even as a path
  helper (ADR-0011 D1, synced 2026-12-01): the host calls the static NavMesh
  queries with the run scene loaded.
- **Presentation Animators have root motion off**, so animation never moves
  an object the rules read.

What only looks alive (animation, effects, ambient audio) is Presentation,
which **suspends those components by name** while paused. The engine's time
scale is never changed for pause, not even for Presentation: it is global and
would also stop the Input System, the pause menu's own animation, Cinemachine
and Netcode's interpolation (decision 27, replacing part of decision 12).

The *paused* flag can be set in At Home, In Run, Launching Run and Ending
Run; set during a waited write, it holds after the write returns (Edge
Cases). Focus loss means the operating system window losing focus; an
overlay that does not take window focus does not pause the game. A focus
loss during Starting, Loading or Resolving is latched and applied on
entering At Home (the game arrives paused, with the pause menu open). With
more than one player in the
session, pause and auto-pause are unavailable (whether a co-op host may pause
is for the co-op ADR).

**R10. Save points and waited writes.** This system is the only caller of the
save queue (`ISaveQueue`, ADR-0003):

- **Home save points.** At the end of every frame in which a home action was
  accepted or a storm resolved at home, it takes one snapshot of the whole
  save model and hands it to the queue with `Request`. It does not wait. One
  snapshot covers every change of that frame, so a fast run of placements
  does not queue dozens of snapshots, and an action's cost and result are
  always in the same snapshot, so they reach the disk together.
- **Waited writes.** At run start (the run marker), at run end, and when an
  abandoned run is resolved at start-up, it uses `RequestAndWait` and holds
  the session in a waiting state until the result arrives; at load it uses
  `LoadAndWait`, which has no time-out and whose failure leads to Refused
  (States). While one is pending, the clock and all home save points are held
  and the "Saving…" indicator is shown (formula F5). A held home save point
  that the waited write's snapshot already covers is dropped, not written
  after it (a held snapshot taken before a marker-free write would otherwise
  bring the marker back). The main thread never blocks: time-outs and retry
  delays are timed in real time and checked each frame.
- **A waited write that fails or times out** (`waited_write_timeout_s`) is
  retried with growing delays (formula F3) and the player is told; no home
  action is accepted until it succeeds. **No new attempt starts until the
  previous one has returned**: the time-out only tells the player and starts
  the failure notice; the attempt still in the writer is never doubled. At
  home (the marker-free write after a cancelled launch) the failure notice
  has **Keep playing** beside Quit: it closes the notice and unpauses, the
  player may walk and look while every request is still refused with
  "Saving…" and the indicator stays up (decision 26), and the notice comes
  back on the next failed retry. In Ending Run the notice has no Keep
  playing, since the player is frozen there. At
  run start a failed marker write cancels the launch instead, as ADR-0003
  Decision 11 sets out (R12). The load is never retried this way.
- **A failed home save** does not block. From the first failure until a save
  succeeds, the HUD shows a persistent "Unsaved changes" mark; each later save
  point tries again with the whole model. After
  `home_save_fail_block_count` failures in a row, a blocking notice says that
  progress is not being saved and why, with **Retry**, **Keep playing**
  ("Unsaved changes" stays on) and **Quit** (Quit says it loses the changes
  since the last good save). In solo play the notice pauses the game while
  open (R9); play resumes when a save succeeds (Retry) or the player chooses
  Keep playing, which is the dismiss. After a dismiss the count starts again, so the
  notice shows again after another `home_save_fail_block_count` failures in a
  row.
- **This set's own knobs used only while something is held**
  (`waited_write_timeout_s`, `retry_base_s`, `retry_cap_s`,
  `saving_indicator_delay_s`) apply from the next request drain after a live
  change, not the next tick, since no tick runs while a waited write is
  pending.

**R11. Building the Simulation.** At session start, after the game data
catalog is ready (Game Data & Tuning), this system builds each Simulation
system and hands it its own tuning set and definitions (Game Data & Tuning
R10). It also puts together the home façade (`IHomeSimulation`, ADR-0003) over
Building, Stash and Storms, and implements the world-query interface
(`IWorldQuery`) with the engine's physics and navigation on the host
(ADR-0001), answering questions of fact only. It includes a ray that hits
static geometry only (rock, boulders, terrain; never players or creatures)
and returns a single hit, used by Perception's sight ray and Creature AI's
line of fire. Its physics and navigation
answers follow R9's rules: queries and triggers only, transforms synced
before each tick's queries, physics stepped only inside the tick.

**R12. Starting, launching and ending runs.** The run sequences follow ADR-0002
and ADR-0003 exactly; this system is the one that carries them out.

- **Launch.** A *launch run* request accepted at home moves to Launching Run.
  The Simulation's `BeginRun(carried)` writes the run marker into the model
  and raises `stats.runsStarted` by 1 with it (Run Flow R4); the
  snapshot is written with `RequestAndWait`. Success: the run scene loads, and
  the session stays in Launching Run (tick held, requests refused with
  "Saving…", movement frozen) until the load reports complete, then enters In
  Run. Failure or time-out of the write, or a failed scene load: the launch is
  cancelled, the marker is removed from the model and `stats.runsStarted` is
  put back, a marker-free snapshot is
  written and waited for, and the player stays home with a message naming
  what failed. The session stays in Launching Run while that marker-free
  write's first attempt is pending. If it fails, the session is At Home with
  a waited write pending: it is retried (F3) and no home action is accepted
  until it succeeds.
- **End.** Run Flow raises the end of a run (extraction or death); it never
  calls Storms or Stash itself. The session enters Ending Run and, in this
  order: calls `AdvanceTo` with the current clock, so every storm that passed
  during the run is applied first; has the haul placed (Stash's and Run Flow's
  rules decide where; on a death there is none); calls `EndRun(outcome)`, which
  records the outcome and clears the marker; takes one snapshot; writes it with
  `RequestAndWait`. On success the home scene loads, the session stays in
  Ending Run until the load reports complete, then enters At Home (where
  `AdvanceTo` runs once more, R7, finding nothing new). A failed home scene
  load is retried (F3, with its own k starting at 1) in Ending Run; the write
  has already landed, so nothing is at risk. On a write failure it retries (F3) and stays in Ending Run; the
  failure notice offers Quit (no Keep playing: the player is frozen in
  Ending Run), labelled "Quitting now loses this haul" after an extraction
  and plain "Quit" after a death, where there is no haul to lose (Edge
  Cases).
- The run-end sequence is a plain C# method on the Authority side, testable
  with no Netcode (ADR-0003).
- How the scene change itself is driven under a host is deferred to the first
  gameplay story (ADR-0001); this document fixes only that the waiting state
  lasts until the load reports complete, and what a failed load does.

**R13. Quitting.** The rule: **Stopping drains everything that can still
decide the next start, and the player is asked to confirm only when an
outcome is unconfirmed.** On an orderly quit (to the main menu or the
desktop): requests stop being accepted, the queue is drained (any waiting
snapshot is written) and a final play-time note is written; no new snapshot
is taken. **One wait rule** for every path: a waited-write attempt still
running (or started) in Stopping is waited for up to
`waited_write_timeout_s`; the rest of the drain is then capped at
`quit_drain_timeout_s`. The worst case is their sum (13 s at the defaults,
40 s at the maxima); an ordinary quit at home waits only for the drain.
After the drain, **every** path to Off calls `NetworkManager.Shutdown()` and
waits until shutdown has finished (`ShutdownInProgress` false; the exact
completion signal in the installed package is verified by the ADR-0001
amendment), so the next Play never finds a running NetworkManager; Play is
not offered until then. If shutdown has not finished after **2 s of real
time**, it is logged as an anomaly: on a quit to the main menu Play stays
held until it finishes; on a quit to the desktop the application quits
anyway. Quitting during a run first asks the player to confirm with the
warning that everything carried will be lost; the run marker stays on disk
and the next start resolves it as an abandoned run (ADR-0002: leaving a run
is a death). Correctness never depends on the quit steps running: a kill
instead of a quit loses only what a crash loses.

**Quit from every state.** A quit may be asked for in any state with a
session:

| State | What the quit does |
|---|---|
| Starting | Takes effect once host start-up returns; nothing is written |
| Loading | Takes effect at once: the load is read-only, so nothing is at risk |
| Resolving | Takes effect after the current resolution attempt returns, capped at `waited_write_timeout_s`; re-resolving at the next start gives the same result (idempotent) |
| At Home | Normal drain within `quit_drain_timeout_s` |
| At Home, waited write pending | Confirmation first (below). Stopping cancels the retry delay and makes one last attempt, waited for up to `waited_write_timeout_s` |
| Launching Run | Confirmation first while the marker write is unconfirmed. The quit cancels the launch: the marker-free snapshot is queued behind the marker write (the queue is first in, first out) and both are drained, each attempt waited for up to `waited_write_timeout_s`, so a marker never outlives the quit unless a write fails |
| In Run | The quit-during-run confirmation, then a normal drain; the marker stays. On the death screen there is no confirmation: Run Flow R7 raises the end of the run as died first, so the quit is handled as Ending Run after a death (cross-GDD review r2, N1) |
| Ending Run | After an extraction, while the run-end write is unconfirmed: the one confirmation, "Quitting now may lose this haul. Quit anyway?" while no attempt has failed, "Quitting now loses this haul" once one has. After a death: no confirmation, since the next start gives the same outcome. Stopping waits for the write up to `waited_write_timeout_s`. Once it has landed (home scene loading), a normal drain with no confirmation |

**Confirmation for an unconfirmed waited write.** One prompt per state, never
two in a row. At Home with a waited write pending, and in Launching Run:
"Quitting now may lose the items you packed. Quit anyway?" In Ending Run
after an extraction: "Quitting now may lose this haul. Quit anyway?" while
no attempt has failed (the write usually lands within the wait), and
"Quitting now loses this haul" once an attempt has failed (the same label
the failure notice's Quit carries, R12). Final wording is owned by the UX and
narrative pass. Cancelling leaves the session where it was. If the drain still fails, the next start finds the
marker and shows the abandoned-run notice (Save & Load). The local fallback
of Open Questions 6 would cover this case too.

- **Quitting to the desktop** (closing the window, Alt+F4) goes through the
  same path: the engine's quit request is held (the `Application.wantsToQuit`
  handler returns false), the confirmation is shown if one applies, the drain
  runs over the next frames without blocking, then `NetworkManager.Shutdown()`
  runs and, once shutdown has finished (above), the application quits with
  `Application.Quit()`, which raises `wantsToQuit` again; the handler
  returns true for that one. A second close
  while a quit is already in progress is ignored (re-entry guard).
  `Application.Quit()` does nothing in the editor; there the path ends by
  leaving Play Mode (`EditorApplication.isPlaying = false`, inside
  `#if UNITY_EDITOR`, taking effect at the end of the frame). The focus and
  quit callbacks reach MonoBehaviours only, so a bridge component forwards
  them to the plain C# Authority. Leaving Play
  Mode directly, a Task Manager kill, an operating-system shutdown that skips
  `wantsToQuit`, and a crash all count as a kill.

**R14. Milestone A.** Milestone A has no runs. Launch run, In Run, Launching
Run and Ending Run do not exist yet; the session goes Off → Starting →
Loading → (Resolving, only if a save holds a run marker, which Milestone A
cannot write) → At Home → Stopping. Everything else in this document applies
unchanged.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the Vertical Slice and Alpha design
docs. None of this changes an MVP rule above unless it says so.

- **The Refused screens (Menus & Settings OQ1; Save & Load R4, R8).** Their
  messages and actions are Save & Load's R4: **newer version** (Quit, Open
  save folder), **locked** (Quit), **unreadable** (Quit, Open save folder,
  Start a new game). Quit goes to Off. Open save folder opens the folder and
  leaves the session in Refused. Start a new game (unreadable only) has Save
  & Load archive the files (R8) and goes to **Loading** for a New profile, as
  Save & Load's state table has it. A fourth screen, **could not start**
  (host start-up failed, from Starting), has the one action Quit.
- **The unbanked-run disclosure (First-Run Guidance T5).** This document owns
  the rule that a quit or a crash from launch until the run is banked loses
  what is carried (including a cancelled launch whose marker-free write keeps
  failing), and a crash between extracting and the run-end write landing
  loses the haul too. From the Vertical Slice, First-Run Guidance's T5
  carries it. **In the MVP, before guidance ships, the first launch prompt
  states it in at most two lines** (Run Flow R2's "At risk" line carries the
  first; the second, on a crash just after extracting, is open conflict 8).
  This closes the hand-off loop with First-Run Guidance's Open Questions 5.

### States and Transitions

| State | Meaning | Tick and clock | Requests |
|---|---|---|---|
| **Off** | Main menu; no session | Stopped | None |
| **Starting** | Transport chosen, host starting, Simulation being built (R11) | Stopped | Refused: Not now |
| **Loading** | `LoadAndWait()` running on the save writer; no time-out (ADR-0003) | Stopped | Refused: Not now |
| **Resolving** | A run marker was found, or Save & Load R7 rebuilt one: storms applied, carried items lost, marker cleared, written and waited for | Stopped | Refused: Not now |
| **At Home** | Home scene; normal play | Running unless paused | Per R5 |
| **Launching Run** | Run marker write pending, then the run scene loading | Held | Refused: Saving |
| **In Run** | Run scene | Running unless paused | Per R5 |
| **Ending Run** | Run-end sequence and its write pending, then the home scene loading | Held | Refused: Saving |
| **Stopping** | Draining the queue and writing the final note | Stopped | Refused: Not now |
| **Refused** | The save could not be opened (newer version, locked by another running copy, unreadable with no readable backup), or the host could not start | Stopped | None |

*Paused* is a flag on At Home, In Run, Launching Run and Ending Run, not a
state of its own. *A waited write pending* is a flag on At Home only, set
while a failed marker-free write is retried (R12); the player may move but
every request is refused with Saving (R5). It cannot occur in Milestone A,
which has no run marker to write (R14).

| From | To | Trigger |
|---|---|---|
| Off | Starting | Player presses Play (game data catalog already Ready) |
| Starting | Loading | Host started; Simulation built |
| Starting | Refused | Host could not start |
| Loading | At Home | Load result: loaded, loaded from a backup (player told), or new profile; no run marker. `AdvanceTo` runs once (R7) |
| Loading | Resolving | Load result says a run was abandoned (marker found, or rebuilt by Save & Load R7) |
| Loading | Refused | Load result: newer version, locked by another running copy, or unreadable |
| Resolving | At Home | Resolution written; abandoned-run notice shown |
| Resolving | Resolving | Resolution write failed: retry (F3) |
| At Home | Launching Run | Launch run request accepted |
| Launching Run | Launching Run | Marker write succeeded; run scene loading. Or the launch was cancelled and the marker-free write's first attempt is pending |
| Launching Run | In Run | Run scene load complete |
| Launching Run | At Home | Marker write failed or timed out, or the run scene failed to load; marker-free snapshot written (if that write fails, At Home with a waited write pending) |
| In Run | Ending Run | Run Flow raises the end of the run |
| Ending Run | Ending Run | Run-end write failed: retry (F3); or write succeeded and the home scene is loading, or its load failed and is retried |
| Ending Run | At Home | Home scene load complete |
| Starting | Stopping | Player quits; takes effect once host start-up returns (R13) |
| Loading | Stopping | Player quits; takes effect at once, since the load is read-only (R13) |
| Resolving | Stopping | Player quits; takes effect after the current attempt returns, capped at `waited_write_timeout_s` (R13) |
| At Home | Stopping | Player quits; with a waited write pending, after the confirmation, and Stopping cancels the retry delay and makes one last attempt (R13) |
| In Run | Stopping | Player quits after the quit-during-run confirmation |
| Launching Run | Stopping | Player quits (after the confirmation while the marker write is unconfirmed); the launch is cancelled and the marker-free snapshot is queued behind the marker write and drained (R13) |
| Ending Run | Stopping | Player quits (after an extraction, after the one confirmation while the run-end write is unconfirmed; after a death, at once); Stopping waits for that write up to `waited_write_timeout_s` (R13) |
| Stopping | Off | Drain and note done, or the time limit for the path reached, then network shutdown finished (R13); then to the main menu, or the application quits (to desktop) |
| Refused | Off | Player chooses Quit (every Refused screen) |
| Refused | Refused | Player chooses Open save folder (newer version, unreadable): the folder opens, nothing is written |
| Refused | Loading | Player chooses Start a new game (unreadable only): Save & Load archives the files (its R8), then loads a New profile |

A cancelled quit confirmation is not a transition: the session stays in the
state it was in.

No other transition exists. In particular, In Run never returns to At Home
except through Ending Run, and nothing leaves Loading before the writer
returns except a quit, which is safe because the load only reads.

**Start-up order.** Game data catalog Ready (Game Data & Tuning) → Starting
(`StartSolo`) → Loading (`LoadAndWait`) → on the main thread, pick the later of
the save's clock and the play-time note's clock (ADR-0003 Decision 8) → resolve
a run marker if there is one → At Home, where `AdvanceTo` runs once before any
request (R7) and applies any storm that fell due between the last save and a
crash.

### Interactions with Other Systems

| System | Direction | What flows | Interface owner |
|---|---|---|---|
| Game Data & Tuning | In / Out | In: the catalog's rules view at session start (each system's tuning set and definitions); `tuning.session_and_authority`. Out: live tuning changes and joins go through this system's queue (R3, R5); it publishes the catalog revision so readers outside the Simulation (Input, Player Controller) get new values (Game Data & Tuning R10, R12) | Game Data & Tuning owns the rules; this system owns the queue and hand-over |
| Save & Load (`ISaveQueue`) | Out / In | `LoadAndWait`, `Request`, `RequestAndWait`, `NotePlayTime`, `Drain`; load results and failure notices back | ADR-0003 fixes the interface; Save & Load's design doc owns the store's behaviour; this system is its only caller |
| Building, Stash, Storms (through `IHomeSimulation`) | Out | Home requests; `Snapshot()`; `AdvanceTo(playTime)` at home ticks and once at run end; `StormReport`s back for Presentation | Each system owns its rules; this system owns when they are called |
| Gathering, Crafting, Pack | Out | Their intents as requests; change lists back | Owners |
| Run Flow | In / Out | Launch run request; `BeginRun(carried)` and `EndRun(outcome)` hooks; Run Flow raises the end of a run, this system carries out the sequence | Run Flow owns the run's states and outcome; this system owns the sequence and the writes |
| Mining, Health & Damage, Oxygen, Creature AI, Perception, Hunter Escalation | Out | Run intents as requests; `Tick(dt)`; `IWorldQuery` facts from physics and navigation on the host | Owners own rules; this system owns the tick and the world-query implementation |
| Player Controller | In / Out | In: owner-authoritative movement and look (not requests); the position the host trusts for range checks. Out: the one published frozen flag (R3), the only thing Player Controller reads to stop movement | Player Controller (movement); this system (the flag) |
| Input, Menus & Settings | In | Pause and quit commands; the auto-pause-on-focus-loss setting | Owners |
| Home HUD & Panels, Run HUD | Out | Published state and change lists with revision; refusal reasons; "Saving…" state; failed-save and abandoned-run notices | This system owns what is published; HUDs own how it looks |
| Co-op Sessions (later) | Out | Join, leave, fingerprint check (Game Data & Tuning R13), whose home it is | Co-op ADR, before Tier 2a |

## Formulas

All values marked `data file` live in `tuning.session_and_authority` (Game
Data & Tuning), except `note_interval_s`, which is Save & Load's. Boundaries
were worked at each variable's minimum, maximum and 0.

### F1. Fixed-step tick accumulator

The `ticks_this_frame` formula is defined as, each rendered frame while the
tick runs (R6):

```
max_ticks_per_frame = ceil(max_frame_dt_s × tick_rate_hz)
acc   = acc + min(frame_dt_s, max_frame_dt_s)
ticks = min(floor(acc / tick_dt_s), max_ticks_per_frame)
acc   = clamp(acc − ticks × tick_dt_s, 0, below(tick_dt_s))
```

with `tick_dt_s = 1 / tick_rate_hz`, all in double precision, and
`below(x)` the next double below `x`, so `acc` stays in [0, tick_dt_s). For
positive finite `x`, `below(x) =
BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(x) − 1)`, which
works under either of Unity's API compatibility levels (`Math.BitDecrement`
is not guaranteed under the .NET Framework profile). `frame_dt_s` is real,
unscaled time since the last frame (differences of
`Time.realtimeSinceStartupAsDouble`, R6) (not the engine's scaled frame time, which
a time scale or the engine's own long-frame cap would change). The cap on
ticks is derived, not tuned, so a counted frame can never lose time at any
legal knob values. Knob values are read as double; the product
`max_frame_dt_s × tick_rate_hz` is rounded to 1e-9 before the `ceil`, so a
value stored as a 32-bit float (0.1f is 0.10000000149) gives the intended
cap (2 at 0.1 and 20 Hz, not 3). While the tick is stopped or held (any state but At Home
and In Run, paused, or a waited write pending), `acc = 0`. If a request
changes the session state, the frame's remaining ticks are not run (R4).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| frame_dt_s | double | ≥ 0 | calculated | Real, unscaled time since the last frame |
| max_frame_dt_s | double | 0.1–1 | data file | Longest frame counted; a longer one (a debugger break, a disk stall) counts as this |
| tick_rate_hz | int | 20–60 | data file | Simulation ticks per second (default 30; no longer provisional: ADR-0005 D1 fixed the tick source and D5 the rate, 2026-11-30) |
| tick_dt_s | double | 1/60–1/20 | calculated | Length of one tick |
| max_ticks_per_frame | int | 2–60 | calculated | Most ticks run in one frame: ceil(max_frame_dt_s × tick_rate_hz); 8 at the defaults |
| acc | double | 0 to < tick_dt_s after each frame | calculated | Unspent time carried to the next frame |
| ticks | int | 0 to max_ticks_per_frame | calculated | Ticks run this frame |

**Output Range:** 0 to `max_ticks_per_frame` ticks per frame. At 60 frames per
second and 30 Hz, one tick every other frame; at 15 frames per second, 2 ticks
a frame.
**Boundaries:** `frame_dt_s = 0` gives 0 ticks. A 5 s stall counts as
`max_frame_dt_s` (0.25 s) → 7 ticks at 30 Hz (under the cap of 8), and the
other 4.75 s are never owed, so the game never tries to catch up for seconds
("spiral of death"). At the knob extremes (max_frame_dt_s 1, 60 Hz) the cap
is 60 ticks: a one-second stall is fully caught up in one burst. Below 1 /
max_frame_dt_s frames per second (4 at the default), play slows down, by
design. `tick_rate_hz` cannot be 0 (range starts at 20), so the division is
defined.
**Example:** 30 Hz (tick 0.0333 s), frame of 0.05 s, acc 0.02: acc = 0.07 →
ticks = 2 → acc = 0.0033. A 5 s frame from acc 0 counts as 0.25 s → 7 ticks
→ acc = 0.25 − 7/30 ≈ 0.01667.

### F2. Play-time clock advance

The `play_time_ms` formula is defined as, once per tick (R7):

`q = rem + 1000`; `play_time_ms' = play_time_ms + floor(q / tick_rate_hz)`; `rem' = q mod tick_rate_hz`

in 64-bit integer arithmetic (Save & Load R1 and R2, decided 2026-11-29: every
clock is integer milliseconds). `rem` (0 to `tick_rate_hz` − 1) is not saved,
so a load loses under 1 ms.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| play_time_ms | int, 64-bit, `ms` | 0 upward | calculated (saved by Storms) | The storm clock |
| tick_rate_hz | int | 20–60 | data file | Ticks per second (F1's `tick_dt_s` = 1 / `tick_rate_hz`) |
| rem | int | 0 to `tick_rate_hz` − 1 | calculated, not saved | Milliseconds owed, in units of 1 / `tick_rate_hz` |
| 1000 | int | — | constant | Milliseconds per second |

**Output Range:** grows by 3,600,000 (under 1 ms behind, never ahead) per hour
of *ticks* at any tick rate, which equals an hour of unpaused play whenever
no frame is longer than `max_frame_dt_s`; time dropped by F1 in a stall is not
counted, so the clock never runs ahead of play. It never grows in the menu,
loading, saving waits or pause.
**Boundaries:** no tick, no change. Integer arithmetic has no drift: after
`n` ticks the clock is exactly `floor(n × 1000 / tick_rate_hz)` ms past its
start.
**Example:** at 30 Hz each tick adds 33.333… ms; 108,000 ticks (one hour) add
3,600,000 ms.

### F3. Waited-write retry delay

The `retry_delay_s` formula is defined as, for the k-th retry of a failed or
timed-out waited write (R10):

`retry_delay_s(k) = min(retry_base_s × 2^(k − 1), retry_cap_s)`, for k ≥ 1

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| k | int | 1 upward | calculated | Retry number; resets to 1 for each new waited write (the marker-free write after a cancelled launch starts again at 1) |
| retry_base_s | double | 0.25–5 | data file | First delay |
| retry_cap_s | double | 5–60 | data file | Longest delay (its range starts at retry_base_s's maximum, so it can never be below it; constraint `retry_base_s ≤ retry_cap_s`) |

Delays are measured in real time (the play-time clock is held during them).
The delay is computed by doubling the previous delay and stopping at the cap,
never by computing 2^(k − 1) as an integer, so no k can overflow.

**Output Range:** `retry_base_s` to `retry_cap_s`. Defaults (1 s, 8 s): 1, 2,
4, 8, 8, 8… s.
**Boundaries:** `k = 0` is not a retry (the first attempt has no delay).
Retries never stop on their own: the player is shown the failure and can
quit; the waited write is never abandoned while the session keeps running.
**Example:** a run-end write fails three times (a cloud-sync tool holding the
file): waits of 1, 2 and 4 s, then the fourth try succeeds about 7 s plus write
time later. Those are fast failures. An attempt that times out instead adds
up to `waited_write_timeout_s` before its retry delay starts, and the next
attempt still waits for it to return (R10).

### F4. Play-time note schedule

The `note_due` formula is defined as, after each tick (R7):

`note_due = play_time_ms ≥ last_note_ms + note_interval_ms`, with
`note_interval_ms = note_interval_s × 1000` (Game Data & Tuning's D3)

When true, the note is requested and `last_note_ms = play_time_ms`.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| play_time_ms | int, 64-bit, `ms` | 0 upward | calculated (F2) | Current clock |
| last_note_ms | int, 64-bit, `ms` | 0 upward | calculated | Clock when the last note was requested; set to the loaded clock at start-up |
| note_interval_s | int, `s` | 5–120 (Save & Load's knob, default 30) | data file (`tuning.save_and_load`) | Play time between notes |
| note_interval_ms | int, 64-bit, `ms` | 5,000–120,000 | calculated (D3) | The same in milliseconds; at most one note per (5 × `tick_rate_hz`) ticks, 100 at 20 Hz |

**Output Range:** one note request per `note_interval_s` of play; a note is
at most one tick (1 / `tick_rate_hz`, up to 50 ms at 20 Hz) late. Each
interval counts from the note before it, so an interval can run up to one
tick long; at 20, 30 and 60 Hz a 30 s interval is a whole number of ticks
and lands exactly.
**Boundaries:** paused or held, the clock does not move, so no note is due.
An orderly quit writes a final note regardless (R13). A storm passing during
a run requests a note on that tick regardless, and sets `last_note_ms` (R7).
**Example:** interval 30 s, last note at 600,000 ms: the next note is
requested on the first tick at or after 630,000 ms.

### F5. "Saving…" indicator

The `show_saving` formula is defined as:

`show_saving = saving_condition ∧ (refused_while_pending ∨ now_s − pending_since_s ≥ saving_indicator_delay_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| saving_condition | bool | — | calculated | The session is in one of R5's Saving conditions: Launching Run or Ending Run (their write, its retries, **and** their scene load), or At Home with a waited write pending; also Resolving's write (where requests are refused with Not now, so only the delay shows it). It stays true through retry delays, so the indicator does not flicker off between attempts. The start-up load is not included (Loading refuses with Not now, which is not shown) |
| now_s, pending_since_s | double | — | calculated | Real time now and when the condition began (real time, since the clock is held) |
| refused_while_pending | bool | — | calculated | A player request was refused with Saving during this condition; once true, it stays true until the condition ends |
| saving_indicator_delay_s | float | 0–1 | data file | Delay before the indicator appears when the player has not acted |

**Output Range:** true or false.
**Boundaries:** delay 0 shows the indicator at once, which flickers for fast
writes; delay 1 leaves a second with no feedback. Default 0.3 s: a typical
write never shows it, a slow one shows it before the player wonders.
**Example:** a run-end write that takes 0.12 s shows nothing; one that takes
2 s shows "Saving…" from 0.3 s to 2 s. A request made at 0.1 s is refused
with "Saving" (R5), and the indicator shows at once with that reason: the
delay only applies while the player has not acted, so an action is never
refused in silence.

## Edge Cases

**Requests**

- **If two requests in the same tick want the same thing** (two "move this
  ore to the stash" for the last ore, possible with double-clicks or, later,
  two players): they are handled in arrival order; the first is accepted, the
  second is checked against the changed model and refused by the owning rule.
  Nothing is duplicated.
- **If a request names an id the catalog does not know, or a piece id that no
  longer exists**: refused as *Malformed* or by the owning rule; never an
  exception that stops the tick.
- **If a request arrives from a player id not in the session**: refused as
  *Unknown player* and logged.
- **If a request arrives while paused, while saving, or in a state that does
  not take it**: refused per R5, with the reason shown; it is not queued.
- **If a refused request is repeated many times per second** (a held mouse
  button): each gets its own refusal; Presentation shows the reason once
  rather than once per refusal (UI Requirements).
- **If an owning system's `Try…` throws an error**: the request is refused
  with **Internal error**, the error is logged with the request, the model is
  not changed, and the session keeps running. In development builds the error
  is also shown on screen.
- **If a client resends a request, or one arrives out of order**: a sequence
  number not above the last one handled for that connection is refused as
  **Duplicate** and logged, and no second result is sent; nothing is applied
  twice. Refusals advance the last-handled number too, so resending a refused
  request is also a Duplicate.
- **If a request names an intent that does not exist in this milestone**:
  refused as **Malformed** (R3).
- **If several checks fail at once** (an unknown player sending a duplicate
  while saving): the first in R4's order wins: Unknown player, Duplicate,
  Malformed, Saving, Paused, then the R5 cell.
- **If a request is enqueued while the drain runs** (the host's own player,
  mid-frame): it waits for the next frame's drain (R4).
- **If a live tuning change is sent from a release build or a session with
  more than one player**: refused with Not now and logged (R5).
- **If a request arrives while paused or saving and no tick runs that
  frame**: it is still handled that frame and refused at once (R4); it does
  not wait for the next tick.

**Time and pause**

- **If a frame takes seconds** (debugger, disk stall, alt-tab on a slow
  machine): F1 counts at most `max_frame_dt_s` and runs at most
  `max_ticks_per_frame` ticks; the rest of the time is not owed. The clock
  advances only by the ticks that ran.
- **If the window loses focus in solo play with auto-pause on** (the release
  default): the game pauses at once, at home or in a run, and the pause menu
  opens; it stays paused when focus returns until the player unpauses. With
  auto-pause off (the editor and development default), it keeps running in
  the background (the project runs in the background, which a host needs).
- **If the window loses focus during Starting, Loading or Resolving**: the
  focus loss is latched and applied on entering At Home, so the player
  arrives paused with the pause menu open.
- **If the player pauses during a waited write**: the write continues (it is on
  the writer); when it returns, the session moves on (for example to In Run)
  but stays paused.
- **If a storm falls due in the same frame the player launches a run**:
  requests are handled before that frame's ticks (R4), so the launch is
  accepted first and the session enters Launching Run, where no tick runs.
  The storm is then resolved by `AdvanceTo` at the end of the run, before the
  haul is placed (R12), with the result the forecast promised. A storm can
  never fall into the gap between home and run unaccounted for.
- **If a storm fell due while the game was closed**: `AdvanceTo` runs once on
  entering At Home, before any request (R7), so nothing can be carried out of
  the home ahead of it.
- **If the player is in the middle of fast actions when a pause starts**:
  paused, requests are refused with "Paused"; but the player is in the pause
  menu then, so they rarely see it.
- **If a stash or other home object is driven by engine physics or
  animation**: rules never read it (R9: queries and triggers only, physics
  stepped inside the tick, root motion off); a paused frame shows the world as
  it stood.
- **If a storm fell due during a pause**: impossible; the clock does not move
  while paused.

**Saving**

- **If a home save fails** (disk full, file held by another program): play
  continues, the "Unsaved changes" mark stays on screen until a save
  succeeds, and the next save point tries again with the whole model, so
  nothing is lost unless the game also crashes before a save succeeds. After
  `home_save_fail_block_count` failures in a row the blocking notice appears
  (R10), so a player cannot build for an hour on a full disk without knowing.
- **If the run-marker write fails or times out**: the launch is cancelled and
  the player stays home (R12); a late arrival of the timed-out write on disk is
  followed by the marker-free write, because the queue writes in order
  (ADR-0003).
- **If the run-end write keeps failing**: the session stays in Ending Run,
  retrying (F3), showing the failure and offering Quit, labelled "Quitting now
  loses this haul" after an extraction (plain "Quit" after a death). If the player quits, the marker is still on disk; the next
  start resolves it as an abandoned run and the haul is lost. This fails
  closed: nothing can be duplicated, and it is the only way a successful
  extraction can still be lost, which is accepted as a rare failure of the
  player's disk, disclosed before the player chooses (Player Fantasy). A local
  fallback write that would let the next start honour the extraction is an
  open question (Open Questions 6).
- **If the run or home scene fails to load**: a run scene that fails after
  the marker write cancels the launch like a failed marker write (R12); a home
  scene that fails after the run-end write is retried in Ending Run, since
  the result is already on disk.
- **If the game is killed during Ending Run before the write lands**: same
  outcome as above, by ADR-0002's marker rule.
- **If the load result is "loaded from a backup"**: the player is told which
  backup and that recent progress may be missing; play continues.
- **If the load result is "newer version", "locked" or "unreadable"**: the
  session enters Refused and shows the matching message; the save is never
  written. "Locked" means another copy of the game is running.

**Run transitions**

- **If the player dies on the same tick they extract**: the order this
  system handles things in decides, deterministically: the extract request is
  handled in the frame's drain, before that frame's ticks (R4), so an
  extraction Run Flow accepts there wins over a lethal hit in those ticks, and
  a lethal hit in an earlier tick wins over a later extract request (Run
  Flow's "the one Session & Authority processed first wins"). Run Flow raises
  exactly one end-of-run event; this system carries out one sequence.
- **If Run Flow raises the end of a run twice**: the second is ignored while in
  Ending Run or At Home, and logged as a programming error.
- **If the player quits during Launching Run**: the confirmation is shown
  while the marker write is unconfirmed; on confirming, the launch is
  cancelled, the marker-free snapshot is queued behind the marker write and
  both are drained, so a marker never outlives the quit (R13).
- **If the player quits during Ending Run**: after an extraction, one
  confirmation is shown while the run-end write is unconfirmed: "Quitting now
  may lose this haul. Quit anyway?" while no attempt has failed, "Quitting
  now loses this haul" once one has; after a death,
  none is shown (the outcome is the same either way). Stopping waits for it up to `waited_write_timeout_s`. If it still fails,
  the marker decides the next start (an abandoned run, R13).
- **If the player quits at home while a waited write is pending**: the
  confirmation is shown; Stopping cancels the retry delay and makes one last
  attempt, waited for up to `waited_write_timeout_s`. If that fails too, the next start
  finds the marker and shows the abandoned-run notice.
- **If the player quits during Resolving**: the quit takes effect after the
  current attempt returns, capped at `waited_write_timeout_s`; resolving
  again at the next start gives the same result.
- **If the player quits during Loading**: the quit takes effect at once; the
  load only reads.
- **If the player cancels a quit confirmation**: nothing changes; the session
  stays where it was (In Run stays In Run).
- **If the window is closed twice while a quit drains**: the second close is
  ignored (R13).
- **If the window is closed during an unpaused run**: the quit confirmation
  opens and, as a system modal, pauses the game while it is open (R9);
  cancelling restores the unpaused state.
- **If the blocking failed-save notice is open at home**: the game is paused
  behind it (R9), so no storm comes due while the player reads it.
- **If the player quits to the main menu and presses Play again at once**:
  Play is offered only once network shutdown has finished (R13), so the new
  host never finds a running NetworkManager.
- **If a launch and a home action are accepted in the same drain**: the
  frame's home save point is dropped; the marker snapshot covers both
  changes, and no non-waited snapshot holds the marker (R4).
- **If a view asks for the full state during a scene load** (Launching or
  Ending Run): the ask is not an intent and is served (R4).
- **If a held home save point is older than a waited write's snapshot**: it
  is dropped (R10), so a snapshot taken before a marker-free write can never
  bring the marker back.
- **If a waited write times out while still in the writer**: the player is
  told, but no second attempt starts until the first returns (R10).
- **If the marker-free write keeps failing at home**: each failure notice
  pauses the game; Keep playing closes it and the player walks while every
  request is refused with "Saving…"; the next failed retry brings the notice
  back (R10, decision 26).
- **If a held use is running when the session state changes** (a launch
  accepted mid-repair, a death mid-drill, a quit): the host ends it before
  the new state's cells apply; the client's later release is a no-op (R5).
- **If the player releases a held tool while paused or saving**: the end
  intent is accepted and the use stops (R5); nothing is saved by it.
- **If the player scrolls tool slots during a waited write at home**: each
  select is refused with Saving, not shown, and the hotbar outline reverts
  (R5, R4 step 6).
- **If a save holds a run marker in Milestone A** (only possible from a later
  build's save loaded into an older one, which ADR-0002 refuses as a newer
  version): not reachable.

**Degenerate strategies**

- **Pausing to scout or to escape a creature**: pause freezes the whole
  Simulation and hides nothing new (the game keeps showing the frozen view), so
  it buys thinking time, not information or safety. Rapid pause and unpause
  lets a player study a creature's wind-up frame by frame. Accepted as an
  accessibility trade-off: solo only, and Pillar 2 favours the player having
  time to read danger. Revisit if a competitive mode is ever added.
- **Quitting during a run to keep the haul**: impossible; the marker makes a
  quit a death (ADR-0002).
- **Killing the game during Ending Run to reroll storms**: storms are a pure
  function of the saved schedule (ADR-0003), so the abandoned-run resolution
  gives the same storms; the haul is lost instead. There is nothing to gain.

## Dependencies

### Upstream (this system depends on)

| System or decision | Hard / soft | Interface |
|---|---|---|
| Game Data & Tuning (#1, `design/gdd/game-data-and-tuning.md`) | Hard | The catalog must be Ready before Starting; this system builds every Simulation system from its rules view (GDT R10) and holds `tuning.session_and_authority` |
| ADR-0001 (Accepted) | Hard | Host-authoritative session on Netcode for GameObjects; three layers; `ISessionHost`, `IWorldQuery`, request and state paths; owner-authoritative movement |
| ADR-0002 and ADR-0003 (Accepted) | Hard | Save points, waited writes, the run marker, `ISaveQueue`, the run-end order, the play-time clock and pause rules |
| Engine | Hard | Netcode for GameObjects with the single-player transport. Engine reference read: `docs/engine-reference/unity/modules/networking.md`; its RPC samples are the older form and must not be copied (ADR-0001). The installed package version is not yet verified (ADR-0001 Verification) |

The systems index row 2 lists Game Data & Tuning under Depends On (checked
2026-11-29; Open Questions 2 closed).

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs from this system | Design doc |
|---|---|---|---|
| Input (3) | Soft | Session state (to choose its Frozen context), pause and quit | [input.md](input.md) (approved) |
| Ore & Item Economy (4) | Hard, Authority side only | Container operations run only inside an accepted request; its refusal reasons are returned as the owning system's | [ore-and-item-economy.md](ore-and-item-economy.md) (approved) |
| Home Valley (5) | Hard | Construction of the valley model (R11), the At Home and dormant states, the tick, the gather request path (R4: Gathering's accepted request calls Home Valley's `TakeFromSpot(spotId, n, clockMs)`, with the play-time clock the Authority layer passes in), the save point after a home action (R10) | [home-valley.md](home-valley.md) |
| Player Controller (6) | Hard | The one published frozen flag (R3), the host's trust of its position; new tuning values when the catalog revision changes | [player-controller.md](player-controller.md) |
| Save & Load (7) | Hard | Its only caller; the load at start-up and every save point; it owns the abandoned-run notice's detection and text | [save-and-load.md](save-and-load.md) |
| Pack (8) | Hard | Requests (pick up, drop), the session check, and published pack state | [pack.md](pack.md) |
| Health & Damage (17) | Hard | Tick and host-only damage | [health-and-damage.md](health-and-damage.md) |
| Run Flow (22) | Hard | The launch request, `BeginRun` / `EndRun`, the run-start and run-end sequences and their waits, the quit confirmation, the same-tick order (Edge Cases) | [run-flow.md](run-flow.md) |
| Tools & Gear, Building, Stash, Crafting, Gathering, Storms, Mining, Oxygen, Creature AI, Perception, Hunter Escalation | Hard (networked part only) | Construction (R11), requests (R4), the tick (R6), save points (R10), `AdvanceTo` (Storms) | Each has its doc in `design/gdd/`. Per the systems index TD note, "rules never depend on Session & Authority"; only their networked parts do |
| Home HUD & Panels, Run HUD, Menus & Settings, First-Run Guidance | Hard | Published state, refusal reasons, "Saving…", notices, pause, auto-pause and quit; the Refused screens; the unbanked-run disclosure | [home-hud-and-panels.md](home-hud-and-panels.md), [run-hud.md](run-hud.md), [menus-and-settings.md](menus-and-settings.md), [first-run-guidance.md](first-run-guidance.md) |
| Co-op Sessions (32) | Hard | The whole session model | Not written; blocked on the co-op ADR |

**Bidirectional check (2026-11-29).** Every written dependent above lists
Session & Authority: `input.md`, `ore-and-item-economy.md`, `home-valley.md`,
`player-controller.md`, `save-and-load.md`, `pack.md`, `health-and-damage.md`,
`run-flow.md`, `building.md`, `stash.md`, `crafting.md`, `gathering.md`,
`storms.md`, `mining.md`, `oxygen.md`, `creature-ai.md`, `perception.md`,
`hunter-escalation.md`, `home-hud-and-panels.md`, `run-hud.md`,
`menus-and-settings.md` and `first-run-guidance.md`; Game Data & Tuning's doc
lists it as its first downstream system. The systems index (Depends On re-derived 2026-11-30)
lists Session & Authority wherever a doc's upstream row for it is Hard. Co-op Sessions must list it when written.

**Open conflicts flagged to owners.** This document does not edit other
documents. Conflicts 1 to 7 were applied by their owners on 2026-11-29
(checked in revision 4):

1. Applied: `player-controller.md` R10 reads the frozen flag and its reason;
   At Home with a waited write pending does not freeze (decision 26); focus
   loss pauses only through auto-pause.
2. Applied: `save-and-load.md` `replace_retry_count` 0 to 4,
   `replace_retry_delay_s` 0.05 to 0.5 s, `waited_write_timeout_s` 5 to 30;
   it owns the abandoned-run notice.
3. Applied: `game-data-and-tuning.md` R12 batching wording and the scene-load
   case (its Edge Cases, live tuning).
4. Applied: `menus-and-settings.md` R2 quit rules follow R13.
5. Applied: `run-flow.md` R2 carries the line, now worded "Quitting or
   crashing from launch loses everything you carry." (conflict 8).
6. Applied: `first-run-guidance.md` Open Questions 5 closed.
7. Applied: `systems-index.md` row 2 lists Game Data & Tuning.

Flagged in revision 4 (8 to 10 since applied by their owners; 11 open):

8. **Applied 2026-11-29.** `run-flow.md` R2: the first launch prompt needs a second line, that a
   crash just after extracting can lose the haul, and its first line should
   read "from launch" rather than "during a run" so it covers the cancelled
   launch (Player Fantasy, Later-tier additions, UI Requirements 8). It may
   take two lines.
9. **Applied 2026-11-29.** `menus-and-settings.md` R2: the Ending Run quit confirmation after an
   extraction reads "Quitting now may lose this haul. Quit anyway?" until an
   attempt has failed, and "Quitting now loses this haul" after (R13).
10. **Applied 2026-11-29.** `tools-and-gear.md` R5 and R6: the end intent is a flag the owning system
    declares on the intent type (R5 here); a select refused with Saving is not
    shown and the client reverts its predicted outline (R4 step 6); its
    "Session & Authority: requested change" note can cite R5 as applied.
11. **Open (lean re-review, 2026-11-29).** `home-hud-and-panels.md` R13
    lists the blocking failed-save notice it draws at home as "(Retry,
    Quit)"; at home it also has **Keep playing** (R10, decision 26, UI
    Requirements). It already draws "with Session & Authority's wording", so
    the change is one word in its R13. **Resolved 2026-12-01 (designer):
    Home HUD & Panels R13, Menus & Settings R8 and ADR-0009 D7 now list Retry,
    Keep playing and Quit.** Which button is focused first is still unstated.

## Tuning Knobs

`tuning.session_and_authority`, in Game Data & Tuning's record shape. All are
`provisional: true` until the first gameplay story measures them.

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `tick_rate_hz` | int | 30 | 20 | 60 | 1 | `hz` | `restart` | Coarse timing: at 20 Hz Tools & Gear's `equip_time_s` minimum (0.1 s) is only 2 ticks; drill and oxygen steps feel lumpy | More CPU per second for the same game; little gain for a slow-paced game | Half the target frame rate; fine enough for the current shortest tick-counted timings (Creature AI `windup_s` 0.8 s = 24 ticks, `stun_drill_s` 0.4 s = 12, Tools & Gear `equip_time_s` 0.3 s = 9), which stay whole ticks at the 20 Hz minimum (16, 8, 6). Input's `hold_release_grace_s` (0.1 s) is counted in frames on the player's machine, not in ticks (restated 2026-11-30, cross-GDD review C6). `restart`: a live change would reinterpret every tick-counted timer mid-run |
| `max_frame_dt_s` | float | 0.25 | 0.1 | 1 | 0.05 | `s` | `live` | Ordinary slow frames lose time (minimum 0.1 since revision 3: at 0.05 play slowed below 20 frames per second, an ordinary hitch rate) | A stall turns into a burst of ticks | A quarter second: anything longer is a stall, not play. The tick cap is derived from it (F1) |
| `waited_write_timeout_s` | float | 10 | 5 | 30 | 1 | `s` | `live` | A slow disk fails launches and run ends that would have succeeded | The player watches "Saving…" for a long time before being told | Long enough for a slow disk and a cloud-sync tool; ADR-0003 requires a time limit. Minimum 5 s (raised from 3 in revision 2) keeps Save & Load's in-writer replace retries well inside one attempt (Dependencies, open conflict 2) |
| `retry_base_s` | float | 1 | 0.25 | 5 | 0.25 | `s` | `live` | Retries hammer a disk that is busy | The player waits after a brief glitch | F3 |
| `retry_cap_s` | float | 8 | 5 | 60 | 1 | `s` | `live` | Retries too frequent while a file stays held | The player waits long after the problem clears | F3; 8 s keeps the next try within a short wait |
| `saving_indicator_delay_s` | float | 0.3 | 0 | 1 | 0.05 | `s` | `live` | Flicker on fast writes | No feedback during a slow write | F5 |
| `quit_drain_timeout_s` | float | 3 | 1 | 10 | 0.5 | `s` | `live` | A pending home save may not finish on quit (allowed: correctness does not depend on it) | Quitting feels stuck | ADR-0003: drain within a bounded wait. Caps the drain after any waited-write attempt, which has its own `waited_write_timeout_s` (R13) |
| `home_save_fail_block_count` | int | 3 | 1 | 20 | 1 | `count` | `live` | A single glitch interrupts play | A player builds a long time on a disk that is not saving | Three failed save points in a row is a pattern, not a glitch (R10) |

Constraint: `retry_base_s ≤ retry_cap_s` (also guaranteed by the ranges).
Owner: Session & Authority. The unit `hz` (whole ticks per second, `int`,
min > 0) is added to Game Data & Tuning's R5 table in its revision 2.
`max_ticks_per_frame` is no longer a knob: F1 derives it, so no legal
combination of knobs can make a counted frame lose time.

Not knobs here: the play-time note interval is Save & Load's
(`tuning.save_and_load`); the auto-pause-on-focus-loss switch is a player
setting owned by Menus & Settings (default on in release builds, off in the
editor and development builds, R9), not tuning. `waited_write_timeout_s`,
`retry_base_s`, `retry_cap_s` and `saving_indicator_delay_s` apply from the
next request drain, not the next tick (R10).

## Visual/Audio Requirements

Optional for a `Core` system; it has no visuals or sounds of its own. It
supplies the events other systems show: refusal reasons, "Saving…", failed-save
and abandoned-run notices, pause. The art bible's UI rules apply to how HUD
systems show them. No asset spec is needed.

## Game Feel

Optional for a `Core` system, but three feel targets belong here because
nothing else owns them:

- **Starting is invisible.** From pressing Play to standing in the valley, the
  session adds no perceptible time over loading the scene and the save, and no
  dialog (ADR-0001 Verification 1). Target: a fresh-install start reaches At
  Home within **2 s** on the reference machine (ADR-0007). Source: the "you never notice
  the host" moment (Player Fantasy) needs a start no longer than an ordinary
  single-player load; 2 s is the budget for the home scene plus an empty
  save, provisional until AC1 measures it.
- **Actions answer at once.** A request made at home gets its result in the
  frame it is drained, at most one frame after it arrives (R4), so placing a
  piece or moving ore never feels laggy in solo play.
- **Waits are short and honest.** Run start and run end show "Saving…" only if
  the write takes longer than `saving_indicator_delay_s` (0.3 s), or at once
  if the player acts and is refused (F5); a failure says what failed and what
  happens next; during the waited writes the player is never left on a
  frozen screen or refused in silence. The start-up load (Loading) has no
  time-out (ADR-0003) and no indicator of this system's; no design doc yet
  specifies a loading screen for it (flagged for the UX pass on Menus &
  Settings).

## UI Requirements

This system raises; the HUD systems show. Required surfaces:

1. **Refusal feedback.** A refused request reaches the player as a short
   reason near the action when the reason is one they can act on: the owning
   system's reasons that it marks as shown (R5), "Saving…" (shown at once
   with the refusal, which also starts the indicator, F5; not for a select)
   and "Can't do that here" (Wrong place). Not now, Paused, Unknown player, Malformed,
   Duplicate and Internal error are logged, not shown (development builds show
   Internal error on screen). Repeats of the same refusal within Home HUD &
   Panels' `repeat_merge_s` (1 s) show once (timed in real time, so it is
   testable with an injected clock).
2. **"Saving…" indicator** during waited writes (F5), at home and on the
   run-start and run-end transitions.
3. **Failed save notices.** Home save failing: a persistent "Unsaved changes"
   mark until a save succeeds, and a blocking notice with Retry, Keep playing
   and Quit after `home_save_fail_block_count` failures in a row; its Quit
   says it loses the changes since the last good save, Keep playing is the
   dismiss, and after a dismiss it shows again after another
   `home_save_fail_block_count` failures. Waited write failing: blocking, with
   retry count and a Quit option; at home it also has Keep playing (R10),
   which comes back on the next failed retry; during run end after an
   extraction the Quit option reads "Quitting now loses this haul" (after a
   death, plain "Quit").
   In solo play each of these notices pauses the game while open (R9).
4. **Abandoned-run notice**: shown on entering At Home after Resolving. Save
   & Load owns its detection and its text (`save-and-load.md`).
5. **Quit confirmations**, one per state (R13), each pausing the game while
   open in solo play: during a run, "Quitting now ends the run. Everything you
   carry will be lost." Confirm or stay. At home with a waited write pending
   and in Launching Run, "Quitting now may lose the items you packed. Quit
   anyway?" In Ending Run after an extraction, "Quitting now may lose this
   haul. Quit anyway?" while no attempt has failed, "Quitting now loses this
   haul" once one has; after a death, none. Final wording owned by the UX and narrative pass.
   Cancelling stays where the player was.
6. **Refused screens**: messages and actions per `save-and-load.md` R4:
   newer version (Quit, Open save folder), locked (Quit), unreadable (Quit,
   Open save folder, Start a new game); plus **could not start** (host
   start-up failed; "Star Haul couldn't start a game session", Quit). Quit
   returns to Off; Open save folder stays on the screen; Start a new game goes
   to Loading for a New profile (States).
7. **Pause menu hook** and the auto-pause setting (owned by Menus & Settings);
   auto-pause opens the pause menu (R9).
8. **The unbanked-run disclosure**, owned by this document: quitting or a
   crash from launch until the run is banked loses what is carried, and a
   crash just after extracting can lose the haul. In the MVP it is at most
   two lines on the first launch prompt (Run Flow R2 carries the first; open
   conflict 8 asks for the second and the "from launch" wording); from the
   Vertical Slice, First-Run Guidance's T5 carries it.

> **📌 UX Flag — Session & Authority**: items 1 to 6 are player-facing. When
> `/ux-design` runs for Home HUD & Panels, Run HUD and Menus & Settings, include
> them. Stories that show them should cite the UX specs, not this document.

## Cross-References

| This document references | Where | What it relies on |
|---|---|---|
| `design/gdd/game-data-and-tuning.md` | R10, R12, R13, D3, States and Transitions | Catalog Ready before the session; systems built from their own tuning sets; D3 to convert `note_interval_s` to milliseconds (F4; the clock's integer rule is Save & Load's R1 and R2); the fingerprint for co-op joins |
| `design/gdd/tools-and-gear.md`, `design/gdd/gathering.md` | R5, R6; refusal table | The select intent and end intents (R5 here); owning systems choosing which of their reasons are shown |
| `docs/architecture/adr-0001-network-model.md` | Decision, Key Interfaces, Implementation Guidelines, deferrals | Host-authoritative session; three layers; `ISessionHost`, `IWorldQuery`; owner-authoritative movement; tick source, seam replication and scene change deferred |
| `docs/architecture/adr-0002-persistence.md` | Decisions 4 to 6 | Run marker; leaving a run is a death; save points; refused loads |
| `docs/architecture/adr-0003-home-and-storm-persistence.md` | Decisions 4, 6, 8 to 15; Key Interfaces | Play-time clock and pause; `AdvanceTo` at home ticks and at run end; save points; waited writes and their failure rules; `ISaveQueue`; `IHomeSimulation` |
| `design/gdd/game-concept.md` | Pillars 2, 3, 5; Technical Risks | Readable danger; the sting of loss; the home as scoreboard; co-op designed in, host-side checks in solo |
| `design/gdd/save-and-load.md` | R3, R4, Edge Cases, UI | The lock file (AC6); the abandoned-run notice's detection and text; the Refused screens' messages and actions (R4) and Start a new game (R8); in-writer replace retries (Dependencies, open conflict 2) |
| `design/gdd/player-controller.md`, `design/gdd/pack.md`, `design/gdd/home-valley.md` | Dependencies | Dependents that read the frozen flag, the session check and the request path |
| `design/gdd/systems-index.md` | Row 2; TD notes | Dependents; "rules never depend on Session & Authority"; Run Flow never calls Storms |

## Acceptance Criteria

**Type**: *Logic* criteria need an automated EditMode test under
`StarHaul/Assets/Tests/EditMode/` with no scene and no Netcode, written against
fakes of the owning systems' `Try…` methods, `IHomeSimulation`, `ISaveQueue`
and an injected real-time clock, so they do not wait on undesigned systems;
*Integration* criteria need an automated PlayMode test or a documented check;
*UI* criteria need a retained screenshot in `production/qa/evidence/`, one
per message named. A criterion that needs more than one kind of evidence is
split into one criterion per kind. Each criterion names its milestone: **[A]** testable in
Milestone A (the valley, no runs), **[B]** from Milestone B (runs). Criteria
marked **(provisional on X)** cannot be finished until X's design doc or ADR
exists. R8's replication method and R12's scene-change mechanism are decided
by ADR-0014 (D4, D5) and get criteria in its stories. The traceability
table at the end maps every rule, formula and state to its criteria.

**Session and start-up**

1. **GIVEN** a fresh install (the save directory deleted before each start),
   in a non-development standalone Windows build run by a user with no
   firewall rule for the game, **WHEN** the player presses Play, **THEN** the
   log shows catalog Ready → Starting → Loading (result: new) → At Home in
   that order, and the median of 5 starts from Play to At Home is at most 2 s
   on the reference machine (ADR-0007) (Game Feel). *(Integration; [A]; R1, States, Game
   Feel; provisional on ADR-0001 Verification 1 for the transport)*
2. **GIVEN** the build and start of criterion 1, **THEN** a screenshot taken
   on reaching At Home shows the valley with no dialog over it. *(UI; [A];
   R1, Game Feel; provisional on ADR-0001 Verification 1)*
2b. **GIVEN** the build and start of criterion 1, **WHEN** the run ends,
   **THEN** `netsh advfirewall firewall show rule name=all` lists no rule
   naming Star Haul. *(Integration; [A]; R1; provisional on ADR-0001
   Verification 1)*
3. **GIVEN** a fake `ISaveQueue` whose load returns a save clock of 600,000 ms
   and a note clock of 630,000 ms, **WHEN** loaded, **THEN** the session clock
   and `last_note_ms` are 630,000; **GIVEN** a note clock of 590,000, **THEN**
   600,000. *(Logic; [A]; start-up order, F4)*
4. **GIVEN** a fake load result holding a run marker, **WHEN** the game
   starts, **THEN** the session passes through Resolving, `AdvanceTo` is called
   exactly once there, the carried items are gone, the marker is cleared in
   one waited write, and the abandoned-run notice event is raised on entering
   At Home. *(Logic; [B]; States, R12, UI Requirements 4)*
5. **GIVEN** that abandoned-run notice, **THEN** a screenshot shows it on
   entering At Home, with the content Save & Load specifies. *(UI; [B]; UI
   Requirements 4; content per `save-and-load.md`)*
6. **GIVEN** a save with a format version newer than the game, a save locked
   by another running copy (the lock designed in `save-and-load.md`, R3 and
   Edge Cases), or an unreadable save with no backup, **WHEN** the player
   presses Play, **THEN** the session enters Refused from Loading with the
   matching message, the save file's bytes are unchanged, and choosing Quit
   returns to Off; **GIVEN** the newer-version or unreadable screen, **WHEN**
   Open save folder is chosen, **THEN** the session stays in Refused and no
   byte changes. *(Integration; [A]; States)*
7. **GIVEN** those three cases and a host that fails to start, **THEN** four
   screenshots show the four messages with exactly these actions: newer
   version (Quit, Open save folder), locked (Quit), unreadable (Quit, Open
   save folder, Start a new game), could not start (Quit). *(UI; [A]; UI
   Requirements 6)*
8. **GIVEN** a solo session whose network client id is 0 and whose profile
   player id is `P-7`, **WHEN** a snapshot is serialised, **THEN** the
   session's `playerId` is `P-7` and no field of the snapshot holds the client
   id. *(Logic; [A]; R2)*
9. **GIVEN** a Milestone A build, **WHEN** it is started and quit, **THEN** the
   log shows exactly Off → Starting → Loading → At Home → Stopping → Off.
   *(Integration; [A]; R14)*
10. **GIVEN** a Milestone A session At Home, **WHEN** a launch-run, mine or
    extract request arrives, **THEN** each
    is refused as Malformed and nothing changes. *(Logic; [A]; R3, R14)*

**Requests**

11. **GIVEN** At Home and a fake Building whose `TryPlace` accepts, **WHEN** a
    place-piece request is sent, **THEN** exactly one accepted result with the
    request's sequence number arrives, carrying the new model revision; the
    model revision rises by one, the change list carries that revision and
    names the new piece, and one snapshot is handed to the queue at the end of
    the frame. *(Logic; [A]; R3, R4, R10)*
12. **GIVEN** two requests in one frame that each move the last ore into the
    stash, and a fake Stash that counts, **WHEN** handled, **THEN** the first is
    accepted, the second refused by the owning rule (the ore is no longer in
    the pack), and the ore exists exactly once. *(Logic; [A]; R4, Edge Cases;
    against a fake of Stash's move rule, `stash.md`)*
13. **GIVEN** each of the **70 cells** of R5's table for player and tuning
    intents (5 intent classes: home action, launch run, run action, select,
    live tuning change; × 14 session conditions: Starting, Loading, Resolving,
    Stopping, At Home, At Home paused, At Home with a waited write pending,
    the same paused, Launching Run, Launching Run paused, Ending Run, Ending
    Run paused, In Run, In Run paused), **WHEN** a request of that class
    arrives, **THEN** the result is exactly: Not now for every class in the
    first four conditions; in At Home, home action and launch run accepted
    for checking, run action Wrong place; in At Home paused and In Run
    paused, every player intent Paused; in the six Saving conditions (waited
    write pending, Launching Run, Ending Run, paused or not), every player
    intent Saving; in In Run, home action and launch run Wrong place, run
    action accepted for checking; select accepted for checking in At Home and
    In Run, Paused in both paused states, Saving (with no shown message) in
    the six Saving conditions, Not now in the first four; and the live tuning
    change queued for the
    next tick in At Home or In Run in all ten At Home, Launching Run, Ending
    Run and In Run conditions. The Join row is deferred to the co-op ADR and
    is not part of this criterion; the Movement row is tested by the frozen
    flag (criterion 27); the End-intent row by criterion 72. *(Logic; R5, one
    test per cell. [A]: the home-action, select and live-tuning rows in
    Starting, Loading, Stopping, At Home and At Home paused. [B]: the launch-run and run-action rows (in Milestone A they are
    Malformed, criterion 10), Resolving, and every waited-write, Launching
    Run, Ending Run and In Run condition, which Milestone A cannot reach)*
14. **GIVEN** At Home, not paused, last-handled number 5, **WHEN** requests
    arrive naming an unknown catalog id (number 6), from a connection with no
    player in the session (number 1 on that connection), number 5 again, and
    number 3, **THEN** they are refused as
    Malformed, Unknown player, Duplicate and Duplicate; the Duplicates get no
    result and are logged; nothing changes; and the frame completes.
    *(Logic; [A]; R3, R4, R5)*
15. **GIVEN** At Home, **WHEN** requests arrive that fail several checks at
    once (unknown player with a duplicate number; duplicate number with
    malformed arguments; malformed arguments during a waited write; a home
    action while saving and paused), **THEN** the reasons are Unknown player,
    Duplicate, Malformed and Saving, per R4's order. *(Logic; [A] for the
    first two cases, [B] for the two during a waited write; R3, R4)*
15b. **GIVEN** a request refused with Malformed at number 7, **WHEN** number 7
    is resent, **THEN** it is a Duplicate with no result. *(Logic; [A]; R3)*
15c. **GIVEN** a second connection joining a two-player test harness, **THEN**
    its number 1 is accepted for checking (last-handled is per connection,
    reset on join), and a request from it carrying the first player's id is
    handled as its own player's (the host binds the id, R3). *(Logic; [A];
    R3; provisional on the co-op ADR for join)*
16. **GIVEN** an owning system that throws inside `Try…`, **WHEN** a request
    reaches it, **THEN** the request is refused with Internal error, the model
    revision is unchanged, the error is logged, and the next tick runs.
    *(Logic; [A]; Edge Cases)*
17. **GIVEN** the session paused, **WHEN** a home request arrives in a frame
    with no tick, **THEN** its Paused refusal is sent that same frame. *(Logic;
    [A]; R4)*
18. **GIVEN** a refusal for player A in a test harness with two player ids,
    **THEN** only A receives a result. **GIVEN** a request that is accepted and
    changes the session state (a launch), **THEN** the rest of that frame's
    requests see the new state and no tick runs after it that frame.
    *(Logic; [B]; R4)*
19. **GIVEN** At Home, **WHEN** three requests numbered 1, 2 and 3 arrive in
    one frame (two accepted, one refused by the owning rule), **THEN** exactly
    three results arrive, matched to 1, 2 and 3, the two accepted ones
    carrying consecutive model revisions. *(Logic; [A]; R4 step 6)*
20. **GIVEN** a fake that enqueues a request while the drain runs, **THEN**
    that request is not handled this frame and is handled at the next
    frame's drain. *(Logic; [A]; R4)*
21. **GIVEN** a fresh solo session, **WHEN** the RPC handler a remote client
    would reach is called directly with a request numbered 1, **AND** in
    another fresh session the same request numbered 1 is sent by the local
    call, **THEN** both reach the same enqueue method and give the same
    result and model revision. *(Integration; [A]; R1)*
22. **GIVEN** a development build, solo, At Home, **WHEN** a live tuning change
    and a home request are queued in that order, **THEN** they are handled in
    that order, the home request's result comes in the same frame and was
    checked against the old tuning, the tuning change applies at the next
    tick (Game Data & Tuning R12), the catalog revision rises by one, the
    model revision does not move for the tuning change, and no snapshot holds
    the catalog revision. *(Logic; [A]; R3, R4, R5)*
23. **GIVEN** a release build, or a test harness with two player ids, **WHEN**
    a live tuning change arrives in At Home, **THEN** it is refused with Not
    now, logged, and the catalog is unchanged. *(Logic; [A]; R5)*
24. **GIVEN** a fake view at model revision 5, **WHEN** it receives change
    list 7, **THEN** it asks for the full state; **GIVEN** change lists 7, 8
    and 9 buffered and a full state stamped 8 arriving, **THEN** the view
    applies the full state, drops 7 and 8, applies 9, and ends at revision 9.
    *(Logic; [A]; R4 full-state resync)*

**Tick, clock and pause**

25. **GIVEN** 30 Hz, `max_frame_dt_s` 0.25 and a frame sequence of 0.05, 0.04,
    0.05 s from acc 0, **WHEN** F1 runs, **THEN** ticks are 1, 1, 2 and acc ends
    at 0.00667 (±1e-6). **GIVEN** a 5 s frame from acc 0, **THEN** 7 ticks run
    and acc ≈ 0.01667 (±1e-6). **GIVEN** 0 s, **THEN** 0. **GIVEN**
    `max_frame_dt_s` 1 and 60 Hz, **THEN** the derived cap is 60 and a 1 s
    frame runs 60 ticks with acc in [0, 1/60). **GIVEN** `max_frame_dt_s`
    stored as the float 0.1f and 20 Hz, **THEN** the derived cap is 2.
    **GIVEN** any frame, **THEN** acc never exceeds F1's `below(tick_dt_s)`
    (the `BitConverter` form), tested under both API compatibility levels.
    *(Logic; [A]; F1)*
26. **GIVEN** `n` ticks at 20, 30, 45 and 60 Hz from a clock of 0 and
    `rem` 0, **THEN** the clock (a 64-bit integer) is exactly
    `floor(n × 1000 / tick_rate_hz)` ms; one hour of ticks
    (`n = 3600 × tick_rate_hz`) adds exactly 3,600,000 with `rem` 0; 7 ticks
    at 30 Hz add 233. *(Logic; [A]; F2, R7)*
27. **GIVEN** each of Starting, Loading, Resolving, Launching Run, Ending Run,
    Stopping, At Home with a waited write pending, At Home paused and In Run
    paused, **WHEN** 1,800 frames of 1/30 s are fed to F1, **THEN** ticks = 0,
    the clock is unchanged and the fake Simulation's `Tick` was never called;
    the published frozen flag is set with reason Not in play (Starting,
    Loading, Resolving, Stopping), Launching Run, Ending Run or Paused, and is
    **clear** At Home with a waited write pending; **GIVEN** At Home and In
    Run, unpaused, with nothing pending, **THEN** the flag is clear. *(Logic;
    [A] for Starting, Loading, Stopping, At Home and At Home paused; [B] for
    Resolving, the waited write and the run states; R3, R5 Movement row, R6,
    R7, R9)*
28. **GIVEN** a paused run with a creature mid-move, **WHEN** 2 s of frames
    pass, **THEN** the creature's position and the physics bodies the rules
    read are unchanged (logged positions before and after are equal).
    *(Integration; [B]; R9; provisional on Creature AI)*
29. **GIVEN** a fake physics stepper, **WHEN** a frame runs two ticks, **THEN**
    each tick calls `SyncTransforms` before its world queries and `Simulate`
    once with `tick_dt_s`; **WHEN** a frame runs no tick, **THEN** it calls
    `SyncTransforms` only. *(Logic; [A]; R9, R11)*
30. **GIVEN** a release build, solo, auto-pause at its default, **WHEN** the
    operating system window loses focus, **THEN** the session is paused within
    one frame, the pause menu opens, and it stays paused after focus returns;
    **GIVEN** a development build at its default, **THEN** the clock keeps
    advancing; **GIVEN** a focus loss during Starting or Loading in a release
    build, **THEN** the session enters At Home paused with the pause menu
    open. *(Integration; [A]; R9; the setting per menus-and-settings.md)*
31. **GIVEN** a fake session with two player ids, **WHEN** a pause is
    requested, **THEN** it is refused and auto-pause does nothing. *(Logic;
    [A]; R9)*
32. **GIVEN** At Home with a fake Storms that has a storm due at the current
    clock, **WHEN** the tick runs, **THEN** `AdvanceTo` resolves it and one
    snapshot is requested; **GIVEN** In Run, **THEN** `AdvanceTo` is not called
    but the clock advances. **GIVEN** a load whose clock is past a due storm,
    **THEN** `AdvanceTo` is called on entering At Home before the first request
    is handled. *(Logic; [A], [B] for the run case; R7)*
33. **GIVEN** a note interval of 30 s and a last note at 600,000 ms, **WHEN**
    ticks advance the clock past 630,000 ms, at home and in a run, **THEN**
    exactly one note request is made on the first tick at or after 630,000 ms.
    *(Logic; [A], [B] for the run case; F4)*

**Saves and runs**

34. **GIVEN** a launch accepted, a fake `ISaveQueue` and an injected clock,
    **WHEN** the marker write succeeds, **THEN** the session stays in Launching
    Run until the fake scene loader reports complete, then enters In Run;
    **WHEN** the write has not returned at `waited_write_timeout_s` minus one
    frame, **THEN** no time-out is reported; at plus one frame, **THEN** the
    time-out is reported, no second attempt starts until the first returns,
    and the launch is cancelled; **WHEN** the write fails or the scene load
    fails, **THEN** the marker is removed from the model, a marker-free
    snapshot is written and waited for, and the session returns to At Home
    with a message naming the failure; **WHEN** that marker-free write also
    fails, **THEN** the session is At Home with a waited write pending and
    home actions are refused with Saving. *(Logic; [B]; R10, R12, ADR-0003)*
35. **GIVEN** In Run with a fake Storms holding due storms and a haul in the
    pack, **WHEN** Run Flow raises an extraction, **THEN** the calls happen in
    the order `AdvanceTo`, haul placement, `EndRun`, one snapshot, one
    `RequestAndWait`, home scene load, and the haul is never affected by a
    storm that fell during the run; **GIVEN** a death, **THEN** the same order
    with no haul placement. *(Logic; [B]; R12, plain C# with no Netcode;
    outcomes **extracted** and **died** per `run-flow.md` R6 and R7)*
36. **GIVEN** an injected clock, `retry_base_s` 1 and `retry_cap_s` 8, and a
    run-end write that fails five times then succeeds, **WHEN** retried,
    **THEN** the delays are exactly 1, 2, 4, 8 and 8 s, home actions are refused
    with Saving throughout, "Saving…" shows continuously from 0.3 s, and the
    session reaches At Home after the sixth try succeeds and the fake scene
    loader reports complete. *(Logic; [B]; F3, F5, R10)*
37. **GIVEN** a marker write that fails, **WHEN** the marker-free write that
    follows also fails twice, **THEN** its delays are 1 and 2 s (k starts again
    at 1 for each new waited write). *(Logic; [B]; F3)*
38. **GIVEN** an injected clock and no request from the player, **WHEN** a
    waited write is pending for 0.12 s, **THEN** "Saving…" never shows; with
    the clock set directly to `saving_indicator_delay_s` (0.3), **THEN** it
    shows; for 2 s, **THEN** it shows from 0.3 s until the write returns.
    *(Logic; [B]; F5)*
39. **GIVEN** an injected clock and a waited write pending, **WHEN** a home
    request is refused at 0.1 s, **THEN** "Saving…" shows at 0.1 s with that
    reason and stays on until the write returns. **GIVEN** Launching Run with
    the marker write landed and the fake scene loader not yet complete,
    **WHEN** a request is refused with Saving, **THEN** "Saving…" shows at
    once. *(Logic; [B]; F5, UI Requirements 1)*
40. **GIVEN** a slow waited write, **THEN** a screenshot shows the "Saving…"
    indicator. *(UI; [B]; UI Requirements 2)*
41. **GIVEN** an injected clock, **WHEN** the same refusal arrives 10 times
    within 0.9 s, **THEN** it is shown once; **WHEN** it arrives again 1.1 s
    after the first, **THEN** it is shown again. *(Logic; [A]; UI
    Requirements 1)*
42. **GIVEN** a fake queue whose home saves fail, **WHEN** home actions are
    accepted, **THEN** each next frame with a change requests a new snapshot,
    the next request is accepted in the same frame (play never blocks), the
    "Unsaved changes" mark is on from the first failure until a save succeeds,
    the blocking notice appears exactly at the third failure in a row
    (`home_save_fail_block_count` 3), and after a dismiss it appears again at
    the sixth; while the notice is open the session is paused and no tick
    runs; Keep playing closes it, restores the prior pause state and leaves
    the mark on; Retry with a fake save that succeeds closes it and clears the
    mark. *(Logic; [A]; R9, R10)*
43. **GIVEN** those states, **THEN** screenshots show the "Unsaved changes"
    mark and the blocking notice with Retry, Keep playing and Quit, whose Quit
    says it loses the changes since the last good save. *(UI; [A]; UI
    Requirements 3)*
44. **GIVEN** a home save point held while a marker-free write is pending,
    **WHEN** the write returns, **THEN** the held save point is dropped and the
    queue never receives a snapshot holding the marker after the marker-free
    one. *(Logic; [B]; R10)*

**Quitting**

45. **GIVEN** the player quits from a run and confirms, **WHEN** the game is
    started again, **THEN** the run is resolved as abandoned (carried items
    lost). *(Integration; [B]; R13)*
46. **GIVEN** an orderly quit at home with a pending snapshot, **THEN** the
    snapshot and a final note are written and no new snapshot is taken;
    **GIVEN** an injected clock and a fake writer that never returns, **THEN**
    Stopping is still waiting at `quit_drain_timeout_s` minus one frame and
    reaches Off at plus one frame. *(Logic; [A]; R13)*
47. **GIVEN** the marker write succeeded, the run scene load failed and the
    marker-free write is pending At Home in a retry delay, **WHEN** a quit is
    requested, **THEN** the confirmation is shown; on confirming, the delay is
    cancelled, one attempt starts at once and is waited for up to
    `waited_write_timeout_s`, then Off is reached within
    `quit_drain_timeout_s` more; if that attempt fails, the next start finds
    the marker and raises the abandoned-run notice. *(Logic; [B]; R13)*
48. **GIVEN** Launching Run with the marker write unconfirmed, **WHEN** a quit
    is confirmed, **THEN** the launch is cancelled, the queue receives the
    marker-free snapshot after the marker write, both are drained, each
    attempt waited for up to `waited_write_timeout_s`, and the fake disk ends
    with no marker. *(Logic; [B]; R13)*
49. **GIVEN** Ending Run after an extraction with the first run-end attempt
    still in the writer (not failed), **WHEN** a quit is requested, **THEN**
    exactly one confirmation, "Quitting now may lose this haul. Quit
    anyway?", is shown (after a failed attempt, "Quitting now loses this
    haul"); on
    confirming, Stopping waits for the write up to `waited_write_timeout_s`;
    a write that lands at 2 s gives Off after the drain with no marker on the
    fake disk; a write that never returns gives Off at
    `waited_write_timeout_s` plus at most `quit_drain_timeout_s`. **GIVEN**
    the same after a death, **THEN** no confirmation is shown. **GIVEN** the
    write already landed (home scene loading), **THEN** no confirmation is
    shown. *(Logic; [B]; R13)*
50. **GIVEN** Resolving with an attempt in the writer, **WHEN** a quit is
    requested, **THEN** Stopping is entered when the attempt returns, or at
    `waited_write_timeout_s` if it does not; a second start resolves the same
    marker to the same result. *(Logic; [B]; R13)*
51. **GIVEN** Loading with a fake load that never returns, **WHEN** a quit is
    requested, **THEN** Stopping is entered at the next frame without waiting
    for the load, and nothing is written. *(Logic; [A]; R13)*
52. **GIVEN** Starting, **WHEN** a quit is requested, **THEN** Stopping is
    entered once host start-up returns, and nothing is written. *(Logic; [A];
    R13)*
53. **GIVEN** the quit-during-run confirmation, **WHEN** the player cancels,
    **THEN** the session stays In Run and the tick resumes; **GIVEN** the
    waited-write confirmation, **WHEN** cancelled, **THEN** the session stays
    in its state. *(Logic; [B]: neither confirmation can arise in Milestone
    A; R13)*
54. **GIVEN** each of the **26 rows** of the transition table (including
    Starting → Refused, Resolving → Resolving retry, Ending Run → Ending
    Run home-load retry, and the three Refused rows), **WHEN** its trigger is
    raised in its From state, **THEN** the session reaches its To state, one
    test per row; **AND** a test that drives every event in every state finds
    no transition outside the table. *(Logic; States, R13. [A]: Off →
    Starting, Starting → Loading, Starting → Refused, Loading → At Home,
    Loading → Refused, Starting → Stopping, Loading → Stopping, At Home →
    Stopping (no waited write), Stopping → Off, Refused → Off, Refused →
    Refused, Refused → Loading. [B]: every other row, including Loading →
    Resolving, both Resolving rows and At Home → Stopping with a waited write
    pending)*
55. **GIVEN** a standalone player At Home with a pending snapshot, **WHEN**
    the window is closed, **THEN** the `wantsToQuit` handler returns false, the
    drain runs over the next frames, `NetworkManager.Shutdown()` runs and
    `Application.Quit()` is called only after `ShutdownInProgress` is false,
    and the application exits; a second close during the drain is ignored.
    *(Integration; [A]; standalone build only, since `Application.Quit()` does
    nothing in the editor; R13)*
56. **GIVEN** a standalone player, **WHEN** the window is closed during a run,
    **THEN** the quit-during-run confirmation appears, and on confirming the
    drain runs and the application exits. *(Integration; [B]; R13)*
57. **GIVEN** the quit-during-run confirmation, the waited-write
    confirmation, and the Ending Run confirmation after an extraction before
    and after a failed attempt, **THEN** a screenshot shows each of the four.
    *(UI; [B]; UI Requirements 5)*
58. **GIVEN** Run Flow raises the end of a run twice, **WHEN** the second
    arrives during Ending Run or At Home, **THEN** it is ignored and logged,
    and only one sequence and one write happen. *(Logic; [B]; Edge Cases)*
59. **GIVEN** a run-end write that keeps failing after an extraction, **THEN** a
    screenshot shows the failure notice with its retry count and Quit labelled
    "Quitting now loses this haul" and no Keep playing; **GIVEN** the same
    after a death, **THEN** a screenshot shows plain "Quit"; **GIVEN** the
    marker-free write failing at home, **THEN** a screenshot shows the notice
    with its retry count, Keep playing and Quit. *(UI; [B]; UI Requirements
    3, Player Fantasy)*

**Cross-system**

60. **GIVEN** a test catalog where `tuning.session_and_authority` sets
    `tick_rate_hz` to 20, **WHEN** a session is built, **THEN** F1 runs at 20 Hz,
    each Simulation system received only its own tuning set (Game Data &
    Tuning R10), and the home façade and world-query implementation were
    built. *(Logic; [A]; R11)*
61. **[spike, not milestone-gated]** **GIVEN** two instances wired together by
    a development-only test harness (a host and one client given a test
    player id), run in Multiplayer Play Mode or as two builds listening on
    127.0.0.1, using the real transport, **WHEN** the client places a piece,
    **THEN** the host validates it and both instances show the same piece at
    the same model revision. *(Integration; the ADR-0001 validation spike, not
    a co-op feature; provisional on the R8 replication amendment and the
    co-op ADR's guest-id rule)*

**Added in revision 3**

62. **GIVEN** a fake view that has just loaded the run scene in Launching Run
    (marker write landed, scene load reported complete to the view but not
    yet to the session), **WHEN** it asks for the full state, **THEN** the ask
    is served, not refused, carries no sequence number, and is stamped with
    the current model and catalog revisions. *(Logic; [B]; R4 full-state
    resync)*
63. **GIVEN** In Run with a fake Oxygen whose replicated value changes every
    tick for 300 ticks and no discrete change, **THEN** the model revision
    does not move and the fake view never asks for a full state. *(Logic;
    [B]; R4 revision streams)*
64. **GIVEN** At Home, **WHEN** a place-piece request and a launch-run request
    are both accepted in one drain, **THEN** no `Request` (non-waited)
    snapshot is handed to the queue that frame, and exactly one
    `RequestAndWait` snapshot is written, holding both the piece and the
    marker. *(Logic; [B]; R4, R10, R12)*
65. **GIVEN** an unpaused In Run with a fake creature moving, **WHEN** the
    window-close quit confirmation opens, **THEN** the session is paused and
    no tick runs while it is open; **WHEN** cancelled, **THEN** the session is
    unpaused again; **GIVEN** the game was already paused when it opened,
    **THEN** it stays paused after cancelling. *(Logic; [B]; R9 system
    modals)*
66. **GIVEN** a solo session, **WHEN** the player quits to the main menu and
    Play is pressed in the same frame Stopping reaches the drain's end,
    **THEN** Play is not offered until `NetworkManager` shutdown has finished,
    and the next `StartSolo` succeeds. *(Integration; [A]; R13)*
67. **GIVEN** the unreadable-save Refused screen, **WHEN** Start a new game is
    confirmed, **THEN** Save & Load archives the files, the session goes
    Refused → Loading → At Home with a New profile, and the archived files'
    bytes are unchanged. *(Integration; [A]; States, UI Requirements 6;
    archive behaviour per `save-and-load.md` R8)*
68. **GIVEN** In Run, **WHEN** a home action is refused with Wrong place,
    **THEN** a screenshot shows "Can't do that here" near the action;
    **GIVEN** a waited write, **WHEN** a request is refused, **THEN** a
    screenshot shows "Saving…" at once. *(UI; [B]; UI Requirements 1)*
69. **GIVEN** At Home with a waited write pending (fake), **WHEN** movement
    input is given, **THEN** the published frozen flag is clear and a home
    action is refused with Saving. *(Logic; [B]; R3, R5 Movement row,
    decision 26)*
70. **GIVEN** the player paused during a waited write, **WHEN** the write
    returns, **THEN** the session moves on and stays paused; **GIVEN** a live
    change to `retry_base_s` during a pending waited write, **THEN** the next
    retry delay uses the new value from the next drain. *(Logic; [B]; R9,
    R10)*
71. **GIVEN** the MVP build's first launch prompt, **THEN** a screenshot
    shows the line that quitting or a crash from launch loses what is
    carried (run-flow.md R2), and the second line on a crash just after
    extracting. *(UI; [B]; UI Requirements 8)*

**Added in revision 4**

72. **GIVEN** each of the 14 session conditions of criterion 13 and a fake
    owning system that declares a use-tool end intent, **WHEN** the end
    intent arrives with the next sequence number, **THEN** it is accepted,
    including while paused or saving; in Starting, Loading, Resolving and
    Stopping the fake's `Try…` is called 0 times; where nothing is running
    the result has an empty change list, the model revision is unchanged and
    no snapshot is handed to the queue; **GIVEN** an end intent from an
    unknown connection, with a stale number, or with malformed arguments,
    **THEN** it is refused as Unknown player, Duplicate or Malformed.
    *(Logic; [A] for Starting, Loading, Stopping, At Home and At Home
    paused; [B] for the rest; R4, R5)*
73. **GIVEN** a fake Gathering whose `TryGather` returns Busy At Home,
    **WHEN** a gather request arrives, **THEN** the result's reason is
    Gathering's Busy, unchanged and not mapped onto this system's list;
    **GIVEN** the session paused, **THEN** `TryGather` is called 0 times and
    the reason is Paused. *(Logic; [A]; R4, R5)*
74. **GIVEN** a fake held repair running At Home, **WHEN** a launch is
    accepted, **THEN** the repair is ended before Launching Run's cells apply
    and a later end intent is a no-op; **GIVEN** a held drill running In Run,
    **WHEN** Run Flow raises a death, **THEN** the drill is ended before
    Ending Run; **GIVEN** a held use At Home, **WHEN** the player quits,
    **THEN** it is ended on entering Stopping. *(Logic; [A] for the quit
    case, [B] for the rest; R5)*
75. **GIVEN** the marker-free write failing At Home (fake), **WHEN** the
    failure notice is open, **THEN** the session is paused and no tick runs;
    **WHEN** Keep playing is chosen, **THEN** the notice closes, the session
    unpauses, the frozen flag is clear, a home action is refused with Saving
    and "Saving…" stays on; **WHEN** the next retry fails, **THEN** the notice
    opens again. *(Logic; [B]; R9, R10, decision 26)*
76. **GIVEN** a frame driven with a fake network receive, Player Controller
    and tick that each log their call, **THEN** the calls come in the order
    receive → frame `SyncTransforms` → `Move` and report → tick
    (`SyncTransforms`, queries, rules, `Simulate`) on the host, and receive →
    frame `SyncTransforms` → `Move` and report on a client, with no tick;
    **GIVEN** a remote player's report and a NetworkTransform holding a
    different position, **THEN** the tick reads the report's position, never
    the NetworkTransform's (ADR-0014 D2); **GIVEN** a trigger
    contact during `Simulate`, **THEN** no rule runs inside the callback and
    the next tick consumes the queued event. *(Logic; [A]; R9)*
77. **GIVEN** a fake owning system returning a refusal it marks as shown,
    **THEN** a screenshot shows its reason near the action; **GIVEN** a
    development build and a throwing `Try…`, **THEN** a screenshot shows
    Internal error on screen. *(UI; [A]; UI Requirements 1)*
78. **GIVEN** `Time.timeScale` set to 0.5 in a development build At Home,
    **WHEN** 10 s of real time pass, **THEN** the tick count is 300 (±1) at
    30 Hz and the clock advanced 10,000 ms (±34). *(Integration; [A]; R6, F1)*

**Traceability**

| Rule, formula or state | Criteria |
|---|---|
| R1 One host, no offline path | 1, 2, 2b, 21, 61 |
| R2 Player identity | 8, 15c |
| R3 Requests, sequence numbers, host-bound player id, Malformed intents, frozen flag and reason | 10, 11, 14, 15, 15b, 15c, 22, 27, 69 |
| R4 Check order, per-frame drain, one result per request, revision streams, resync, same-drain launch, end-intent checks | 11, 12, 14, 15, 17, 18, 19, 20, 22, 24, 62, 63, 64, 72, 73 |
| R5 Session check, select, end intents, held uses ended on state changes, owning-system reasons | 13, 14, 22, 23, 27, 69, 72, 73, 74 |
| R6 Fixed tick, unscaled time | 25, 27, 78 |
| R7 Play-time clock, `AdvanceTo` | 26, 32 |
| R8 Publishing | 11 (change list and revision); replication in ADR-0014 D4 (61 is its spike) |
| R9 Pause, system modals, physics, frame order and movement rules | 17, 27, 28, 29, 30, 31, 42, 65, 70, 75, 76 |
| R10 Save points, waited writes, failed saves, Keep playing at home | 11, 34, 36, 38, 39, 42, 44, 47, 64, 70, 75 |
| R11 Building the Simulation | 29, 60 |
| R12 Runs | 4, 34, 35, 36, 37, 44, 47, 48, 49, 58, 59, 64 |
| R13 Quitting, one criterion per path | 45 and 56 (In Run), 46, 55 and 66 (At Home), 47 (At Home, waited write pending), 48 (Launching Run), 49 (Ending Run), 50 (Resolving), 51 (Loading), 52 (Starting), 53 (cancel), 54 (transitions) |
| R14 Milestone A | 9, 10 |
| F1, F2, F3, F4, F5 | 25, 78; 26; 36, 37; 3, 33; 36, 38, 39 |
| States and transitions | 54 (every row), plus 4, 6, 9, 34, 35, 67 for their sequences |
| UI Requirements 1 to 8 | 1: 39, 41, 68, 73, 77; 2: 40; 3: 43, 59; 4: 5; 5: 57; 6: 7, 67; 8: 71. Item 7 belongs to Menus & Settings |

Total: 81 criteria (1 to 78, plus 2b, 15b and 15c).

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Which per-frame entry after network receive runs F1 (a frame update, or a PlayerLoop entry after Netcode's receive step; the network tick and FixedUpdate are struck, since neither can follow F1, R6), how seams and the home are replicated (including how a full-state resync is split into chunks, R4), and how the home-to-run scene change runs under a host. The physics and movement rules are fixed (R9). Seam replication and the scene change were deferred by ADR-0001 to the first gameplay story, to be recorded in ADR-0014. ADR-0014 also verifies against the installed package: where NetworkTransform applies received state (R9's frame order), Netcode's receive stage, the shutdown completion signal (`ShutdownInProgress`, `OnServerStopped`, `IsListening`), whether `OnApplicationPause(true)` fires for a minimised exclusive-fullscreen window on Windows with Run In Background on and whether the player keeps updating there, and that a NavMeshAgent used as a path helper does not drift (else use `NavMesh.CalculatePath` and `SamplePosition` with no agent) **(this drift item closed 2026-12-01 by ADR-0011 D1: no NavMeshAgent is used)**. **Decided 2026-11-30 by ADR-0014 with ADR-0005 and ADR-0008:** tick entry = the PlayerLoop system at the head of `Update`, after Netcode's `EarlyUpdate` receive (ADR-0014 D1, ADR-0005 D1); tick order = ADR-0005 D3; frame placement = ADR-0005 P3–P7 and ADR-0008 D2; `tick_rate_hz` 30, no longer provisional (ADR-0005 D5); replication and full-state chunks ADR-0014 D4; scene change ADR-0014 D5; shutdown signal ADR-0014 D7; NetworkTransform is display-only and the host reads the owner's report (ADR-0014 D2; NGO 2.14.0 applies it in `PreLateUpdate`, after the tick entry, spike S1-bis; R9 revised 2026-12-01). The package checks remain ADR-0014's network-spike verifications (co-op items before Tier 2a; `OnApplicationPause` is its Verification 8); the NavMeshAgent-drift item moves to ADR-0011. | technical-director / network-programmer | First gameplay story (Milestone A for the tick and home replication; Milestone B for seams and the scene change) |
| 2 | ~~Row 2's Depends On~~ **Resolved 2026-11-29**: `systems-index.md` row 2 lists Game Data & Tuning | — | Closed |
| 3 | ~~Storms' focus-loss question~~ **Resolved 2026-11-29**: `storms.md` no longer asks it; auto-pause is on in release builds (decision 21) and storms never come due while paused (storms.md R1, R10) | — | Closed |
| 4 | Whether a co-op host may pause, and what guests see; join and leave rules; whose home it is | Co-op ADR | Before Tier 2a |
| 5 | ~~A deliberate "Abandon run" option~~ **Resolved 2026-11-29**: `run-flow.md` decides none in the MVP (quitting already costs what a death costs); if one is ever added it goes through Run Flow's end-of-run event, not a session shortcut | — | Closed |
| 6 | **Local fallback for a failing run-end write.** Writing the extraction result beside the marker, so the next start can honour a finished extraction after the player quits during retries, would remove the one way a successful extraction can be lost. It would also cover a quit confirmed while any waited write is unconfirmed (R13: Launching Run, Ending Run, At Home with a waited write pending). Needs an ADR-0003 amendment | technical-director | Vertical Slice |
| 7 | **Request rate and held actions.** Held actions are begin and end intents (settled: Tools & Gear R6; end intents and held-use ending are R5 here). Still open: a per-player cap on requests per frame (with rate-limited logging of Unknown player and Internal error) is needed before co-op. A range-check tolerance for remote players' delayed positions, a speed plausibility check, and the host ignoring a remote player's position updates while that player is frozen (the flag is advisory for remote clients, R3) also belong here | network-programmer, with the Mining design doc | Before Tier 2a; begin and end intents with Mining |
| 8 | **Auto-unpause after a focus return** (a countdown, as a setting) | Menus & Settings | After the MVP |

### Decisions taken on the designer's behalf (2026-11-27, autonomous mode)

Logged in `production/session-logs/decision-log.md`; each can be reversed:

1. Player Fantasy is indirect: "You never notice the host", supported by "The
   world agrees with itself" and "Nothing you did is lost to the save".
2. Requests that arrive while a waited write is pending are **refused** with
   "Saving…", not queued (R5).
3. Pause in solo play freezes **everything**, at home and in runs (R9).
4. Solo play **auto-pauses when the window loses focus**, as a player setting
   that defaults to on (R9).
5. The tick is a **fixed step**, 30 Hz provisionally (R6, F1).
6. Quitting during a run asks for confirmation, then leaves the marker so the
   next start resolves it as abandoned (R13).
7. Default timings: waited-write time limit 10 s, retries 1 s doubling to 8 s,
   "Saving…" after 0.3 s, quit drain 3 s (Tuning Knobs).

Added in revision 1 (2026-11-28), from the creative-director's rulings in the
first `/design-review`; also logged in the decision log:

8. Requests are **drained every frame**, whether or not a tick runs, so
   refusals while paused or saving reach the player at once; network handlers
   only enqueue (R4).
9. Live tuning changes and joins share the **one request queue** (R3, R5).
10. Per-player **sequence numbers** and a Duplicate refusal (R3); two named
    revision streams, model and catalog (R4).
11. The **transition table is closed**: quit from every state with a session,
    quit to the desktop through the same path, and Launching Run and Ending
    Run hold until the scene load completes (R12, R13, States).
12. **Pause stops everything that rules read**; ~~Presentation may use a
    time scale of 0~~ (amended by decision 27: no time scale for pause) (R9).
13. **"Unsaved changes"** stays on screen while home saves fail, and a
    blocking notice follows after 3 failures in a row (R10).
14. When the run-end write fails, Quit is labelled **"Quitting now loses this
    haul"**; no ADR-0003 amendment now (Open Questions 6). Crash = death stays
    (ADR-0002), worded "an unfinished run is an unbanked run" and disclosed in
    a first-run tip (Player Fantasy).
15. `max_ticks_per_frame` is **derived**, not tuned (F1); every knob has an
    `apply` mode; `tick_rate_hz` is `restart` and uses a new unit `hz`.
16. Only reasons a player can act on are shown; the rest are logged (UI
    Requirements). Pause buffering is accepted as an accessibility trade-off.

Added in revision 2 (2026-11-28), from the creative-director's rulings in the
second `/design-review`; also logged in the decision log:

17. **Quit rule**: Stopping drains everything that can still decide the next
    start, and the player confirms only when an outcome is unconfirmed; one
    path per state (R13, States).
18. **One frozen flag**, set in exactly R5's Frozen cells; Player Controller
    reads only it (R3, R5). (At Home with a waited write pending is no longer
    frozen: amended by decision 26.)
19. **Check order** Unknown player → Duplicate → Malformed → Saving → Paused
    → the R5 cell; refusals advance the last-handled number, kept per
    connection; a Duplicate gets no second result (R3, R4).
20. **Tuning order**: requests in arrival order; live tuning changes queued
    and applied at the first tick in At Home or In Run; refused with Not now
    in a release build or with more than one player (R3, R5).
21. **Auto-pause split**: on in release builds, off in the editor and
    development builds; it opens the pause menu; a focus loss before At Home
    is latched (R9).
22. **"Saving…" at once** when the player is refused during a waited write;
    the 0.3 s delay only applies while the player has not acted (F5, UI 1).
23. **Physics and tick source are rules**: queries and triggers only, physics
    stepped inside the tick, CharacterController players, NavMesh-query
    creatures, root motion off; the tick runs from a per-frame entry after
    network receive (R6, R9, Open Questions 1).
24. **`waited_write_timeout_s` minimum 5 s** (was 3), to keep Save & Load's
    in-writer retries inside one attempt (Tuning Knobs).
25. **Abandoned-run notice owner** is Save & Load (detection and text); this
    document only says when it shows. ~~The Refused screen's one action is
    Quit~~ (superseded by decision 31: the actions are Save & Load's R4) (UI
    Requirements 4 and 6).

Added in revision 3 (2026-11-29), from the creative-director's rulings in the
third `/design-review`; to be logged in the decision log:

26. **Movement allowed at home during a waited-write retry** (amends 18):
    requests stay refused with "Saving…", the indicator stays up, the body
    may walk and look (R3, R5).
27. **No time scale for pause, not even for Presentation** (replaces part of
    12): Presentation suspends components by name; frame time comes from
    `Time.realtimeSinceStartupAsDouble`; Run In Background is on and
    auto-pause comes from the focus and pause callbacks (R6, R9).
28. **System modals pause in solo play**, restoring the prior pause state when
    closed; the blocking failed-save notice gains **Keep playing** (R9, R10).
29. **One quit wait rule**: a waited-write attempt in Stopping waits up to
    `waited_write_timeout_s`, the rest of the drain up to
    `quit_drain_timeout_s`; every path to Off shuts the network down and waits
    for it; one quit prompt per state, none after a death (R13).
30. **Network contract**: the full-state ask is not an intent; only discrete
    change-list events raise the model revision; a launch accepted in a drain
    drops that frame's home save point; the host binds the player id to the
    connection; requests are reliable and ordered (R3, R4).
31. **Refused screens follow Save & Load's R4**; Start a new game goes to
    Loading for a New profile; Open save folder stays on Refused; a fourth
    screen covers a host that could not start (States, UI Requirements 6).
32. **This document owns the unbanked-run disclosure**, including a crash just
    after extracting; in the MVP it is one line on the first launch prompt
    (Player Fantasy, UI Requirements 8).
33. **Same-tick death and extraction** are settled by this system's handling
    order (drain before ticks), matching Run Flow (Edge Cases).

Added in revision 4 (2026-11-29), from the creative-director's rulings in the
fourth `/design-review`; to be logged in the decision log:

34. **Decision 26 kept**: the home waited-write failure notice gains **Keep
    playing** (walk, requests refused with "Saving…", the notice returns on
    the next failed retry); Ending Run keeps the freeze (R10).
35. **End intents**: Unknown player, Duplicate and Malformed still apply and
    the sequence number advances; Saving, Paused and the R5 cell are skipped;
    outside At Home and In Run this system answers no-op itself; no save
    point; no revision on a no-op; a declared flag on the intent type. The
    host ends running held uses on every state change and on a connection
    leaving (R4, R5).
36. **Ending Run quit wording**: "Quitting now may lose this haul. Quit
    anyway?" until an attempt fails, "Quitting now loses this haul" after;
    plain "Quit" after a death (R13, UI Requirements 5).
37. **Select during a waited write is refused silently**; the client reverts
    its predicted outline (R4, R5).
38. **Each owning system decides which of its reasons are shown** (R5, UI
    Requirements 1).
39. **The disclosure covers "from launch"**, including the cancelled-launch
    case and a crash after the marker lands; the MVP launch prompt may take
    two lines (Player Fantasy, UI Requirements 8, open conflict 8).
40. **Frame order is a rule here** (receive, NetworkTransform apply,
    `SyncTransforms` on every peer, `Move`, tick), trigger callbacks only
    queue; the PlayerLoop placement is the ADR-0001 amendment's (R9).
    *(Revised 2026-12-01: the "NetworkTransform apply" step is gone; the
    host reads the owner's report, ADR-0014 D2.)*

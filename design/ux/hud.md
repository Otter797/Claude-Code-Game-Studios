# HUD Design

> **Status**: In Review (authored in one pass under the designer's standing approval; run `/ux-review hud` next)
> **Author**: designer + ux-designer (Claude, `/ux-design hud`, autonomous under standing approval)
> **Last Updated**: 2026-12-03 (pre-production gate fix: the hunter-rise notice's trigger cites Hunter Escalation R3, where `HunterRose{level}` is raised, not R5); 2026-12-01 (designer decisions: HD2, HD7 (provisional, owner art director), HD8, HD9 confirmed; conflicts C1 to C12 resolved in the owning docs, C1 now follows Run HUD R3 (at risk all run); crack line moved to ADR-0012's screen-FX feature); 2026-12-01
> **Platform Targets**: PC (Steam / Epic), Windows. Keyboard and mouse primary and, in the MVP, the only UI input (Input R10, ADR-0009 Decision 4: no gamepad drives UI). Gamepad Partial from Alpha (glyphs only, Accessibility & Options UI 4). No touch.
> **Template**: HUD Design
> **Scope**: the **Run HUD** (`design/gdd/run-hud.md`) and the on-foot components it shares with Home HUD & Panels (interaction prompt, feedback line, notices, hotbar, pack box, hint strip, crosshair, toggle markers, busy cue, save status). The **home layout** (Home HUD & Panels R1: preview line, statements, build bar, save status at home) is a later retrofit of this same file; the **panels** (stash, workbench, home pack, Repair, Run Pack) and the **launch prompt** get their own specs (see Open Questions, H1).
> **Config used**: `modes.rigor: full` → `workflow: full`, `docs.density: thorough`; `automation: collaborative`, overridden for this run by the designer's standing approval (recommended option taken at every ask, logged in Decisions).
> **Sources** (read by section): Run HUD (all), Home HUD & Panels (R1, R3, R4, R6, R7, R13 to R15, F1 to F5, Tuning, Visual/Audio, UI Requirements), Oxygen (R3 to R5, Visual/Audio, UI, OQ9), Health & Damage (R7, F4, Visual/Audio, UI, OQ7), Pack (R8, F3, Visual/Audio, UI), Tools & Gear (R5, Visual/Audio, UI), Hunter Escalation (R5, Visual/Audio, UI), Perception (UI, OQ1, OQ8), Visual Feedback & Lighting (R5, R8, F5), Mining (R2, UI), Run Flow (R6, R7, UI), Storms (R4, UI), Asteroid World, Input, Player Controller, Session & Authority, Accessibility & Options, Audio, First-Run Guidance (UI Requirements), `design/accessibility-requirements.md`, art bible Sections 4 and 7, ADR-0009 (Decisions 1 to 11), ADR-0012 (D3, D6, D7).

---

## HUD Philosophy

**"One glance, nothing else."** Star Haul's run screen carries only what the
world cannot show in first person (art bible Section 7). At rest the player sees
three things: the **oxygen ring** (with health inside it) bottom left, the small
**storm forecast** top centre, and the crosshair. Everything else (pack box,
hotbar, prompt, lines, chevrons, edges) appears when it has news and leaves when
it has none. There is no minimap, compass, stir meter, hunter counter, run clock
or enemy marker (Run HUD R1): seams, dens, the exit and the hunters are read in
the world and in sound.

The design is **adaptive by news, not by mode**: the HUD does not switch into a
"combat layout", because the game has no combat state in the MVP (no weapons;
creatures are fled). Density rises only because more elements have something to
say at once (a hit, a rise, a drop at a seam).

Three rules every later decision in this spec is checked against:

1. **The two clocks never hide** while the player is playing (Run HUD R2:
   oxygen and health, one widget, one corner).
2. **Danger pre-empts chatter** (Run HUD R4): a hit, low oxygen and a hunter
   rise outrank a refusal or a zone name, on every channel.
3. **The number is the reward** (Pillar 1): worth is the largest text on screen
   and changes in the frame a piece enters the pack.

**Player journey context.** No `design/player-journey.md` exists (Open
Questions, H2). From the concept's core loop: the player arrives on the run
tense and deliberate, decides "one more seam or turn back" every 30 seconds
under the oxygen clock, and on death meets "blunt loss, no softening". The HUD
serves exactly those three moments: the bet, the turn back, the loss.

---

## Information Architecture

### Full Information Inventory

Everything the GDDs ask the run screen to communicate, aggregated from the UI
Requirements of all 34 system GDDs (39 files in `design/gdd/`; 5 are not
systems: `game-concept`, `systems-index` and three cross-reviews). Systems that
state **no run HUD needs** (confirmed headless for this screen in their own UI
Requirements): Creature AI (hits reach the HUD through Health & Damage), Visual
Feedback & Lighting (supplies post effects only), Game Data & Tuning (data error
screen and dev panel belong to Menus & Settings' specs), Audio (sliders and
captions belong to settings and Accessibility & Options), and the home-only
systems (Building, Crafting, Gathering, Stash, Home Valley, Ore & Item Economy
through Pack). Later-tier systems (Farming, Stealth & Guard AI, Melee Combat &
Bosses, Market & Trading, Ship & Destination Map) are listed under *Later-tier
placements* in Layout Zones.

| # | Information | Source (owner) |
|---|---|---|
| I1 | Oxygen share of tank; Low state; Empty state | Oxygen R3, R4, UI |
| I2 | The low line (`oxygen_low` 0.40) as a tick, seen coming | Oxygen UI |
| I3 | Canisters carried, with the Use Canister key | Oxygen R5, UI |
| I4 | Where one canister would fill the tank to (preview) | Run HUD F1; Oxygen UI |
| I5 | Health share; Low health | Health & Damage R7, F4 |
| I6 | Direction of each hit's source | Health & Damage Visual/Audio; Run HUD R6, F2 |
| I7 | Low-health strength (edges, crack line) | Run HUD F3; Health & Damage Visual/Audio |
| I8 | Oxygen Empty (edge darkening) | Oxygen Visual/Audio; ADR-0012 D3 |
| I9 | Pack worth (largest text) | Pack R8; Run HUD R3 |
| I10 | At risk (all run, also when equal to worth) | Run HUD R3; Pack R8 |
| I11 | Fill "13 / 16", ore vs non-ore slots, amber brightness | Pack R8, F3, Visual/Audio |
| I12 | Drop target with its key ("G  Drop 2 canisters") | Pack UI |
| I13 | Pack full (cue) | Run HUD R3; Pack Visual/Audio |
| I14 | Storm countdown, strength pips and word | Storms R4 |
| I15 | Storm On the way (glyph magenta + triangle) and the run notice | Storms R4; Run HUD R4 |
| I16 | Storm Passed ("Storm hit home, Strong: see on return") | Storms R4 |
| I17 | Hunter rise ("Something bigger is coming") | Hunter Escalation R5, UI |
| I18 | Zone name on first entry this run | Asteroid World UI |
| I19 | "Unstuck: moved to a safe spot" | Player Controller R9 |
| I20 | Recovery refusal "Not now: something is close" | Run Flow (Run HUD R4) |
| I21 | Seam prompt: ore, tier mark, pieces left, worth each, key / "Needs a better drill" | Mining R2 |
| I22 | Drilling progress (arc) | Mining UI |
| I23 | Pick-up prompt "E  Pick up [item] × [n]" | Pack UI |
| I24 | Exit prompt "E  Leave with [worth]" | Run Flow R6 |
| I25 | Refusals and hints (feedback line): "Needs a better drill", "Pack full", "No room", "Too far", "Pack empty", "Dropped [item] × [n], E to take back", "Tank full", "No canister", "Already in use", "Only on a run" (home), "Saving…" as a refusal reason | Mining, Pack, Oxygen, Session & Authority UI 1 |
| I26 | Hotbar: three slots, icon, key number, equipped slot; bare-hands pulse | Tools & Gear R5, UI |
| I27 | Toggle markers: latched Sprint, Use Tool (Tier 2b Sneak) | Run HUD UI 4; Home HUD UI 10 |
| I28 | Control hints for the context | Input UI 1; Run HUD UI 4 |
| I29 | Crosshair dot | Player Controller UI |
| I30 | Busy cue (hourglass, "One moment…") | Input UI 6; Run HUD R9 |
| I31 | "Saving…" during run-start and run-end writes | Session & Authority UI 2; Run HUD R9 |
| I32 | Death: cause, "Lost:" list, drain to grey | Run Flow R7; Health & Damage UI; Run HUD R8; VFL R5 |
| I33 | (Fallback only) per-creature stir indicator at stir step 2 | Perception OQ1 |
| I34 | "Click or press any key to look" before the cursor is first captured | Input UI 5 |

### Categorization

Category decisions follow the Run HUD GDD where it decides; the rest are this
spec's, recommended option taken (Decisions, HD1 to HD6).

| Category | Items | Why |
|---|---|---|
| **Must Show** (always, while playing) | I1, I2, I3, I4 (when applicable), I5, I14 to I16, I29 | The two clocks and the news from home (art bible decisions 2026-11-26 and 2026-11-27; Run HUD R1, R2). The canister block sits inside the ring widget, so it costs no extra element. |
| **Contextual** (shown on news, then fade or expire) | I9 to I13 (pack box: on change, panel open, oxygen Low), I26 (hotbar: on change or use), I21 to I24 (prompt: when targeted), I25 (feedback line), I17 to I20 + I15's notice (notice line), I6 to I8 (edges and chevrons on the event), I27 (while latched), I28 (on context news), I30, I31, I32, I34 | Art bible: "the pack box fades when idle"; Run HUD R1 fades the hotbar too. Danger cues live at the edges, where they do not cover the rock. |
| **On Demand** | Full pack contents, at-risk breakdown, re-make hints | In the Run Pack panel (Tab), a separate spec. The pack box is also summoned by opening the panel. |
| **Hidden** (world and sound only, never on screen) | Creature alert and stirs (Perception R8), hunter level (body, spines, light dim), seam locations, the exit's location (beacon), zone boundaries, run time | Run HUD R1's "no" list; Perception and Hunter Escalation chose world cues. I33 stays Hidden unless Perception's playtest fails (Reserved element S1). |

**Conflict check (philosophy vs Must Show):** the Must Show list is three widgets
(ring with its canister block, forecast, crosshair), inside "nearly HUD-free at
rest". No conflict.

---

## Layout Zones

**Arrangement chosen** (of the GDD's fixed corners, so one arrangement was
weighed against two variants for the open placements only, HD1):

- **A (chosen):** the art bible's four corners as Run HUD R1 places them; the
  hotbar bottom centre on the bottom edge; the hint strip directly above the
  hotbar; the notice line under the forecast. Keeps the bottom-left for the
  clocks alone.
- B (rejected): hint strip bottom left as at home, above the ring. Puts text
  next to the clocks and pushes the ring off its corner at UI scale 2.0.
- C (rejected): hint strip top left. A second top element breaks "the forecast
  is the only thing at the top" further (art bible Section 7).

### Zone diagram (1920 × 1080, UI scale 1.0; design units = px at 1080p)

```
+--------------------------------------------------------------------------------+
| safe margin 32                                                                 |
|                         [ Z1  FORECAST  ☁ 38:40 ●● Strong ]                    |
|                         [ Z2  NOTICE LINE (one line)       ]                    |
|                                                                                |
|<<Z7 chevrons ride an ellipse at chevron_inset 0.85 of half-width/height>>      |
|                                                                                |
|                                  [ Z4 PROMPT ]                                 |
|                                      ·  (crosshair, drilling arc around it)    |
|                                  [ Z5 FEEDBACK LINE ]                          |
|                                                                                |
|  Z8 tip card (VS)                                                              |
|                         [ Z9 caption line (Alpha) ]                            |
|   ___                   [ Z6b HINT STRIP          ]           +-----------+    |
|  / O \ ▮▮ ×2 Q          [ Z6a HOTBAR [1][2][3] ▸⇧ ]           | 590  Z3   |    |
|  \_H_/   Z0 ring                                              | at risk 640|   |
|                                                               | ▮▮▮▮▯▯ 13/16 |  |
|                                                               | G Drop 2 can.| |
+--------------------------------------------------------------------------------+
  Z0 = oxygen ring (outer) + health arc (inner, "H") + canister block
  Z10 = screen edges (post effect: low-health grey/blur, Empty darkening; helmet crack line)
```

### Zone specification

| Zone | Anchor (to the safe area) | Holds | Size budget at 1080p, scale 1 (design px) | Layer (ADR-0009 D1) |
|---|---|---|---|---|
| Z0 Clocks | Bottom left, 32 px in from left and bottom | Oxygen ring, health arc, low tick, preview arc, canister block | Ring Ø 96 (outer stroke 10, inner arc stroke 6, 6 gap); canister block 72 × 40 to its right; zone ≤ 190 × 110 | L0 |
| Z1 Forecast | Top centre, 32 px from top | Forecast block (run form) | ≤ 320 × 44 (wraps to 2 lines at scale 2.0 only for "Passed") | L2 |
| Z2 Notice line | Top centre, 8 px under Z1 | One notice | ≤ 560 × 40; wraps to 2 lines at scale 2.0 (Run HUD Edge Cases) | L2 |
| Z3 Pack box | Bottom right, 32 px in | Worth, at risk, fill, segments, drop line | ≤ 240 × 130 | L0 |
| Z4 Prompt | Centre, 40 px above the crosshair | Interaction prompt | ≤ 520 × 36 (single line; "…" past +30%) | L0 |
| Z5 Feedback line | Centre, 40 px below the crosshair | One message | ≤ 440 × 32 | L0 |
| Z6a Hotbar | Bottom centre, 32 px from bottom | 3 slots + toggle markers to its right | Slots 56 × 56, gap 8 → 184 × 64; markers ≤ 120 × 32 | L0 |
| Z6b Hint strip | Bottom centre, 8 px above the hotbar | Context hints | ≤ 720 × 28 | L0 |
| Z7 Edge ring | Ellipse at `chevron_inset` (0.85) of half-width and half-height from centre | Hit chevrons (and reserved stir markers, S1) | Chevron 40 × 28 each | L0 |
| Z8 Left stack (later tiers) | Left edge, 32 px above the ring | First-Run Guidance tip card (Vertical Slice) | ≤ 360 × 120 | L0 |
| Z9 Caption line (Alpha) | Bottom centre, above Z6b, below the crosshair | Captions, ≤ 3 lines | ≤ 760 × 96 | L0 |
| Z10 Screen edges | Full screen | Low-health edge (post), Empty darkening (post), helmet crack line (ADR-0012 screen FX) | Post effects: not HUD area | Post (ADR-0012 D6), crack line included (its D6 note) |
| Centre overlay | Full screen | Busy cue (centre), death screen (centre column) | Busy ≤ 280 × 48; death column ≤ 640 wide | L2 (busy), L3 (death screen) |

**All sizes are provisional look values** (USS theme, not tuning knobs) for the
art director to confirm at the first HUD build (HD7). They are chosen to meet
the visual budget below; text sizes are not provisional (Home HUD & Panels F1:
labels 16, values 22, worth 32).

**Safe area.** Every zone is placed inside ADR-0009's `SafeAreaRoot` (padded to
`Screen.safeArea`), plus the 32 px design margin, which scales with F1's
`screen_h / 1080` and the UI scale.

### Later-tier placements (reserved, not built in the MVP)

| Item | Tier | Placement in this spec | Note |
|---|---|---|---|
| "Next:" guidance line | Vertical Slice (First-Run Guidance UI 1) | Z2, as a persistent line *under* the notice line | Never in the notice queue |
| Tip card | Vertical Slice (First-Run Guidance UI 2) | Z8 (left edge above the ring); at home it is "lower left above the hint strip" | Conflict C10 |
| Caption line | Alpha (A&O R4, UI 2) | Z9 | Matches A&O: "bottom centre, above the hint strip and below the crosshair" |
| Health overfill (gold segment) | Alpha (Farming F3) | Z0, appended to the health arc | Run HUD later tiers |
| Security level, shift warning; Sneak icon | Tier 2b (Stealth & Guard AI R9) | Security: top left, opposite nothing; Sneak: a toggle marker (Z6a) and a small icon by the crosshair | Top-left breaks "forecast is the only top element" (C4) |
| Boss bar; dodge notch on the ring | Tier 3 (Melee) | Top centre *above* the forecast, which moves down one row while the bar shows | C4; the forecast moving breaks Home HUD's "the forecast never moves" (home only today) |
| Co-op Menu mode (no pause) | Tier 2a | Menu state keeps chevrons and Died live under the menu | Run HUD OQ7 |

---

## HUD Element Specifications

### Element overview

| ID | Element | Zone | Always visible | Visibility trigger | Data source | Update | Overlap priority (1 = wins) | Non-colour / non-visual alt |
|---|---|---|---|---|---|---|---|---|
| E1 | Oxygen ring | Z0 | Yes (Out, Pack open) | — | Oxygen share, state | Continuous value, written per displayed quantum | 1 | Segments, triangle, pulse, tone |
| E2 | Health arc | Z0 | Yes (Out, Pack open) | — | Health share, Low | Continuous value + Damaged | 1 | Arc length in bite segments; edges; crack; hit sound |
| E3 | Canister block | Z0 | Yes | — | Oxygen (count, Refilling), Input (key) | Change list | 1 | Count digits; greyed icon + "× 0" |
| E4 | Pack box | Z3 | No | On change, panel open, oxygen Low; idle fade | Pack R8 | Change list | 3 | Digits; solid vs hollow segments; full thud |
| E5 | Forecast (run form) | Z1 | Yes (all modes but Dead) | — | Storms | Countdown per shown second; state on change | 1 | Glyph shape + triangle; pips + word; cue |
| E6 | Notice line | Z2 | No | A notice is up | Hunter, Storms, Player Controller, Run Flow, Asteroid World | Event | 2 | Words; rank-1 sounds; captions (Alpha) |
| E7 | Crosshair | Centre | Yes (Out) | Hidden in Pack open, Frozen, Menu, Dead | Player Controller | Static | 1 | — |
| E8 | Interaction prompt + drilling arc | Z4 + crosshair | No | Valid in-range target or presence offer | Interact arbiter; Mining, Pack, Run Flow | Per frame (arbiter winner) | 2 | Words, bound key, tier mark shape, arc length, drill sound |
| E9 | Feedback line | Z5 | No | A message raised | Owners' refusals and hints | Event | 3 | Words; owner sounds |
| E10 | Hotbar | Z6a | No | On tool change or use; bare-hands press; idle fade | Tools & Gear | Change list | 4 | Key numbers; thick outline + raise |
| E11 | Toggle markers | Z6a (right of hotbar) | No | While a toggle is latched | Input | On change | 4 | Shape + word |
| E12 | Hint strip | Z6b | No | Context news (F4 fade) | Input | On change | 5 | Words, bound keys |
| E13 | Hit chevrons | Z7 | No | Damaged with a source, `hit_cue_s` each | Health & Damage, Player Controller yaw | Per frame while shown | 1 | Shape + position; hit sound; caption (Alpha) |
| E14 | Low-health edges + crack line | Z10 | No | Health Low | Health & Damage; Run HUD F3 | On hp change | (post) | Blur/greying (not hue), crack shape, arc length |
| E15 | Empty-oxygen darkening | Z10 | No | Oxygen Empty | Oxygen | On state change | (post) | Triangle pulsing on the ring; choke sound |
| E16 | Busy cue | Centre | No | Busy event, ≥ `busy_show_s` | Input | Event | 1 | Icon + text |
| E17 | Save status "Saving…" | Z0 slot (Frozen only) | No | Waited write (S&A F5) | Session & Authority | On change | 2 | Words + three-dot cycle |
| E18 | Death screen + drain | Centre column, whole HUD | No | Died | Run Flow R7, VFL F5 | Drain per frame; content once | 1 | Words; silence; drain is a fade, never a flash |
| S1 | Stir markers (reserved) | Z7 | No | Only if Perception OQ1's playtest fails | Perception | Per frame | 2 | Shape + pulse |

### Element detail blocks

Shared components (ADR-0009 Decision 3) are named in brackets: the Run HUD
places them, Home HUD & Panels defines them. Interaction patterns are named as
the pattern library (being written in parallel) is expected to name them;
reconcile names at `/ux-review` (Open Questions, H3).

---

**E1 Oxygen ring** (`OxygenRing`, run only)

- **Visual:** a ring Ø 96 on a slate backing disc, Haze Sky `#BFD9E6` stroke
  10, full circle at share 1, the filled arc starting at 12 o'clock and
  draining clockwise (Oxygen Visual/Audio). A small cream tick crosses the ring
  at `oxygen_low` (0.40) so the line is seen coming while Normal (Oxygen UI).
- **Data:** `share = o / oxygen_tank_s` (Oxygen). No numeric readout (the ring
  is the number; Oxygen UI asks for none).
- **Update:** written only when the displayed quantum changes (one pixel of arc
  at the current size; ADR-0009 D2 step 4). Canister use fills over 0.8 s, read
  from the share as it rises (no HUD-side lerp).
- **Urgency states:**

  | State | Look | Sound (owner) |
  |---|---|---|
  | Normal | Haze Sky, solid | Suit hiss (Oxygen) |
  | Low (`share ≤ 0.40`) | Magenta `#FF2E93`, broken into segments, warning triangle at the ring's top-right, slow pulse ≤ 2 Hz (opacity 1.0 ↔ 0.7) | One tone on each entry, then a slow breath (Oxygen, Audio R4) |
  | Empty | Ring empty, triangle pulsing ≤ 2 Hz; E15 darkens the edges | Choking breath (Oxygen) |
  | Refilling | Ring fills over 0.8 s; no preview arc | Pressurised hiss |

- **Preview arc (Run HUD F1)** (HD3): while a canister is carried, the tank is
  not full and not Refilling, a **hollow** (outline-only, cream 50% opacity)
  arc runs from the fill's end to `mark = min(1, share + canister_refill)`.
  At share ≥ 0.55 it reaches the full point, which is how waste reads. Outline
  vs solid is the shape cue.
- **Interaction:** display only. **Customisation:** UI scale only (no hide:
  Run HUD R2).

---

**E2 Health arc** (inside `OxygenRing`)

- **Visual:** a cream `#FFF1D0` arc inside the ring (stroke 6, gap 6), same
  start and direction, drawn in **segments one burrower bite wide** (22 hp,
  Creature AI's bite `damage_hp`; at `max_health` 100 that is 4 full segments
  and one 12 hp segment) with 2 px gaps, as a counting aid (Health & Damage
  Game Feel, Run HUD R2).
- **Data:** `hp / max_health` (Health & Damage F4). No number.
- **Update:** drops at once on Damaged, in the frame the event arrives (no
  drain animation: "the arc drops at once"). Suffocation ticks it down per tick
  of damage.
- **Urgency:** the arc itself never changes colour (never colour alone; length
  is the value). Low health is carried by E14 (edges, crack line) and the
  heartbeat (Audio R3; C8 resolved).
- **Later tiers:** gold overfill segment above `max_health` (Farming, Alpha).

---

**E3 Canister block** (inside `OxygenRing`)

- **Visual:** to the right of the ring: an outline canister icon, "× 2" in
  value size (22, fixed-width digits), and the Use Canister key in a keycap
  ("Q" by the player's layout, Input R6), label size.
- **States:** carried ≥ 1: cream. **None carried:** icon greyed, "× 0", key
  still shown (Run HUD Edge Cases: never mistaken for hidden), no preview arc.
  **Refilling:** icon outline pulses once at use start (≤ 0.25 s), count
  already decremented (the canister is taken at once, Oxygen R5).
- **Interaction:** display only (Q is the action). Refusals go to E9.

---

**E4 Pack box** (`PackBox`, run form)

- **Visual:** slate box ≤ 240 × 130. Top: **worth** in Haul Amber `#FFAE00`,
  worth size (32), fixed-width digits (`DigitStrip`). Under it: **"at risk
  640"** in cream, value size, with "at risk" as a label (16), shown **all
  run, also while it equals worth** (Run HUD R3 wins, decided 2026-12-01 by the designer; Pack R8
  updated; conflict C1).
  Then **fill**: 16 segments in a row (solid for ore, hollow for anything else,
  Pack Visual/Audio) and "13 / 16" in value size. Bottom: the **drop line**
  "G  Drop 2 canisters" (keycap + label), hidden while the Run Pack panel is
  open (Pack UI). The box's amber brightens with Pack F3's glow (mapping is
  art, VFL F4).
- **Update:** on change lists only. A piece entering shows the box **in that
  frame** (no fade-in) and the worth **pops**: a scale 1.0 → 1.12 → 1.0 over
  0.2 s (≤ 0.25 s, Home HUD constraint); with Reduce motion a size step without
  bounce (Run HUD Edge Cases). Rock, stick and canister fill a hollow segment
  and do not pop the worth.
- **Visibility (Run HUD R1, Home HUD F3 with `run_pack_idle_s`):** shown on any
  change, when the Run Pack panel opens or closes, and **always while oxygen is
  Low**; otherwise starts fading at 6 s idle, gone at 6.5 s (`fade_s` 0.5).
- **Pack full (Run HUD R3):** at 16 / 16 the outline pulses once (0.2 s,
  scale 1.0 → 1.05), "Pack full" goes to E9 and the full thud plays. A piece
  then dropping at a seam repeats "Pack full" (Mining R4).
- **Empty state:** worth "0", "at risk 0" (shown all run, R3), 16 hollow-outline empty
  slots, no drop line ("Pack empty" is a refusal on G, E9).
- **Overflow:** `DigitStrip`'s "999,999+" form (Home HUD edge case).

---

**E5 Forecast, run form** (`ForecastBlock`, small)

- **Visual:** slate strip: storm glyph (cream), countdown "m:ss" (value size,
  fixed-width digits, Home HUD F5), pips (1 or 2 filled cream) and the word
  "Normal" / "Strong" (label size). No preview line on a run (Storms R4).
- **States:** *Clear*: cream glyph. *On the way*: glyph magenta **with the
  warning triangle added** (shape + colour; Storms R4), and a rank-1 notice on
  E6 (below). *Due* (F5 `s ≤ 0` before Passed takes over): "Due".
  *Passed*: countdown replaced by "Storm hit home, Strong: see on return" with
  the pips, until the run ends.
- **Update:** countdown redraws once per shown second from the pre-built
  string table (ADR-0009 D5); state changes on change list. Runs on play time,
  so it stops under the pause menu.
- **Visibility:** every mode except Dead, where it drains with the rest and
  then sits under the death screen. Never moves, never resizes (Game Feel
  "stable anchors"); the Passed form widens to the right of the glyph only.

---

**E6 Notice line** (`NoticeLine`, run form of `NoticeQueue`)

- **Visual:** one line of cream text on a slate strip under the forecast, value
  size. Rank-1 notices carry the **warning triangle** before the text (warnings
  only, art bible Section 3); ranks 2 and 3 have none.
- **Content and ranks (Run HUD R4, F4):**

  | Rank | Notice | Owner |
  |---|---|---|
  | 1 | "Something bigger is coming" | Hunter Escalation R5 |
  | 1 | "Storm at home in 10:00, Strong" (time from `warning_lead_s`) | Storms R4 |
  | 2 | "Unstuck: moved to a safe spot" (C7) | Player Controller R9 |
  | 2 | "Not now: something is close" | Run Flow |
  | 3 | Zone name, first entry this run | Asteroid World |

- **Timing:** `t_card = max(t_msg, notice_min_s)` (Home HUD F2; 3 s to 5 s at
  defaults), on the HUD clock (suspended in Menu). Slide down 0.2 s, stay, slide
  up 0.2 s; Reduce motion: appear and vanish in place.
- **Queue:** see Feedback & Notification Systems.

---

**E7 Crosshair** (Player Controller)

- 6 px cream dot with a 1 px dark outline, ≥ 3:1 against any background,
  scaled by F1 and UI scale. Hidden in Pack open, Frozen, Menu and Dead
  (Player Controller UI; Run HUD UI 4). Crosshair styles from Alpha (A&O).

---

**E8 Interaction prompt and drilling arc** (`InteractionPrompt`)

- **Rules:** the shared Interaction Prompt pattern (Home HUD R4): one prompt at
  a time, the Interact arbiter's winner; appears and disappears in the frame
  the target changes; a cream rim on the target (world side, ADR-0012); the
  bound key by the player's layout. The exit is a **presence offer**: it shows
  only when nothing in reach is looked at.
- **Run variants:**

  | Target | Prompt | Source |
  |---|---|---|
  | Seam, drill tier ok | "[LMB]  Drill · Gild ◆◆ · 4 left · 35 each" | Mining R2 |
  | Seam, tier too low | "Gild ◆◆◆ · Needs a better drill" (no key) | Mining R2 |
  | Seam, no drill in hand | "Gild ◆◆ · 4 left · 35 each" (no key) | Mining R2 |
  | Loose unit in `pickup_range_m` | "E  Pick up Gild × 3" | Pack UI |
  | Exit volume (presence) | "E  Leave with 590" | Run Flow R6 |

  Tier marks (◆) are shapes, never colour alone; the ore name is the ore's
  only colour (Pack Visual/Audio).
- **Drilling arc:** a thin cream arc (stroke 3, Ø 28) around the crosshair,
  filling with the current piece's progress (Mining UI). The arc is length,
  not colour; the drill sound rises with it.
- **Empty state:** nothing targeted → no prompt (the crosshair alone).
- **Update:** per frame (the only element that reads the arbiter every frame,
  Home HUD R15.2); its text is a pre-built line per (verb, binding name), so a
  frame without a change allocates nothing (ADR-0009 D6).

---

**E9 Feedback line** (`FeedbackLine`)

- Shared Feedback Line pattern (Home HUD R6): one line under the crosshair,
  newest wins, same text within `repeat_merge_s` (1 s) not re-shown (its timer
  restarts), `t_msg` from F2 (1.5 s to 5 s), fades out over `fade_s`. Cream on
  a slim slate strip, value size. Run strings: I25.

---

**E10 Hotbar** (`Hotbar`)

- Three 56 × 56 slots on slate, each with the tool's outline icon and its key
  number (1 to 3); an empty slot shows the number only. **Equipped**: thicker
  cream outline (3 px vs 1 px) and raised 6 px, never colour alone; moves at
  once on a select (predicted, restored if the host refuses: Tools & Gear R5).
- **Visibility:** fades like the pack box with `hotbar_idle_s` (4 s, gone at
  4.5 s); returns on a tool change, a use, and a Use Tool press in bare hands,
  where the equipped (empty) slot's outline pulses once (0.2 s).

---

**E11 Toggle markers** (`ToggleMarkers`)

- To the right of the hotbar: a small outline icon **plus a word** per latched
  toggle ("Sprint", "Use Tool"; Tier 2b "Sneak"). **Shown whenever a toggle is
  latched, even while the hotbar is faded** (HD5): it is state the player set
  and must be able to see. Hidden when nothing is latched (hold mode: never
  shown).

---

**E12 Hint strip** (`HintStrip`, run form)

- One line of keycaps and verbs on slate, label size, for the context's live
  actions (Input UI 1; leaving out home-only ones such as B). Bottom centre
  above the hotbar (HD1, conflict C5).
- **Visibility:** Home HUD F4 (`hint_fade_s` 6 s, `fade_s` 0.5): shown on
  context, equipped-tool, prompt or binding change, then fades on foot; always
  shown in Pack open (not Walking). Updates at once after a rebind (VS).

---

**E13 Hit chevrons** (`HitChevrons`)

- **Visual:** a magenta `#FF2E93` chevron sprite (40 × 28) on Z7, pointing
  outward along θ (Run HUD F2), one per source, for `hit_cue_s` (0.6 s) each;
  the same source refreshes its timer. It **turns with the view** while shown
  (positions at the hit, current yaw; ADR-0012 D7). Fades out over its last
  0.15 s (Reduce motion: vanishes at the end, the chevron itself stays: Run HUD
  R6).
- **No chevron** for suffocation (no source). Source at distance 0: the
  creature's facing reversed.
- **Paired cues:** hit thud (Health & Damage), arc drop (E2), camera kick
  (removed by Reduce motion).

---

**E14 Low-health edges and helmet crack line**

- **Edges:** a post-process weight, not a UI element: Run HUD F3's `edge`
  (0.25 to 0.7 while Low) desaturates and blurs an elliptical edge band
  (ADR-0012 D6). Grey, never magenta. Unchanged by Reduce motion (it does not
  move).
- **Crack line** (HD6, conflict C9): a thin static crack, drawn by ADR-0012's
  `RunScreenFxFeature` (its D6 note; decided 2026-12-01 by the designer; how it is drawn is settled at
  its story), at the lower-left helmet edge, above the ring zone's corner,
  appearing on entering Low and staying until the run ends or Low clears (it
  cannot clear in the MVP: no healing, Health & Damage R8). Shape cue for low
  health, distinct from the ring's triangle (Run HUD Edge Cases).

---

**E15 Empty-oxygen darkening**

- ADR-0012 D3's black `Vignette` while Oxygen is Empty, fading on F1 of VFL.
  Paired with E1's pulsing triangle and the choking breath.

---

**E16 Busy cue** (`BusyCue`) and **E17 Save status** (`SaveStatus`)

- Busy: hourglass outline icon + "One moment…" on slate, centre, at least
  `busy_show_s` (1.5 s); a new busy event restarts it; never stacks (Run HUD
  R9, Home HUD R13).
- Saving: "Saving…" in label size with a slow three-dot cycle (one step per
  0.5 s, so ≤ 2 Hz), shown **in the ring's slot (Z0)** during Frozen, when the
  ring is hidden (HD4). Same corner as at home (bottom left).

---

**E18 Death screen and drain**

- **Drain (Run HUD R8, VFL F5, ADR-0012 D6):** from the frame Died arrives,
  every HUD colour lerps to its own grey by `sat = max(0, 1 − t /
  death_drain_s)` (1.0 s) on the HUD clock, reading the same
  `DeathDrainState` as the world. The pack box drains with the HUD (the
  in-world pack is the last colour, not the HUD box). Open Run Pack panel
  closes. Silence after one impact.
- **Death screen** (L3, centre column ≤ 640 wide, grey text (the statement grey) on
  slate holding ≥ 4.5:1, exact grey shared with Home HUD's statements):
  1. Cause, value size: "Killed by a burrower" / "Killed by a spitter" /
     "Killed by a hunter" / "Suffocated"; missing key: "Killed" (Run Flow R7).
  2. "Lost:" then one line each: the pack's worth ("590 worth of ore and
     materials" as a whole-line template), every tool by name, the canisters
     ("2 canisters"). Grey, no amber, no consolation.
  3. **Dismiss hint** (HD8): after `death_screen_min_s` (3 s), "[E] / Click
     to continue" appears in label size (bound key shown); before that nothing
     invites a press. Auto-ends at `death_screen_max_s` (12 s). Pause opens
     the pause menu over it.
- **Visible under it:** the drained forecast only; ring, pack box, hotbar,
  prompt, lines and chevrons are hidden once the drain completes.

---

**S1 Stir markers (reserved; not built unless Perception OQ1 fails)**

- If built: one marker per creature at stir step 2, on Z7, **hollow outline
  chevron** (the hit chevron is solid), cream outline with a magenta point,
  pulsing ≤ 2 Hz, pointing to the den's last known position. Shape (hollow vs
  solid) and pulse separate it from E13. A per-creature marker, never a single
  meter (Perception OQ1).

---

## HUD States by Gameplay Context

Contexts mapped to the four `/ux-review` requires: *exploration* = Out, calm;
*combat* = Out under threat (the MVP has no combat; danger is chase and hits);
*dialogue/cutscene* = none in the MVP; the nearest are the Frozen transitions
(launch and run-end writes) and the death screen; *paused* = Menu.

| Context | Shown | Hidden | Modified | Transition in |
|---|---|---|---|---|
| **Out, calm** (exploration) | E1 to E3, E5, E7; E4, E10, E12 only while within their idle time | E6, E9, E13 to E18 | — | Run scene loaded, first tick: the hint strip shows for `hint_fade_s`, pack box and hotbar for their idle times (all "news" at arrival) |
| **Out, working** (drilling, picking up) | + E8 (prompt, arc), E4 (on each piece), E9 (refusals) | — | Worth pops per piece | Same frame as the target / change |
| **Out, threatened** ("combat") | + E13 per hit, E14 when Low, E6 rank 1 on a rise | — | Ring magenta/segmented when oxygen Low; pack box held visible while oxygen Low | Same frame as Damaged / HunterRose; no slide on danger except the notice line's 0.2 s |
| **Out, oxygen Low** | + E4 held shown | — | E1 Low state | On entering Low; re-raised on every entry |
| **Out, oxygen Empty** | + E15 | — | E1 Empty state | On Empty |
| **Pack open** (Run Pack context, not modal) | E1 to E3, E4 (shown, no drop line), E5, E6, E9, E12 (always), E13, E14, the Run Pack panel in the lower half | E7, E8, E10 | — | Open Pack (Tab); panel opens 0.12 s (Home HUD Game Feel) |
| **Frozen** (Launching / Ending writes) | E5, E16, E17 (in Z0) | Everything else | — | Session & Authority's frozen flag; open panel closes |
| **Menu** (solo pause) | The whole HUD, dimmed under the menu's slate | — | HUD clock suspended: no timer expires, no fade advances | Pause; the world dim element moves under the menu (ADR-0009 D1) |
| **Dead** | E18; drained E5 | Everything else after the drain | Whole HUD drains to grey over 1.0 s | Died, same frame |
| **Cutscene / dialogue** | n/a in the MVP | — | — | — |
| **Before first look** | "Click or press any key to look" (centre, value size) over the Out layout | E8 | — | Until the cursor is first captured (Input R11) |

### State and variant table

| State / variant | Trigger | What changes |
|---|---|---|
| Default | Out, nothing new | Ring, forecast, crosshair only |
| Low oxygen | `share ≤ 0.40` | Ring magenta + segments + triangle + ≤ 2 Hz pulse; tone once; pack box pinned visible |
| Low health | `hp ≤ low_hp` (45) | Edges grey/blur by F3; crack line; heartbeat (Audio R3) |
| Both low | Both | Both sets; ring triangle and crack are different shapes |
| No canister | count 0 | Greyed icon, "× 0", key; no preview arc |
| Tank full / Refilling | share 1 or in use | No preview arc |
| Pack full | 16 / 16 | Outline pulse once, "Pack full", thud |
| Pack empty | 0 / 16 | "0", 16 empty outlines, no drop line |
| Storm On the way | Storms F4 | Glyph magenta + triangle; rank-1 notice; Storms' cue |
| Storm Passed | `playTimeMs ≥ nextStormAtMs` | Countdown replaced by "Storm hit home, Strong: see on return" |
| No target | Nothing in reach | No prompt |
| Toggle latched | Sprint / Use Tool toggled | Marker + word by the hotbar |
| UI scale 2.0 at 1280 × 720 | Setting (VS) | Corners keep their anchors; hotbar spacing shrinks first; notice line wraps to two lines; nothing overlaps the crosshair (Run HUD AC 12) |

---

## Information Hierarchy

| Element | Tier | Reason | If hidden, carried by |
|---|---|---|---|
| E1 Oxygen ring | MUST KEEP | The run's clock (art bible decision 2026-11-26) | — (never hidden while playing) |
| E2 Health arc | MUST KEEP | The second clock (Run HUD R2) | — |
| E3 Canister block | MUST KEEP | The only lever on the clock; part of the ring widget | — |
| E5 Forecast | MUST KEEP | News from home (art bible decision 2026-11-27) | — |
| E13 Hit chevrons | MUST KEEP | Pillar 2: every hit points to its source | Hit sound (directional) |
| E14 / E15 Edges | MUST KEEP | Danger state; post effects cost no HUD area | Heartbeat (Audio R3), choke sound |
| E7 Crosshair | MUST KEEP (Out) | Targeting | — |
| E8 Prompt | SHOULD KEEP | Reading a seam is the bet (Mining R2) | Cream rim on the target (world) |
| E6 Notice line | SHOULD KEEP | Rank 1 is danger news | Rank 1: owners' sounds, light dim (hunter), forecast glyph (storm) |
| E4 Pack box | CAN HIDE (idle) | Art bible fade decision | Worth on the next change; Run Pack panel on demand; pack glow (co-op later) |
| E10 Hotbar | CAN HIDE (idle) | Run HUD decision 3 | The tool in hand (world) |
| E9 Feedback line | CAN HIDE (expires) | Answers the last press | The owner's sound |
| E11 Toggle markers | SHOULD KEEP while latched | State the player set (accessibility) | — |
| E12 Hint strip | CAN HIDE (fades) | Keys learnt quickly | Prompts show their keys |
| E16, E17 | MUST KEEP when raised | Never ignore a press (Home HUD Game Feel) | — |
| Minimap, compass, stir meter, hunter counter, run clock, enemy markers | ALWAYS HIDE | Run HUD R1 | Beacon, light, sound, the forecast as the only clock beyond oxygen |

**Drop order when a state would exceed the budget** (UI scale 2.0 at 720p is
the only realistic case): E12 hint strip first, then E10 hotbar spacing
shrinks (then fades early), then E6 wraps to two lines. MUST KEEP elements are
never dropped.

---

## Visual Budget

| Constraint | Limit | Measurement | Estimate (1080p, scale 1) | Status |
|---|---|---|---|---|
| Elements visible at rest | 3 (E1–E3 as one widget, E5, E7) | Count of non-faded elements, idle 10 s | 3 | Holds by design |
| Max simultaneous element groups | 10 (chevrons count as one group) | Count in the worst Out frame | 10: Z0, E5, E6, E7, E8, E9, E4, E10, E11, E13 (E12 faded) | To verify |
| HUD share of screen, at rest | ≤ 2.5% | Pixel area of visible HUD elements / screen | ≈ 1.6% (Z0 ≈ 0.95%, E5 ≈ 0.6%) | To verify |
| HUD share, everything shown | ≤ 8% | Same, worst Out frame | ≈ 6.5% | To verify |
| HUD share, everything shown, scale 2.0 | ≤ 26% | Same at 1280 × 720, scale 2.0 | ≈ 26% (area × 4) | To verify; drop order applies |
| Centre zone (middle 40% × 40%) | Only E7, E8, E9, drilling arc, busy cue | Element positions | 4 elements, ≤ 5% of the centre zone | To verify |
| Text contrast | ≥ 4.5:1 on the backing, at default backing opacity over the brightest ground (sunlit Chalk Stone) | Measured on a capture | Cream on slate 14.5:1; amber 8.7:1; magenta text 4.7:1; Haze Sky 11.0:1 (on solid slate) | Computed; verify on capture |
| Backing opacity | Default ≥ 0.80 (HD7); 1.0 with Solid HUD backing | USS value | At 0.80 over sunlit rock cream keeps ≈ 5.8:1; at 0.65 it falls to ≈ 4.0:1 (fails) | Provisional, art director |
| Minimum text | 16 px at 1080p and scale 1 (CI on `design_px`) | CI | Labels 16, values 22, worth 32 | Fixed |
| Minimum icon | 24 px at 1080p (canister icon, hotbar icons inside 56 px slots) | Capture | ≥ 24 | To verify |
| Main thread | ≤ 0.5 ms per frame, Pack open, the Deep | Profiler, reference machine (ADR-0007) | — | To verify (Run HUD AC 14) |
| GC | 0 B on frames with no displayed text change | ProfilerRecorder (ADR-0009 D6) | — | To verify |

---

## Feedback & Notification Systems

| Type | Trigger (owner) | Position | Duration | Max shown | Priority | Queue behaviour |
|---|---|---|---|---|---|---|
| Rank-1 notice: hunter rise | HunterRose (Hunter Escalation R3) | E6 | `t_card` (3 s+) | 1 | 1 | Replaces a showing rank 2–3 at once (dropped, not queued); behind another rank 1 it waits in order; **never goes stale** |
| Rank-1 notice: storm On the way | Storms R4 | E6 | `t_card` | 1 | 1 | As above |
| Rank-2 notice: Unstuck, recovery refusal | Player Controller R9; Run Flow | E6 | `t_card` | 1 | 2 | Waits; dropped after `notice_stale_s` (6 s) waiting |
| Rank-3 notice: zone name | Asteroid World | E6 | `t_card` | 1 | 3 | Waits; stale after 6 s; once per zone per run |
| Queue limit | — | — | — | `notice_queue_max` (3) waiting in one queue, ordered by rank then arrival (publish order within a tick) | — | Full: drop the oldest waiting of the largest rank number, never the one showing; a new notice of lower priority than all waiting is the one dropped (Run HUD F4) |
| Feedback line | Owners' refusals and hints | E9 | `t_msg` 1.5–5 s | 1 | (by recency) | Newest replaces at once; same text within 1 s merges (timer restarts); never queued |
| Pack full | Pack (16 / 16) | E4 outline + E9 | 0.2 s pulse; line `t_msg` | 1 | Hint | Not queued; repeats on each blocked piece (merged within 1 s) |
| Worth pop | Pack change list | E4 | 0.2 s | 1 per piece | — | Never queued; each piece pops in its frame |
| Hit chevron | Damaged with source | E13 | `hit_cue_s` 0.6 s | One per source, uncapped | Danger | Never queued; same source refreshes |
| Busy cue | Input busy | Centre | ≥ 1.5 s | 1 | — | Restarts, never stacks |
| Death | Died | E18 | 3–12 s | 1 | Overrides all | Clears the notice queue and the feedback line; chevrons end with the drain |

**Held during danger?** Nothing is held back: the MVP has no combat mode, and
rank ordering already makes danger pre-empt. **Held under the pause menu:**
every timer (HUD clock suspended), so nothing expires unseen (Home HUD R15.1).
**Never queued:** feedback line, chevrons, pops, busy cue, death.

**Reading time (accessibility A2, decided here, HD2):** feedback lines and
notices keep Home HUD F2's 1.5 s to 5 s, below the template's 5 s, because
(1) every rank-1 notice also changes a persistent cue (the forecast glyph stays
magenta; the hunter's light dim stays), (2) feedback lines answer a press and
re-appear on the next press, and (3) captions (Alpha) repeat warnings. Recorded
for the designer to confirm; raising `notice_min_s` to 5 (range allows 6) is
the alternative.

---

## Platform Adaptation

| Aspect | PC (only MVP target) |
|---|---|
| Resolutions | 1280 × 720 to 3840 × 2160; every size by F1 (`screen_h / 1080` × UI scale), so the HUD is the same physical size at every height |
| Aspect ratios | 16:9 reference. 16:10: more vertical room, no change. 21:9 and wider: corners anchor to the full safe area (ADR-0009 `SafeAreaRoot`); chevrons follow the ellipse of the full screen. Eye travel to the corners on ultrawide is Open Question H5 |
| Safe area | `Screen.safeArea` (normally the whole window on Windows) + 32 design px margin |
| Windowed / resize | Layout re-applies on resize (U5); the window's minimum size is 1280 × 720 equivalent |
| Input | Keyboard and mouse. All key labels are the player's bindings by keyboard layout (Input R6), refreshed on rebind. No HUD element is interactive by pointer except the Run Pack panel (separate spec) |
| Gamepad | MVP: none drives UI (Input R10). Alpha: prompt and hint glyphs follow the last device (A&O UI 4); layout unchanged |
| Touch | None |
| Steam Deck / handheld | Not a target; no adaptation |

---

## Accessibility

Committed tier: **Standard with seven Comprehensive features elevated**, met at
Alpha, with stated MVP and Vertical Slice floors
(`design/accessibility-requirements.md`; tier awaiting the designer's
confirmation, its A1). This HUD meets the **MVP floor** on its own and leaves
hooks for the rest:

| Check | How this HUD meets it | Milestone |
|---|---|---|
| Never colour alone | Oxygen Low: segments + triangle + pulse + tone; health: arc length in bite segments + edges (blur, not hue) + crack shape; chevron: shape + position; forecast: triangle added + pips + word; equipped slot: outline weight + raise; tier: ◆ marks; ore vs other in the pack: solid vs hollow; preview: outline vs fill; toggles: icon + word | MVP |
| Text size | 16 / 22 / 32 design px, F1, CI floor; UI scale 1.0 (MVP) to 2.0 (VS) without overlap (AC8) | MVP / VS |
| Contrast | All text on slate backing ≥ 0.80 opacity (≥ 4.5:1 over sunlit rock); Solid HUD backing makes it 1.0 (Alpha) | MVP / Alpha |
| Flashing | No HUD pulse above 2 Hz (ring, triangle, saving dots, stir reserve); one-shot pulses are single 0.2 s scale changes, not flashes; the death drain is a 1.0 s fade | MVP |
| Reduce motion | Removes notice slides, worth bounce (size step kept), pulses become steady state markers (Low ring stays segmented with its triangle, unpulsed), chevron fade-out becomes a cut; the camera kick goes; **every state still shows** (ADR-0009 D10). Edges and drain unchanged (they do not move) | MVP |
| Focus order | The run HUD has **no focusable element**; keyboard focus exists only in the Run Pack panel and the pause menu (their specs). The death screen is dismissed by Confirm, Interact or Click, not by focus | MVP |
| Bound keys | Every prompt, hint, canister block and drop line shows the live binding | MVP |
| Captions | Z9 reserved; warnings (oxygen low, hit with direction, hunter rise, storm, pack full, death) are captioned by A&O R4 | Alpha |
| Screen reader | Out of scope for the HUD (A&O R11: menus only); the death screen's cause and "Lost:" list, the Unstuck notice are read (accessibility doc, Known Intentional Limitations) | Alpha |
| Repositioning | Not offered (accessibility doc: Known Intentional Limitation) | — |
| Visual for every critical sound | Every warning in the Gameplay-Critical SFX Audit has a HUD or world cue here (E1, E4, E6, E13, E14, E18); the heartbeat is in Audio R3 (C8 resolved) | MVP |

---

## Tuning Knobs

**Player settings that act on this HUD** (owned by Menus & Settings /
Accessibility & Options; applied here):

| Setting | Range | Default | Milestone | Effect here |
|---|---|---|---|---|
| UI scale | 1.0 to 2.0 | 1.0 | VS (fixed 1.0 in MVP) | Every element and text (F1) |
| Reduce motion | on / off | off | MVP | As in Accessibility |
| Solid HUD backing | on / off | off | Alpha | Backing opacity 1.0 |
| Crosshair style | small / large / large with ring | small | Alpha | E7 |
| Captions, caption size | on/off; 1.0 to 2.0 | off; 1.0 | Alpha | Z9 |
| Show guidance | on / off | on | VS | "Next:" line, tip card |

No per-element show/hide and no HUD opacity slider: the two clocks may never
be hidden (Run HUD R2), and the fades already remove everything else.

**Designer knobs** (data, pointed to, not duplicated): `tuning.run_hud`
(`chevron_inset` 0.85, `edge_floor` 0.25, `edge_max` 0.7, `notice_stale_s` 6,
`run_pack_idle_s` 6, `hotbar_idle_s` 4); `tuning.home_hud` (`design_px` 16 /
22 / 32, `msg_*`, `notice_min_s` 3, `notice_queue_max` 3, `fade_s` 0.5,
`hint_fade_s` 6, `busy_show_s` 1.5); `hit_cue_s` 0.6 (Health & Damage);
`oxygen_low` 0.40, `canister_refill` 0.45 (Oxygen); `death_drain_s` 1.0 (VFL);
`death_screen_min_s` 3, `death_screen_max_s` 12 (Run Flow).

**Look values introduced by this spec** (**provisional; owner: art director**,
decided 2026-12-01 by the designer; USS theme, not catalog knobs, until the art director confirms them
at the first HUD build; HD7): safe margin 32;
ring Ø 96 / strokes 10 and 6; slot 56; chevron 40 × 28; backing opacity 0.80;
worth pop 1.12 over 0.2 s; Low pulse ≤ 2 Hz between opacity 1.0 and 0.7.

---

## Acceptance Criteria

These are the spec's own checks; the GDD ACs (Run HUD AC 1 to 19) still apply
and are not repeated. Each is verifiable from this document alone. Evidence
screenshots go to `production/qa/evidence/`.

- [ ] **AC1 Rest state.** On a run at 1920 × 1080, scale 1, after 10 s with no
  input and oxygen above 0.40: only the ring (with health arc and canister
  block) bottom left, the forecast top centre and the crosshair are visible;
  no minimap, compass, stir meter, hunter counter, run clock or enemy marker
  exists anywhere. Retained screenshot.
- [ ] **AC2 Safe margins.** Every HUD element's bounding box lies at least 32
  px (× `screen_h / 1080` × UI scale) inside the safe area at 1280 × 720,
  1920 × 1080, 2560 × 1440 and 3440 × 1440.
- [ ] **AC3 Contexts.** In each context of the HUD States table (Out calm,
  Pack open, Frozen, Menu, Dead), the shown and hidden elements match the
  table; in Pack open the ring and forecast are visible and the crosshair is
  not; in Frozen "Saving…" shows bottom left where the ring was.
- [ ] **AC4 Budget at rest and at worst.** On captures at 1080p scale 1, the
  visible HUD covers at most 2.5% of the screen at rest, and at most 8% in a
  frame with pack box, hotbar, prompt, feedback line, notice line and one
  chevron all showing.
- [ ] **AC5 Centre zone.** In the worst Out frame, only the crosshair, prompt,
  drilling arc and feedback line lie inside the middle 40% × 40% of the screen.
- [ ] **AC6 Colour-independence.** With a greyscale filter applied to captures
  of: oxygen Low, health Low, a hit from behind-left, storm On the way, a
  full pack, the equipped slot, an empty canister block and a latched Sprint,
  each state is still identifiable (segments/triangle, crack/edges, chevron
  position, triangle/pips/word, outline pulse/"Pack full", outline weight,
  "× 0", the word "Sprint").
- [ ] **AC7 Reduce motion.** With Reduce motion on, a hit, a rise notice, a
  worth change and oxygen entering Low each still show their state (chevron,
  notice text, new number, segmented magenta ring with triangle) with no
  slide, bounce, pulse or camera kick.
- [ ] **AC8 Scale 2.0.** At 1280 × 720, UI scale 2.0, with every Out element
  shown, no element overlaps another or the crosshair, the hint strip is the
  first thing dropped, and the notice line wraps to two lines. Retained
  screenshot (VS).
- [ ] **AC9 Notice queueing.** With "The Ridge" (rank 3) showing, a hunter
  rise replaces it in the same frame; a storm On the way arriving 0.5 s later
  waits and shows when the rise's `t_card` ends; a rank-3 zone name that has
  waited more than 6 s is never shown.
- [ ] **AC10 Feedback merge.** "Too far" raised twice 0.5 s apart shows once
  with its timer restarted; "No room" raised then replaces it at once.
- [ ] **AC11 Contrast.** On a capture over the sunlit landing area, every HUD
  text's measured contrast against its backing pixels is at least 4.5:1, and
  the crosshair's fill or outline at least 3:1.
- [ ] **AC12 Pulse rate.** No HUD element changes luminance by more than 10%
  at a rate above 2 Hz in a 10 s capture of oxygen Low plus a Saving cycle.
- [ ] **AC13 Pause.** With a notice showing and the pack box mid-fade, opening
  the pause menu for 30 s and closing it resumes both exactly where they
  were.
- [ ] **AC14 Death.** On Died, HUD saturation is 1.0 in that frame and 0 from
  1.0 s; the death screen shows the cause and "Lost:" list in grey, no amber;
  the dismiss hint appears at 3 s and not before. Retained screenshot at
  1.0 s.
- [ ] **AC15 Bound keys.** After rebinding Interact to F (VS), the exit prompt
  reads "F  Leave with [worth]", the pick-up prompt "F  Pick up …" and the
  hint strip shows F, in the frame after the rebind.

---

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| H1 | Specs still needed: **home layout** (retrofit this file: Home HUD R1 preview line, statements, build bar, home save status), `run-pack-panel.md`, `stash-panel.md`, `workbench-panel.md`, `home-pack-and-repair.md`, `build-mode.md`, the launch prompt, the pause menu, and the run-end/extraction summary (Run Flow OQ2) | ux-designer | Before epics for each |
| H2 | No `design/player-journey.md`. Author it from `.claude/docs/templates/player-journey.md` so arrival state and critical moments are sourced, not inferred from the concept | designer, ux-designer | Before `/gate-check production` |
| H3 | Pattern names used here (Interaction Prompt, Feedback Line, Notice Queue run form, Idle Fade, Toggle Marker, Busy Cue, Bound-Key Label, Reduce-Motion Substitution, Panel Frame) must match `design/ux/interaction-patterns.md`, written in parallel; reconcile at `/ux-review` | ux-designer | `/ux-review hud` |
| H4 | **Decided 2026-12-01 by the designer (closed for the MVP):** Oxygen OQ9 (walk-home mark on the ring), Storms OQ10 (frozen preview line on the run), Health & Damage OQ7 ("one hunter bite" line on the arc): **not added in the MVP** (HD9; the three GDD questions marked decided); each adds to the four-element screen and the first two need new published data. Revisit with Milestone B playtest evidence | game-designer, ux-designer | First Milestone B playtest; H&D OQ7 before the VS playtest |
| H5 | Ultrawide (21:9+): keep corners at the screen edges, or clamp the HUD to a centred 16:9 region to shorten eye travel to the ring? | ux-designer, art-director | First HUD build |
| H6 | All look values (HD7), provisional, owner art director (designer, 2026-12-01), to be confirmed by the art director on the first HUD capture; the art bible's colourblind pairs are still unsimulated (its Section 4) | art-director | First HUD build |
| H7 | Run HUD OQ3 / Perception OQ1: S1 is reserved, not built | game-designer | First Milestone B playtest |

### Conflicts found (GDDs and ADRs not edited; for each owner)

| # | Conflict | Docs | This spec follows | Suggested owner |
|---|---|---|---|---|
| C1 | **Resolved 2026-12-01 (designer):** Run HUD R3 wins; Pack R8, UI Requirements and ACs 26, 47 updated; this spec now shows at risk all run. At risk: Run HUD R3 says it "sits under it, on the box all run"; Pack R8's 2026-11-29 presentation rule shows it only while it differs from worth | run-hud.md, pack.md | Run HUD R3 (designer) | Done |
| C2 | **Resolved 2026-12-01 (designer):** Pack now cites R3. Pack Visual/Audio says "Run HUD owns the full cue at 16 / 16, R11"; Run HUD has no R11 (it is R3) | pack.md | R3 | Pack |
| C3 | **Resolved 2026-12-01 (designer):** art bible Section 7 minimally synced to Storms R4 and Run HUD (noted there). Art bible Section 7: on the way the icon "changes to the warning triangle" and "Storm on the way" slides in *beside* it; Storms R4 / Run HUD R1, R4: triangle *added* to the glyph and the notice "Storm at home in m:ss, Strong" on the notice line *under* it | art-bible.md, storms.md, run-hud.md | Storms R4 / Run HUD | art-director (art bible revision) |
| C4 | **Resolved 2026-12-01 (designer):** art bible names the health arc, hotbar, hint strip and notice line (minimal sync). Art bible Section 7's four elements omit the health arc (Run HUD OQ2), the hotbar and the notice line, and call the forecast "the only HUD element at the top"; the notice line and the later-tier boss bar and security level also sit at the top | art-bible.md, run-hud.md, melee-combat-and-bosses.md, stealth-and-guard-ai.md | Run HUD | art-director |
| C5 | **Resolved 2026-12-01 (designer):** Run HUD R1 places it bottom centre above the hotbar. The hint strip on runs is required (Input UI 1, Run HUD UI 4) but Run HUD R1 does not place it; at home it is bottom left, which the ring holds on a run | run-hud.md, input.md, home-hud-and-panels.md | Bottom centre above the hotbar (HD1) | Run HUD (add to R1) |
| C6 | **Resolved 2026-12-01 (designer):** Run HUD R2 now hides the ring only while Frozen (the spec's recommendation). Run HUD R2 says the ring is always visible on a run and nothing hides it; Run HUD's States table shows only the forecast, "Saving…" and the busy cue in Frozen | run-hud.md | States table (ring hidden in Frozen, nothing to play) | Run HUD (scope R2 to Out and Pack open) |
| C7 | **Resolved 2026-12-01 (designer):** Run HUD R4 uses "Unstuck: moved to a safe spot", F2 timing. Unstuck wording: Player Controller "Unstuck: moved to a safe spot", shown 3 s; Run HUD R4 "Unstuck", F2 timing (3 s at defaults either way) | player-controller.md, run-hud.md | Player Controller's text, F2 timing | Run HUD |
| C8 | **Resolved 2026-12-01 (designer):** heartbeat added to Audio R3 (Audio owns the sound; Health & Damage and Run HUD the trigger). Heartbeat named as a low-health cue (Health & Damage, Run HUD Visual/Audio) but absent from Audio's tables (accessibility X1) | health-and-damage.md, run-hud.md, audio.md | Listed as pending | Audio / Health & Damage |
| C9 | **Resolved 2026-12-01 (designer):** assigned to ADR-0012's `RunScreenFxFeature` by a one-line note in its D6 (no other ADR change); HD6 revised. The helmet crack line had no implementer: ADR-0012 D6 draws the edges only and ADR-0009 D9 does not list it | run-hud.md, ADR-0009, ADR-0012 | A UI Toolkit L0 element (HD6) | technical-director (ADR-0009 note) |
| C10 | **Resolved 2026-12-01 (designer):** First-Run Guidance puts the run tip card above the ring (Z8); A&O's caption placement already matches Z9. First-Run Guidance puts the tip card "lower left above the hint strip" and A&O puts captions "above the hint strip"; on a run the lower left is the ring | first-run-guidance.md, accessibility-and-options.md | Tip card Z8 above the ring; captions Z9 | First-Run Guidance |
| C11 | **Resolved 2026-12-01 (designer):** Pack's line now says no option lengthens it (A2 kept). Pack UI says hint durations "Accessibility & Options may lengthen"; A&O has no message-time option | pack.md, accessibility-and-options.md | F2 times only | Pack or A&O |
| C12 | **Already resolved:** Tools & Gear UI Requirements notes the fade; Run HUD OQ1 closed. Tools & Gear's hotbar UI line vs Run HUD's fade (Run HUD OQ1, carried) | tools-and-gear.md | Fade | Tools & Gear |

### Decisions taken on the designer's behalf (2026-12-01, standing approval)

- **HD1** Hint strip on runs at bottom centre, directly above the hotbar (over bottom left above the ring, or top left).
- **HD2** Accessibility A2: keep Home HUD F2's 1.5 to 5 s for lines and notices (persistent cues and captions back them up); *confirmed by the designer 2026-12-01*.
- **HD3** Canister preview drawn as a hollow outline arc from the fill's end to the mark (over a single tick).
- **HD4** "Saving…" during Frozen sits in the ring's slot, bottom left, as at home.
- **HD5** Toggle markers stay visible while a toggle is latched, even when the hotbar has faded.
- **HD6** The helmet crack line is shown from entering Low. *Revised 2026-12-01 by the designer: drawn by ADR-0012's `RunScreenFxFeature` (its D6 note), not a UI Toolkit element.*
- **HD7** Provisional look values (sizes, margins, backing opacity 0.80, pop and pulse) for the art director to confirm. *Confirmed by the designer 2026-12-01: provisional, owner art director.*
- **HD8** The death screen shows a dismiss hint with the bound key once `death_screen_min_s` has passed. *Confirmed by the designer 2026-12-01.*
- **HD9** No walk-home mark, frozen preview line or hunter-bite line in the MVP (Oxygen OQ9, Storms OQ10, H&D OQ7). *Confirmed by the designer 2026-12-01.*
- **HD10** Sections authored in one pass and written once, without per-section approval prompts, under the standing approval.

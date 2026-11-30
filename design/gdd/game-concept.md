# Game Concept: Star Haul

*Created: 2026-11-26*
*Status: Draft*

*"Star Haul" is a working title.*

---

## Elevator Pitch

> It's a first-person co-op extraction game where you fly out from your
> homestead into a bright, sunlit solar system, grab everything you can carry,
> and try to get home alive, because whatever you're holding when you die stays
> there.

---

## Core Identity

| Aspect | Detail |
| ---- | ---- |
| **Genre** | First-person extraction game with farming, crafting and base building |
| **Platform** | PC (Steam / Epic) |
| **Target Audience** | Achievers who love deep progression and risk; see Target Player Profile |
| **Player Count** | Co-op against the world (players vs AI only). Fully playable solo. Crew size: open question |
| **Session Length** | 30 to 120 minutes; one run is 10 to 45+ minutes depending on the trade |
| **Monetization** | None yet (hobby project) |
| **Estimated Scope** | Large (estimate: 4 to 6+ years, solo, for the full vision; each tier below is a finished game on its own) |
| **Comparable Titles** | Escape from Tarkov, Dark and Darker, Astroneer. Sales and audience size: not researched |

---

## Core Fantasy

You are the space scavenger who always pushes one room further than is
sensible, and gets rich doing it.

The emotional promise is risk paying off: the hard boss finally going down, the
airlock closing behind you with a full pack. Wealth here is earned under
pressure and then lived in. You walk through it at home.

**In the designer's words:** "a first person colorful space world with farming,
crafting and building houses, taking a spaceship to various moons planets and
asteroids"; "possible to stay on your home planet or home space station the
whole game just crafting and farming but encouraged to venture to the planets
higher risk higher reward"; "a game that does it all"; "feeling like im getting
rich".

---

## Unique Hook

It's like a hardcore extraction game, **and also** every destination is a
different trade: asteroids are mining runs, moons are stealth heists, planets
are melee extraction runs with bosses. All three pay into one stash, one
crafting economy and one home you build yourself.

The alternative considered was a single run type with more depth. It was
rejected because the three trades are the designer's core idea; the scope cost
is handled by building one trade at a time (Pillar 4).

---

## Player Experience Analysis (MDA Framework)

### Target Aesthetics (What the player FEELS)

| Aesthetic | Priority | How We Deliver It |
| ---- | ---- | ---- |
| **Challenge** (obstacle course, mastery) | 1 | Extract-or-lose stakes, bosses, guard routes and hazards that are learned |
| **Fantasy** (make-believe, role-playing) | 2 | The scavenger getting rich; a homestead in space |
| **Discovery** (exploration, secrets) | 3 | New destinations unlocked by the ship; routes, seams and secrets on each |
| **Expression** (self-expression, creativity) | 4 | Building and arranging the home; choosing a trade and a loadout |
| **Fellowship** (social connection) | 5 | Co-op crews sharing risk and haul; showing friends your home |
| **Sensation** (sensory pleasure) | 6 | Loot that glows against a pastel world; weighty melee hits |
| **Submission** (relaxation, comfort zone) | 7 | Farming and crafting at home between runs, with no timers |
| **Narrative** (drama, story arc) | N/A | No story campaign; stories are the runs players tell each other |

### Key Dynamics (Emergent player behaviors)

- Players debate "one more room or leave now" on every run, alone and aloud with their crew.
- Players scout before committing: watching patrols, reading a boss, checking a seam.
- Players plan runs around a home goal ("two more of these and I can build the forge").
- Players specialise in a trade, then cross over because another trade holds a material they need.
- From Farming onward (after the first game), stay-home players supply crews with food, gear and tools, and process what crews bring back.

### Core Mechanics (Systems we build)

1. **Extraction runs:** a limited pack, exits, and loss of everything carried on death. A failed run never touches what is stored at home; only a storm can, and only a stash that is not under a roof.
2. **Three trades:** asteroid mining, moon stealth heists, planet melee combat with bosses.
3. **Home:** a small valley on a planet where the player builds freely (foundations, walls, floors, ceilings, roofs, stairs) and sets up workbenches. The valley offers only rocks and sticks; everything better comes back from runs. Storms are forecast and damage or destroy what is not built to withstand them; the stash is safe only under a roof. Farming comes later.
4. **Progression:** gear tiers crafted from run materials; ship upgrades that unlock further, more dangerous destinations.
5. **Co-op:** host-authoritative crews against AI.

---

## Player Motivation Profile

### Primary Psychological Needs Served

| Need | How This Game Satisfies It | Strength |
| ---- | ---- | ---- |
| **Autonomy** (freedom, meaningful choice) | The player chooses the trade, the stake, when to leave, and whether to run at all | Core |
| **Competence** (mastery, skill growth) | Guard routes, boss patterns and ore seams are learned; a veteran clears what a beginner can't | Core |
| **Relatedness** (connection, belonging) | Co-op crews share risk and haul; the home is something to show | Supporting |

### Player Type Appeal (Bartle Taxonomy)

- [x] **Achievers** (goal completion, collection, progression) — How: the stash, gear tiers, the boss ladder, a visibly richer home. Primary.
- [x] **Explorers** (discovery, understanding systems, finding secrets) — How: new destinations, learning each one's routes and secrets. Secondary.
- [x] **Socializers** (relationships, cooperation, community) — How: co-op crews; supplying friends from home. Secondary.
- [ ] **Killers/Competitors** (domination, PvP, leaderboards) — Not served. There is no player-versus-player play.

Creators (Quantic Foundry's Creativity motive) are a secondary audience through
home building.

**Not for:** players who want player-versus-player competition, a written story
to follow, a purely cozy game with nothing to lose, or slow turn-based strategy.

### Flow State Design

- **Onboarding curve**: the game starts in the valley home: gather rocks and sticks, build a first shelter and a workbench, craft a hammer and a basic drill, and see the first storm forecast with time to prepare. The first run is then a short asteroid mining trip with one tool and one hazard, which teaches the run in miniature: fill the pack, watch the danger rise, get out.
- **Difficulty scaling**: the player sets it. Further destinations and deeper areas are more dangerous and richer; nothing forces the step up.
- **Feedback clarity**: wealth is visible. The pack brightens with loot, the stash fills, the home grows.
- **Recovery from failure**: death costs what was carried (the pack, the drill and any other carried gear; in the MVP, only the hammer if it was taken on the run; suits and other gear arrive with Tier 1a's gear tiers) and nothing else. The stash and home are untouched, so a new run can start at once with a spare or newly made drill. Failure stings (Pillar 3) but never ends a save. A storm is the one thing that can cost the player at home: it damages what was not built for it, and a stash that is not under a roof loses its contents. What backs "never ends a save": rocks and sticks always come back in the valley, so the valley can never be used up. From an empty pack, an empty stash and a flattened home, bare hands plus rocks and sticks can always reach a workbench, a hammer, a basic drill, everything a run needs to launch, and at least one repair of a rock-and-stick shelter. The target for that rebuild is well under the 50-minute minimum storm interval (suggested: 10 minutes or less). Owners: Home Valley (rocks and sticks coming back), Gathering and Crafting (the rebuild path and its time). Even after losing the tools, the home and the stash together, the player can always start again.

---

## Core Loop

### Moment-to-Moment (30 seconds)

In the first game, on the asteroid: you move carefully across the rock, watching
your oxygen and listening for creatures. You find a seam and read what it is
worth, then decide whether to drill it. Drilling takes a few seconds and makes
noise that carries, so every seam is a small bet: ore into the pack against
oxygen spent and the chance of waking something nearby. There are no weapons.

The feel is **tense and deliberate**. It satisfies on its own because every
action has a visible cost and a readable result: drilling is loud, oxygen only
goes down, a full pack has no room for the better seam you find next.

In the full game the same beat carries over to the other trades: opening a
container in a guarded room on a moon heist, or a few committed swings, blocks
and dodges in a planet fight.

### Short-Term (5-15 minutes)

Scout, drill, reassess. Each cycle ends on the same choice: push deeper for
richer seams, or walk back to the ship with what you have. The pack fills while
oxygen drains and hunters rise the longer you stay, so pressure rises with the
value carried. A storm alert can arrive during the run; it tells you what is
coming at home, but it never forces you to leave. "One more seam" lives here
("one more room" in the full game).

### Session-Level (30-120 minutes)

In the first game: check the storm forecast → gather rocks and sticks, build,
repair with the hammer and craft at the workbenches → launch a run to the
asteroid (the forecast is shown before launch) → the run, with a notification if
a storm is on the way → extract or die → unpack into the stash, craft, build
stronger pieces from what the run brought back, prepare for the next storm →
pick the next run.

In the full game the same loop widens: pack food from the farm, pick a
destination and a trade, fly out, and sell what comes back.

| Trade | Destination | Run length | Character |
| ---- | ---- | ---- | ---- |
| Mining | Asteroids | 10 to 15 minutes | Quick material runs you can chain; the risk is staying for one more seam |
| Heists | Moons | 20 to 30 minutes | Slow, careful stealth |
| Extraction | Planets | 30 to 45+ minutes | Big maps, melee fights and a boss; highest stakes, biggest haul |

The natural stopping point is at home after unpacking. The reason to come back
is a crop that will be ready, a recipe one part short, or a boss you now have
the gear to try.

### Long-Term Progression

Wealth grows along four tracks:

1. **Stash and money**
2. **Gear tier**, crafted from run materials
3. **Home**: workshops, farm plots and the house itself, which unlock recipes and storage
4. **Ship**, which unlocks further and more dangerous destinations

The long-term goal is the richest home and the hardest bosses beaten. In the
first game, home spends what runs earn: the valley gives only rocks and sticks,
and everything better comes from runs. Once Farming arrives, after the first
game, staying home becomes a slower, safe income inside the same economy:
farming and crafting make the food, gear and tools that runs use, and process
what runs bring back.

### Retention Hooks

- **Curiosity**: destinations the ship can't reach yet; deeper areas and bosses not yet seen
- **Investment**: a stash and a home built from survived runs
- **Social**: a crew to run with; friends to supply and show the home to
- **Mastery**: routes, patterns and seams to learn; harder destinations to clear

---

## Game Pillars

### Pillar 1: The haul is the heartbeat
Every system exists to make loot more desirable or getting it home more tense.
Home is part of this: farming and crafting feed the haul.

*Design test*: Debating a feature that doesn't touch the haul or one that does,
this pillar picks the one that does.

### Pillar 2: Risk is a choice
The player always decides how much to stake. Danger is always readable and can
be scouted before it is lethal. Heists and bosses may keep secrets; a careful
player could always have seen it coming. Storms at home follow the same rule:
they are always forecast, with their strength shown and time to prepare.

*Design test*: Debating a surprise that kills an unwarned player or a danger
they could have seen coming, this pillar picks the visible danger.

### Pillar 3: Bright world, real stakes
It looks friendly and colourful; it plays seriously.

*Design test*: Debating softening a loss to match the art or keeping the sting,
this pillar picks the sting.

### Pillar 4: Three trades, one fortune
Stealth, melee and mining play differently but pay into the same stash, crafting
and home. A trade ships only when it plays well alone. Build order: mining,
then heists, then planets.

*Design test*: Debating a material only one trade uses or one that links two,
this pillar picks the link.

### Pillar 5: Home is the scoreboard
Wealth is something you see and walk through, not a number.

*Design test*: Debating a stat upgrade in a menu or a workshop you build and
stand in, this pillar picks the workshop.

### Anti-Pillars (What This Game Is NOT)

- **NOT player-versus-player raids**: they would turn chosen risk into imposed risk (Pillar 2) and multiply the build.
- **NOT busywork upkeep**: nothing at home decays by itself and nothing comes due (no dying crops, no bills). The one threat to the home is storms: always forecast, prepared for by building, and survivable by a home built for them (Pillars 2 and 5).
- **NOT a story campaign with fixed missions**: it would pull the game's centre away from the haul (Pillar 1).
- **NOT gear sold or granted outside play**: wealth must mean something (Pillars 1 and 3).
- **NOT timers that force a run**: no cooldowns, no waiting, and the player runs when they choose. A forecast storm sets a deadline for preparing the home, not for leaving it (Pillar 2).

---

## Visual Identity Anchor

**Direction: Cargo Is the Colour**

> **Updated 2026-11-26.** The look is now stylised realism, chosen by the
> designer after playing the prototype. `design/art/art-bible.md` Section 1 is
> the current word on the look; the rule and the three principles below are
> unchanged.

**Visual rule:** *The most saturated thing on screen is always something you
could carry home.*

Supporting principles:

1. **Loot owns saturation and gloss.** The world is smooth, matte and naturally coloured: textured rock in stone colours with a soft pastel cast, under real light and shadow; loot is the only faceted, glossy, fully saturated geometry, and rarity reads as saturation. *Design test*: debating a vivid environment prop or a muted one, pick the muted one, so loot keeps the eye.
2. **One hue means danger.** Hot magenta is reserved for threat and is used for nothing else. *Design test*: debating magenta for a decorative flower or a rare gem, the answer is no; pick another hue.
3. **Home brightens with wealth.** As the stash fills and the home is built, the home becomes the most colourful place in the game. *Design test*: debating showing wealth as a counter or as displayed, coloured objects, pick the objects.

**Colour philosophy:** brightness comes from value and lighting, not chroma. The
world is sunlit, matte and calm; desire is where the colour is. Tension rises as
the pack gets brighter.

**Trade-off accepted:** limiting environment saturation pulls slightly against
"bright" in Pillar 3. The alternatives considered were *Painted Tin* (a painted
toy world where worn bare metal marks danger; strongest identity, more work per
asset) and *Noon Shadows* (high-key, hard shadows, one hue per trade; depends on
lighting quality). Noon Shadows' per-trade hues (mining amber, heist teal, melee
coral) can be layered on later as accent lighting.

---

## Inspiration and References

| Reference | What We Take From It | What We Do Differently | Why It Matters |
| ---- | ---- | ---- | ---- |
| Escape from Tarkov | Extreme depth; the feeling of getting out with a good haul | No player-versus-player; a bright world; a home you build | The designer's defining thrill. Market validation: not researched |
| Dark and Darker | Depth; weighty melee combat in an extraction game | Co-op against AI only; melee is one trade of three | Shows melee and extraction fit together. Market validation: not researched |
| Astroneer | The colourful space look and mood | Real stakes and loss; an original look built on a loot-colour rule, not that game's style | Shows a friendly look can carry a space game. Market validation: not researched |
| Thief | Stealth heists: casing a place, staying unseen | Heists are runs with an extract-or-lose haul | The model for the moon trade |

**Explicitly avoided:** slow, turn-based strategy in the mould of Sid Meier's
Civilization.

**Non-game inspirations**: none named yet.

---

## Target Player Profile

| Attribute | Detail |
| ---- | ---- |
| **Age range** | Not researched |
| **Gaming experience** | Mid-core to hardcore |
| **Time availability** | Sessions of 30 minutes to 2 hours; a short mining run fits a spare quarter hour |
| **Platform preference** | PC |
| **Current games they play** | Escape from Tarkov, Dark and Darker, Astroneer |
| **What they're looking for** | Extraction tension and deep progression without other players hunting them, plus a home that shows what they've earned |
| **What would turn them away** | Loss that feels unfair or unreadable; home as chores; shallow progression; forced player-versus-player |

---

## Technical Considerations

| Consideration | Assessment |
| ---- | ---- |
| **Recommended Engine** | Unity 6.3 LTS (C#, URP), chosen with `/setup-engine`. The network model and save versioning are decided in ADR-0001 and ADR-0002; the built home and the storm clock are saved as decided in ADR-0003. Still to address in later tiers: very large worlds (a floating origin, plus map streaming) and runtime-rebuilt navigation around player-built structures |
| **Key Technical Challenges** | Co-op designed in from day one; networked first-person melee; stealth guard AI and boss AI under netcode; persistence of a player-built home; large planet maps |
| **Art Style** | 3D stylised realism: realistic light and textured surfaces on simplified, rounded shapes; facets reserved for ore. See `design/art/art-bible.md` |
| **Art Pipeline Complexity** | High (custom 3D), reduced by the style. The cost is quantity, not fidelity |
| **Audio Needs** | Moderate. Sound is gameplay in a tense, deliberate game: noise, footsteps, guard awareness |
| **Networking** | Host-authoritative co-op. Solo play runs as a host with one player, from the first build |
| **Content Volume** | Not estimated. To be sized per tier during `/map-systems` |
| **Procedural Systems** | Candidate: procedurally assembled asteroid fields and modular kits. Not decided |

---

## Risks and Open Questions

### Design Risks
- Three trades are about three games' worth of design. Mitigation: Pillar 4's rule and build order.
- Home could become a menu between runs. Mitigation: Pillar 5; home feeds the haul.
- A harsh loss could feel wrong in a friendly-looking world. Pillar 3 chooses the sting; needs playtesting.
- The stay-home path may be too slow to feel worthwhile, or so good that nobody runs.
- The run's tension is unproven. Asked after a few minutes of the browser prototype whether "one more seam or leave now" felt tense, the designer answered "No, not really" (`prototypes/star-haul/REPORT.md`). With the valley home built first, it is not tested in Unity until Milestone B. Mitigation: retest it in the browser prototype **before Milestone A begins, meaning before the first `/design-system` run, and in any case before any design doc for Oxygen, Hunter Escalation, Mining or Ore & Item Economy**, which costs days, not months: play full runs, tune `config.js`, play again. Failure condition (the prototype brief's kill condition, marked there as guessed, so the designer may restate it): leaving still never feels like a hard choice after two tuning rounds. If it fails, the designer decides what happens next before Milestone A starts; the valley-first order itself is not changed by this rule. The retest also records whether losing only the pack (the basic drill is free to remake) stings enough; that answer feeds the Ore & Item Economy design doc and is not a kill condition.

### Technical Risks
- **Co-op cannot be bolted on later.** Decision taken: build for it from day one. All inventory, stash, crafting and world changes go through host-side checks even in solo play, with game state kept apart from presentation. A short ADR on the network model comes before any MVP code.
- **Networked melee** needs lag compensation and host-confirmed hits. Prototype with simulated latency before Tier 3.
- **Persistence in co-op**: whose home and stash it is, and stopping loot duplication when guests carry items between hosts. Decide before Tier 2a.
- **Save migration**: patches can break player-built homes. Version save data from the MVP onward (ADR-0002; built homes and storms in ADR-0003).
- **Large worlds**: float precision far from the origin (ship flight, planets).
- **AI under netcode**: guard perception runs on the host only.
- **Testing multiplayer alone**: needs multiple local instances and a latency simulator early.

### Market Risks
- Competition in the extraction genre: not researched.
- Size of the audience for co-op-only extraction without player-versus-player: not researched.
- This is a hobby project; no commercial target is set.

### Scope Risks
- Full vision is a multi-year goal for one developer, not a commitment. Each tier must stand as a finished game; Milestone A is an internal milestone inside the MVP, not a tier, and cannot ship on its own.
- This is the designer's first first-person 3D game after two finished mobile games; the MVP will take longer than it looks, mostly on controller feel and hazard tuning.
- Bosses, animation and big maps cost a lot.
- Most likely cut point: inside the MVP, after Milestone A or partway through Milestone B. Milestone A is not a finished game: it has no run, so nothing in it tests the core hypothesis or Pillar 1. The first finish line is the end of Milestone B. Splitting Tier 1 into 1a and 1b keeps later stops graceful.
- On 2026-11-26 the designer moved the buildable valley home, gathering and storms into the MVP. On 2026-11-27 the producer sized the reworked 24-system MVP as one milestone at 14 to 20 months, solo, low confidence (PR-SCOPE: UNREALISTIC), and recommended building the asteroid run first. The designer chose two milestones with the valley home first: Milestone A, the valley home (systems 1 to 15), then Milestone B, the asteroid run (systems 16 to 24). The valley-first order has not been sized.

### Open Questions
- Crew size for co-op. Answer during `/design-system` for co-op, before Tier 2a.
- What the worsening hazard on an asteroid is. Answered by the browser prototype: oxygen that drains all run, creatures that notice noise and sight, and hunters that rise the longer the player stays.
- Does death also cost equipped gear, or only the pack? Answered: death loses everything carried, which is the pack, the drill and any other carried gear (in the MVP, only the hammer if it was taken on the run; suits and other gear arrive with Tier 1a's gear tiers) (`design/game-brief.md`; saved as `carried` in ADR-0003). The next run starts from a basic drill the player can always make from valley materials (see Recovery from failure).
- Storms, answered by the designer on 2026-11-27: they come every 50 to 70 minutes of play; the clock keeps running during a run, with a clear notification when one is on the way, and does not run while the game is closed; a rock-and-stick shelter falls after 2 storms if not repaired, and is repaired with a hammer; a stash or furniture counts as sheltered if it is under a roof; building pieces snap to each other; one repair action fixes the whole home; materials from runs build stronger pieces that need little or no repair; a storm's strength is always shown, the forecast is visible before a run is launched, and a run of normal length cannot destroy a home that was ready at launch. Still open: how strong storms are and whether strength varies.
- The stay-home path ("possible to stay on your home planet... the whole game just crafting and farming") arrives with Farming, after the first game (designer, 2026-11-27). In the first game a player who never leaves can keep a basic home standing, because rocks and sticks always come back (see Recovery from failure), but cannot progress.
- How a stay-home player earns: trading with crews, a market, or both?

### Director Review Record

| Gate | Verdict | Outcome |
| ---- | ---- | ---- |
| CD-PILLARS (creative-director) | CONCERNS | Wording concerns on Pillars 1, 2 and 4 resolved by the designer's revisions; a fifth anti-pillar added. Not re-run after revision |
| AD-CONCEPT-VISUAL (art-director) | CONCEPTS (three directions) | Designer chose the recommended direction, Cargo Is the Colour |
| TD-FEASIBILITY (technical-director) | CONCERNS | Viable as tiered. Co-op from day one adopted; remaining concerns recorded under Technical Risks |
| PR-SCOPE (producer) | OPTIMISTIC | Adjusted tiers applied (Tier 1 and Tier 2 each split in two). Not re-run after adjustment |
| PR-SCOPE (producer), 2026-11-27, on the reworked systems index | UNREALISTIC | 14 to 20 months as one milestone; recommended the asteroid run first. The designer chose the valley home first (Milestone A), not sized |

---

## MVP Definition

**Core hypothesis**: "One more seam or leave now" is tense on a 10 to 15 minute
asteroid mining run, and unpacking the haul at home is satisfying enough to make
the player go straight back out.

Only Milestone B tests this hypothesis. Milestone A, the valley home, proves the
home and the toolchain, not the fantasy: Pillar 1, getting rich and "one more
seam" wait for the run.

**Required for MVP**:
1. One asteroid, one mining tool, and a pack with limited space
2. A hazard that worsens the longer you stay
3. An exit; die before reaching it and the pack is lost
4. A home valley: gathering rocks and sticks, free building from basic parts (foundations, walls, floors, ceilings, roofs, stairs), basic workbenches, a persistent stash that is safe when sheltered, and forecast storms
5. Solo play running as a host with one player, with versioned save data

**Explicitly NOT in MVP** (defer to later):
- Co-op play itself (the architecture allows for it; the feature is Tier 2a)
- Farming
- Weapons (the drill and the hammer are the only tools; melee arrives with the planet trade)
- Heists, melee combat, bosses
- The ship as a flyable vehicle and the destination map

### Scope Tiers (if budget/time shrinks)

Each tier is a finished game on its own and adds one new risk. If time runs out,
the last completed tier ships. The MVP is a tier only once both of its
milestones are done; Milestone A alone does not ship. Timelines are estimates,
solo. The producer sized only the MVP, as one milestone (PR-SCOPE, 2026-11-27);
the valley-first order and all later tiers are not sized. The MVP as listed (systems 1 to 24) is the first playable; to ship as a finished game it also needs Visual Feedback & Lighting, Audio, Menus & Settings and First-Run Guidance (systems 25 to 28, Vertical Slice in the index), which the 14 to 20 month estimate leaves out.

| Tier | Content | Features | Timeline (estimate) |
| ---- | ---- | ---- | ---- |
| **MVP** | One asteroid, the home valley | Built as two milestones: A, the valley home (gathering, building, workbenches, stash, forecast storms); then B, the asteroid run (mining, pack, hazard, exit). `design/gdd/systems-index.md` is the authoritative MVP system list (24 systems) | 14 to 20 months as one milestone (producer, 2026-11-27, low confidence); the valley-first order has not been sized. Earlier estimates: 9 to 12 months, originally 2 to 4 |
| **1a. The mining game** | Several asteroids | Tool and gear tiers, crafting, stash. The first expansion after the MVP (the first finish line is the end of Milestone B) | Not estimated |
| **1b. Home and ship** | Destination map | Basic farming, ship (the buildable home moved into the MVP on 2026-11-26) | Not estimated |
| **2a. Crew** | Existing mining content | Online co-op | Not estimated |
| **2b. Heists** | Moons | Guard AI, stealth | Not estimated |
| **3. Planets** | Large planet maps | Melee combat, bosses | Not estimated |
| **4. Full Vision** | Many destinations per trade | Deep progression across gear, home, ship and farm; full house building | 4 to 6+ years in total |

---

## Next Steps

- [x] Prototype the core idea (`/prototype`): the asteroid mining run, before any GDD
- [x] Choose and pin the engine (`/setup-engine`)
- [x] Author the art bible from the Visual Identity Anchor (`/art-bible`)
- [x] Check this concept is complete (`/design-review design/gdd/game-concept.md`)
- [x] Decompose the concept into systems (`/map-systems`)
- [x] Retest the run's tension in the browser prototype (full runs, two tuning rounds) before the first `/design-system` run: passed on round 2, on one run, 2026-11-27 (`prototypes/star-haul/REPORT.md`)
- [x] Design each system (`/design-system [system-name]`): 34 of 35 designed; all 24 MVP GDDs Approved 2026-11-30
- [x] Write the network-model ADR before MVP code (`/architecture-decision`)
- [ ] Build a vertical slice in Pre-Production (`/vertical-slice`)
- [ ] Validate the core loop with a playtest (`/playtest-report`)
- [ ] Plan the first milestone (`/sprint-plan new`)

# Epics Index

Last Updated: 2026-12-12
Engine: Unity 6.3 LTS (6000.3.29f1), URP 17.3

| Epic | Layer | System | GDD | Stories | Status |
|------|-------|--------|-----|---------|--------|
| [Game Data & Tuning](game-data-and-tuning/EPIC.md) | Foundation | Game Data & Tuning | game-data-and-tuning.md | 87 (85 Ready, 2 Blocked) | Ready |
| [Tick & Determinism](tick-and-determinism/EPIC.md) | Foundation | Tick & Determinism | session-and-authority.md | 39 (35 Ready, 4 Complete) | Ready |
| [Persistence store](persistence-store/EPIC.md) | Foundation | Persistence store | None | 55 Ready | Ready |
| [Session & Authority](session-and-authority/EPIC.md) | Foundation | Session & Authority | session-and-authority.md | Not yet created | Ready |
| [Network Session & Physics](network-session-and-physics/EPIC.md) | Foundation | Network Session & Physics | session-and-authority.md | Not yet created | Ready |
| [Input](input/EPIC.md) | Foundation | Input | input.md | Not yet created | Ready |
| [Ore & Item Economy](ore-and-item-economy/EPIC.md) | Core | Ore & Item Economy | ore-and-item-economy.md | Not yet created | Ready |
| [Home Valley](home-valley/EPIC.md) | Core | Home Valley | home-valley.md | Not yet created | Ready |
| [Save & Load](save-and-load/EPIC.md) | Core | Save & Load | save-and-load.md | Not yet created | Ready |
| [Pack](pack/EPIC.md) | Core | Pack | pack.md | Not yet created | Ready |
| [Player Controller](player-controller/EPIC.md) | Core | Player Controller | player-controller.md | Not yet created | Ready |
| [Asteroid World](asteroid-world/EPIC.md) | Core | Asteroid World | asteroid-world.md | Not yet created | Ready |
| [Health & Damage](health-and-damage/EPIC.md) | Core | Health & Damage | health-and-damage.md | Not yet created | Ready |
| [Perception](perception/EPIC.md) | Core | Perception | perception.md | Not yet created | Ready |

## Build order and milestones

Producer review PR-EPIC, 2026-12-12: REALISTIC after revision (Session & Authority split into three epics; a Milestone tag on every epic). The systems index puts systems 1–15 in Milestone A (the valley home) and 16–24 in Milestone B (the asteroid run).

1. `game-data-and-tuning` — Foundation, Milestone A
2. `tick-and-determinism` — Foundation, Milestone A
3. `persistence-store` — Foundation, Milestone A
4. `session-and-authority` — Foundation, Milestone A
5. `network-session-and-physics` — Foundation, Milestone A
6. `input` — Foundation, Milestone A
7. `ore-and-item-economy` — Core, Milestone A
8. `home-valley` — Core, Milestone A
9. `save-and-load` — Core, Milestone A
10. `pack` — Core, Milestone A
11. `player-controller` — Core, Milestone A
12. `asteroid-world` — Core, Milestone B
13. `health-and-damage` — Core, Milestone B
14. `perception` — Core, Milestone B

Player Controller's asteroid-side stories are Milestone B and wait for `asteroid-world`; its Milestone A stories use `home-valley`.

## Spikes first

The open engine verification items in each epic's Overview are written and scheduled as the first stories, before the stories that rely on them: ADR-0005's verification items (`tick-and-determinism`), ADR-0015's write-path items W1–W9 (`persistence-store`), the ADR-0006 Input spike (`input`) and the ADR-0008 controller spike (`player-controller`).

## Next

Run `/estimate` on the Milestone A epics and record a Milestone A file before `/create-stories` (producer recommendation; no milestone dates or estimate are recorded yet). `session-and-authority` (10 TRs, 72 ACs) is the largest epic: size it in the estimate rather than splitting it again.

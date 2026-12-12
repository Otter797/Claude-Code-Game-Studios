# Milestone: A — The Valley Home

> **Status**: Active (recorded 2026-12-12 by the designer: "Yes, record and plan")
> **Source of the figures**: `/estimate` for Milestone A, 2026-12-12 (expected 198
> working days, range 130–320, **Low confidence**: no sprint history, first 3D game,
> four engine spike groups still open). Systems 1–15 per `design/gdd/systems-index.md`.

## Overview

- **Target Date**: 2027-09-17 — **provisional**. It assumes 5 working days a week from
  sprint 1 (2026-12-14), which nobody has measured. Re-set it at the sprint 2 review from
  the measured pace (at 2.5 days a week the same estimate lands in mid-2028).
- **Type**: Prototype (the first playable build: the valley home; Milestone B adds the
  asteroid run)
- **Duration**: about 40 weeks at the assumed pace
- **Number of Sprints**: about 20 two-week sprints (provisional, as above)

## Milestone Goal

A player can live in the valley: gather rocks and sticks, build a home from snapped
pieces, set up workbenches, craft a hammer and a basic drill, and keep the home standing
through forecast storms, with the game saved and restored safely throughout. It proves the
Foundation (data, tick, persistence, session, network, input) and the home loop in Unity.
**It is not evidence that the game works**: the core hypothesis (the run's tension,
Pillar 1) is tested only in Milestone B (creative director, CD-SYSTEMS 2026-11-27; risk
accepted by the designer).

## Success Criteria

- [ ] Every acceptance criterion of the 11 Milestone A epics in `production/epics/` is
      verified, and their stories are closed with `/story-done`
- [ ] Every acceptance criterion of Tools & Gear, Gathering, Building, Stash, Crafting,
      Storms and Home HUD & Panels is verified (their epics are written when development
      reaches the Feature layer)
- [ ] One unscripted session in a built player: gather, build a sheltered home with a
      workbench and a stash, craft the hammer and the basic drill, survive at least two
      storms, quit and reload with nothing lost or duplicated
- [ ] The four engine spike groups (ADR-0005 verification items, ADR-0015 W1–W9, the
      ADR-0006 Input spike, the ADR-0008 controller spike) pass before the stories that
      rely on them
- [ ] All S1 and S2 bugs resolved
- [ ] Performance within ADR-0007's budgets on the reference machine
- [ ] CI test workflow green on GitHub (needs the Unity secrets) for the last 5 pushes

## Feature List

### Must Ship (Milestone Fails Without These)

| Feature | Design Doc | Owner | Sprint Target | Status |
|---------|-----------|-------|--------------|--------|
| Engine spikes | ADR-0005, ADR-0006, ADR-0008, ADR-0015 | Designer + Claude | 1 | Not started |
| Game Data & Tuning (`game-data-and-tuning`) | game-data-and-tuning.md | Designer + Claude | 1–2 | Ready |
| Tick & Determinism (`tick-and-determinism`) | session-and-authority.md | Designer + Claude | 1 | Ready |
| Persistence Store (`persistence-store`) | save-and-load.md, ADR-0002/0015 | Designer + Claude | 2–3 | Ready |
| Session & Authority (`session-and-authority`) | session-and-authority.md | Designer + Claude | 3–4 | Ready |
| Network Session & Physics (`network-session-and-physics`) | session-and-authority.md | Designer + Claude | 4–5 | Ready |
| Input (`input`) | input.md | Designer + Claude | 5 | Ready |
| Ore & Item Economy (`ore-and-item-economy`) | ore-and-item-economy.md | Designer + Claude | 6 | Ready |
| Home Valley (`home-valley`) | home-valley.md | Designer + Claude | 6–7 | Ready |
| Save & Load (`save-and-load`) | save-and-load.md | Designer + Claude | 7–8 | Ready |
| Pack (`pack`) | pack.md | Designer + Claude | 8 | Ready |
| Player Controller, valley side (`player-controller`) | player-controller.md | Designer + Claude | 9–10 | Ready |
| Tools & Gear | tools-and-gear.md | Designer + Claude | 11 | No epic yet |
| Gathering | gathering.md | Designer + Claude | 11–12 | No epic yet |
| Building | building.md | Designer + Claude | 12–14 | No epic yet |
| Stash | stash.md | Designer + Claude | 14–15 | No epic yet |
| Crafting | crafting.md | Designer + Claude | 15 | No epic yet |
| Storms | storms.md | Designer + Claude | 16 | No epic yet |
| Home HUD & Panels | home-hud-and-panels.md | Designer + Claude | 16–17 | No epic yet |

Sprints 18–20: integration, playtest fixes, budget measurement on the reference machine.
Sprint targets follow the epic build order in `production/epics/index.md` and the estimate's
per-epic days; they are provisional until the sprint 2 review.

### Should Ship (Planned but Cuttable)

| Feature | Design Doc | Owner | Sprint Target | Cut Impact | Status |
|---------|-----------|-------|--------------|-----------|--------|
| — | — | — | — | None recorded: every Milestone A system is MVP | — |

### Stretch Goals (Only if Ahead of Schedule)

| Feature | Design Doc | Owner | Value Add |
|---------|-----------|-------|----------|
| Start Milestone B's Core epics (`asteroid-world`, `health-and-damage`) | asteroid-world.md, health-and-damage.md | Designer + Claude | Brings the core-hypothesis test closer |

## Quality Gates

| Gate | Threshold | Measurement Method |
|------|-----------|-------------------|
| Crash rate | 0 crashes in the success-criteria session | Built player, manual session |
| Frame rate | 60 fps; 16.6 ms frame budget; per-system budgets of ADR-0007 | Profiler on the reference machine (i9-10850K, RTX 5060 Ti) |
| Load time | Not set (no GDD or ADR commits to one) | — |
| Critical bugs | 0 open S1 | Bug reports in `production/qa/` |
| High-severity bugs | 0 open S2 | Bug reports in `production/qa/` |
| Test coverage | Every Logic and Integration story has passing tests; every Visual/UI story a retained screenshot | `/story-done`, `/test-evidence-review` |

## Risk Register

| Risk | Probability | Impact | Mitigation | Owner | Status |
|------|------------|--------|-----------|-------|--------|
| Real pace far from the assumed 5 days a week | High | High | Re-estimate at the sprint 2 review from measured pace | Designer | Open |
| An engine spike fails and forces an ADR revision | Medium | High | Spikes first (sprint 1); a failure goes to `/architecture-decision` | Designer | Open |
| Building's 2,000-piece snapping/rendering misses budget | Medium | High | ADR-0010 checks; measure early on the reference machine | Designer | Open |
| `session-and-authority` (72 ACs) grows past its 15 days | Medium | Medium | Size it during `/create-stories` (producer advice: don't split again) | Designer | Open |
| Run tension untested until Milestone B | Accepted | High | Accepted by the designer 2026-11-27 | Designer | Accepted |
| CI never runs on GitHub (secrets missing) | High | Medium | Designer adds `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` | Designer | Open |

## Dependencies

### Internal Dependencies

| Feature | Depends On | Owner of Dependency | Status |
|---------|-----------|-------------------|--------|
| Every epic | `game-data-and-tuning`, `tick-and-determinism` | Designer + Claude | Ready |
| `session-and-authority` | `persistence-store` (built first; S&A is the sole `ISaveQueue` caller) | Designer + Claude | Ready |
| `player-controller` | `input`, `home-valley`, `pack` | Designer + Claude | Ready |
| Feature systems | All Milestone A Core epics | Designer + Claude | Ready |

### External Dependencies

| Dependency | Provider | Status | Risk if Delayed |
|-----------|---------|--------|----------------|
| Unity 6.3 LTS 6000.3.29f1, URP 17.3, NGO 2.14.0, Input System 1.20.1 | Unity | Installed | Low (pinned) |
| Unity licence secrets for CI | Designer | Missing | CI gate can't run |

## Review Schedule

| Date | Review Type | Attendees |
|------|-----------|-----------|
| End of sprint 2 (2027-01-08, provisional) | Pace check; re-estimate and re-set the target date | Designer, producer |
| Midpoint (after sprint 10) | Mid-milestone review (`/milestone-review`) | Designer, producer, directors |
| Sprint 19 | Pre-milestone review | Designer, producer, directors |
| Target date | Milestone review (`/milestone-review`) | Designer, producer, directors |

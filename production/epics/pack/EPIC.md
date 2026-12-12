# Epic: Pack

> **Layer**: Core
> **GDD**: design/gdd/pack.md
> **Architecture Module**: Pack
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories pack`
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

This epic implements the Pack: 16 slots on the player's back that hold everything they carry except tools. On a run, ore goes into it as each piece breaks free, it glows brighter as ore fills it, slows the player as it fills, and is lost entirely if the player dies or quits before extracting. At home it holds rocks and sticks gathered from the valley and the haul until it is moved into a stash. Underneath it is one container in Ore & Item Economy's sense (`carried.<playerId>.pack`, 16 slots, scale 1). Per the architecture's Module Ownership the Pack owns the `carried.<playerId>.pack` rules, the drop target and the loose world units; it exposes `PickUp`, `Drop`, `Discard`, the pack-load interface (`Fill`, `SprintSlow`, `WalkSlow`) and the glow fraction; it consumes only Ore & Item Economy and uses no engine API. It does not own how ore is mined (Mining), what a stash does (Stash), the death rule (Run Flow) or the player's speed (Player Controller applies the slow this epic defines). The Pack is where "one more seam or leave now" is decided (Pillars 1 and 3).

ADR-0001 and ADR-0014 shape the request path: every change is an Economy op inside an accepted host request (refusal order per Pack R4 and R5), the pack is published as a container in the change list and each client keeps its own copy in the mirror (TR-pack-009), and the drop and clearance geometry is answered by `IWorldQuery` (`CastDown`, `FirstSolidHit`). ADR-0003 and ADR-0013 govern persistence: the pack is saved at home as part of `carried` but never during a run; overflow slots are kept and a lowered cap routes through `salvage`. ADR-0006 puts pick-up targeting under Input's Interact arbiter (offer ranking, regrab grace). ADR-0009 D8 fixes panel states and modality by session state (home panels modal, Run Pack panel not modal), and ADR-0010 D8 fixes the glow as presentation only on the pack's own material instance. ADR-0004 hosts the CI checks for the escape-check constraints. Code placement: rules in `StarHaul.Simulation` (`noEngineReferences`), the pack-load interface injected into Player Controller, views (`PackGlowView`, panels) in `StarHaul.Presentation`; the system is built by constructor injection by Session & Authority after the catalog is Ready (architecture initialisation order step 7).

Engine risk is HIGH (most governing ADRs rate HIGH; ADR-0006 MEDIUM). There is no engine API in the Pack's own rules, so the risk sits in the integrations: the networked mirror and the change-list path (ADR-0014's network spike items 1 to 6 before the first networked story), Input's spike (ADR-0006, before the first input story), the UI Toolkit panel path (ADR-0009 U1 to U13 results recorded in `modules/ui.md`) and the glow's material and bloom path (ADR-0010 spike items). Three requirements, TR-pack-004, TR-pack-006 and TR-pack-007, are pure rules the GDD fully specifies with no ADR (traceability ➖), so 9 of 12 are covered by Accepted ADRs.

Dependencies: `game-data-and-tuning`, `session-and-authority`, `input`, `ore-and-item-economy` and `save-and-load` (the systems index lists exactly these). Built on it: `player-controller` (consumes the pack-load interface), and the later Feature epics Gathering, Mining, Stash, Oxygen (canisters), Home HUD & Panels and Run HUD.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0003 | One save document holds the home and `carried` (pack, tool, equipped gear); the pack is saved at home and not during a run, so it is lost on death or quit. Containers are saved keyed by id. | HIGH |
| ADR-0001 | Host-authoritative session on NGO; solo is a one-player host; rules are plain C# and every state change is an accepted request. Every pack change is an Economy op inside an accepted request. | HIGH |
| ADR-0014 | Amends ADR-0001. Only `SessionLink` and the player are networked objects; the pack is published as a container in the change list and every client keeps its own copy in the mirror (D4). Owns `IWorldQuery` (`CastDown`, `FirstSolidHit` for the drop point, D8). | HIGH |
| ADR-0006 | Input owns the Interact arbiter: ranked offers by a written total order, winner's owner turns the press into a host-validated request. Pick-up targeting (nearest to the crosshair ray, regrab grace) is an offer to it. | MEDIUM (HIGH where it touches UI Toolkit routing and the scripting runtime) |
| ADR-0010 | D8: `PackGlowView` reads the published pack, computes the glow fraction (Pack F3) and writes emission on that pack's own material instance only when the value changes; no rule reads it. | HIGH |
| ADR-0009 | D8: panels are opened by `PanelHost` with modality decided from published session state (home panels modal; the Run Pack panel not modal); it publishes context flags to Input and never sets a context itself. | HIGH |
| ADR-0013 | Save format v1 fields including `salvage`: unlimited-length, take-only; overflow slots are kept and lowered pack caps go through salvage. | HIGH |
| ADR-0004 | Catalog, validator and CI checks over rules data: the home of the pack's escape-check constraints (TR-pack-012). | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-pack-001 | Pack is container `carried.<playerId>.pack`, 16 slots; saved at home only (R1) | ADR-0003 ✅ |
| TR-pack-002 | Every change is an Economy op in an accepted request (R2–R4) | ADR-0001 ✅ |
| TR-pack-003 | `PickUp/Drop/Discard` with refusal order (R4, R5) | ADR-0001 ✅ |
| TR-pack-004 | Loose world units with ids; left-in-world sink at scene end (R5) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-pack-005 | Pick-up targeting nearest to crosshair ray, regrab grace (R4) | ADR-0006 ✅ |
| TR-pack-006 | Deterministic drop target shown before the press (R5) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-pack-007 | Injected pack-load interface; speed factor on a run only (R6, F1, F2) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-pack-008 | Glow fraction, presentation only (F3) | ADR-0010 D8 ✅ |
| TR-pack-009 | Pack published and replicated; client keeps a copy (R11) | ADR-0014 ✅ |
| TR-pack-010 | Pack states and panel modality by session state (R9) | ADR-0009 D8 ✅ |
| TR-pack-011 | Overflow slots kept; lowered caps through salvage (Tuning) | ADR-0013 (salvage) ✅ |
| TR-pack-012 | CI tests for escape-check constraints (Tuning) | ADR-0004 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/pack.md verified (52 ACs)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)

# Epic: Ore & Item Economy

> **Layer**: Core
> **GDD**: design/gdd/ore-and-item-economy.md
> **Architecture Module**: Ore & Item Economy
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories ore-and-item-economy`
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

Ore & Item Economy defines what the player can pick up, carry, store and spend, and the one set of rules every container in the game follows. It owns three things. First, the materials: the six ores mined on runs (two families, amber and teal, of three tiers each), the two valley materials (rock and stick) and the few other items that sit in a container, such as the oxygen canister, each defined in game data with its worth, its stack size and the fields Mining needs. Second, the item-container contract: a container is a fixed number of slots, each holding a stack of one kind of thing, and adding, taking, moving and clearing work the same way in the pack, in every stash and in what the player carries, so an item can never be copied or silently destroyed between them. Third, the economy's shape: the faucets (gathering, mining), the sinks (crafting, building, repair, canisters used up, losses on death or to a storm, what is left in the world when a scene ends, what Save & Load removes at load) and a pacing report that prices every recipe and piece in runs. There is no money in the MVP; worth is a readout.

From architecture.md's Module Ownership table the module owns the container model, the closed op set, the reason codes, the session-only conservation ledger and the worth maths. It exposes `Add`, `AddAll`, `Take`, `TakeSlot`, `Move`, `TakeCost`, `Exchange`, `Clear` and `Remove`, plus ledger hooks, and consumes only the catalog. It uses no engine API (pure C# in `StarHaul.Simulation`, `noEngineReferences`, ADR-0001 and ADR-0004 D4), so the rules are unit-testable without Unity (TR-economy-012).

The ADR rationale that shapes it. ADR-0001 puts the rules in plain C# Simulation and has every change arrive as an accepted request on the host, so operations run only inside an accepted request and a request touches only the requester's own carried containers and shared ones (TR-economy-004, 007). ADR-0003 Decision 3 names this system the contract's owner, keys stash contents by the piece's id, saves what the player carries as `carried`, and requires that a container never outlives its piece; one step is one snapshot. ADR-0002 and ADR-0013 fix the saved slot shape by stable id and the `salvage` container for overflow at load (TR-economy-008). ADR-0004 fixes holdable definitions as strict-JSON rules data with their limits, the integer scaled arithmetic and the blocking catalog test (TR-economy-001, 009, 010). ADR-0014 D4 replicates containers as absolute slot values with a full state on join and no prediction (TR-economy-013). ADR-0007 gives the allocation and time budget: 10,000 mixed ops on a 200-slot container allocate 0 bytes (blocking, EditMode) and take under 10 ms in total (advisory). The ledger is session-only and never saved (TR-economy-005).

Engine risk is HIGH because every governing ADR carries HIGH knowledge risk, but this module calls no engine API; the remaining risk is in the tests (the zero-allocation test uses `Is.Not.AllocatingGCMemory()` in EditMode and ADR-0007 lists the measuring API as unverified, Verification 1) and in the replication of containers, which is the `session-and-authority` epic's. Milestone note: GDD criteria marked [B] need ore in play and cannot run before Milestone B (R12); fixture-based Logic tests do not.

Dependencies: `game-data-and-tuning` (holdable definitions, `limits.holdable`, `limits.ore`, the catalog test) and `session-and-authority` (the accepted-request path and published change lists). Epics that build on it: `pack`, `save-and-load` (the Economy mapper), and the Feature systems that hold or spend items (Tools & Gear, Gathering, Building, Stash, Crafting, Mining, Run Flow, Storms).

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Host-authoritative session; rules in plain C# Simulation; changes only through accepted requests | HIGH |
| ADR-0002 | Versioned save keyed by stable string ids | HIGH |
| ADR-0003 | Containers keyed by piece id and `carried`; Economy owns the item-container contract; one step is one snapshot | HIGH |
| ADR-0004 | Rules data is strict JSON; holdable definitions and limits; integer scaled maths; catalog validation and the blocking catalog test | HIGH |
| ADR-0007 | Reference machine and budgets: 0-byte, under-10-ms container op test | HIGH |
| ADR-0013 | Save format v1, including `salvage` | HIGH |
| ADR-0014 | Replication of containers: absolute slot values, snapshot on join, no prediction | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-economy-001 | Holdable fields `stack_max`, `worth`, `family`, `tier`; slot = id + count (R1, R3, R5) | ADR-0004 ✅ |
| TR-economy-002 | Container model: ids, owner, slots, stack scale, accepts, overflow (R4) | ADR-0003 ✅ |
| TR-economy-003 | Closed op set with (count, reason) results and reason precedence (R6) | ADR-0001 ✅ |
| TR-economy-004 | Ops only inside an accepted request; one step = one snapshot (R6) | ADR-0001, ADR-0003 ✅ |
| TR-economy-005 | Session conservation ledger, never saved (R7) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-economy-006 | Named faucet/sink table incl. death, storm, left-in-world, removed-at-load (R8, R10) | ADR-0003 ✅ |
| TR-economy-007 | Request touches only own carried + shared containers (R4, OQ10) | ADR-0001 ✅ |
| TR-economy-008 | Save slot shape by stable id; load order; salvage for overflow (R4, R6, R8) | ADR-0002, ADR-0013 (salvage) ✅ |
| TR-economy-009 | 64-bit integer worth maths; at-risk worth computed at catalog load (R9) | ADR-0004 ✅ |
| TR-economy-010 | Blocking EditMode catalog test + advisory ore pacing report (R13) | ADR-0004 ✅ |
| TR-economy-011 | Zero allocation over 10,000 ops on a 200-slot container; <10 ms advisory (AC34–35) | ADR-0007 ✅ |
| TR-economy-012 | Rules are plain C#, unit-testable without Unity | ADR-0001 ✅ |
| TR-economy-013 | Container replication: absolute slot values, snapshot on join, no prediction (OQ11) | ADR-0014 D4 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/ore-and-item-economy.md verified (56 ACs; those marked [B] once ore is in play)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)

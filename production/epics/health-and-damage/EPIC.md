# Epic: Health & Damage

> **Layer**: Core
> **GDD**: design/gdd/health-and-damage.md
> **Architecture Module**: Health & Damage
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories health-and-damage`
> **Manifest Version**: 2026-12-05
> **Milestone**: B (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

This epic implements Health & Damage: the player's health on a run and the one path by which anything hurts or kills them. Each player has health from 0 to `max_health` (100). Creature bites, a spitter's splash and suffocation all arrive the same way: their owner (Creature AI for every creature bite and splash, hunters included; Oxygen for suffocation) calls `Damage` with an amount and a cause on the host. At 0 the player is dead once, with the cause recorded; Run Flow then ends the run and everything carried is lost (Pillar 3). Health is full at the start of every run, never regenerates, and does not exist at home. The system owns the health number, the order damage is applied in, the death event and its cause, the rule that no single hit takes more than half of full health, and the hit and low-health signals that Run HUD, Visual Feedback & Lighting and Audio turn into what the player sees and hears. It owns no damage values: each source owns its own. It is deliberately small (sized S). Per the architecture's Module Ownership it owns per-player `hp`, the rate accumulator and the dead flag; exposes `Damage`, `SetDamageRate`, `IsDead`, `ResetForRun` and the events `Damaged`, `Died`, `LowHealth`; consumes only the catalog; and uses no engine API (pure C#).

ADR-0005 fixes where it runs: creature damage in T5, then Oxygen in T7 and the `SetDamageRate` accumulator (integer thousandths, R4a, F3) in T8, the last damage source in the tick, so a lethal bite is always the call that reaches 0, with D4's per-tick cause memory covering a bite that leaves 1 hp followed by suffocation in the same tick. ADR-0001 and ADR-0014 D4 make `hp` host state published as a continuous value and the signals run events in the change list. ADR-0004 hosts the CI checks (max single hit, low threshold, escape rules), and ADR-0009 D11 holds the death strings. The rules live in `StarHaul.Simulation` (`noEngineReferences`), built by constructor injection by Session & Authority after the catalog is Ready; the visible response (chevron, low-health edge, heartbeat) belongs to Run HUD, Visual Feedback & Lighting and Audio, not to this epic's rules, though its Visual and UI acceptance criteria (hit chevron, low-health capture, death text) need retained evidence.

Engine risk is HIGH only through the governing ADRs' general Unity 6.3 knowledge risk; the module itself calls no engine API. Open items a story must run first: ADR-0005's Verification 1 to 4 (S1-bis passed for the `Update` head; the pcg32 and hash reference outputs in IL2CPP are a determinism item shared with Session & Authority) and ADR-0007's Verification 1 and 2 (the profiling tools read correctly in an IL2CPP development player, then a first measurement) before the 0.01 ms per tick bar is claimed. Two requirements, TR-health-002 (the single death path with synchronous outcomes) and TR-health-008 (the dev-only warning for damage on safe ground), are pure rules the GDD fully specifies with no ADR (traceability ➖), so 6 of 8 are covered by Accepted ADRs.

Dependencies: `game-data-and-tuning` and `session-and-authority` (the systems index lists exactly these). Built on it: the Feature epics Oxygen (via `SetDamageRate`), Creature AI (bites and splashes through `Damage`), Run Flow (`Died`), Run HUD and, in later tiers, Melee Combat & Bosses.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Host-authoritative rules in plain C#; `hp` is host state per player and never saved. | HIGH |
| ADR-0005 | Fixed 30 Hz tick order: creature damage (T5) before Oxygen (T7) and the Health & Damage rate step (T8), the last damage source in the tick; D4 gives the cause-of-death rule (a lethal same-tick bite names the creature, memory cleared at T0). | HIGH |
| ADR-0004 | Catalog and CI checks over rules data: max single hit and low threshold checks (TR-health-005). | HIGH |
| ADR-0014 | D4: `Damaged` and `Died` are run events in the change list; `hp` is a continuous per-tick value replicated to peers. (ADR-0014 D4 does not list `LowHealth`; TR-health-006 cites it for the published signals.) | HIGH |
| ADR-0009 | D11: death strings are project string-table keys `death.<causeKind>` and `death.<causeKind>.<sourceDefinitionId>`, with a CI check that every MVP cause and source has an entry. | HIGH |
| ADR-0007 | Reference machine and tick budgets; supplies the under 0.01 ms per tick with four attackers bar (AC17). | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-health-001 | Integer `hp` per player, host state, run-only, never saved (R1, R2) | ADR-0001 ✅ |
| TR-health-002 | Single death path `Damage(...)` with synchronous outcomes (R3) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-health-003 | Applied in arrival order within the tick; one `Died`; a same-tick bite names the cause of death (R4, R5, Edge Cases) | ADR-0005 T5/T8, D4 ✅ |
| TR-health-004 | `SetDamageRate` integer-thousandths accumulator (R4a, F3) | ADR-0005 ✅ |
| TR-health-005 | CI checks of max single hit and low threshold (R6, R7) | ADR-0004 ✅ |
| TR-health-006 | Published signals and death strings table (R7) | ADR-0014 D4; ADR-0009 D11 (death strings) ✅ |
| TR-health-007 | <0.01 ms per tick with 4 attackers, min spec (AC17) | ADR-0007 ✅ |
| TR-health-008 | Dev-only warning for damage on safe ground (R9) | ➖ No ADR needed (pure rule; traceability ➖) |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/health-and-damage.md verified (25 ACs)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)

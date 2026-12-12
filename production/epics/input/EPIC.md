# Epic: Input

> **Layer**: Foundation
> **GDD**: design/gdd/input.md
> **Architecture Module**: Input
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories input`
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

Input turns what the player's hands do (keys, mouse buttons, mouse movement, the scroll wheel, and later a gamepad) into named actions: Move, Look, Sprint, Use Tool, Interact, Place, Rotate, Pause and the rest. Every other system listens for actions, never for keys, so any action can be rebound and a gamepad added without touching a rule. Input decides which actions are live from the player's context (On Foot, Build, Run Pack, Panel, Menu, Frozen), applies the player's control settings (sensitivity, invert, hold or toggle sprint and Use Tool) and releases every held action when the game loses focus. In the MVP the pause menu's Options page offers mouse sensitivity, invert vertical look and the hold-or-toggle modes; keyboard look speed and bindings arrive with Menus & Settings at Vertical Slice. Input never changes game state: a pressed action becomes a request to Session & Authority or movement handed to Player Controller, and the rules decide.

The architecture module owns binding overrides (player settings), the context stack, the per-frame snapshot, toggles, holds and cursor lock. It exposes the snapshot read API, `ClearToggle`, `Disarm` and a busy event, plus the Interact arbiter and the `InteractBlock` mask (recommended in architecture.md and decided in ADR-0006). It consumes the frozen flag, Presentation context flags and `tuning.input`. Engine APIs: Input System 1.20 actions and the UI input module (MEDIUM/HIGH). It lives in `StarHaul.Presentation.Input`, which may reference Core, Simulation (read-only), Data and Authority (published state).

ADR-0006 shapes the epic. Input reads the Input System 1.20.1 actions once per frame into its own zero-allocation snapshot that is the only read path (a CI search forbids direct device reads elsewhere); gates actions by context in its own code and not by enabling and disabling action maps; stores rebinds as engine binding overrides in the player settings, never the save (ADR-0002); and owns a client-side `IInteractArbiter` that ranks the offers of Gathering, Stash, Crafting, Tools & Gear, Pack and Run Flow by one written total order (tier, effective distance, kind, owner order, target id), tested in EditMode, and hands the press to the winner's owner, whose Presentation code turns it into an ordinary host-validated request. A non-actionable winner swallows the press. The arbiter contains no range maths, reason codes or requests. ADR-0005 places Input's processing in `Update` before listeners (steps 4a-4c). ADR-0009 D4 amends ADR-0006 Decision 1 in part: the UI Toolkit module reads pointer actions only, `AlternateClickPointer` is added, and UI navigation and its repeat setting are owned by ADR-0009. ADR-0004 supplies `tuning.input` (read every frame; raw mouse counts; scroll step cap).

Engine risk is HIGH overall: ADR-0006 rates MEDIUM for the Input domain but HIGH where it touches UI Toolkit routing and the scripting runtime, and ADR-0009 (UI Toolkit) is HIGH. The engine reference page for input was written against Input System 1.11, not 1.20.1. The first story must be the Input spike (GDD Open Questions 5; ADR-0006 Verification 1-10), recorded in `docs/engine-reference/unity/modules/input.md` before any other input story: same-frame press reporting under dynamic update; the latch enumerating held controls at context change and focus return; scroll and mouse-delta units and direction; positional bindings on AZERTY and QWERTZ with layout-localised names; override JSON round trip by stable binding id and detection of an unresolved path; interactive rebinding excluding Escape, Enter, mouse position, delta and scroll; driving UI Toolkit from the project's own UI map with Navigate repeat off and no gamepad reaching game or UI (settled with ADR-0009's U1-U13 UI spike); cursor lock behaviour on focus loss and return in a standalone Windows player; and background input behaviour settings. ADR-0005 Verification 2 (same-frame key visibility to the pipeline's input step) runs with the same spike. Known upgrade risk: `HitColliderId` uses `GetInstanceID()`, which Unity 6.4+ replaces with `EntityId`; it stays inside the `IInteractRay` adapter. The GDD's Interact arbiter owner order and the three design choices A-C of ADR-0006 were confirmed by the designer 2026-11-30.

Dependencies: `game-data-and-tuning` (`tuning.input`, initialisation order step 4) and `session-and-authority` (frozen flag and the request path the arbiter's winner uses). Every system with a player action builds on it, and in particular Gathering, Stash, Crafting, Tools & Gear, Pack and Run Flow as arbiter offer owners, Player Controller (look and move), and the UI epics (ADR-0009).

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0006 | Per-frame snapshot as the only read path; software context gating; rebinds as engine overrides in player settings; Input-owned client-side Interact arbiter with a total-order ranking | MEDIUM (HIGH where it touches UI Toolkit routing and the scripting runtime) |
| ADR-0009 | UI Toolkit on one panel; the UI module reads pointer actions only (`AlternateClickPointer` added); partly amends ADR-0006 Decision 1 | HIGH |
| ADR-0005 | `StarHaulFrame` pipeline: Input processes in `Update` before listeners; arbiter steps 4a-4c ordering | HIGH |
| ADR-0004 | `tuning.input` comes from the catalog | HIGH |
| ADR-0002 | Binding overrides are player settings (prefs), never the save | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-input-001 | Named actions only; Input System; per-frame snapshot is the only read path (R1) | ADR-0006 ✅ |
| TR-input-002 | UI actions via UI module only in Panel/Run Pack/Menu; custom UI map (R1, R2, R10) | ADR-0006 D3; ADR-0009 D4 (UI-module half; partly amends ADR-0006 D1) ✅ |
| TR-input-003 | Context stack recomputed per frame; Locomotion group stays live (R4) | ADR-0006 ✅ |
| TR-input-004 | Release held buttons on context change/focus loss; busy cue throttle (R5) | ADR-0006 ✅ |
| TR-input-005 | Processed in Update before listeners; press delivered once (R3) | ADR-0005, ADR-0006 ✅ |
| TR-input-006 | Positional bindings with layout-localised names (R6) | ADR-0006 ✅ |
| TR-input-007 | Rebinding with conflict check; overrides as player settings (prefs), never the save (R7) | ADR-0002, ADR-0006 ✅ |
| TR-input-008 | Settings applied pre-delivery; `ClearToggle`, `Disarm` (R8) | ADR-0006 ✅ |
| TR-input-009 | Holds timed in real time with grace; arm-then-confirm (R9) | ADR-0006 ✅ |
| TR-input-010 | KB+M only in MVP; gamepad ignored without error (R10) | ADR-0006 ✅ |
| TR-input-011 | Cursor lock in On Foot/Build; first delta discarded (R11) | ADR-0006 ✅ |
| TR-input-012 | Reads `tuning.input` every frame; raw mouse counts; scroll step cap (F4, F5) | ADR-0004, ADR-0006 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/input.md verified (52 ACs)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)

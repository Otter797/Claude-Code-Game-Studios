# Story 005: Spike — a key pressed in frame N is visible to the pipeline's input step in frame N

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/session-and-authority.md`
**Requirement**: `TR-session-007` (entry after network receive, sees this frame's input; R6)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives
**ADR Decision Summary**: The entry goes at the head of `Update` rather than right after `NetworkEarlyUpdate` because the Input System's dynamic update is expected to process events after `EarlyUpdate`; a snapshot taken earlier would read the previous frame's input and add a frame of look latency.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1), Input System 1.20.1 | **Risk**: HIGH
**Engine Notes**: ADR-0005 Verification Required item 2 (also ADR-0006 Verification item 1, "run with this entry"), with the Input System update mode set to dynamic update (ADR-0006 §2). The 2026-11-30 run found 20 of 20 synthetic presses seen in the same frame at the head of `Update` and 0 of 20 at the fallback spot (seen a frame late); `Input.after(Dynamic)` fires in `PreUpdate`. Caveat recorded there: it used a virtual keyboard with `backgroundBehavior = IgnoreFocus`, and a real OS key press was not tested.

**Control Manifest Rules (this layer)**:
- Required: `FramePipeline` slot P2 `InputSnapshot` runs after P1 `FrameClock`; it is the first reader of input in the frame — ADR-0005 D2
- Forbidden: legacy `Input.GetKey*` and friends; input only through Input's snapshot — ADR-0006

---

## Acceptance Criteria

*Spike exit criterion (no GDD AC of its own; from ADR-0005 Verification Required 2, nothing invented beyond it):*

- [ ] With the Input System's update mode set to dynamic update, in a development player with focus, 20 of 20 real OS key presses and 20 of 20 virtual-keyboard presses are each visible at the head of `Update` in the same frame as the press = PASS; virtual presses all same-frame but real presses not = PARTIAL; any press (real or virtual) seen a frame late = FAIL. The count and result are written to a dated spike record under `docs/architecture/spikes/` stating PASS, PARTIAL or FAIL.

---

## Implementation Notes

*Derived from ADR-0005 D1, Risks and Verification Required 2:*

Re-run the S1-bis input test (virtual keyboard, 20 presses), then add the real key press the 2026-11-30 run did not cover, in a development player with focus. On FAIL, ADR-0005 Risks names Alternative 1's spot with Input polling unchanged; the slots and tick order do not move. If the Input spike for ADR-0006 runs first, reuse its record rather than repeating it and cite it.


PASS rule (2026-12-12 revision): the 20/20 count mirrors the 2026-11-30 virtual-keyboard run (20 of 20 same frame at the head of `Update`, 0 of 20 at the fallback spot). A real OS key press means a physical or OS-injected key event delivered to the focused player window, not `InputSystem.QueueStateEvent`. PARTIAL keeps ADR-0005's order (virtual evidence stands) but the record must say the real-key result is open.
---

## Out of Scope

- The `input` epic: the snapshot itself (`Input.Snapshot()`), actions and rebinding.

---

## Files

- `StarHaul/Assets/Spikes/Runtime/S1bisSpike.cs` (existing throwaway spike, re-run). **It is untracked and was never committed** (only its results are, in `docs/architecture/spikes/2026-11-30-engine-spikes-raw/s1bis/`). If it is missing, rebuild a minimal harness from the S1-bis section of `docs/architecture/spikes/2026-11-30-engine-spikes.md` (a PlayerLoop entry at the head of `Update` that logs the frame on which a key press is first seen)
- `docs/architecture/spikes/2026-12-XX-tick-entry-reverify.md` (spike record; date set when run)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With Input System update mode = dynamic update, in a focused development player, 20/20 real OS key presses and 20/20 virtual-keyboard presses are visible at the head of `Update` in the press frame = PASS; virtual all same-frame but real not = PARTIAL; any press a frame late = FAIL; count and result written to a dated spike record under `docs/architecture/spikes/`.
  Given: a Windows development player built from the S1-bis spike with Input System update mode = dynamic update, window focused, frame counter logged at the head of `Update` and at the press event
  When: 20 virtual-keyboard presses (`InputSystem.QueueStateEvent`, as the 2026-11-30 run) are sent, then 20 real OS key presses (physical keys or OS-injected events such as `SendInput` delivered to the focused window, not `QueueStateEvent`)
  Then: for each press the frame in which the head-of-`Update` reader first sees it equals the press frame; the record states real count x/20, virtual count y/20 and PASS (both 20/20), PARTIAL (virtual 20/20, real < 20/20, with "real-key result open" stated) or FAIL (any press late)
  Edge cases: two presses in one frame (space presses at least 3 frames apart so each is attributable); a press during a frame over `max_frame_dt_s`; window losing focus mid-run invalidates the run (rerun, do not count); if ADR-0006's Input spike already produced the record, cite it instead of re-running

---

## Test Evidence

**Story Type**: Integration (engine verification spike)
**Required evidence**: the dated spike record under `docs/architecture/spikes/` (a documented check).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/tick-and-determinism/story-026-frame-pipeline-slot-order.md`

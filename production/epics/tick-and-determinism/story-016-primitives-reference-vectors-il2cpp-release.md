# Story 016: Primitives reproduce their reference vectors in an IL2CPP release player at Minimal stripping

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (primitives have no GDD of their own)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism primitives)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (Verification Required 4, Validation Criteria)
**ADR Decision Summary**: `pcg32/1`, `hash64/1` and FNV-1a 64 reproduce their reference implementations' published outputs in the editor (Mono) and an IL2CPP release player at the project's `Minimal` stripping, before the first Storms or save story.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: ADR-0005 Verification Required item 4. The 2026-11-30 spike did not run it. This is an engine verification item and the gate named in ADR-0005 Risks ("reference-vector tests in Mono and IL2CPP before the first Storms or save story"). IL2CPP builds are slow (about 200 s) and rewrite project settings, as in story 002. The stories that add the first save or Storms code depend on this one.

**Control Manifest Rules (this layer)**:
- Required: primitives match their reference implementations' published outputs in the editor and an IL2CPP release player — ADR-0005 Implementation Guidelines
- Required: the target player is Windows x64 IL2CPP; stripping `Minimal` — ADR-0005 Engine Compatibility
- Forbidden: `GetHashCode`-based or engine-RNG substitutes — ADR-0005 D7

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria and Verification Required 4 (no GDD AC):*

- [ ] The same vector tests from stories 006, 010, 012 and 013 (and the story 008 round-trip) pass in the editor (Mono) and in an IL2CPP release player at `Minimal` stripping, with identical outputs, and the result is written to a dated spike record under `docs/architecture/spikes/` stating PASS, PARTIAL or FAIL.

---

## Implementation Notes

*Derived from ADR-0005 Verification Required 4:*

Run the same fixture in a player, not a copy of it: a small development harness under `StarHaul/Assets/Spikes/` (throwaway) that references `StarHaul.Core` and prints each primitive's outputs and a pass/fail line, built with `SpikeCli.BuildS1bisPlayers`-style tooling from story 002. Compare the player's output to the editor's byte for byte. A mismatch is FAIL for the primitive named and blocks the first Storms and save stories.

---

## Out of Scope

- Stories 006 to 013: the Mono tests themselves.
- Story 002: the PlayerLoop check in the same kind of player.

---

## Files

- `StarHaul/Assets/Spikes/Runtime/` (throwaway player harness)
- `docs/architecture/spikes/2026-12-XX-determinism-primitives-il2cpp.md` (spike record; date set when run)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

1. Run the EditMode vector tests of stories 006, 008, 010, 012 and 013 in the editor (Mono); all must pass. Save the harness's printed output (each primitive's outputs plus a pass/fail line) as editor-output.txt.
2. Build the spike harness under StarHaul/Assets/Spikes/ (referencing StarHaul.Core and the same fixture, not a copy) as an IL2CPP release player with Managed Stripping Level = Minimal, using the story-002 build tooling. Record scripting backend, stripping level and configuration.
3. Launch the player and capture its log as player-output.txt.
   Expected: every primitive's pass line reads PASS.
4. Diff editor-output.txt against player-output.txt byte for byte.
   Expected: no difference. Any mismatch is FAIL for the primitive named.
5. Write docs/architecture/spikes/<date>-primitives-il2cpp-release.md stating PASS / PARTIAL / FAIL, the editor version, the player build settings, the diff result and both outputs (or their hashes).
   Retain: a screenshot of the player's log window showing the pass lines, saved as production/qa/evidence/tick-and-determinism-016-il2cpp-vectors.png.
Note: needs a player build; DEFERRED to a build environment, not BLOCKED.

---

## Test Evidence

**Story Type**: Integration (engine verification spike)
**Required evidence**: the dated spike record under `docs/architecture/spikes/` (a documented check).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-006-pcg32-reference-outputs.md`, `production/epics/tick-and-determinism/story-008-pcg32-state-roundtrip-above-2-63.md`, `production/epics/tick-and-determinism/story-010-splitmix64-mix64-reference.md`, `production/epics/tick-and-determinism/story-011-hash64-two-round-mix.md`, `production/epics/tick-and-determinism/story-012-fnv1a64-reference-vectors.md`, `production/epics/tick-and-determinism/story-013-spotjitter32.md`
- Unlocks: the first Storms story and the first save story (other epics)

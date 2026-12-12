# Story 007: Spike W7 — `wantsToQuit` holds a quit under IL2CPP, for `Application.Quit()` and for window close

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: In a player the quit is held by `wantsToQuit` (returning false while Stopping), the queue is drained without blocking, then `Application.Quit()` raises `wantsToQuit` again and it returns true. Spike S4 verified this in the Mono player only.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: S4 (`docs/architecture/spikes/2026-11-30-engine-spikes.md`) ran only in a Mono player and only called `Application.Quit()` from script. The IL2CPP case and the window-close case are unverified.

**Control Manifest Rules (this layer)**:
- Required: quit goes through the one quit bridge (ADR-0014 D7); the persistence side only drains and writes a final note.
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 Verification Required, item W7:*

- [ ] In an IL2CPP player, (a) `Application.Quit()` raises `wantsToQuit`, returning false holds the quit with the player still running, and a later `Application.Quit()` with true quits with exit code 0; and (b) closing the window (title-bar close and Alt+F4) raises `wantsToQuit` and honours false.

---

## Implementation Notes

*Derived from ADR-0015 D8 and W7:*

Repeat S4's script case in an IL2CPP build, then add the window-close cases (title-bar X, Alt+F4), each followed by a later `Application.Quit()` returning true. Record exit codes in the shared spike record. The quit bridge itself is Session & Authority's (ADR-0014 D7); this spike only proves the engine behaviour the bridge relies on.

---

## Out of Scope

- The quit bridge and the drain bounds (`session-and-authority` epic).
- Story 049: the store's `Drain` behaviour.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: In an IL2CPP player, Application.Quit() and window close raise wantsToQuit, false holds the quit, and a later true quits with exit code 0.
  Given: an IL2CPP player with a wantsToQuit handler that returns false on the first call and true when a spike flag is set
  When: (a) the spike calls Application.Quit(); after 5 s it sets the flag and calls Application.Quit() again; (b) the window is closed by the title-bar button, then by Alt+F4, with the handler returning false
  Then: (a) the handler ran, the process is still running 5 s later, and after the second call it exits with code 0; (b) for each close method the handler ran and the process is still running; exit codes per case are recorded in W7
  Edge cases: handler throwing (recorded behaviour); taskkill /F does not raise wantsToQuit (recorded as expected); repeated Alt+F4 while held

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record (W7 section with exit codes for each case) in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`

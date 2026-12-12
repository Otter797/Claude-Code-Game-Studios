# Story 008: Spike W8 — a kill harness of at least 1,000 kills never loses the newest-or-previous complete snapshot

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: L
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Every crash point is repaired by an idempotent reconcile run before each load and write, so the newest complete snapshot is always recoverable. W8 proves it against a real kill harness.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Child IL2CPP release player on the reference machine (ADR-0007), killed from outside. Runs the ADR-0015 D2 and D4 sequences from throwaway spike code; see Open Questions.

**Control Manifest Rules (this layer)**:
- Required: landing a save is `File.Replace(tmp, main, bak0)`, or `File.Move(tmp, main)` when no main exists; backups rotate only after a successful landing.
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 Verification Required, item W8:*

- [ ] A child IL2CPP player writing continuously is killed at least 1,000 times: at the times and pause points a seeded pseudo-random generator picks (the seed is printed at the start of the run and recorded in the spike record, and re-running with the same seed repeats the same kill plan), including a kill at each injected pause between every file step; every restart loads either the newest or the previous complete snapshot, never New while a save existed, and never more than one backup lost.

---

## Implementation Notes

*Derived from ADR-0015 D2, D4 and W8:*

The harness is a parent process that starts the child, kills it at random times and at each pause point injected between the D2 file steps (serialize, tmp write, `Flush(true)`, landing, each rotation move), then runs the D4 reconcile and a load in a fresh child and checks the result against the sequence number the child was writing. Record the kill count per step, the outcomes and any failure in the shared spike record.


Seeded kill plan (2026-12-12 revision): the harness (parent process) draws kill delays and pause-point choices from one `System.Random` seeded with a recorded integer seed (this is throwaway spike code in the Spikes folder, so `System.Random` is allowed there; the product ban of ADR-0005 D7 applies to `StarHaul.Simulation`). A failure is reproduced by rerunning with the recorded seed.
---

## Out of Scope

- Stories 032 to 040: the product write path and reconcile. This spike uses throwaway code that follows D2 and D4, because the product code does not exist until the spikes pass.
- Story 045: lock release on kill.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code and harness)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: W8 — a child IL2CPP player writing continuously is killed >= 1,000 times at seeded times and at every injected pause point; every restart loads the newest or previous complete snapshot, never New while a save existed, never more than one backup lost; same seed reproduces the plan.
  Given: parent harness with `System.Random(seed)`, seed printed and recorded; child writing sequence-numbered snapshots with pause points between serialize, tmp write, `Flush(true)`, landing and each rotation move
  When: the harness runs >= 1,000 kill-restart cycles (random times and each pause point), each followed by reconcile and load in a fresh child
  Then: every load returns sequence N or N-1 of the last write in progress, never New when a save existed, never > 1 backup lost; kill count per step and outcomes in the spike record; rerun with the same seed gives the identical kill plan (compare plan logs)
  Edge cases: kill before the first save ever lands (New is correct then); kill during rotation; any failure logged with seed and cycle index

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record (W8 section with the kill counts and outcomes) in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-001-spike-w1-file-replace-ntfs.md`, `production/epics/persistence-store/story-002-spike-w2-flush-true-reaches-flushfilebuffers.md`, `production/epics/persistence-store/story-003-spike-w3-move-and-directory-move-single-rename.md` (the harness runs the sequences those spikes verify)
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`

## Open Questions

- ADR-0015 lists W8 as a pre-story spike but a kill harness needs a writer to kill. This story assumes spike code that follows D2 and D4. Whether the harness should be re-run against the product store after story 040 is not stated in the ADR; the lead should decide.

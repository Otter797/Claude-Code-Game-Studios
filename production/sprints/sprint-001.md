# Sprint 1 — 2026-12-14 to 2026-12-25

> **Milestone**: A — The Valley Home (`production/milestones/milestone-a-valley-home.md`)
> **Review**: PR-SPRINT CONCERNS (2026-12-12) — taken under the designer's standing approval: T&D-005 up to Must Have and early, T&D-019 down to Should Have, GDT-087 on day 1, GDT-087 added to the dependent stories' files
> **QA Plan**: none yet — run `/qa-plan sprint` before implementation begins (sprint-plan Phase 5, recommended option taken under the designer's standing approval)

## Sprint Goal
The game's assemblies exist, and the determinism primitives (`pcg32/1`, `hash64/1`,
FNV-1a 64, `spotjitter32/1`) and the fixed-tick accumulator run as engine-free code with
their reference tests passing in EditMode — the first Foundation step toward Milestone A's
goal of a valley home that is saved and restored safely.

## Goal Prerequisites
| Needed to show the goal | Status |
|-------------------------|--------|
| The ADR-0004 D4 game assemblies (`StarHaul.Core`, `StarHaul.Simulation`, `StarHaul.Authority`, …) | built by GDT-087 (story written 2026-12-12 for this gap) |
| EditMode test assembly and Unity Test Framework | exists (`StarHaul/Assets/Tests/EditMode/EditModeTests.asmdef`) |
| The S1-bis spike harness for T&D-005 | exists, untracked (`StarHaul/Assets/Spikes/Runtime/S1bisSpike.cs`); story 005 says how to rebuild it if it is gone |
| A scene or player build | None needed: the goal is logic and tests only (T&D-005 runs in the editor harness) |

## Capacity
- Total days: 10 (two weeks at the milestone's assumed 5 days a week; **unmeasured**)
- Buffer (20%): 2 days reserved for unplanned work
- Available: 8 days

Story sizes are converted at **S = 0.4 day, M = 1 day, L = 3 days** (the create-stories
scale: S "a few hours", M "about a day", L "several days"). These sizes and `/estimate`
disagree: summed this way, the three storied epics come to about 130 days against the
estimate's 26. Sprint 1's measured pace decides which is right (milestone review at the end
of sprint 2).

## Tasks

### Must Have (Critical Path)
| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| GDT-087 | **Day 1, checked done that day.** ADR-0004 D4 assemblies with exact references and flags (`game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md`) | Designer + Claude | 0.4 | — | Story file |
| T&D-005 | Spike: real key press seen in frame N (`story-005-spike-input-same-frame-visibility.md`) | Designer (at the PC) + Claude, **first week, before 24 December** | 0.4 | — | Story file |
| T&D-006 | Pcg32 reference outputs (`tick-and-determinism/story-006-pcg32-reference-outputs.md`) | Designer + Claude | 0.4 | GDT-087 | Story file |
| T&D-007 | Pcg32.NextBelow with no float draw (`story-007-pcg32-next-below.md`) | Designer + Claude | 0.4 | T&D-006 | Story file |
| T&D-008 | Pcg32 state round-trip above 2^63 (`story-008-pcg32-state-roundtrip-above-2-63.md`) | Designer + Claude | 0.4 | T&D-006 | Story file |
| T&D-009 | Pcg32.TryRestore rejects inconsistent state (`story-009-pcg32-restore-rejects-inconsistent.md`) | Designer + Claude | 0.4 | T&D-008 | Story file |
| T&D-010 | Hash64.Mix64 reference outputs (`story-010-splitmix64-mix64-reference.md`) | Designer + Claude | 0.4 | GDT-087 | Story file |
| T&D-011 | Hash64.Of two-round mix (`story-011-hash64-two-round-mix.md`) | Designer + Claude | 0.4 | T&D-010 | Story file |
| T&D-012 | Fnv1a64 reference vectors (`story-012-fnv1a64-reference-vectors.md`) | Designer + Claude | 0.4 | GDT-087 | Story file |
| T&D-013 | SpotJitter32 (`story-013-spotjitter32.md`) | Designer + Claude | 0.4 | GDT-087 | Story file |
| T&D-014 | Primitives never throw on overflow (`story-014-primitives-unchecked-no-overflow-throw.md`) | Designer + Claude | 0.4 | T&D-006, 007, 009, 011, 012, 013 | Story file |
| T&D-015 | Forbidden time/random/hash API scan in Simulation (`story-015-simulation-forbidden-api-scan.md`) | Designer + Claude | 0.4 | GDT-087 | Story file |
| T&D-017 | F1 accumulator frame sequence, stall, zero frame (`story-017-f1-sequence-stall-and-zero-frames.md`) | Designer + Claude | 0.4 | GDT-087 | Story file |
| T&D-018 | F1 derived tick cap (`story-018-f1-derived-cap.md`) | Designer + Claude | 0.4 | T&D-017 | Story file |
| T&D-020 | F1 held states keep acc at 0 (`story-020-f1-held-states-zero-acc.md`) | Designer + Claude | 0.4 | T&D-017 | Story file |
| T&D-033 | TickContext/TickOutcome, no frame dt (`story-033-tick-context-and-outcome-no-frame-dt.md`) | Designer + Claude | 0.4 | GDT-087 | Story file |
| T&D-021 | State change stops remaining ticks (`story-021-state-change-stops-remaining-ticks.md`) | Designer + Claude | 0.4 | T&D-017, T&D-033 | Story file |

Must Have: 17 stories, 6.8 days. Order: GDT-087 on day 1 (15 Must Have stories wait on it), T&D-005 in the first week while the designer is at the PC, then the primitives and the accumulator.

### Should Have
| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| T&D-019 | F1 acc bound under both API levels (`story-019-f1-acc-below-tick-dt-both-api-levels.md`) | Designer + Claude | 0.4 | T&D-017 | Story file |
| T&D-023 | PlayerLoopInstaller remove-then-insert (`story-023-installer-remove-then-insert-head-of-update.md`) | Designer + Claude | 0.4 | GDT-087 (001, 003 Complete) | Story file |
| T&D-024 | Installer checks NetworkEarlyUpdate (`story-024-installer-checks-network-early-update.md`) | Designer + Claude | 0.4 | T&D-023 | Story file |

Should Have: 3 stories, 1.2 days (running total 8.0 days). T&D-019 is here because how the suite runs under the second API compatibility level is still open (its engine notes).

### Nice to Have
| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| T&D-026 | FramePipeline slot order (`story-026-frame-pipeline-slot-order.md`) | Designer + Claude | 0.4 | T&D-005 (004 Complete) | Story file |
| T&D-032 | No FixedUpdate / second loop entry scan (`story-032-no-fixedupdate-or-second-loop-entry-scan.md`) | Designer + Claude | 0.4 | GDT-087 | Story file |

All story paths are under `production/epics/`; T&D = `tick-and-determinism`, GDT = `game-data-and-tuning`.

## Carryover from Previous Sprint
| Task | Reason | New Estimate |
|------|--------|-------------|
| — | First sprint | — |

## Risks
| Risk | Probability | Impact | Mitigation |
|------|------------|--------|------------|
| Capacity is a guess (5 days a week assumed); the sprint spans 24–25 December | High | Medium | Record days actually worked; the sprint 2 review resets the pace |
| Story sizes and `/estimate` disagree by about 5× | High | High | This sprint measures it; re-estimate at the end of sprint 2 |
| T&D-005 needs a real (non-virtual) key press at the PC, and the untracked spike harness | Medium | Low |
| GDT-087 is a single gate in front of 15 Must Have stories | Medium | High | Day-1 task, checked done that day |
| T&D-019's second API-level run is undefined | Medium | Low | Should Have; answer the question before starting it | Designer at the PC; story 005 says how to rebuild the harness |
| CI has never run on GitHub (Unity secrets missing) | High | Medium | Tests run locally headless until the designer adds the secrets |

## Dependencies on External Factors
- The designer's time over the holiday period.
- GitHub secrets `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` for CI (not blocking: tests run locally).

## Definition of Done for this Sprint
- [ ] All Must Have tasks completed
- [ ] All tasks pass acceptance criteria
- [ ] QA plan exists (`production/qa/qa-plan-[sprint-slug]-[date].md`, from `/qa-plan sprint`)
- [ ] All Logic/Integration stories have passing unit/integration tests
- [ ] Smoke check passed (`/smoke-check sprint`)
- [ ] QA sign-off report: APPROVED or APPROVED WITH CONDITIONS (`/team-qa sprint`)
- [ ] No S1 or S2 bugs in delivered features
- [ ] Design documents updated for any deviations
- [ ] Code reviewed and merged

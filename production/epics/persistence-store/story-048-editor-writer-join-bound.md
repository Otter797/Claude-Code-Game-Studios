# Story 048: On Play Mode exit and `Application.quitting` the writer is joined within `quit_drain_timeout_s` and then told to stop

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: On `ExitingPlayMode` and `Application.quitting` the store stops the queue, joins the writer for at most `quit_drain_timeout_s` (blocking is acceptable in the editor), then closes the lock. If the join times out the writer is told to stop and starts no further file operation; at worst it finishes the one in progress, which the next Play Mode's reconcile handles.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `quit_drain_timeout_s` (default 3 s) is Session & Authority's tuning value, passed in as plain config.

**Control Manifest Rules (this layer)**:
- Required: editor Play Mode exit joins the writer within `quit_drain_timeout_s` and closes the lock; the writer is stopped with its owner's teardown.

---

## Acceptance Criteria

*From ADR-0015 D8 (Editor) and Risks:*

- [ ] With the bound injected as 0.2 s (in place of `quit_drain_timeout_s`'s 3 s) and a fake that blocks a write longer than that, the stop returns after at least 0.2 s and at most 0.3 s (tolerance +0.1 s), the writer starts no new file operation after the stop signal (observed on the fake), the lock is closed afterwards, and with a fake that finishes in time the join returns within 0.1 s of the writer ending.

---

## Implementation Notes

*Derived from ADR-0015 D8:*

The stop signal is checked between file steps, not inside one. A stopped writer that is abandoned never keeps the process alive (story 021's `IsBackground`).


Bound and tolerance (2026-12-12 revision): `quit_drain_timeout_s` is passed in as plain config (default 3 s, minimum 1 s in the GDD), so a test injects a smaller value (the injected bound is a test constant, not a tuning value) to keep the suite fast. Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc: bound 0.2 s, tolerance +0.1 s (thread scheduling slack); the tolerance can widen if CI timing proves noisy, the bound check (never more than bound plus tolerance) is the point.
---

## Out of Scope

- The built-player quit drain (story 049, `session-and-authority` epic's quit bridge).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveStoreEditorHooks.cs`
- `StarHaul/Assets/Scripts/Persistence/SaveWriterThread.cs`
- `StarHaul/Assets/Tests/PlayMode/Persistence/WriterJoinBoundTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With the bound injected as 0.2 s and a write blocked longer, stop returns after >= 0.2 s and <= 0.3 s, no new file operation starts after the stop signal, the lock is closed; with a write finishing in time, the join returns within 0.1 s of the writer ending.
  Given: real writer thread; recording fake that blocks a write for e.g. 2 s (and a second fake that finishes after 0.05 s); bound 0.2 s, tolerance 0.1 s (provisional test constants)
  When: stop is called with the write in progress, timed with `Stopwatch`; then the same with the fast fake
  Then: blocked case: 0.2 s <= elapsed <= 0.3 s; fake records no file operation started after the stop timestamp; lock closed; fast case: join returns <= 0.1 s after the writer's end timestamp
  Edge cases: stop signal checked only between file steps (an in-progress step is not interrupted); abandoned writer is background (story 021); upper bound is CI-timing sensitive, widen the tolerance rather than drop the bound

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `StarHaul/Assets/Tests/PlayMode/Persistence/WriterJoinBoundTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-021-writer-thread-lifecycle.md`, `production/epics/persistence-store/story-006-spike-w6-writer-thread-lifetime.md`
- Unlocks: `production/epics/persistence-store/story-047-play-mode-exit-releases-lock-and-resets-statics.md`

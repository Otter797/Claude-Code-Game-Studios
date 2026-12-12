# Story 002: Spike W2 — `FileStream.Flush(true)` reaches `FlushFileBuffers` under IL2CPP

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: `save.tmp` is flushed with `FileStream.Flush(true)` and closed before it is landed; `FileOptions.WriteThrough` is not used unless W2 shows `Flush(true)` does not reach `FlushFileBuffers`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Not covered by the engine reference for IL2CPP. Fallbacks, also unverified: `FileOptions.WriteThrough`, then a P/Invoke of `FlushFileBuffers` on the stream's `SafeFileHandle`.

**Control Manifest Rules (this layer)**:
- Required: `save.tmp` is flushed with `FileStream.Flush(true)` and closed first.
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 Verification Required, item W2:*

- [ ] In an IL2CPP release player, `FileStream.Flush(true)` reaches the Win32 `FlushFileBuffers` (observed with Process Monitor); if it does not, the first fallback (`FileOptions.WriteThrough`) and then the P/Invoke fallback are tried and the one that works is recorded in the spike record.

---

## Implementation Notes

*Derived from ADR-0015 D2 step 3 and W2:*

Write a file the way D2 step 3 does (`FileMode.Create`, `FileAccess.Write`, `FileShare.None`, write, `Flush(true)`, close) and capture the file system calls with Process Monitor. Record the trace excerpt or a description in the shared spike record. If `Flush(true)` is not seen to reach `FlushFileBuffers`, the chosen fallback changes story 032's write step; record that in the spike record and in Open questions below.

---

## Out of Scope

- Story 032: the product write sequence.
- Story 001: `File.Replace`.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: In an IL2CPP release player, FileStream.Flush(true) reaches the Win32 FlushFileBuffers (observed with Process Monitor); if not, WriteThrough and then the P/Invoke fallback are tried and the working one recorded.
  Given: an IL2CPP release player (managed stripping Minimal) on the reference machine; Process Monitor filtered to the player process and the spike file path
  When: the spike opens a FileStream, writes a known payload and calls Flush(true), then closes it
  Then: Process Monitor shows a FlushBuffersFile operation on that path between the last WriteFile and CloseFile; the W2 section records the trace excerpt; if absent, the same run with FileOptions.WriteThrough, then with the P/Invoke FlushFileBuffers call, is recorded and the first one showing the flush is named as the chosen mechanism
  Edge cases: Flush(false) as a control (no FlushBuffersFile expected); Mono editor run recorded for comparison; a fallback that also shows no flush is recorded as failed, not omitted

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record (W2 section with the Process Monitor observation) in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`

# Epic: Persistence store

> **Layer**: Foundation
> **GDD**: None of its own (infrastructure); write-path rules in design/gdd/save-and-load.md
> **Architecture Module**: Persistence store (infra)
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories persistence-store`
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

The Persistence store is the infrastructure that turns a `SaveModel` snapshot into files on a Windows disk and back. It has no GDD of its own; the rules it must obey are the write-path parts of `design/gdd/save-and-load.md` (R1, R3, R7 to R9, F3, F4), and the framing of the document (`SaveModel`, `formatVersion`, migrations, retired ids, load results, per-system mappers) is the separate epic `save-and-load`, which sits on top of this one. Per architecture.md's Module Ownership table the store owns the save files, the backups, the lock file, the note file and the writer thread. It exposes `ISaveStore`, `ISaveFiles` and `ISaveSerializer`, with the writer thread behind `ISaveQueue`, and it consumes the immutable snapshots that Session & Authority takes (S&A is the sole caller of `ISaveQueue`).

What it builds, from the Accepted ADRs. ADR-0002 fixes one human-readable JSON document per installation, written only by the host at safe points, with an integer `formatVersion`, a temporary file in the same folder, three backups, a lock file that refuses a second hosting process, and the rule that leaving a run is a death. ADR-0003 moves the writing off the main thread: a save point only takes an immutable snapshot (budget under 1 ms at 2,000 pieces, ADR-0007), and one background writer takes the newest snapshot, serializes it and runs the write. The queue holds at most one pending snapshot and one pending play-time note, each newest-wins within its kind. Run start, run end, abandoned-run resolution and migration are waited writes, and `LoadAndWait` has no timeout. ADR-0013 fixes format version 1 and the number rules the serializer must meet: every 64-bit value is a plain JSON integer, never a double, identical under every Windows culture. ADR-0015 amends ADR-0002 with the Windows write path. Saves live under `Application.persistentDataPath/Saves/current/`, with `companyName` `TameOtter` and `productName` `StarHaul` frozen at the first save story and guarded by an EditMode test. A write is serialize, `save.tmp`, `Flush(true)`, `File.Replace` into the staging backup `bak0`, then rotation. One idempotent reconcile step repairs every crash point before each load and each write. The serializer is ADR-0004's hand-written `StrictJsonReader` plus a streaming `JsonTokenWriter` extended for int64, with no Newtonsoft. Snapshots are pooled flat buffers (three sets), and a narrow `ISaveWriter` interface lives in `StarHaul.Simulation`. New game archives `current/` with one `Directory.Move`. The lock is `Saves/save.lock` outside `current/`, opened only by `LoadAndWait` and held until the store closes. The title screen reads nothing in `Saves/`.

TR split with `save-and-load` (each `save` TR is in exactly one epic). This epic holds the TRs about the file write path, the writer thread and queue, backups, lock and note files, and the serializer: TR-save-001, 002, 005, 006, 007, 008, 009, 014, 015. TR-save-014 (the `LoadAndWait` and file-size budgets) is here because the budget is the snapshot, serializer and write-path budget of ADR-0007 and ADR-0015. `save-and-load` holds TR-save-003, 004, 010, 011, 012, 013.

Engine risk is HIGH, and none of it is confirmed by the engine reference: the folder has no core, scripting, file or threading page. ADR-0015 lists nine unverified items, W1 to W9, that must pass in an IL2CPP release player on the reference machine (ADR-0007) before the first save story. The first story must run them: W1 `File.Replace` on NTFS, W2 `FileStream.Flush(true)` reaching `FlushFileBuffers`, W3 `File.Move` and `Directory.Move` as a single rename, W4 the `FileShare.None` lock, W5 `persistentDataPath` for non-ASCII user names, W6 a background writer thread that is joined or abandoned correctly on Play Mode exit, W7 `wantsToQuit` under IL2CPP including window close, W8 a kill harness of at least 1,000 kills, W9 byte-identical output under `de-DE` and `tr-TR`. ADR-0013's freeze also waits on the 2,000-piece / 1 ms snapshot spike (ADR-0007, ADR-0003 Verification 1; spike S6 already measured 0.07 to 0.17 ms p95 with 0 bytes allocated for a pooled flat snapshot). Allocation is measured with `ProfilerRecorder`, never `GC.GetAllocatedBytesForCurrentThread()`.

Assembly and tier placement (ADR-0001, ADR-0004 D4): the store and serializer live in `StarHaul.Persistence` (may reference Simulation and Core). `StarHaul.Simulation` holds `SaveModel`, `SaveDocument`, `ISaveWriter` and the migrations and must never reference Persistence. The writer thread makes no engine call. The path, build version and fingerprint are captured on the main thread at open (TR-save-006). `StarHaul.Authority` references Persistence. Persistence sits at step 5 of the initialisation order, after the catalog and Input.

Dependencies: `game-data-and-tuning` (the `StrictJsonReader`, `JsonTokenWriter` and `IHash256` seam in `StarHaul.Core`, and the store's tuning values, `replace_retry_count`, `replace_retry_delay_s` and `note_interval_s`, with the F4 constraint). Its caller `session-and-authority` is built after it (build order game-data-and-tuning, tick-and-determinism, persistence-store, session-and-authority; producer review 2026-12-12): it is the sole caller of `ISaveQueue`, owns the waited-write timeout and the quit drain, and calls `LoadAndWait` right after `StartSolo()`. Epics that build on it: `save-and-load` (framing, migrations and the per-system mappers over the store's write path and load), and every Simulation owner that writes its part through `ISaveWriter`.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0002 | One versioned human-readable JSON save, written only by the host at safe points; temp file, replace, three backups, lock file; leaving a run is a death; Simulation never touches the disk | HIGH |
| ADR-0003 | Saves written off the main thread by a single writer behind `ISaveQueue`; immutable snapshot under 1 ms at 2,000 pieces; one pending snapshot and one pending note; waited writes; play-time note; `LoadAndWait` through the writer | HIGH |
| ADR-0007 | One reference machine and one budget table: snapshot under 1 ms on the main thread at 2,000 pieces; `LoadAndWait` median under 1,000 ms | HIGH |
| ADR-0013 | Save format version 1 and note format version 1; 64-bit values as plain JSON integers, culture-invariant, read without a double | HIGH |
| ADR-0015 | Windows write path: `persistentDataPath/Saves/current/`, temp, `Flush(true)`, `File.Replace` into `bak0`, rotate; idempotent reconcile; `StrictJsonReader` plus streaming token writer; lock, New game as one `Directory.Move`; quit and Play Mode exit | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-save-001 | One JSON document; host's writer only; separate play-time note (R1) | ADR-0002, ADR-0003 ✅ |
| TR-save-002 | Culture-invariant numbers; lossless int64 literals; int64 ms clocks (R1, OQ11, OQ17, AC44) | ADR-0013, ADR-0015 ✅ |
| TR-save-005 | Temp, flush, replace, 3 backups, lock; recovery outcomes 1–4 (R3) | ADR-0015 ✅ |
| TR-save-006 | Writer thread calls no engine API; path/version/fingerprint captured at open (R3) | ADR-0003, ADR-0015 ✅ |
| TR-save-007 | Lock held Loading→Closed; Play Mode exit release; static reset (R3, AC51) | ADR-0015 ✅ |
| TR-save-008 | Store state machine; ≤1 snapshot + 1 note pending; retry with whole model | ADR-0003 ✅ |
| TR-save-009 | Per-write retry budget; constraint vs waited-write timeout, CI-checked (R9, F4) | ADR-0003 ✅ |
| TR-save-014 | `LoadAndWait` <1 s and file <1,024 KB at 2,000 pieces (AC25, F3) | ADR-0007, ADR-0015 ✅ |
| TR-save-015 | New game archives by one directory move of `current/` and draws a new profileSeed (R8) | ADR-0015 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Spike items W1–W9 of ADR-0015 passed in an IL2CPP release player and recorded, before the first save story
- Every acceptance criterion of design/gdd/save-and-load.md that tests the write path verified (this epic has no GDD of its own; the write-path ACs are 18, 19, 21–23, 25, 35, 36, 40, 44 and 49–52 of the 54; the others belong to `save-and-load`)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)

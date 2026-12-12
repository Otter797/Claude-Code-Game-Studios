# Epic: Persistence store

> **Layer**: Foundation
> **GDD**: None of its own (infrastructure); write-path rules in design/gdd/save-and-load.md
> **Architecture Module**: Persistence store (infra)
> **Status**: Ready
> **Stories**: 55 stories, listed in the Stories table below (stories 001 to 010 are the spike stories)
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

## Stories

| # | Story | Type | Status | ADR |
|---|-------|------|--------|-----|
| 001 | Spike W1 — `File.Replace` swaps in one call on NTFS under IL2CPP and Mono | Integration | Ready | ADR-0015 |
| 002 | Spike W2 — `FileStream.Flush(true)` reaches `FlushFileBuffers` under IL2CPP | Integration | Ready | ADR-0015 |
| 003 | Spike W3 — `File.Move` and `Directory.Move` are a single rename; a held file blocks the folder move | Integration | Ready | ADR-0015 |
| 004 | Spike W4 — a `FileShare.None` lock refuses a second process, dies with its process, and is released on Play Mode exit | Integration | Ready | ADR-0015 |
| 005 | Spike W5 — `persistentDataPath` is the same in editor and player, writable without admin, and works with a non-ASCII user name | Integration | Ready | ADR-0015 |
| 006 | Spike W6 — a background writer thread runs under IL2CPP, never holds the process open, and is joined on Play Mode exit | Integration | Ready | ADR-0015 |
| 007 | Spike W7 — `wantsToQuit` holds a quit under IL2CPP, for `Application.Quit()` and for window close | Integration | Ready | ADR-0015 |
| 008 | Spike W8 — a kill harness of at least 1,000 kills never loses the newest-or-previous complete snapshot | Integration | Ready | ADR-0015 |
| 009 | Spike W9 — writer and reader give byte-identical files and identical values under `de-DE` and `tr-TR` | Integration | Ready | ADR-0015 |
| 010 | Spike — a pooled 2,000-piece snapshot costs under 1 ms on the main thread | Integration | Ready | ADR-0007 |
| 011 | `companyName` and `productName` equal committed constants, guarded by an EditMode test | Logic | Ready | ADR-0015 |
| 012 | `StarHaul.Persistence` assembly, the `ISaveFiles` seam and an in-memory fake that can inject blocked operations | Logic | Ready | ADR-0015 |
| 013 | Real `ISaveFiles` over `System.IO` on NTFS | Integration | Ready | ADR-0015 |
| 014 | `ISaveWriter` and `ISavePartWriter<T>` in `StarHaul.Simulation`, with no double method and no reference to Persistence | Logic | Ready | ADR-0015 |
| 015 | `JsonSaveWriter` writes every int64 as a plain integer literal by its own digit loop | Logic | Ready | ADR-0015 |
| 016 | `JsonSaveWriter` output is UTF-8 without BOM, LF, two-space indented, with JSON string escaping | Logic | Ready | ADR-0015 |
| 017 | The same snapshot always gives the same bytes: member order and ascending numeric keys | Logic | Ready | ADR-0015 |
| 018 | `SaveDocument.TryGetInt64` and `TryGetInt32` read integers from token digits, never through a double | Logic | Ready | ADR-0015 |
| 019 | An architecture test bans double, culture-aware number calls and JSON libraries from save code | Logic | Ready | ADR-0015 |
| 020 | A pool of three snapshot buffer sets with single-owner hand-off and zero allocation per save point | Logic | Ready | ADR-0015 |
| 021 | One dedicated background writer thread, owned by the store, with no static state | Logic | Ready | ADR-0003 |
| 022 | The writer catches every error, fails every pending wait, reports on the main thread and stays alive | Logic | Ready | ADR-0003 |
| 023 | The queue holds at most one pending snapshot and one pending note, newest wins within each kind | Logic | Ready | ADR-0003 |
| 024 | `Request` returns at once and does no file or serialization work on the calling thread | Logic | Ready | ADR-0003 |
| 025 | `RequestAndWait` completes with success, failure or timed-out, and refuses other requests until it does | Logic | Ready | ADR-0003 |
| 026 | The store state machine: Closed, Loading, Idle, Writing, Failed write, Draining, Refused | Logic | Ready | ADR-0003 |
| 027 | A save written through the real writer thread under `de-DE` holds `playTimeMs` as the exact plain integer (AC 44) | Logic | Ready | ADR-0015 |
| 028 | Path, build version and fingerprint are captured on the main thread at open; the writer calls no engine API | Logic | Ready | ADR-0015 |
| 029 | One retry budget per write: attempts, delays and a single reported failure (AC 22) | Logic | Ready | ADR-0015 |
| 030 | The store takes its three tuning values as plain config and applies a change live | Logic | Ready | ADR-0004 |
| 031 | The F4 constraint CI test: retry time stays under half the waited-write timeout (AC 23) | Logic | Ready | ADR-0003 |
| 032 | A write serializes, writes `save.tmp`, flushes, closes and lands it by `File.Replace` into `bak0` | Logic | Ready | ADR-0015 |
| 033 | After a failed `File.Replace` the writer decides from the files present, never from the error code | Logic | Ready | ADR-0015 |
| 034 | Backups rotate once per successful landing, never on a retry or a failed write (AC 50, first part) | Logic | Ready | ADR-0015 |
| 035 | The first write (no main file yet) lands by `File.Move` and no load ever finds nothing (AC 50, second part) | Logic | Ready | ADR-0015 |
| 036 | A failed write is retried with the whole model by the next snapshot; a failed note never fails the store (AC 52) | Logic | Ready | ADR-0003 |
| 037 | Reconcile finishes a pending rotation from wherever it stopped | Logic | Ready | ADR-0015 |
| 038 | With no main file, reconcile promotes a complete `save.tmp` and deletes one that does not parse (AC 49) | Logic | Ready | ADR-0015 |
| 039 | A valid main file loads and a stray `save.tmp` is deleted, never loaded (AC 36) | Logic | Ready | ADR-0015 |
| 040 | Reconcile from every row of the crash table ends in one stable state and loads the expected snapshot | Logic | Ready | ADR-0015 |
| 041 | The play-time note is written by temp, flush and replace (or move), with its own budget, and a failure is only logged | Logic | Ready | ADR-0015 |
| 042 | Reconcile repairs the play-time note's files the same way, without backups | Logic | Ready | ADR-0015 |
| 043 | `LoadAndWait` runs on the writer: lock, reconcile, read `save.json` then `bak1` to `bak3`, with no time-out | Logic | Ready | ADR-0003 |
| 044 | A second process opening the store is refused as locked, writes nothing, and the first keeps saving (AC 35, first part) | Integration | Ready | ADR-0015 |
| 045 | A killed process leaves no stale lock: the next instance loads normally (AC 35, second part) | Integration | Ready | ADR-0015 |
| 046 | Only `LoadAndWait` opens the store; the title screen and a non-hosting process read nothing in `Saves/` | Logic | Ready | ADR-0015 |
| 047 | Play Mode exit releases the lock and statics reset, so re-entering Play Mode is not Refused: locked (AC 51) | Integration | Ready | ADR-0015 |
| 048 | On Play Mode exit and `Application.quitting` the writer is joined within `quit_drain_timeout_s` and then told to stop | Integration | Ready | ADR-0015 |
| 049 | `Drain` writes what waits plus a final note, never blocks the main thread and never takes a new snapshot | Logic | Ready | ADR-0003 |
| 050 | New game archives `current/` with one `Directory.Move` and starts from an empty `current/` (AC 18) | Integration | Ready | ADR-0015 |
| 051 | A New game blocked by a held file changes nothing and leaves no partial archive (AC 19) | Integration | Ready | ADR-0015 |
| 052 | New game twice in the same second gives two distinct, complete archive folders (AC 40) | Logic | Ready | ADR-0015 |
| 053 | New game draws a new `profileSeed` from the injected random source (AC 45, New game clause) | Logic | Ready | ADR-0015 |
| 054 | A generated 2,000-piece save is under 1,024 KB and its measured size is recorded against F3 (AC 21) | Logic | Ready | ADR-0007 |
| 055 | `LoadAndWait` median is under 1,000 ms for a 2,000-piece save in a built player (AC 25) | Integration | Ready | ADR-0007 |

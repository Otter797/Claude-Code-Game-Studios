# ADR-0015: Windows Save Write Path and Save Serializer — Amendment to ADR-0002

## Status
Accepted

> **Accepted 2026-11-30 by the designer** (`/architecture-decision accept ADR-0015`), after the technical director's review (APPROVE WITH CHANGES). W1–W9 must still pass before the first save story; the final `companyName` is still to be chosen.

> Written 2026-11-30 under the designer's standing approval: at each design choice the recommended option was taken and is recorded under "Choices taken on the designer's behalf". **Acceptance is the designer's** (`/architecture-decision accept ADR-0015`); nothing here is accepted automatically.

## Date
2026-11-30

## Last Verified
2026-11-30

## Decision Makers
Designer (project owner), through the standing approval of 2026-11-30 (recommended option taken at every choice); drafted with Claude (`/architecture-decision`, normal authoring). Engine-specialist validation (step 5.5) and the technical-director gate TD-ADR (step 5.6): **NOT ASSESSED** — skipped for this draft at the caller's direction; both should run before acceptance. TD review 2026-11-30: APPROVE WITH CHANGES; changes applied. **Awaiting the designer:** the final `companyName` (D1).

## Summary
ADR-0002 promised a save whose main file is never absent and left the serializer and save folder to "the first save story", but no Windows file replace is guaranteed atomic and ADR-0013 now requires exact 64-bit integers that a double-based JSON library cannot promise. This ADR amends ADR-0002 (without editing it): saves live under `Application.persistentDataPath/Saves/`, are written by ADR-0003's single background writer from pooled flat snapshot buffers through a temporary file, `Flush(true)` and `File.Replace` into a staging backup, with backups rotated only after a successful replace and every crash point recoverable at load; the serializer is ADR-0004's hand-written `StrictJsonReader` plus a streaming `JsonTokenWriter` extended for int64, not Newtonsoft.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#; target player Windows x64 **IL2CPP** (managed stripping `Minimal`, the project's setting per the 2026-11-30 spike) |
| **Domain** | Core (scripting runtime, file I/O, threading, application lifecycle) |
| **Layer** | Foundation (architecture.md layer map: Save & Load / Persistence store) |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md); `docs/engine-reference/unity/` has no core, scripting, file or threading page |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`; `docs/engine-reference/unity/` searched for `persistentDataPath`, `File.Replace`, `wantsToQuit`, threads and write-through (no coverage); `docs/architecture/spikes/2026-11-30-engine-spikes.md` (S4 `Application.wantsToQuit`, S6 pooled snapshot, V3/V4/V10 IL2CPP, "Other facts observed": Newtonsoft); ADR-0002, ADR-0003, ADR-0004 (D3, D4), ADR-0007 (Loading budgets), ADR-0013; `docs/architecture/architecture.md` (Data Flow 4–5, ADR Audit, Required ADRs row 5, QQ-05); `StarHaul/Packages/packages-lock.json`; `StarHaul/ProjectSettings/ProjectSettings.asset` (`companyName: DefaultCompany`, `productName: StarHaul`) |
| **Post-Cutoff APIs Used** | None new in Unity 6. Engine calls: `Application.persistentDataPath` (read once, main thread), `Application.wantsToQuit` / `Application.Quit()` / `Application.quitting` (**verified by spike S4 in the Mono Windows player only**; IL2CPP is unverified, W7), `EditorApplication.playModeStateChanged` (editor only). Everything else is .NET class library: `FileStream` + `Flush(true)`, `File.Replace`, `File.Move`, `Directory.Move`, `FileShare.None`, `System.Threading.Thread` — none is covered by the spike or the engine reference for IL2CPP on 6000.3.29f1. |
| **Verification Required** | **Verified (spike, 2026-11-30):** `Application.wantsToQuit` returning false holds the quit, the player keeps running, a later `Application.Quit()` raises it again and `true` quits with exit code 0 (S4, **Mono player only**; the IL2CPP case is W7); a pooled flat 2,000-piece snapshot is p95 0.07–0.17 ms with 0 bytes allocated (S6); `noEngineReferences` Core assemblies compile and run under IL2CPP at `Minimal` stripping (V4, V10). **Unverified — must pass before the first save story (spike W1–W9):** **(W1)** `File.Replace(tmp, main, bak0)` on NTFS under IL2CPP (and Mono, for the editor) swaps in one call, leaves the old main as `bak0`, and throws (rather than succeeding) when `main` does not exist; record the exception types and `HResult`s for "destination missing", "file in use" and "unable to move replacement". **(W2)** `FileStream.Flush(true)` reaches the Win32 `FlushFileBuffers` in the IL2CPP class library (observable with Process Monitor); fallbacks, also unverified: `FileOptions.WriteThrough`, then a P/Invoke of `FlushFileBuffers` on the stream's `SafeFileHandle`. **(W3)** `File.Move` and `Directory.Move` on one NTFS volume are a single rename under IL2CPP, and `Directory.Move` fails without moving anything when another process holds a file inside the folder. **(W4)** A `FileStream` opened with `FileShare.None` on `save.lock` refuses a second process (sharing-violation `IOException`), is released by the OS when the process is killed, and is released in the editor when Play Mode exits with domain reload off. **(W5)** `Application.persistentDataPath` in an IL2CPP Windows player equals the editor's, is writable without admin rights, and works under a Windows user name with non-ASCII characters. **(W6)** A dedicated `System.Threading.Thread` with `IsBackground = true` runs under IL2CPP, never keeps the player process alive after `Application.Quit()`, and is joined (or abandoned within its bound) on `EditorApplication.playModeStateChanged` → `ExitingPlayMode` with domain reload off, leaving no writer thread in the next Play Mode (ADR-0003 Verification 3). **(W7)** In an IL2CPP player: (a) S4's script case — `Application.Quit()` raises `wantsToQuit`, `false` holds the quit with the player still running, and a later `Application.Quit()` with `true` quits with exit code 0 (S4 ran this in the Mono player only); (b) closing the window (title-bar close, Alt+F4) raises `wantsToQuit` and honours `false` — S4 only called `Application.Quit()` from script. **(W8)** A kill harness: a child IL2CPP player writing continuously is killed at random points (≥ 1,000 kills, including between every file step via an injected pause); every restart loads either the newest or the previous complete snapshot, never New while a save existed, and never more than one backup lost. **(W9)** Writer and reader produce byte-identical files and identical values with `CurrentCulture` and `CurrentUICulture` set to `de-DE` and `tr-TR` on both threads, with every int64 field at `long.MaxValue`, `long.MinValue` and 2^53 + 1, and a generator word above 2^63 (ADR-0013 Verification 1). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0002 (Accepted) — the ADR this amends; ADR-0003 (Accepted) — single background writer, save queue, note, quit drain; ADR-0004 (Accepted) — `StrictJsonReader`/`JsonTokenWriter` in engine-free `StarHaul.Core`; ADR-0013 (Accepted) — format-1 fields and number rules, pooled flat snapshot; ADR-0007 (Accepted) — `LoadAndWait` and snapshot budgets; ADR-0001 (Accepted) — only the host writes |
| **Enables** | The first save story, the first play-time-note story, the New game / archive story (Save & Load R8) and the quit story (Session & Authority R13) |
| **Blocks** | Every story that writes or reads a file in the save folder: the save store, the note, the lock, the archive, the quit drain |
| **Ordering Note** | Must be Accepted, and spike W1–W9 run, before the first save story. It amends ADR-0002 without replacing it: ADR-0002 stays Accepted and in force except for the clauses listed under "What this changes in ADR-0002". It changes no saved field: format 1 is ADR-0013's. |

## Context

### Problem Statement
ADR-0002 fixed the write as "temporary file, flush, then in a single operation make the temporary file the main file while the previous main becomes backup 1 … no moment at which the main file is absent", and left the serializer and the save folder to the first save story. Since then:

- Save & Load OQ13 (a) found that no Windows replace guarantees that outcome: Win32 `ReplaceFile` has a documented failure mode that leaves the old main under the backup name and the new file under the temporary name, and it fails outright when no main file exists yet. (b) Shifting backups before a replace that may fail and be retried wears backup 3 away. (c) "Only a hosting process opens the store" is not reconciled with `LoadAndWait` at boot. (d) New game's copy-then-remove archive is not atomic. (e) The quit drain's bounded wait has no owner.
- Save & Load R3 (revision 2) states four required outcomes whatever the mechanism: the newest complete snapshot always loads (promote a complete temporary file when the main is missing), rotation once per successful replace, a first-write path, and the note written the same way.
- ADR-0013 requires every 64-bit value as a plain JSON integer read back without a double, unsigned words as their `long` bit pattern, culture-invariant (Save & Load OQ17).
- ADR-0013's spike note: the in-memory snapshot must be pooled flat buffers.
- `com.unity.nuget.newtonsoft-json` 3.2.2 is now resolved in the project as a transitive dependency (spike "Other facts observed"; `packages-lock.json` lists it under `com.unity.pipeline` 1.0.1, not under NGO 2.14.0), so "no JSON package is present" no longer holds and the choice must be explicit.

### Constraints
- ADR-0002: one human-readable JSON document per installation, host only, three backups, a lock, migrations on `SaveDocument`, no serializer library type in any interface.
- ADR-0003: one background writer that makes no engine call; snapshot < 1 ms on the main thread at 2,000 pieces with near-zero managed allocation on either thread in steady state; quit only drains and writes a final note; correctness never depends on quit.
- ADR-0004: `StarHaul.Core` and `StarHaul.Simulation` are `noEngineReferences: true`; the reader keeps every number as its text token; no JSON package added without technical-director sign-off.
- ADR-0007: `LoadAndWait` median < 1,000 ms for a 2,000-piece save of the previous format; file < 1,024 KB (Save & Load F3, AC 25).
- Windows x64 only, IL2CPP release players; one hobby developer.

### Requirements
- Killing the process, or losing power, at any instant never loses the whole save and never loads an older snapshot than the newest complete one on disk (except after power loss, see Risks).
- Repeated failed writes never consume backups.
- No 64-bit value passes through `double`; output identical under every culture.
- Zero steady-state managed allocation for a save point on the main thread and near-zero on the writer.
- A quit waits for the pending write within Session & Authority's bounds and never hangs the process.

## Decision

**Saves live in `persistentDataPath/Saves/current/`, are written by the single background writer from pooled flat snapshots through a streaming token writer, landed by temp → `Flush(true)` → `File.Replace` into a staging backup → rotate, and every crash point is repaired by one idempotent reconcile step that runs before each load and each write.**

### D1. Where saves live
- **Root:** `Application.persistentDataPath + "/Saves"`, read **once on the main thread** when the store opens and passed to the writer as a string (ADR-0003; TR-save-006). On Windows this is the per-user `LocalLow\<companyName>\<productName>` folder (W5): per-user, no admin rights, the same folder for the editor and a built player (Save & Load R3 expects a second copy to be refused).
- **Layout:**

  | Path under `Saves/` | What |
  |---|---|
  | `save.lock` | The lock file — **outside** `current/` so the archive move never touches it |
  | `current/save.json` | Main document (ADR-0013 format) |
  | `current/save.tmp` | Temporary file of the write in progress |
  | `current/save.bak0` | Staging backup: the previous main, only between a replace and its rotation |
  | `current/save.bak1` … `save.bak3` | Backups, newest first (ADR-0002: three) |
  | `current/playtime.json`, `current/playtime.tmp` | Play-time note and its temporary file |
  | `current/save.v<N>.premigration` | ADR-0002 D7, outside rotation, never deleted by the game |
  | `current/save.recovered-<n>.json` | Save & Load R5, outside rotation, never deleted by the game |
  | `archive/<yyyy-MM-dd_HH-mm-ss>[-k]/` | A whole former `current/` (D7) |

- **The path depends on `companyName` and `productName`.** `companyName` is still `DefaultCompany`. Both are **frozen at the first save story**. **Design item, awaiting the designer:** the final `companyName` must be chosen before the first save story starts (it is not a standing-approval choice: it names the player-visible save folder) and an EditMode test fails if either differs from a committed constant; changing either later is a migration story that moves the folder. This meets ADR-0002 Verification 2's "stable if the company or product name changes" by forbidding the change rather than surviving it.
- **"Open save folder"** opens `Saves/` (Save & Load R4, R8).

### D2. The write (main document)
One write, run on the writer thread, with **one retry budget per write** (Save & Load R9, F4: `replace_retry_count` × `replace_retry_delay_s`, shared by every file operation below; a sharing-violation `IOException` waits and retries, any other error fails the write):

1. **Reconcile** (D4).
2. **Serialize** the snapshot into the writer's reused UTF-8 output buffer (D5).
3. **Write the temporary file:** open `save.tmp` with `FileMode.Create`, `FileAccess.Write`, `FileShare.None`; write the buffer; `FileStream.Flush(true)` (to disk, W2); close. `FileOptions.WriteThrough` is **not** used unless W2 shows `Flush(true)` does not reach `FlushFileBuffers`.
4. **Land it:**
   - main exists → `File.Replace(save.tmp, save.json, save.bak0)`: one call makes the new file main and the old main `bak0` (W1).
   - main absent (first write, or a reconcile left none) → `File.Move(save.tmp, save.json)` (W3).
   - If `File.Replace` throws, the writer does **not** branch on the error code; it looks at the files: if `save.json` is now absent and `save.tmp` exists (the "unable to move replacement" case), it runs `File.Move(save.tmp, save.json)` within the same budget; otherwise nothing has changed and the operation is retried.
5. **The write has succeeded** once `save.json` holds the new bytes. Success is reported now.
6. **Rotate** (only after a success, so a retried or failed write never shifts a backup — OQ13b): delete `bak3`; `bak2 → bak3`; `bak1 → bak2`; `bak0 → bak1`, each a `File.Move`. A rotation error is logged and left for the next reconcile; it never fails the write or shows "Unsaved changes".

### D3. The play-time note
Same writer, same steps, its own files: `playtime.tmp` → `Flush(true)` → `File.Replace(playtime.tmp, playtime.json, null)` (no backup), or `File.Move` when no note exists. Fields exactly ADR-0013's note table. A failed note write is logged only and never changes the store's state (Save & Load R3 outcome 4); it shares R9's budget model but has its own budget per note write.

### D4. Reconcile — one idempotent repair, before every load and every write
Run by the writer only, holding the lock:

1. **Finish a pending rotation:** if `bak0` exists, run D2 step 6 from wherever it stopped (each move only if its source exists and its target is free; `bak3` deleted only if `bak2` exists). Re-running after a crash at any point gives the same result.
2. **Main missing:** if `save.tmp` exists, parses (D5 reader) and is consistent (Save & Load: `formatVersion` known, no duplicate keys), `File.Move(save.tmp, save.json)` — the newest complete snapshot is promoted (Save & Load R3 outcome 1). A `save.tmp` that does not parse is deleted.
3. **Main present:** a leftover `save.tmp` is deleted, never loaded (ADR-0002 D6 as written).
4. The same three steps for `playtime.*` (without backups).

**What each crash point leaves, and what the next start loads:**

| Process killed or power lost … | On disk | Next start loads |
|---|---|---|
| while writing `save.tmp` | old main, torn tmp | old main; tmp deleted |
| after `Flush(true)`, before landing | old main, complete tmp | old main; tmp deleted (at home, the last action or two is undone whole, ADR-0003 D12; a run-start marker that never landed means the run never started, and the note still says `onRun` false, Save & Load R7) |
| inside `File.Replace`, "unable to move replacement" state | old main as `bak0`, new tmp, no main | reconcile: rotation finished (`bak0 → bak1`), then tmp promoted → **new** snapshot, result Loaded |
| after landing, before or during rotation | new main, `bak0` and a partial shift | new main; rotation finished |
| first write, before `File.Move` | complete tmp only | tmp promoted → Loaded (outcome 3) |
| main present but unreadable (disk corruption) | — | newest readable `bak1`…`bak3` → Loaded from backup (ADR-0002, Save & Load R4) |

Load order after reconcile: `save.json` → `bak1` → `bak2` → `bak3` (a `bak0` cannot survive reconcile). **ADR-0002's "no moment at which the main file is absent" becomes "at every instant the newest complete snapshot is recoverable by reconcile"**, which is the outcome Save & Load R3 requires.

### D5. Serializer: ADR-0004's reader, plus a streaming writer — no package
- **Read:** `StrictJsonReader` (ADR-0004 D3, `StarHaul.Core`) parses the file into its `JsonNode` tree; the Persistence assembly converts it to ADR-0002's `SaveDocument` (Simulation), keeping each number as its exact token text. `SaveDocument` gains typed accessors `TryGetInt64` / `TryGetInt32` that build the value from the token's digits with an overflow check — **never through `double`, never through a culture-aware parse**. A token with a fraction, an exponent or out of range in an integer field is Malformed. Duplicate member names are already rejected by the reader (ADR-0004 D3), which Save & Load reads as an inconsistent file. Unsigned 64-bit words are read with `unchecked((ulong)l)` (ADR-0013).
- **Write (steady state):** no tree is built. Each owning system writes its own part **directly from its immutable snapshot buffers** to `ISaveWriter`, a narrow interface in `StarHaul.Simulation` (begin/end object and array, member name, `Int64`, `Int32`, `Bool`, `String`, `Null`) implemented in Persistence over ADR-0004's `JsonTokenWriter`, extended with an int64 path. There is **no double method** — format 1 holds none (ADR-0013). Integers are emitted by the writer's own digit loop into the reused byte buffer (no `ToString`, no culture, no allocation); strings by its own UTF-8 + JSON escape loop. Unsigned words are written as `unchecked((long)u)`.
- **Write (rare):** `SaveDocument → text` through the same token writer, used only for `save.recovered-<n>.json` (Save & Load R5). A migrated save is written by mapping the migrated document to the `SaveModel` and taking a normal snapshot, so there is one steady-state write path.
- **Output form:** UTF-8 without BOM, LF line endings, two-space indentation, members in ADR-0013's table order, keyed parts (`home.pieces`, `containers`) in ascending numeric key order (the writer sorts the pooled buffer in place if it is not already ordered). The same snapshot always gives the same bytes, so samples diff cleanly and Save & Load's sample-save tests can compare bytes.
- **Why not Newtonsoft (`com.unity.nuget.newtonsoft-json` 3.2.2, now present):** it is only a transitive dependency of a tooling package and would have to be adopted deliberately (ADR-0002/0004: technical-director sign-off); on read it turns number tokens into `long`/`double`/`BigInteger` and loses the exact text, so a `1.0` or `1e3` in an int64 field is accepted or coerced instead of reported (ADR-0004 Alternative 4); its default duplicate-property handling keeps the last value, against "a duplicate key makes the file inconsistent" (ADR-0013); a `JObject` tree per write allocates per value on the writer thread, against ADR-0003's near-zero-allocation rule; and it is a second JSON implementation beside the one ADR-0004 already tests. `JsonUtility` is an engine call (banned on the writer, ADR-0003) and holds no dictionaries; `System.Text.Json` is not in Unity's .NET Standard 2.1 profile.

### D6. Off the main thread (ADR-0003 D10, ADR-0013 spike note)
- **Snapshot:** on the main thread, at most once per frame (architecture principle 4), each owner copies its live state into a **pooled flat buffer set** (struct arrays such as `PieceRec[]`, shared immutable strings, no per-piece object) — S6's strategy C. The pool holds **three** buffer sets (one being written, one pending, one being filled); a newer snapshot displaces the pending one, whose buffers go straight back to the pool. A buffer set has exactly one owner at a time: the main thread until handed to the queue, then the writer until it returns it.
- **Writer:** one dedicated `System.Threading.Thread` (`IsBackground = true`, so a missed stop never keeps the process alive), created when the store opens, owned by the store object, with no static state. Its loop takes the load, then pending snapshots and notes as ADR-0003 orders them. It makes no engine call; log lines and results are queued to the main thread.
- **Allocation is measured** with `ProfilerRecorder` ("GC Allocated In Frame") or `GC.GetTotalMemory` deltas, never `GC.GetAllocatedBytesForCurrentThread()` (spike S6: it returns 0 on Unity's runtime).

### D7. Lock, store opening and New game (OQ13 c, d)
- **The lock** is `Saves/save.lock`, opened `FileShare.None` and held from `LoadAndWait` until the store closes (Save & Load R3), opened within R9's retry budget. Only `LoadAndWait` (or R8's archive from the Refused: unreadable screen, which already holds it) opens the store.
- **Opening the store is the commitment to host.** Session & Authority calls `LoadAndWait` only after it has decided this process hosts; in the MVP every session is a solo host, so it is called right after `ISessionHost.StartSolo()` (architecture.md initialisation steps 6–7). **The title screen reads nothing in `Saves/`** and a process that will not host (a future co-op guest, or ADR-0001's two-instance smoke test's second instance) never opens the lock, so it is never refused. Title-screen New game opens the store, archives, then loads New.
- **New game archives `current/` with one `Directory.Move(current, archive/<stamp>)`** (same volume, a single rename, W3), then creates an empty `current/`. The writer is idle and holds no handle inside `current/` at that moment (the lock is outside it). If the move fails (a scanner holds a file) nothing has changed: retried within R9's budget, then reported as Save & Load's "new game could not be started". A crash after the move and before the new folder exists starts as New, which is what was asked. This replaces Save & Load's copy-then-remove procedure (Edge Cases, Starting over) with a mechanism that has no half-archived state at all.

### D8. Quit and Play Mode exit (ADR-0003 D13; Session & Authority R13)
- **Built player:** the quit bridge is **ADR-0014 D7's** (this ADR defines none); through it the Authority's handler returns `false` while Stopping, the queue is drained over the following frames **without blocking the main thread**, then a final note, then `NetworkManager.Shutdown()`, then the lock is closed and `Application.Quit()` raises `wantsToQuit` again, which now returns `true` (S4, verified in Mono; IL2CPP is W7). NGO's 2 s shutdown bound (ADR-0014 D7) starts after this drain. The bounded waits are Session & Authority's: `waited_write_timeout_s` for a waited write in flight, then `quit_drain_timeout_s` (3 s default) for the rest — **OQ13e is answered: Session & Authority owns the drain bound**. When it runs out, the quit proceeds; the background thread dies with the process and reconcile repairs whatever it left.
- **Editor:** on `EditorApplication.playModeStateChanged` → `ExitingPlayMode`, and on `Application.quitting`, the store stops the queue, joins the writer for at most `quit_drain_timeout_s` (blocking is acceptable here, the editor is leaving Play Mode), then closes the lock. If the join times out the writer is told to stop and starts no further file operation; at worst it finishes the one in progress, which the next Play Mode's reconcile handles. Statics are reset at `SubsystemRegistration` (spike V1: field initialisers do not rerun).
- **Correctness never depends on any of this** (ADR-0003 D13): a kill leaves only D4's crash table.

### What this changes in ADR-0002

ADR-0002 remains Accepted. The clauses below are amended; everything else stands.

| ADR-0002 | Amended by this ADR |
|---|---|
| Engine Compatibility, Post-Cutoff APIs: "The JSON serializer and the save-folder API are NOT SOURCEABLE … chosen and verified at the first save story" | Chosen here: ADR-0004's reader plus a streaming token writer (D5); `Application.persistentDataPath/Saves` (D1); verified by W1–W9 |
| Verification Required (1), (2), (3) | Replaced by W5 (folder), W1–W4 and W8 (atomic write, flush, lock, kills), W9 (round-trip exactness); (4)–(6) stand |
| Decision 6: "in a single operation, make the temporary file the main file while the previous main file becomes backup 1. There must be no moment at which the main file is absent. Older backups shift down first" | `File.Replace` into the staging backup `bak0` is the single operation; backups shift **after** a successful replace (D2); "never absent" becomes "always recoverable by reconcile" (D4) |
| Decision 6: "A temporary file left over at start-up is deleted, never loaded" | Still deleted when the main file exists; promoted when the main is missing and the temporary file parses and is consistent (D4; Save & Load R3 outcome 1) |
| Decision 6: "A replace that fails because another program holds the file is retried a few times" | One retry budget per write shared by every file operation (Save & Load R9, F4) |
| Decision 6: "A lock file in the save folder" | `Saves/save.lock`, outside `current/`; taken by `LoadAndWait` only once the process has decided to host; the title screen reads nothing (D7) |
| Key Interfaces, `ISaveSerializer`: "text to `SaveDocument` and back" | Read: text → `SaveDocument`. Write: owners write from snapshots to `ISaveWriter`; `SaveDocument` → text only for the recovered copy (D5) |
| Implementation Guideline: "Making the new file the main file and the old one backup 1 **must** be a single operation; the main file **must never** be absent between steps" | Landing **must** be one `File.Replace` (or `File.Move` with no main); every intermediate state **must** be repaired by reconcile (D4) |
| Implementation Guideline: "The serializer and the save-folder API **must** be verified … before the first save story" | W1–W9 before the first save story |

ADR-0003 is touched only where it points at ADR-0002's write: Decision 10's "runs ADR-0002's write … unchanged" now runs D2; Decision 13's "bounded wait" is Session & Authority's `quit_drain_timeout_s` (D8). ADR-0003 stays Accepted and is not edited.

### Architecture Diagram
```
 main thread                                 writer thread (one, IsBackground, no engine calls)
 ───────────                                 ───────────────────────────────────────────────────
 open: path = persistentDataPath/Saves ──►   LoadAndWait: lock → reconcile → read main|bak1..3
 save point: owners copy into pooled           → StrictJsonReader → SaveDocument → migrations → SaveModel
   flat buffers (3 sets) ── Request ──►      write: reconcile → owners' WritePart(ISaveWriter)
 quit: wantsToQuit=false, poll Drain           → JsonTokenWriter bytes → save.tmp → Flush(true)
   ≤ waited_write + quit_drain timeouts        → File.Replace(tmp, main, bak0) | File.Move(tmp, main)
   → Shutdown → close lock → Quit()            → success → rotate bak0→bak1→bak2→bak3
                                             note: playtime.tmp → Flush(true) → Replace/Move

 Saves/ save.lock    current/ save.json save.tmp save.bak0..3 playtime.json/.tmp
                              save.v<N>.premigration save.recovered-<n>.json
        archive/<stamp>/  ◄── Directory.Move(current) on New game
```

### Key Interfaces
Names are provisional until the first save story; the shapes are the contract.
```csharp
// StarHaul.Simulation (noEngineReferences) — what owners write to; no library type
public interface ISaveWriter {
    void BeginObject(); void EndObject(); void BeginArray(); void EndArray();
    void Name(string member);
    void Name(long key);                           // keyed parts: writes the key as an invariant decimal string
    void Int64(long v); void Int32(int v); void Bool(bool v); void String(string v); void Null();
    // no Double: format 1 holds none (ADR-0013)
}
public interface ISavePartWriter<TSnapshot> { void Write(in TSnapshot s, ISaveWriter w); } // pure; snapshot only
// SaveDocument (ADR-0002) gains: bool TryGetInt64(out long v); bool TryGetInt32(out int v); // digits, no double

// StarHaul.Persistence
public sealed class JsonSaveWriter : ISaveWriter { /* over JsonTokenWriter, reused byte buffer */ }
public interface ISaveFiles {                      // ADR-0002's seam, now explicit about the Windows steps
    bool Exists(string name); byte[] ReadAll(string name);
    void WriteFlushed(string name, byte[] buf, int len);          // FileMode.Create, Flush(true)
    void Replace(string tmp, string main, string backupOrNull);   // File.Replace
    void Move(string from, string to); void Delete(string name);
    void MoveDirectory(string from, string to);                   // New game archive
    IDisposable OpenLock(string name);                            // FileShare.None
}
public sealed class SaveReconciler { public void Run(ISaveFiles f); }  // D4; idempotent; unit-tested on the fake
```
`ISaveStore`, `ISaveQueue` (ADR-0003) and `ISaveSerializer` keep their roles; only the write side's shape changes (D5).

### Implementation Guidelines
- The save root **must** be `Application.persistentDataPath + "/Saves"`, read once on the main thread at store open; the writer **must never** call an engine API.
- `companyName` and `productName` **must** equal committed constants (EditMode test); changing either **must** come with a folder-moving migration story.
- The writer **must** land a save only by `File.Replace(tmp, main, bak0)`, or `File.Move(tmp, main)` when no main exists; it **must never** write `save.json` in place.
- `save.tmp` **must** be flushed with `FileStream.Flush(true)` and closed before it is landed.
- Backups **must** rotate only after a successful landing; a failed or retried write **must never** shift a backup.
- Reconcile **must** run before every load and every write, and **must** be idempotent; it **must** promote a parseable, consistent `save.tmp` only when `save.json` is missing and delete it otherwise.
- After a failed `File.Replace` the writer **must** decide from the files present, never from the exception's error code.
- Every file operation in one write **must** share one retry budget (`replace_retry_count`, `replace_retry_delay_s`); only sharing violations are retried.
- Int64 values **must** be written by the writer's own digit loop and read by `SaveDocument.TryGetInt64` from token digits; no save code **may** call `double.Parse`, `long.Parse` with a culture, `Convert.ToInt64(double)`, or `ToString()` on a number.
- Unsigned 64-bit words **must** be written as `unchecked((long)u)` and read with `unchecked((ulong)l)`.
- `ISaveWriter` **must never** gain a double method while the format holds no double.
- Output **must** be UTF-8 without BOM, LF, deterministic member and key order.
- Newtonsoft (`Newtonsoft.Json.*`), `JsonUtility` and `System.Text.Json` **must never** be referenced by Persistence, Simulation or Core for saves.
- Snapshots **must** be copied into pooled flat buffer sets (three); a part writer **must** read only its snapshot, never live state.
- The writer **must** be one dedicated `Thread` with `IsBackground = true`; pooled tasks (`Task.Run`, `ThreadPool`) **must never** run save work (ADR-0003 Risks).
- The lock **must** live outside `current/`; only a process that has decided to host **may** open it; the title screen **must never** read the save folder.
- New game **must** archive by one `Directory.Move` of `current/`.
- Quit in a player **must** be held by `wantsToQuit` and drained without blocking the main thread, bounded by Session & Authority's timeouts; Play Mode exit in the editor **must** join the writer within `quit_drain_timeout_s` and close the lock.
- Managed allocation **must** be measured with `ProfilerRecorder` or `GC.GetTotalMemory` deltas, never `GC.GetAllocatedBytesForCurrentThread()`.

### Choices taken on the designer's behalf (standing approval, 2026-11-30)
1. Save root `persistentDataPath/Saves`, with company and product names frozen, over a hand-built `%LOCALAPPDATA%` or Saved Games path (Alternative 4).
2. `File.Replace` into a staging `bak0`, rotation after success, and a state-based reconcile (Alternative 1, 2).
3. `Flush(true)`; no `WriteThrough` unless W2 fails.
4. Reuse ADR-0004's reader and writer; streaming write with no tree; no Newtonsoft (Alternative 3).
5. The store opens only when the process hosts; the title screen reads nothing (OQ13c).
6. New game archives by one directory move (OQ13d).
7. The drain bound is Session & Authority's `quit_drain_timeout_s` (OQ13e).

## Alternatives Considered

### Alternative 1: ADR-0002 as written — shift backups, then `File.Replace(tmp, main, bak1)`
- **Description**: Shift `bak2 → bak3`, `bak1 → bak2`, then replace with the old main going straight to `bak1`.
- **Pros**: No staging file; fewer renames.
- **Cons**: Each retried write shifts again, wearing backup 3 away (OQ13b); the shift happens even when the replace then fails.
- **Rejection Reason**: Save & Load R3 outcome 2 requires rotation once per successful replace.

### Alternative 2: Rename-only (main → bak, tmp → main) with no `File.Replace`
- **Description**: Two `File.Move` calls.
- **Pros**: Uses only rename, the most portable primitive.
- **Cons**: A guaranteed window with no main file between the two renames, on every write.
- **Rejection Reason**: `File.Replace` makes that window a rare failure mode instead of a certainty; reconcile covers both, but fewer windows is better. Kept as the first-write path and the repair after a failed replace.

### Alternative 3: Newtonsoft (`com.unity.nuget.newtonsoft-json` 3.2.2)
- **Description**: `JsonTextReader`/`JsonTextWriter` or `JObject` for saves, now that the package is resolved.
- **Pros**: Mature; already on disk; handles 64-bit integers as `long` on read.
- **Cons**: Present only transitively (via `com.unity.pipeline` 1.0.1), so adopting it is a new direct dependency needing sign-off; loses the exact number token, so integer-field strictness is gone; duplicate keys keep the last value by default; a tree per write allocates on the writer; a second JSON stack beside ADR-0004's.
- **Rejection Reason**: D5.

### Alternative 4: An explicit folder (`%LOCALAPPDATA%\StarHaul` or the Windows Saved Games folder)
- **Description**: Build the path with `Environment.GetFolderPath` or a `SHGetKnownFolderPath` P/Invoke, independent of Unity's names.
- **Pros**: Survives a company or product rename; Saved Games is the Windows convention for games.
- **Cons**: Unverified under IL2CPP (P/Invoke for Saved Games); differs from Unity's documented per-user path that every tool and guide points at; a rename is a one-time decision that can simply be frozen.
- **Rejection Reason**: Freezing the names costs one decision; a custom path costs a P/Invoke and its verification. Revisit with the Steam Cloud decision (Save & Load OQ4).

### Alternative 5: Build a `SaveDocument` tree for every write
- **Description**: Owners map snapshots to `SaveDocument`; one serializer writes the tree.
- **Pros**: One mapping per owner for read and write; ADR-0002's interface unchanged.
- **Cons**: A node per value (tens of thousands at 2,000 pieces) allocated on the writer at every save point; garbage there still pauses the main thread (ADR-0003 Verification 1).
- **Rejection Reason**: Allocation; the streaming writer costs one `Write` method per owner.

## Consequences

### Positive
- Every crash point has a stated, tested outcome; repeated failures never consume backups; the first write has its own path.
- Saves are exact for every int64 and culture, with one JSON implementation in the project.
- Steady-state save points allocate nothing on the main thread and close to nothing on the writer.
- New game cannot leave a half-archived state; a second instance that is not hosting is never refused.

### Negative
- Each owner writes two mappings (snapshot → `ISaveWriter`, `SaveDocument` → model) instead of one.
- A fifth backup-like file (`bak0`) exists for a moment on every write.
- The company and product names can no longer change freely.
- Nine verification items (W1–W9) must run before the first save story, including a kill harness.

## Risks
- **`File.Replace` or `Flush(true)` behaves differently under IL2CPP's class library.** Mitigation: W1/W2; reconcile is state-based, so an unexpected exception type changes nothing; fallbacks `WriteThrough`, then a `FlushFileBuffers` P/Invoke.
- **Power loss after the rename but before NTFS commits its journal** can leave the previous main in place. The previous complete snapshot loads; the last action or two is undone whole. Accepted (no directory flush exists on Windows).
- **A Play Mode exit join times out** and an abandoned writer finishes one file step after the next Play Mode opened the store. Mitigation: the writer starts no new operation after stop; the next reconcile repairs it; the lock prevents two live stores.
- **Antivirus or cloud sync holds `save.tmp` or the folder.** Mitigation: R9's per-write retries, then Session & Authority's slower ones; `Directory.Move` failing changes nothing.
- **The company name is never set and ships as `DefaultCompany`.** Mitigation: the EditMode name test fails until the constant is committed.
- **A future part needs a double.** Mitigation: adding one to `ISaveWriter` is a format change with its own ADR and a shortest-round-trip, invariant formatter test.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| save-and-load.md | R1, OQ17: int64 as plain JSON integers, culture-invariant, read without double (TR-save-002) | D5 reader and writer; W9 |
| save-and-load.md | R3 outcomes 1–4: temp promotion, rotation once per successful replace, first write, note written the same way (TR-save-005) | D2, D3, D4 |
| save-and-load.md | R3: writer calls no engine API; path captured on the main thread (TR-save-006) | D1, D6 |
| save-and-load.md | R3: lock held Loading→Closed, released on Play Mode exit, statics reset (TR-save-007) | D7, D8 |
| save-and-load.md | R8: New game archives atomically (TR-save-015); Edge Cases, Starting over | D7 directory move (replaces copy-then-remove) |
| save-and-load.md | R9, F4: one retry budget per write | D2 |
| save-and-load.md | OQ1 (serializer, save folder), OQ13 a–e | D1, D2/D4, D7, D8 |
| save-and-load.md | F3, AC 25: file < 1,024 KB, `LoadAndWait` < 1 s at 2,000 pieces (TR-save-014) | Compact deterministic output; single-pass reader; measured per ADR-0007 |
| session-and-authority.md | R13: quit held by `wantsToQuit`, drained without blocking, bounded by `waited_write_timeout_s` + `quit_drain_timeout_s`; editor Play Mode exit | D8 |

GDD sync: checked 2 referenced GDDs. One mechanism difference: Save & Load's Edge Cases ("Starting over") and R8 describe New game's archive as copy-then-remove; D7 archives by one directory move, which meets the same outcome. Save & Load R8 / Edge Cases should be updated when this ADR is accepted. No interface names were renamed.

## Performance Implications
- **CPU**: Main thread per save point: the pooled snapshot (spike S6: p95 0.07–0.09 ms IL2CPP, 0.17 ms Mono at 2,000 pieces). Writer: serializing ~262 KB (Save & Load F3) plus a flush, expected tens of milliseconds, off the main thread. Not measured.
- **Memory**: Three pooled snapshot buffer sets and one reused output buffer (about 3 × 100 KB + 0.3–1 MB); no steady-state allocation.
- **Load Time**: One file read, a single-pass parse and a `SaveDocument` build per start; ADR-0007's < 1,000 ms median budget, measured at the first save story.
- **Network**: None.

## Migration Plan
No save code and no shipped save exist. On acceptance: add a note under ADR-0002's Status pointing to this ADR and its amended clauses (as ADR-0002 carries for ADR-0003); close Save & Load OQ1 and OQ13 and update its R8 / Edge Cases archive mechanism; close architecture.md QQ-05; update `docs/registry/architecture.yaml` (`persistent_profile`, `save_request`) with the user's approval; set `companyName` (designer) and commit the name constants; regenerate the control manifest.

## Validation Criteria
- Spike W1–W9 pass on the reference machine (ADR-0007) in an IL2CPP release player.
- EditMode: reconcile on the `ISaveFiles` fake, started from every row of D4's crash table and from every partial rotation, ends in one stable state and loads the expected snapshot; running it twice changes nothing.
- EditMode: a failed landing retried N times leaves `bak1`–`bak3` unchanged.
- The format-1 sample save round-trips byte for byte; int64 extremes and a > 2^63 generator word round-trip under `de-DE` and `tr-TR`.
- A 2,000-piece save point allocates 0 bytes on the main thread over 1,000 save points (`ProfilerRecorder`).
- Closing the window during a pending write in an IL2CPP player lands the write and exits with code 0.

## Related
- ADR-0002: Persistence (Accepted) — amended by this ADR, clauses listed above
- ADR-0003: Home and Storm Persistence (Accepted) — writer, queue, note, quit drain this ADR implements
- ADR-0004: Game Data Catalog (Accepted) — D3 reader and token writer reused
- ADR-0007: Reference Machine and Performance Budgets (Accepted) — snapshot and load budgets
- ADR-0013: Save Format Version 1 (Accepted) — fields and number rules this writer emits
- `docs/architecture/spikes/2026-11-30-engine-spikes.md` — S4, S6, V1, V4, V10, Newtonsoft note
- `design/gdd/save-and-load.md` R1, R3, R8, R9, F3, F4, OQ1, OQ13, OQ17; `design/gdd/session-and-authority.md` R13

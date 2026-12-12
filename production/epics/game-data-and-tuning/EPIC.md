# Epic: Game Data & Tuning

> **Layer**: Foundation
> **GDD**: design/gdd/game-data-and-tuning.md
> **Architecture Module**: Game Data & Tuning
> **Status**: Ready
> **Stories**: 87 stories (see Stories table below)
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

Game Data & Tuning (GD&T) is the one place where Star Haul's content and numbers live. It holds two kinds of data: definitions (every material, item, tool, building piece, recipe, creature and storm strength under a stable string id such as `ore.cobalt`) and tuning values (every number a balance pass would change). This epic implements how both are written, named, checked and handed to the rest of the game; it does not decide what any value is, because each value's meaning and starting number belong to the system that uses it and is listed in that system's Tuning Knobs. The player never touches it. The developer gets a game where no gameplay number is written into code, balance changes are data changes checked before the game runs, and in a development build a value can be tried live without a restart.

The architecture module owns the immutable catalog (definitions, `tuning.*`, `limits.*`, `layout.*`), the catalog revision, the fingerprint and the validation results. It exposes a rules view and a display view by id, constructor-injected config, the catalog guard and apply-revision (development only). It consumes authoring assets only. Engine APIs it touches: ScriptableObject authoring (LOW), `RuntimeInitializeOnLoadMethod` (HIGH) and managed SHA-256 (LOW).

ADR-0004 shapes almost all of it. Rules data is strict JSON text in `StarHaul/Assets/Data/Rules/`, reached by direct reference from a bootstrap scene (no Addressables, no `Resources`) and read by a hand-written strict JSON reader that keeps every number as its text token. Display data is ScriptableObjects. The catalog, validator and SHA-256 fingerprint live in the engine-free `StarHaul.Core` and `StarHaul.Simulation` assemblies (`noEngineReferences: true`, own `Vec3d`); `StarHaul.Data` holds `CatalogBootstrap`, `StartupRoot`, loader/guard/registry, the data error screen, `DataAssetList`, `DisplayTable`, layout markers and `VecBridge`; `StarHaul.Data.Editor` holds the asset-list generator, import-time validation, layout bake, CI entry points and the release step. Layouts are baked by an editor command into ordinary JSON records that CI re-bakes and compares. Validation is one code path run in four places (editor import, CI, startup, release). Live tuning is a development-only assembly (`UNITY_EDITOR || DEVELOPMENT_BUILD`) using a change queue, solo only. The fingerprint is SHA-256 over canonical bytes behind an `IHash256` seam, and it is what the co-op join check compares (ADR-0001). ADR-0002 supplies the rule that a save carries no tuning and uses retired/released id lists. ADR-0007 names the reference machine and the 0.5 s catalog load budget.

Engine risk is HIGH: Knowledge Risk for ADR-0004 is HIGH, no API it names is confirmed by the engine reference, and every engine API used is unverified on 6000.3.29f1 until its spike item passes. The engine spikes of 2026-11-30 (`docs/architecture/spikes/2026-11-30-engine-spikes.md`) passed V1-V5, V7-V10 with throwaway code; V6 is PARTIAL (the Build Profile asset path was not exercised) and V10 still needs the real parser and `canonical_bytes` (GDD AC24). Open items a story must run first or alongside: re-run V10 (golden fingerprint plus SHA-256 vectors through `IHash256`/`SHA256Managed`) in EditMode and in an IL2CPP release player at `Minimal` stripping against the real parser; exercise V6 with a real Build Profile asset; measure catalog load (<= 0.5 s median, TR-data-015) in the first catalog story on the reference machine. Fallbacks are recorded in ADR-0004 Risks (two assemblies with one define each for V4, `link.xml` or the hand-written hash behind `IHash256` for V10, compact numeric route-graph encoding for load time).

Dependencies: none upstream (it consumes authoring assets only). Every other epic builds on it. Its direct dependants in this layer are `session-and-authority` (the guard blocks `StartSolo` and `LoadAndWait` until the catalog is Ready; S&A builds the Simulation from the catalog) and `input` (needs `tuning.input` at initialisation step 4). Several of its acceptance criteria (26, 26b, 34, 36, 38, 38b to 38d, 39, 53, 68, 69 and 70, as the GDD lists them) call S&A's `StartSolo`, `LoadAndWait` or request queue and cannot close until `session-and-authority` provides them; stories should sequence around that. Initialisation order (architecture.md section 5): step 1 `SubsystemRegistration` resets statics (domain reload off); step 2 `BeforeSceneLoad` additively loads the bootstrap scene with roots to DontDestroyOnLoad; step 3 the catalog goes Loading, Validating, Ready (or the data error screen, which is terminal). The epic ends at step 3 and the hand-over to the registration hub at step 4.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0004 | Rules data as strict JSON in `Assets/Data/Rules/` read by a hand-written strict reader (numbers kept as tokens); display data as ScriptableObjects; engine-free Core/Simulation assemblies with own `Vec3d`; bootstrap scene with no Addressables; one validation path in four places; layouts baked to JSON and CI re-baked; SHA-256 fingerprint behind `IHash256`; live tuning in a dev-only assembly | HIGH |
| ADR-0001 | Every build is a host-authoritative NGO session; rules in plain C# apart from networking and presentation; the catalog reaches Simulation by constructor injection and its fingerprint gates co-op join | HIGH |
| ADR-0002 | One versioned save; the save carries no tuning; retired/released id lists back the CI checks on ids a save may name | HIGH |
| ADR-0007 | One named reference machine (the designer's PC) for every performance AC; catalog load budget 0.5 s median | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-data-001 | Four record classes: definitions, `tuning.<system>`, `limits.*`, `layout.*` (R1–R4) | ADR-0004 ✅ |
| TR-data-002 | Tuning record schema; set constraints; floats are 64-bit everywhere (R3, R5) | ADR-0004 ✅ |
| TR-data-003 | Immutable catalog; rules view (no engine types) vs display view (R7, R8) | ADR-0001, ADR-0004 ✅ |
| TR-data-004 | Instance catalog; `BeforeSceneLoad` bootstrap scene; statics reset at `SubsystemRegistration` (R8, R11) | ADR-0004 ✅ |
| TR-data-005 | Registration hub; nothing reads tuning in Awake/OnEnable/Start (R8) | ADR-0004 ✅ |
| TR-data-006 | Catalog lifecycle; guard blocks `StartSolo` and `LoadAndWait` until Ready | ADR-0004 ✅ |
| TR-data-007 | 10 ordered validation checks, structured failures, CI EditMode test, editor OnValidate (R9) | ADR-0004 ✅ |
| TR-data-008 | Catalog and error screen load with no Addressables; CI data-asset list (R11) | ADR-0004 ✅ |
| TR-data-009 | Release reads shipped content only; no rules in remote content (R11) | ADR-0004 ✅ |
| TR-data-010 | Constructor injection; test factories; no asset loading in tests (R10) | ADR-0001, ADR-0004 ✅ |
| TR-data-011 | Out-of-Simulation readers pick up a new revision next frame (R10) | ADR-0004 ✅ |
| TR-data-012 | Live tuning: dev-gated assembly, change queue, revision n+1, solo only (R12) | ADR-0004 ✅ |
| TR-data-013 | Fingerprint: SHA-256 of canonical bytes, IL2CPP-safe, golden test (R13) | ADR-0004 ✅ |
| TR-data-014 | Save carries no tuning; retired/released id lists with CI checks (R12.6, R14) | ADR-0002, ADR-0004 ✅ |
| TR-data-015 | Seconds→ms as double; catalog load ≤0.5 s median on reference machine (AC33) | ADR-0004, ADR-0007 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/game-data-and-tuning.md verified (84 ACs)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)

## Stories

| # | Story | Type | Status | ADR |
|---|-------|------|--------|-----|
| 001 | Spike V6 — real Build Profile asset path (scene index 0, BuildReport result) | Integration | Ready | ADR-0004 |
| 002 | Spike V10 — golden fingerprint and SHA-256 vectors through IHash256 in EditMode and an IL2CPP release player | Integration | Ready | ADR-0004 |
| 003 | Strict JSON reader keeps number tokens; decimals() from the token | Logic | Ready | ADR-0004 |
| 004 | Tuning value range boundaries (D1) | Logic | Ready | ADR-0004 |
| 005 | Tuning value invalid-case table (D1, R5) | Logic | Ready | ADR-0004 |
| 006 | Effective steps and pinned values (D1, R3) | Logic | Ready | ADR-0004 |
| 007 | Unit table — every R5 unit accepted, `percent` and `ratio` refused | Logic | Ready | ADR-0004 |
| 008 | Tuning record required fields (check 4) | Logic | Ready | ADR-0004 |
| 009 | Tuning set keys match the owner's schema (check 6) | Logic | Ready | ADR-0004 |
| 010 | Set constraints — checks 9a and 9b | Logic | Ready | ADR-0004 |
| 011 | Provisional values fail check 10 in a release candidate only | Logic | Ready | ADR-0004 |
| 012 | Id grammar, kinds and limits/layout ids (check 2) | Logic | Ready | ADR-0004 |
| 013 | Duplicate ids across assets (check 2) | Logic | Ready | ADR-0004 |
| 014 | Definition fields checked against the kind's schema (checks 4 and 5) | Logic | Ready | ADR-0004 |
| 015 | References resolve to a defined id of the expected kind (check 5) | Logic | Ready | ADR-0004 |
| 016 | Independent mistakes give one record each, with no cascade | Logic | Ready | ADR-0004 |
| 017 | Field-limits records bound definition fields (checks 4, 6, 8) | Logic | Ready | ADR-0004 |
| 018 | In-definition constraints and 9a/9b skip rules | Logic | Ready | ADR-0004 |
| 019 | Limits fields' `apply` rules (check 4) | Logic | Ready | ADR-0004 |
| 020 | Layout record numbers checked against `limits.layout` (checks 6 and 8) | Logic | Ready | ADR-0004 |
| 021 | Unreadable tuning set asset gives check 1 and no check 6 | Logic | Ready | ADR-0004 |
| 022 | Catalog loader — one unreadable asset fails the catalog without an exception | Logic | Ready | ADR-0004 |
| 023 | Retired ids cannot be defined or referenced (checks 3 and 5) | Logic | Ready | ADR-0004 |
| 024 | Check-3 record carries `retired_in` | Logic | Ready | ADR-0004 |
| 025 | Catalog answers known, retired or unknown for a save's ids | Logic | Ready | ADR-0004 |
| 026 | Released ids must be defined or retired (CI data check) | Integration | Ready | ADR-0004 |
| 027 | CI script — retired list is append-only against git history | Integration | Ready | ADR-0004 |
| 028 | The committed game data reports no validation record (runs on every push) | Integration | Ready | ADR-0004 |
| 029 | `tuning.game_data` holds exactly one key | Config/Data | Ready | ADR-0004 |
| 030 | D2 live tuning step — positions, clamping and ties | Logic | Ready | ADR-0004 |
| 031 | D2 positions are computed, not accumulated | Logic | Ready | ADR-0004 |
| 032 | `live_step_big_multiplier` sets the modifier-click step and is range-checked | Logic | Ready | ADR-0004 |
| 033 | D3 — seconds in data become milliseconds as a double | Logic | Ready | ADR-0004 |
| 034 | Golden fixture — canonical bytes and 16-character fingerprint (D4) | Logic | Ready | ADR-0004 |
| 035 | Fingerprint changes for each rules edit (23b) | Logic | Ready | ADR-0004 |
| 036 | Fingerprint is unchanged by order, display and metadata edits (23c) | Logic | Ready | ADR-0004 |
| 037 | IL2CPP player parses text and matches the editor's fingerprint and decimals vectors | Integration | Ready | ADR-0004 |
| 038 | Rules view carries no display field; display view returns it by id | Logic | Ready | ADR-0004 |
| 039 | Revisions are immutable; a held revision still reads its old value | Logic | Ready | ADR-0004 |
| 040 | Simulation architecture test — no catalog or engine types, constructor injection | Logic | Ready | ADR-0004 |
| 041 | Each data asset is read exactly once; reset equals revision 1 | Logic | Ready | ADR-0004 |
| 042 | `CatalogRegistry` hands values at Ready, at once after Ready, never after Failed | Logic | Ready | ADR-0004 |
| 043 | Failed catalog is terminal; no session or save starts | Logic | Ready | ADR-0004 |
| 044 | `StartSolo` and `LoadAndWait` see Ready; one start-up event carries the fingerprint | Logic | Ready | ADR-0004 |
| 045 | `CatalogGuard` answers no outside Ready and names the caller | Logic | Ready | ADR-0004 |
| 046 | Bootstrap scene survives domain-reload-off Play Mode, scene loads and double-load cases | Integration | Ready | ADR-0004 |
| 047 | Data error screen and catalog work with Addressables failing | Integration | Ready | ADR-0004 |
| 048 | Data error screen — title, fingerprint, count, problem line, three actions | UI | Ready | ADR-0004 |
| 049 | CI manifest check — data asset list, no Addressables, bootstrap in every profile | Integration | Ready | ADR-0004 |
| 050 | Release-candidate build fails before a player on a provisional value | Integration | Ready | ADR-0004 |
| 051 | Release compile contains no live tuning assembly | Integration | Ready | ADR-0004 |
| 052 | Panel does not open when the development-settings toggle is off | Integration | Ready | ADR-0004 |
| 053 | Release player ignores a modified data file and opens no panel | Integration | Ready | ADR-0004 |
| 054 | A data file saved above its max reports check 8 on import | Integration | Ready | ADR-0004 |
| 055 | A live change is lost at Play Mode exit unless kept; "keep" writes the file | Integration | Ready | ADR-0004 |
| 056 | "Keep" refuses a constraint-breaking value; "keep set" writes both | Integration | Ready | ADR-0004 |
| 057 | A stepped request carries a scaled integer; "keep" writes its exact text | Logic | Ready | ADR-0004 |
| 058 | Panel grid coarsens a very fine range (credits 0 to 1,000,000) | Logic | Ready | ADR-0004 |
| 059 | Live requests above max or breaking a constraint are refused, revision unchanged | Logic | Ready | ADR-0004 |
| 060 | A live change applies from the next tick and logs one structured event | Logic | Ready | ADR-0004 |
| 061 | Batched requests in one tick — one revision, ordered checks | Logic | Ready | ADR-0004 |
| 062 | `apply` modes — `next_run` held and re-checked, `restart` never applied | Logic | Ready | ADR-0004 |
| 063 | A live definition field change (`ore.cobalt` toughness) applies next tick | Logic | Ready | ADR-0004 |
| 064 | Definition structure is fixed — id, references, enums, list length, undeclared fields refused | Logic | Ready | ADR-0004 |
| 065 | Definition field limits and list-item counts are checked live | Logic | Ready | ADR-0004 |
| 066 | A live definition change breaking an in-definition constraint is refused | Logic | Ready | ADR-0004 |
| 067 | Live requests naming a `limits.*` record are refused | Logic | Ready | ADR-0004 |
| 068 | Live requests naming a layout or its spots are refused | Logic | Ready | ADR-0004 |
| 069 | A `next_run` definition field changed live applies at the next run launch | Logic | Ready | ADR-0004 |
| 070 | Two `next_run` requests are held, not refused, and apply together | Logic | Ready | ADR-0004 |
| 071 | Reset of a set with mixed `live` and `next_run` keys is never refused | Logic | Ready | ADR-0004 |
| 072 | Resetting a set raises the revision by exactly one | Logic | Ready | ADR-0004 |
| 073 | After a full reset the fingerprint is "not modified" and equals revision 1's | Logic | Ready | ADR-0004 |
| 074 | Reset follows each key's apply mode (`live`, `next_run`, `restart`) | Logic | Ready | ADR-0004 |
| 075 | Reset a definition, then a whole kind, with no refusal | Logic | Ready | ADR-0004 |
| 076 | A live change while paused shows "queued (paused)" and applies on unpause | Logic | Ready | ADR-0004 |
| 077 | Live tuning is solo only; join and change ordering in one tick | Logic | Ready | ADR-0004 |
| 078 | A save carries no tuning or revision; a differing `writtenBy` changes nothing | Logic | Ready | ADR-0002 |
| 079 | An unkept live change is gone after a restart | Integration | Ready | ADR-0004 |
| 080 | Live tuning panel shows keys, values, units, ranges, modes, markers, revision and fingerprint | UI | Ready | ADR-0004 |
| 081 | Readers outside the Simulation pick up a new revision on their next update | Logic | Ready | ADR-0004 |
| 082 | A live change sends no network message in a solo session | Logic | Blocked | ADR-0004 |
| 083 | Storm interval draws convert seconds to ms within bounds, unrounded | Logic | Ready | ADR-0004 |
| 084 | A live storm interval change leaves the scheduled storm alone | Logic | Ready | ADR-0004 |
| 085 | A forecast storm arrives exactly as forecast despite live changes | Integration | Ready | ADR-0004 |
| 086 | Catalog load median at most 0.5 s on the reference machine | Integration | Blocked | ADR-0004 |
| 087 | The ADR-0004 D4 assemblies exist with exactly their allowed references and flags | Logic | Ready | ADR-0004 |

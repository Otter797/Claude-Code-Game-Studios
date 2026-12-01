# Engine spikes 2026-12-01: UI Toolkit input/focus/GC (ADR-0009 U1–U3) and navigation (ADR-0011 N1, N2, N6, N9)

**Engine:** Unity 6000.3.29f1, URP 17.3.0, Input System 1.20.1, uGUI 2.0.0, AI Navigation 2.0.16.
**Machine:** Intel i9-10850K (this machine is the measurement machine; not confirmed as ADR-0007's reference machine).
**Players:** Windows x64 development builds, Mono (`uinav-mono-dev`) and IL2CPP with `Minimal` stripping
(`uinav-il2cpp-dev`), in `StarHaul/Builds/Spikes/` (gitignored). The build switched the backend to IL2CPP
for the build only and restored `Mono2x` in a `finally`; settings the builds rewrote (URP assets,
`GraphicsSettings`, `ProjectSettings`) were put back with `git restore`.
**Code:** throwaway, `StarHaul/Assets/Spikes/UiNav/` (asmdefs `Spikes.UiNav.Runtime`, `Spikes.UiNav.Editor`).
**Raw:** `2026-12-01-ui-nav-spikes-raw/` (editor and player logs, JSON results, two screenshots).

**Allocation method (U3, N1):** `ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame")`,
`LastValue` read once per frame (it holds the previous frame, including UI Toolkit's update and render of
that frame's writes), first frames of each phase skipped; cross-checked with `GC.CollectionCount(0)` and
`Profiler.GetMonoUsedSizeLong` deltas. Positive control in every run: `new byte[1024]` per frame reads
**1,056 B** on 29 of 29 frames, so the counter works in both players. `GC.GetAllocatedBytesForCurrentThread`
was not used (reads 0 on Unity Mono, spike S6).

## Summary

| Item | Result | Key numbers | Meaning for the ADR |
|---|---|---|---|
| **U1** pointer-only module, no navigation at the panel | **PARTIAL** | Pointer events arrive; Input System/InputForUI path: 0 events from keyboard and gamepad; **OS keys reach the panel through `PanelEventHandler`: KeyDown/KeyUp always, and Tab → `NavigationMoveEvent(Next)` that moves focus** | Decision 4 holds only with `EventSystem.sendNavigationEvents = false` (verified to remove the Tab event) and, if KeyDown matters, a trickle-down swallow at the root (ADR's own second guard) |
| **U2** focus from code, `tabIndex = -1` | **PASS** | `Focus()` works with nothing selected, selects the panel itself, `:focus` applies; click on empty space blurs, next `Focus()` restores; layout change under a resting cursor sends no `PointerMoveEvent` | No `PanelHost` selection step needed. Caveat: a pointer's first move onto the panel can report delta 0 |
| **U3** 0 B per frame | **PARTIAL** | Idle 0 B; same-string assignment 0 B; realistic HUD 0 B Mono, **1 of 299 frames 384 B IL2CPP**; all 146 labels changing every frame 24/299 frames, max 21,024 B (IL2CPP) | "0 every frame" (AC28) is not proven for a changing HUD: idle frames meet it, change frames can allocate inside the engine |
| **N1** static NavMesh queries 0 B | **PASS** (players) | 0 B on 299/299 frames with 50 queries/frame, and per API, Mono and IL2CPP. **Editor allocates** (`CalculatePath` ≈ 1.1 KB/call) | Measure in a player only |
| **N2** cost within budget | **PASS** | IL2CPP p95: chase path 0.0024 ms (≤ 0.05), longest 0.034 ms (≤ 0.2), sample 0.0005 ms (≤ 0.01), 14 samples 0.0048 ms (< 0.1), 6 TryPath/tick 0.016 ms (≤ 0.3), worst tick 4 HasPathTo 0.009–0.134 ms (≤ 0.35) | Budget has ample headroom on this proxy |
| **N6** safe prism via `BuildNavMeshData` | **FAIL** as written (prism mesh and collider fallback); **PASS** for `ModifierBox` volumes | Prism: 889/889 inside probes still on NavMesh (enclosed island). ModifierBox stripes: 0/889, edge 34.6–35.2 m (eroded by r 0.6); assigned data survives save/reopen and loads in both players | D2's mechanism must change to Not Walkable **ModifierBox** sources (or a coplanar flat mesh per level) |
| **N9** rebake identical | **PASS** on one backend; **FAIL** across backends | Route graph 12,979 nodes / 52,770 edges, same hash twice in editor, Mono, IL2CPP; NavMesh triangulation hashes equal everywhere; **IL2CPP route graph has 52,769 edges** and a different hash, even at 3 decimals | CI re-bake check must run on the same backend as the record bake (the editor = Mono); exact compare is fine there |

## U1 — event routing (IL2CPP dev player, Mono identical)

Setup: `EventSystem` + `InputSystemUIInputModule` created **inactive**, given a runtime `InputActionAsset`
with `Point` (`<Mouse>/position`), `Click` (`<Mouse>/leftButton`), `AlternateClickPointer`
(`<Mouse>/rightButton`), then activated (an enabled module with no actions calls `AssignDefaultActions()`).
Project-wide actions (`InputSystem_Actions`, with a UI map) were present. Native keyboard and mouse were
disabled; virtual keyboard, mouse and gamepad were added. A panel handler object was created by the
`EventSystem` (`u1.panelHandlerObjects = SpikePanelSettings`). Elements A, B, C, E, F are
`focusable`, `tabIndex = -1`; D is a `Button` (`tabIndex 0`) as the navigation control.

```
u1.module.move = null / submit = null / cancel = null / scrollWheel = null / middleClick = null
u1.k1.tab|shiftTab|downHold60|right|enter|escape|space = | events=0 ... | focus=A
u1.gp.dpadDownHold60|south|east|start|leftStickRight = | events=0 ... | focus=A
u1.ptr.leftClickB  = PointerDown[btn=0 @B] FocusIn[@B] PointerUp[btn=0 @B] Click[btn=0 @B]
u1.ptr.rightClickB = PointerDown[btn=1 @B] PointerUp[btn=1 @B]
```

OS keys (`WM_KEYDOWN`/`WM_KEYUP` posted to the player's own window, native keyboard enabled; the Input
System saw 3 native keyboard events per run). Events marked `imgui` carry an `imguiEvent`, so they come
from `PanelEventHandler.ProcessImguiEvents` (uGUI 2.0.0 source confirms: it pops IMGUI events for the
selected panel and sends Tab as `NavigationMoveEvent` when `sendNavigationEvents` is true):

```
u1.os.sendNav.tab      = KeyDown[Tab @A imgui] NavMove[Next @A] FocusIn[@D_tabIndex0] KeyDown[None/ch9 @A imgui] KeyUp[Tab imgui] | focus=D_tabIndex0
u1.os.sendNav.down     = KeyDown[DownArrow imgui] KeyUp[DownArrow imgui]
u1.os.sendNav.enter    = KeyDown[Return imgui] KeyDown[None/ch10 imgui] KeyUp[Return imgui]
u1.os.sendNav.escape   = KeyDown[Escape imgui] KeyUp[Escape imgui]
u1.os.noSendNav.tab    = KeyDown[Tab @A imgui] KeyDown[None/ch9 @A imgui] KeyUp[Tab @A imgui] | focus=A
u1.os.panelNotSelected.tab = | events=0
```

**Result PARTIAL.** The module and InputForUI deliver no keyboard or gamepad UI events, and Enter,
Escape and arrows never become `Navigation*Event`s. But Tab does, through `PanelEventHandler`, and it
moves engine focus to any `tabIndex >= 0` element; all keys also arrive as `KeyDownEvent`/`KeyUpEvent`
at the focused element. The ADR's first mitigation works: **`EventSystem.sendNavigationEvents = false`**
removes the Tab navigation event (it also gates nothing else the design needs, because the module has no
move/submit/cancel). KeyDown events remain; the root trickle-down swallow (Risks, U1 second guard) covers
them if any element reacts to keys. Limitation: real keyboard presses were simulated by posted window
messages; the window was not foreground (`isForeground = False`) and the keys still arrived.

## U2 — focus from code

```
u2.beforeFocus.focused = null, selectedGO = null
u2.focusA.focused = A, selectedGO = SpikePanelSettings, focusStyleApplied = True
u2.A.tabIndex/focusable/canGrabFocus = -1/True/True
u1.k1.* (keys, gamepad) -> focus stays A
u2.afterClickB.focused = B                              (PointerDown moves focus)
u2.afterClickEmpty.focused = null selected=null         (click on non-picking space)
u2.refocusAfterClickEmpty.focused = C selected=SpikePanelSettings focusStyle=True
u1.ptr.restingNoLayoutChange = pointerMoves=0
u1.ptr.layoutChangeUnderRestingCursor = PointerLeave[E] PointerEnter[F] | pointerMoves=0
u1.ptr.realMove3px = pointerMoves=1 firstMove=d=(3.0, 0.0)
u1.ptr.moveToB = pointerMoves=2 zeroDeltaMoves=1 firstMove=d=(0.0, 0.0)
```

**Result PASS.** `Focus()` needs no prior selection (the `FocusEvent` makes `PanelEventHandler` select
the panel), `:focus` styling applies, and nothing but Tab-with-`sendNavigationEvents` moved focus. A
click outside the panel's picked elements deselects and blurs; the next `Focus()` recovers. A layout
change under a resting cursor sends no `PointerMoveEvent` at all, so the `deltaPosition != 0` rule holds.
Caveat: the first `PointerMoveEvent` when the pointer enters the panel carried delta 0 although the
pointer moved, so that first real move does not take focus (harmless, one event).

## U3 — per-frame allocation (24-row panel, 144 digit labels, countdown, prompt)

300 frames per phase after 180 warm-up frames of the full-change workload; 299 measured.

| Phase | Mono dev: frames ≠ 0 / max B | IL2CPP dev: frames ≠ 0 / max B / sum B |
|---|---|---|
| idle, no writes | 0 / 0 | 0 / 0 / 0 |
| same strings re-assigned every frame (146 labels) | 0 / 0 | 0 / 0 / 0 |
| realistic HUD: countdown each 60 frames, digits each 10, prompt each 30, `opacity`/`translate` every frame | 0 / 0 | **1 / 384 / 384** |
| all 146 labels change every frame + `display` toggle | 9 / 21,024 | 24 / 21,024 / 156,536 |
| positive control `new byte[1024]` | 29 / 1,056 | 29 / 1,056 |

No GC collection in any phase; the spike's own per-frame code writes cached strings and structs only.
**Result PARTIAL.** Same-string `Label.text` is free and idle frames are 0 B, but changing text
occasionally allocates inside the engine (TextCore/UI renderer buffers; not attributable from script),
rarely at HUD rates and often under a heavy all-change load. AC28 as written ("0 every frame for 300
frames with countdown ticks") would have failed once in IL2CPP. Not tested: whether a longer warm-up
removes it (buffer growth that stops), and the ADR's image-glyph `DigitStrip` fallback.
Screenshots: `player-il2cpp-ui.png`, `player-mono-ui.png` (focus style on C, 24 rows drawn).

## N1 — allocation of static NavMesh queries

Per frame: 6 `TryPath` (2 `SamplePosition` + `CalculatePath` + `GetCornersNonAlloc` into `Vector3[65]`),
26 grounding samples, 4 `HasPathTo`, 14 hunter samples, reused `NavMeshPath`, cached filter
(agent 0, all areas but Not Walkable).

```
IL2CPP and Mono players:
n1.queries(...).framesMeasured = 299 framesNonZero = 0 maxBytesPerFrame = 0 monoUsedDelta = 0
n1.perApi.{SamplePosition,CalculatePath,GetCornersNonAlloc,NavMesh.Raycast,TryPath,HasPathTo}(50 calls/frame, 59 frames) = 0/0/0
n1.positiveControl(new byte[1024] per frame).maxBytesPerFrame = 1056
Editor (GetMonoUsedSizeLong per 20,000 calls): CalculatePath 22,597,632; SamplePosition 1,531,904;
  NavMesh.Raycast 2,404,352; GetCornersNonAlloc 901,120; empty loop 12,288
```

**Result PASS** in both players. The editor allocates on every query, so editor-side measurements
(including EditMode tests) would report false failures.

## N2 — cost (Stopwatch per call, 2,000 iterations over 64 endpoint pairs, after warm-up)

| Measure (ms) | Budget | Editor p50/p95 | Mono dev p50/p95/max | **IL2CPP dev p50/p95/max** |
|---|---|---|---|---|
| `CalculatePath` 55 m chase (56.5 m, 2 corners) | p95 ≤ 0.05 | 0.0014/0.0025 | 0.0014/0.0024/0.0062 | 0.0013/**0.0024**/0.0329 |
| `CalculatePath` longest (259.9 m, 10 corners) | p95 ≤ 0.2 | 0.0249/0.0360 | 0.0244/0.0423/0.3653 | 0.0236/**0.0339**/0.0943 |
| `SamplePosition` | p95 ≤ 0.01 | 0.0003/0.0005 | 0.0003/0.0005/0.0040 | 0.0003/**0.0005**/0.0049 |
| 14 samples (Hunter) | < 0.1 | 0.0046/0.0056 | 0.0042/0.0052/0.0576 | 0.0040/**0.0048**/0.0462 |
| `TryPath` chase | ≤ 0.05 | 0.0022/0.0033 | 0.0021/0.0031/0.0298 | 0.0020/**0.0030**/0.0265 |
| 6 `TryPath` per tick, chase | ≤ 0.3 | 0.0140/0.0269 | 0.0128/0.0163/0.2058 | 0.0121/**0.0155**/0.1149 |
| 6 `TryPath` per tick, all longest | ≤ 0.3 | 0.1700/0.2379 | 0.1607/0.2774/0.4112 | 0.1564/**0.1960**/0.3809 |
| 26 grounding samples | — | 0.0077/0.0110 | 0.0068/0.0075/0.0483 | 0.0063/**0.0069**/0.0415 |
| worst tick: 4 `HasPathTo`, creatures ≤ 20 m | ≤ 0.35 | 0.0080/0.0116 | 0.0076/0.0140/0.0407 | 0.0067/**0.0088**/0.0424 |
| worst tick: 4 `HasPathTo`, longest paths | ≤ 0.35 | 0.1066/0.1574 | 0.1000/0.1163/0.2823 | 0.0979/**0.1344**/0.2739 |

Status checks: chase and longest `PathComplete`; target on the pit floor (island) `PathPartial`;
target on the deck via the ramp `PathComplete` (34.5 m). **Result PASS**; single-call maxima stay under
0.4 ms in players (editor maxima up to 8 ms are editor noise). The proxy is coarse (519-vertex creature
NavMesh); a detailed asteroid will cost more, so the measurement repeats at the first bake (AC15).

## N6 — safe ground (burrower 0.6/1.0, 34 m circle, 889 probe points inside)

| Variant | Inside probes on NavMesh | Edge radius (min–max) | Path across |
|---|---|---|---|
| control, no exclusion | 889 | — | straight through (2 corners) |
| **ADR D2: closed 64-sided prism `Mesh` source, area Not Walkable, -8 to +12 m** | **889** | inside ground stays walkable | goes round at 34.67 m |
| **ADR fallback: prism `MeshCollider` + `NavMeshModifier` Not Walkable, `BuildNavMesh()`** (Humanoid 0.5/2.0) | **889** | same | goes round at 34.51 m |
| `ModifierBox` sources, area Not Walkable, 1 m stripes covering the circle, 20 m tall | **0** | 34.60–35.19 | goes round at 34.60 m |
| flat 64-gon `Mesh` source at ground +0.02 m, Not Walkable | **0** | 34.60–34.87 | goes round at 34.67 m |

The prism's walls and roof rasterise as Not Walkable geometry, but Recast voxelises surfaces, not
solids, so the ground inside the prism keeps a walkable top with clearance up to the roof: an enclosed
island (paths go round it; `SamplePosition` lands on it). A `ModifierBox` marks the area of every span
in its volume (all heights, like `NavMeshModifierVolume`); a coplanar flat mesh merges with the ground
span and wins as Not Walkable (one height only). Both erode the edge by the agent radius (34.6 = 34 + 0.6).

Persistence (ModifierBox data, chosen automatically): `BuildNavMeshData` result saved with
`AssetDatabase.CreateAsset`, assigned to `NavMeshSurface.navMeshData`, scene saved. Reopened in a new
editor process: `n6.reload.insideViolations = 0`, edge 34.6; Mono and IL2CPP players:
`n6.player.surfaceHasData = True`, `insideViolations = 0`, edge 34.6. **Result FAIL for D2 as written
(and its fallback); PASS for the assign-and-save mechanism with `ModifierBox` sources.**

## N9 — reproducible rebakes

D5 steps 1–3 implemented on the proxy (player route 0.35/1.8, grid 1.414 m, `RaycastNonAlloc` down,
`SamplePosition` within 0.25 m, 8-neighbour edges by `NavMesh.Raycast`, one one-way drop edge).
Agent types were not added to project settings: builds used agent id 0 with overridden build settings.

| Run | NavMesh tri hash (player route / creature) | Route nodes / edges | Route hash exact / 3 dp |
|---|---|---|---|
| editor bake 1, 2 | cf66f149… / 48415681… (equal) | 12,979 / 52,770 | 51ab7a22… / c34c6ebf… (equal) |
| Mono player bake 1, 2 | equal to editor | 12,979 / 52,770 | 51ab7a22… / c34c6ebf… (equal) |
| IL2CPP player bake 1, 2 | equal to editor | 12,979 / **52,769** | **8aeb39e1… / 6936264f…** (equal to each other) |

**Result PASS for "two bakes on one machine" (exact, ~80 ms per bake). FAIL for Mono vs IL2CPP**:
identical NavMesh, but the C# grid-and-raycast stage gives one edge fewer under IL2CPP (float
evaluation differences reaching a borderline `NavMesh.Raycast`; not isolated further). Consequence: the
record bake and ADR-0004 D6's CI re-bake must both run in the editor (Mono); if a check ever runs under
IL2CPP it needs a tolerance rule.

## Not covered / follow-ups

- Agent types `burrower` and `player_route` were not created in Navigation settings (spike used id 0
  with overridden build settings), so N5's name resolution is untested.
- U3: longer warm-up, and the image-glyph `DigitStrip`, were not measured.
- The U1 KeyDown swallow at the root was not exercised (only `sendNavigationEvents = false`).

# Asteroid World — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, level-designer, qa-lead, unity-specialist, creative-director (senior)
Blocking items: 13 | Recommended: 9
Summary: The gradient design holds and F1–F3 recompute correctly; the blockers are definitions. Walking distance, zone membership, recovery choice off the route graph, edges and traps, and validation were not pinned down. Most are fixed in this revision; the edge-case and AC rewrites remain.
Prior verdict resolved: First review
Findings:
- [BLOCKING] F4: walk(x, ship) undefined off-graph; "chasing" unnamed; empty-P_clear fallback could return the landing point (fixed)
- [BLOCKING] R9: route graph meaning undefined; validation mixes scene and record checks (fixed; mechanism to ADR, OQ1)
- [BLOCKING] R2: no adjacency or entrances; 2D outlines break on stacked ground (fixed)
- [BLOCKING] R7: "consecutive points" on a branching route; recovery beside dens (fixed)
- [BLOCKING] R6: interior drops, crest backstop, kill height and trap detection undefined (fixed)
- [BLOCKING] F1: furthest seam vs "from anywhere" (fixed: all route nodes)
- [BLOCKING] F5: 25 of 26 miscount; three set definitions (fixed)
- [BLOCKING] R3: seam record lacked Mining's drilling point (fixed)
- [BLOCKING] R4: Perception OQ3 aggro clearance not adopted (fixed)
- [BLOCKING] Acceptance Criteria: AC14 chased rule, IsSafe/R6 boundaries (fixed); AC5 split, AC18 (open)
- [RECOMMENDED] Stale OQ2/OQ4/oxygen provisional/dependency statuses (fixed)
- [RECOMMENDED] F2/F3 boundaries: stock range, sum tolerance, zone stock check (fixed)
- [RECOMMENDED] Den tells readable under the helmet lamp; beacon/landmark chain from every seam
- [RECOMMENDED] Engine reference navigation.md may predate AI Navigation 2.x (NavMeshSurface), unverified
[run: bash .claude/scripts/review-receipts.sh hash "design/gdd/asteroid-world.md" "design/registry/entities.yaml" ".claude/skills/design-review/SKILL.md" design/gdd/perception.md design/gdd/creature-ai.md design/gdd/run-flow.md design/gdd/oxygen.md design/gdd/mining.md design/gdd/game-concept.md]

## Review — 2026-11-30 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 4
Summary: Narrow re-review with two questions: are the prior entry's 10 blocking lines resolved, and does any MVP rule contradict another doc or prove unbuildable? All are resolved in the doc: F4, R9, R2, R7, R6, F1, F5, R3 and R4 were fixed in the first revision, and the two left open (AC5 split into the scene check AC5 and the capture AC5b; AC18's art-bible capture criterion) are done. Commit 6b55547's changes (seam reach by Mining R1's eye-point rule, den distances from Perception's den anchor, `oxygen_low` 0.40 with `low_margin_s` 25, `stock_min_packs` max 6) agree with Mining, Perception, Oxygen, Player Controller and the registry. Of commit cdaa752's decisions, 14 is recorded (Decision 11); 5 (spitter wakes only on a clear line) keeps R4's distance-only seam clearance conservative, so no contradiction; 7 (pit-stuck return) left two stale lines here, fixed in this pass; 11 (hunter dead ends) asked nothing of this doc.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] R7's pause-menu line and Open Questions 2 still said Run Flow refuses Return to a recovery point whenever an awake creature is within `recovery_refuse_m`; Run Flow R11 (designer, 2026-11-30) refuses only when that creature has a navigation path to the player. Fixed in this pass.
- [RECOMMENDED] R5, AC5 and AC5b checked the beacon line from 1.7 m above each entrance, above the player's eye (Player Controller `eye_height` 1.6, max 1.6), so a beacon could pass the check yet be hidden from the player; set to 1.6 m (the eye height the seam reach check already uses). Fixed in this pass.
- [RECOMMENDED] Open Questions 4 still quoted `oxygen_low` 0.35; Oxygen now sets 0.40 with `low_margin_s` 25 (F4, registry `oxygen_low_line`); updated. Fixed in this pass.
- [RECOMMENDED] AC16 still tested "more than the mining range from walkable ground", not R9's eye-point rule (Mining R1); rewritten to the eye-point rule with a passing case. Fixed in this pass.
Reviewed-Content-Hash: design/gdd/asteroid-world.md 8a1261dd0b7f518ec949addfce0fdbdab64da221
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/run-flow.md 6fd29d6e2e9878fddde3a4c695fd3b9f5743292a
Reviewed-Content-Hash: design/gdd/perception.md 40cfc4442025b6583de5108455e25f8558c2ef33
Reviewed-Content-Hash: design/gdd/player-controller.md 2534bcb68dec384dfb7d324960752872979ed987
Reviewed-Content-Hash: design/gdd/oxygen.md 5151f7ece95b2cd1548ede4c38db495809041362
Reviewed-Content-Hash: design/gdd/mining.md beb757bf910eedfcf51ed362f21ebd7afb6c7838
Note: the asteroid-world.md header Status is set to Approved; systems-index.md is left to the orchestrating session. run-flow.md had uncommitted edits from another reviewer when hashed.

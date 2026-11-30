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

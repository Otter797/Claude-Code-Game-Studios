# Unity 6.3 — Navigation Module Reference

**Last verified:** 2026-02-13
**Knowledge Gap:** Unity 6 NavMesh improvements

---

## Overview

Unity 6 navigation systems:
- **NavMesh**: Built-in pathfinding for AI agents
- **NavMeshComponents**: Package for runtime NavMesh building

---

## NavMesh Basics

### Bake Navigation Mesh

1. Mark walkable surfaces:
   - Select GameObject (floor/terrain)
   - Inspector > Navigation > Object tab
   - Check "Navigation Static"

2. Bake NavMesh:
   - `Window > AI > Navigation`
   - Bake tab
   - Click "Bake"

3. Configure settings:
   - **Agent Radius**: How wide the agent is (0.5m default)
   - **Agent Height**: How tall the agent is (2m default)
   - **Max Slope**: Maximum walkable slope (45° default)
   - **Step Height**: Maximum climbable step (0.4m default)

---

## NavMeshAgent (AI Movement)

### Basic Agent Setup

```csharp
using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour {
    private NavMeshAgent agent;
    public Transform target;

    void Start() {
        agent = GetComponent<NavMeshAgent>();
    }

    void Update() {
        // ✅ Move to target
        agent.SetDestination(target.position);
    }
}
```

---

### NavMeshAgent Properties

```csharp
NavMeshAgent agent = GetComponent<NavMeshAgent>();

// Speed
agent.speed = 3.5f;

// Acceleration
agent.acceleration = 8f;

// Stopping distance
agent.stoppingDistance = 2f; // Stop 2m before destination

// Auto-braking (slow down at destination)
agent.autoBraking = true;

// Rotation speed
agent.angularSpeed = 120f; // Degrees per second

// Obstacle avoidance
agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
```

---

### Check Path Status

```csharp
void Update() {
    agent.SetDestination(target.position);

    // Check if agent has a path
    if (agent.hasPath) {
        // Check if path is complete
        if (agent.pathStatus == NavMeshPathStatus.PathComplete) {
            Debug.Log("Valid path");
        } else if (agent.pathStatus == NavMeshPathStatus.PathPartial) {
            Debug.Log("Partial path (destination unreachable)");
        } else {
            Debug.Log("Invalid path");
        }
    }

    // Check if agent reached destination
    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance) {
        Debug.Log("Reached destination");
    }
}
```

---

### Calculate Path (Don't Move Yet)

```csharp
NavMeshPath path = new NavMeshPath();
agent.CalculatePath(targetPosition, path);

if (path.status == NavMeshPathStatus.PathComplete) {
    // Valid path exists
    agent.SetPath(path); // Apply the path
}
```

---

## NavMesh Areas (Walkable Costs)

### Define Areas
`Window > AI > Navigation > Areas tab`
- **Walkable**: Cost 1 (default)
- **Not Walkable**: Unwalkable
- **Jump**: Cost 2 (prefer other routes)
- **Custom**: Define your own

### Assign Area Costs

```csharp
// Prefer shorter paths over low-cost paths
agent.areaMask = NavMesh.AllAreas; // Walk on all areas

// Only walk on "Walkable" area (avoid "Jump")
agent.areaMask = 1 << NavMesh.GetAreaFromName("Walkable");
```

---

## NavMesh Obstacles (Dynamic Obstacles)

### NavMeshObstacle Component

```csharp
// Add: GameObject > Add Component > NavMesh Obstacle

// Carve: Create hole in NavMesh (agents avoid)
// Don't Carve: Agent pushes through (local avoidance)
```

### Dynamic Carving (Moving Obstacles)

```csharp
NavMeshObstacle obstacle = GetComponent<NavMeshObstacle>();
obstacle.carving = true; // Create dynamic hole in NavMesh
```

---

## Off-Mesh Links (Jumps, Teleports)

### Create Off-Mesh Link

1. `GameObject > Create Empty` (at jump start)
2. Add `Off Mesh Link` component
3. Set Start/End transforms
4. Configure:
   - **Bi-Directional**: Can traverse both ways
   - **Cost Override**: Path cost for this link

### Detect Off-Mesh Link Traversal

```csharp
void Update() {
    // Check if agent is on an off-mesh link
    if (agent.isOnOffMeshLink) {
        // Manually traverse (e.g., play jump animation)
        StartCoroutine(TraverseOffMeshLink());
    }
}

IEnumerator TraverseOffMeshLink() {
    OffMeshLinkData data = agent.currentOffMeshLinkData;
    Vector3 startPos = agent.transform.position;
    Vector3 endPos = data.endPos;

    float duration = 0.5f;
    float elapsed = 0f;

    while (elapsed < duration) {
        agent.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
        elapsed += Time.deltaTime;
        yield return null;
    }

    agent.CompleteOffMeshLink(); // Resume normal pathfinding
}
```

---

## NavMeshComponents Package (Runtime Baking)

### Installation
1. `Window > Package Manager`
2. Add from Git URL: `com.unity.ai.navigation`

### Runtime NavMesh Baking

```csharp
using Unity.AI.Navigation;

public class NavMeshBuilder : MonoBehaviour {
    public NavMeshSurface surface;

    void Start() {
        // Bake NavMesh at runtime
        surface.BuildNavMesh();
    }

    void UpdateNavMesh() {
        // Update NavMesh after terrain changes
        surface.UpdateNavMesh(surface.navMeshData);
    }
}
```

---

## Common Patterns

### Patrol Between Waypoints

```csharp
public Transform[] waypoints;
private int currentWaypoint = 0;

void Update() {
    if (!agent.pathPending && agent.remainingDistance < 0.5f) {
        // Reached waypoint, move to next
        currentWaypoint = (currentWaypoint + 1) % waypoints.Length;
        agent.SetDestination(waypoints[currentWaypoint].position);
    }
}
```

### Chase Player

```csharp
public Transform player;
public float chaseRange = 10f;

void Update() {
    float distance = Vector3.Distance(transform.position, player.position);

    if (distance <= chaseRange) {
        agent.SetDestination(player.position);
    } else {
        agent.ResetPath(); // Stop moving
    }
}
```

### Flee from Player

```csharp
public Transform player;
public float fleeRange = 5f;

void Update() {
    float distance = Vector3.Distance(transform.position, player.position);

    if (distance <= fleeRange) {
        // Run away from player
        Vector3 fleeDirection = transform.position - player.position;
        Vector3 fleeTarget = transform.position + fleeDirection.normalized * 10f;

        agent.SetDestination(fleeTarget);
    }
}
```

---

## Debugging

### NavMesh Visualization
- `Window > AI > Navigation > Bake tab`
- Check "Show NavMesh" to visualize walkable areas

### Agent Path Gizmos

```csharp
void OnDrawGizmos() {
    if (agent != null && agent.hasPath) {
        Gizmos.color = Color.green;
        Vector3[] corners = agent.path.corners;

        for (int i = 0; i < corners.Length - 1; i++) {
            Gizmos.DrawLine(corners[i], corners[i + 1]);
        }
    }
}
```

---

## Performance Tips

- **Limit Obstacle Avoidance Quality**: Use `LowQualityObstacleAvoidance` for distant agents
- **Update Frequency**: Don't call `SetDestination()` every frame if target hasn't moved
- **Area Masks**: Limit walkable areas to reduce pathfinding search space
- **NavMesh Tiles**: Use tiled NavMesh for large worlds (NavMeshComponents package)

---

## Sources
- https://docs.unity3d.com/6000.0/Documentation/Manual/Navigation.html
- https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/index.html

---

## Verified on 6000.3.29f1 + AI Navigation 2.0.16 (spike 2026-12-01, ADR-0011 N1/N2/N6/N9)

Evidence: `docs/architecture/spikes/2026-12-01-ui-nav-spikes.md`. Proxy asteroid: 160 m square,
two long walls (longest path 259.9 m, 10 corners), a deck with a ramp (stacked ground), a 4 m pit
(island), a 34 m safe circle. Editor, Mono dev player and IL2CPP dev player (i9-10850K).

- **N1 — static queries allocate 0 B in a player.** `NavMesh.SamplePosition`, `NavMesh.CalculatePath`
  with a reused `NavMeshPath`, `NavMeshPath.GetCornersNonAlloc` into a preallocated `Vector3[]`,
  `NavMesh.Raycast`, with a cached `NavMeshQueryFilter`: `ProfilerRecorder` "GC Allocated In Frame"
  = 0 on every one of 299 frames (50 queries/frame) and per API, in IL2CPP and Mono dev players
  (positive control `new byte[1024]`/frame reads 1,056 B). **In the editor they do allocate**
  (`GetMonoUsedSizeLong`: `CalculatePath` ≈ 1.1 KB/call, `SamplePosition` ≈ 77 B/call): measure
  allocation in a player, never in the editor.
- **N2 — cost (IL2CPP dev, p95):** `CalculatePath` 55 m chase 0.0024 ms, longest 0.034 ms;
  `SamplePosition` 0.0005 ms; 14 samples 0.0048 ms; `TryPath` 0.003 ms; 6 `TryPath`/tick 0.016 ms
  (chase) / 0.196 ms (all longest); 4 `HasPathTo` worst tick 0.009 ms (≤ 20 m) / 0.134 ms (longest).
- Status: connected target `PathComplete`; pit floor (island) `PathPartial`.
- **N6 — a Not Walkable *mesh* source does not remove ground.** A closed prism `Mesh` source
  (`NavMeshBuildSource.area = 1`, `BuildNavMeshData`) and the collider fallback (prism `MeshCollider`
  + `NavMeshModifier` Not Walkable + `BuildNavMesh()`) both leave the ground inside walkable as an
  enclosed island (889 of 889 probe points sample onto it). What works: `ModifierBox` sources
  (volume, all heights; 1 m stripes approximating the circle) or a flat polygon `Mesh` source
  coplanar with the ground (+0.02 m; covers one level only): 0 points inside, edge eroded by the
  agent radius (34.6 m for r 0.6). `BuildNavMeshData` assigned to `NavMeshSurface.navMeshData` and
  saved with `AssetDatabase.CreateAsset` survives scene save/reopen and loads in both players.
- **N9 — rebakes are reproducible on one backend.** Two `BuildNavMeshData` runs give identical
  `CalculateTriangulation` hashes (editor, Mono, IL2CPP all equal); the D5 route graph (12,979
  nodes) is bit-identical twice on each backend and editor = Mono player, **but the IL2CPP player's
  route graph differs** (52,769 vs 52,770 edges; hash differs even at 3 decimals) from the same
  NavMesh — the C# grid/raycast float math differs between backends. Bake and CI-check on one backend.

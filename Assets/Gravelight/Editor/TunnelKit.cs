using System.Collections.Generic;
using Gravelight.Core;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Builds the undercity's tunnels from the "Underground Dungeon Kit": takes one wall, one corner
    /// and one floor module out of the kit, and assembles a 12 m tunnel piece for each shape
    /// (straight, corner, tee, cross, dead end) on a 3 x 3 grid of 4 m modules. Each wall module
    /// carries half the vault, so two facing walls close the ceiling; a corner module fills the
    /// quarter of a junction between two open sides. Safe to re-run: prefabs are overwritten.
    /// </summary>
    internal static class TunnelKit
    {
        public const string KitPath = "Assets/Gravelight/Models/UndergroundDungeonKit/UndergroundDungeonKit.glb";
        public const string OutDir = "Assets/Gravelight/Prefabs/UndercityTunnels";

        /// <summary>Side of one kit module, metres.</summary>
        public const float Module = 4f;
        // The kit is modelled in centimetres and imports a hundred times too small.
        private const float KitScale = 100f;
        // The cobbles' highest point sits this far above the walking surface (the collider top).
        private const float CobbleProud = 0.02f;
        // Vertices below this height are a module's foot: they tell the wall from the vault it carries.
        private const float FootHeight = 0.3f;
        private const float WallColliderThickness = 0.4f;
        private const float WallColliderHeight = 4.8f;
        private const float FloorColliderThickness = 0.5f;

        private static readonly (CellSides side, Vector2Int step, float yaw)[] Sides =
        {
            (CellSides.North, new Vector2Int(0, 1), 0f),
            (CellSides.East, new Vector2Int(1, 0), 90f),
            (CellSides.South, new Vector2Int(0, -1), 180f),
            (CellSides.West, new Vector2Int(-1, 0), 270f),
        };

        /// <summary>A single kit module ("Wall", "Doorway", "Corner", "Floor", "DirtFloor"), or null.</summary>
        public static GameObject ModulePrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{OutDir}/Module_{name}.prefab");

        /// <summary>
        /// Points the prop models at the kit's wall, doorway and floor modules (building them first if
        /// needed) and measures how far behind its origin a wall module's back is.
        /// </summary>
        public static void FillKit(Gravelight.Config.PropModels props)
        {
            if (ModulePrefab("Doorway") == null && Build() == 0) return;
            props.KitWall = ModulePrefab("Wall");
            props.KitDoorway = ModulePrefab("Doorway");
            props.KitFloor = ModulePrefab("Floor");
            props.KitOpenFloor = ModulePrefab("DirtFloor");
            props.KitModule = Module;
            if (props.KitWall != null)
            {
                GameObject probe = Object.Instantiate(props.KitWall);
                props.KitWallBack = WorldBounds(probe.transform, out _).max.z;
                Object.DestroyImmediate(probe);
            }
            EditorUtility.SetDirty(props);
        }

        /// <summary>The tunnel prefab for a shape, or null when the tunnels have not been built.</summary>
        public static GameObject Hall(PieceShape shape) => AssetDatabase.LoadAssetAtPath<GameObject>($"{OutDir}/Tunnel_{shape}.prefab");

        /// <summary>Makes the module and tunnel prefabs if the kit is imported. Returns how many tunnel shapes were written.</summary>
        [MenuItem("Gravelight/Undercity/Build Tunnel Pieces (Underground Dungeon Kit)")]
        public static int Build()
        {
            var kit = AssetDatabase.LoadAssetAtPath<GameObject>(KitPath);
            if (kit == null)
            {
                Debug.LogWarning("[Gravelight] Underground Dungeon Kit not found at " + KitPath);
                return 0;
            }
            Step1GreyboxMenu.EnsureFolder(OutDir);
            GameObject instance = Object.Instantiate(kit);
            instance.transform.localScale *= KitScale;
            foreach (Animation a in instance.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(a);

            // Every module drops by the same amount, so the cobbles' tops end up just proud of y = 0.
            Transform floorNode = Find(instance.transform, "Tile_floor");
            Transform wallNode = Find(instance.transform, "Brick_wall8");
            Transform cornerNode = Find(instance.transform, "Brick_wall_corner");
            if (floorNode == null || wallNode == null || cornerNode == null)
            {
                Debug.LogWarning("[Gravelight] The Underground Dungeon Kit is missing its wall, corner or floor module.");
                Object.DestroyImmediate(instance);
                return 0;
            }
            float drop = WorldBounds(floorNode, out _).max.y - CobbleProud;

            GameObject floor = Module_Floor(floorNode, drop);
            GameObject wall = Module_Wall(wallNode, drop);
            GameObject corner = Module_Corner(cornerNode, drop);
            var modules = new List<GameObject> { floor, wall, corner };
            Transform doorwayNode = Find(instance.transform, "Brick_wall_doorway");
            if (doorwayNode != null)
            {
                GameObject doorway = Module_Wall(doorwayNode, drop);
                doorway.name = "Doorway";
                Object.DestroyImmediate(doorway.GetComponent<BoxCollider>());   // a wall-wide box would close the arch
                modules.Add(doorway);
            }
            Transform dirtNode = Find(instance.transform, "Dirt_ground");
            if (dirtNode != null)
            {
                GameObject dirt = Module_Floor(dirtNode, WorldBounds(dirtNode, out _).max.y - CobbleProud);
                dirt.name = "DirtFloor";
                modules.Add(dirt);
            }
            Object.DestroyImmediate(instance);
            foreach (GameObject module in modules) PrefabUtility.SaveAsPrefabAsset(module, $"{OutDir}/Module_{module.name}.prefab");

            int written = 0;
            foreach (PieceShape shape in new[] { PieceShape.Cap, PieceShape.Straight, PieceShape.Corner, PieceShape.Tee, PieceShape.Cross })
            {
                GameObject tunnel = Assemble(shape, floor, wall, corner);
                PrefabUtility.SaveAsPrefabAsset(tunnel, $"{OutDir}/Tunnel_{shape}.prefab");
                Object.DestroyImmediate(tunnel);
                written++;
            }
            foreach (GameObject module in modules) Object.DestroyImmediate(module);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Gravelight] Built {written} tunnel pieces from the Underground Dungeon Kit.");
            return written;
        }

        // A tunnel of a shape, opening on DungeonPlan.BaseOpenings(hall, shape): a floor under the
        // centre module and under one module toward each opening, walls on every closed side, and a
        // corner module wherever two neighbouring sides are both open.
        private static GameObject Assemble(PieceShape shape, GameObject floor, GameObject wall, GameObject corner)
        {
            CellSides open = DungeonPlan.BaseOpenings(true, shape);
            var cells = new HashSet<Vector2Int> { Vector2Int.zero };
            foreach ((CellSides side, Vector2Int step, float _) in Sides)
                if ((open & side) != 0) cells.Add(step);

            var root = new GameObject($"Tunnel_{shape}");
            foreach (Vector2Int cell in cells)
            {
                var at = new Vector3(cell.x * Module, 0f, cell.y * Module);
                Place(floor, root.transform, at, 0f);
                var isOpen = new bool[Sides.Length];
                for (int i = 0; i < Sides.Length; i++)
                {
                    Vector2Int next = cell + Sides[i].step;
                    // Past the 3 x 3 grid is the neighbouring piece: an arm only exists where the tunnel opens.
                    isOpen[i] = cells.Contains(next) || Mathf.Abs(next.x) > 1 || Mathf.Abs(next.y) > 1;
                    if (!isOpen[i]) Place(wall, root.transform, at, Sides[i].yaw);
                }
                for (int i = 0; i < Sides.Length; i++)
                    if (isOpen[i] && isOpen[(i + 1) % Sides.Length]) Place(corner, root.transform, at, Sides[i].yaw);
            }
            return root;
        }

        private static void Place(GameObject module, Transform parent, Vector3 at, float yaw)
        {
            GameObject copy = Object.Instantiate(module, parent);
            copy.name = module.name;
            copy.transform.localPosition = at;
            copy.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // The floor module, centred, with a flat collider so feet do not catch on the cobbles.
        private static GameObject Module_Floor(Transform node, float drop)
        {
            Bounds b = WorldBounds(node, out _);
            GameObject root = Rooted("Floor", node, new Vector3(b.center.x, drop, b.center.z), Quaternion.identity);
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -FloorColliderThickness * 0.5f, 0f);
            box.size = new Vector3(Module, FloorColliderThickness, Module);
            return root;
        }

        // The wall module on the north (+Z) side of a module centred on the origin. The vault's edge
        // is over the centre, so the centre is the side of the bounds farthest from the wall's foot.
        private static GameObject Module_Wall(Transform node, float drop)
        {
            Bounds b = WorldBounds(node, out Vector3 foot);
            bool alongX = b.size.x > b.size.z;
            Vector3 centre = b.center;
            if (alongX) centre.z = Mathf.Abs(b.min.z - foot.z) > Mathf.Abs(b.max.z - foot.z) ? b.min.z : b.max.z;
            else centre.x = Mathf.Abs(b.min.x - foot.x) > Mathf.Abs(b.max.x - foot.x) ? b.min.x : b.max.x;
            centre.y = drop;
            Vector3 toFoot = alongX ? new Vector3(0f, 0f, Mathf.Sign(foot.z - centre.z)) : new Vector3(Mathf.Sign(foot.x - centre.x), 0f, 0f);
            GameObject root = Rooted("Wall", node, centre, Quaternion.LookRotation(toFoot));
            float face = Mathf.Abs(alongX ? foot.z - centre.z : foot.x - centre.x);
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, WallColliderHeight * 0.5f, face + WallColliderThickness * 0.5f - 0.05f);
            box.size = new Vector3(Mathf.Max(b.size.x, b.size.z), WallColliderHeight, WallColliderThickness);
            return root;
        }

        // The corner module with its pier at the north-east corner of a module centred on the origin.
        private static GameObject Module_Corner(Transform node, float drop)
        {
            Bounds b = WorldBounds(node, out Vector3 foot);
            var centre = new Vector3(
                Mathf.Abs(b.min.x - foot.x) > Mathf.Abs(b.max.x - foot.x) ? b.min.x : b.max.x, drop,
                Mathf.Abs(b.min.z - foot.z) > Mathf.Abs(b.max.z - foot.z) ? b.min.z : b.max.z);
            var toFoot = new Vector3(Mathf.Sign(foot.x - centre.x), 0f, Mathf.Sign(foot.z - centre.z));
            GameObject root = Rooted("Corner", node, centre, Quaternion.LookRotation(toFoot) * Quaternion.Euler(0f, -45f, 0f));
            var box = root.AddComponent<BoxCollider>();
            float half = Module * 0.5f;
            box.center = new Vector3(half, WallColliderHeight * 0.5f, half);
            box.size = new Vector3(WallColliderThickness, WallColliderHeight, WallColliderThickness);
            return root;
        }

        // A copy of a kit node under a new root, so that the root's place and turn become the origin.
        private static GameObject Rooted(string name, Transform node, Vector3 origin, Quaternion facing)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(origin, facing);
            Transform clone = Object.Instantiate(node.gameObject).transform;
            clone.name = "Mesh";
            clone.SetParent(null, true);
            clone.SetPositionAndRotation(node.position, node.rotation);
            clone.localScale = node.lossyScale;
            clone.SetParent(root.transform, true);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return root;
        }

        // World bounds of a node's meshes, and the middle of its foot (the vertices near its base).
        private static Bounds WorldBounds(Transform node, out Vector3 foot)
        {
            bool any = false;
            var bounds = new Bounds();
            var all = new List<Vector3>();
            foreach (MeshFilter mf in node.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 w = mf.transform.TransformPoint(v);
                    all.Add(w);
                    if (!any) { bounds = new Bounds(w, Vector3.zero); any = true; }
                    else bounds.Encapsulate(w);
                }
            }
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (Vector3 w in all)
                if (w.y < bounds.min.y + FootHeight) { sum += w; count++; }
            foot = count > 0 ? sum / count : bounds.center;
            return bounds;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}

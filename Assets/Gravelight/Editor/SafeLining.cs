using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The inside of the strongbox, made here in code. The downloaded safe ("Old iron safe") is a shell with outsides only: with
    /// its door open, the wall behind it was seen through it. This is what the door closes on: a sill as deep as the door's own
    /// plug, a room behind it and a shelf, painted from the bare, rusty plate in the safe's own picture. It is in the
    /// safe file's own measure (<see cref="Unit"/>), so it goes where the safe goes when it is put under the same holder.
    /// </summary>
    public static class SafeLining
    {
        /// <summary>Where the made lining is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/safe_lining.prefab";
        /// <summary>The safe's one material.</summary>
        public const string MaterialName = "Lambert01";
        /// <summary>How many of the safe file's units its whole height is.</summary>
        public const float Unit = 5.158f;

        // The shell's door opening as its maker measured it: half its width, its sill and head, and the plane of the front.
        private const float Half = 1.16f, Sill = 0.753f, Head = 4.348f, Front = 2.27f;
        // The room behind the opening: how deep the sill is, how much wider and higher than the opening it is, and where its back is.
        private const float Deep = 0.32f, Wider = 0.2f, Higher = 0.14f, Back = -1.95f;
        // The shelf: the height of its top, how thick it is, and how far behind the sill it begins.
        private const float ShelfTop = 2.8f, ShelfThick = 0.1f, ShelfSet = 0.25f;
        // The rusty plate in the safe's picture (0..1 from the bottom left), and how much of the safe it was painted for.
        private static readonly Rect Plate = new Rect(0.574f, 0.69f, 0.171f, 0.275f);
        private static readonly Vector2 PlateFor = new Vector2(2.84f, 4.41f);
        private const string Stamp = "safe-lining-v1";

        /// <summary>The lining for <paramref name="safe"/>, made when missing or out of date. Null when that is not the safe it was measured for.</summary>
        public static GameObject Build(GameObject safe, bool force = false)
        {
            Material paint = ModelMaterials.Named(safe, MaterialName);
            if (paint == null) return null;
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            Mesh mesh = MadeModel.Save(Shape(), MadeModel.Folder + "/safe_lining_mesh.asset");
            return MadeModel.SavePrefab(PrefabPath, "Lining", mesh, new[] { paint }, Quaternion.identity, Vector3.one, Stamp);
        }

        /// <summary>The lining's mesh: all its faces look inwards, out through the door.</summary>
        public static Mesh Shape()
        {
            var plates = new Plates();
            float inner = Front - Deep, wide = Half + Wider, low = Sill - Higher, high = Head + Higher;
            // The sill, which the door's plug fills.
            Tunnel(plates, Half, Sill, Head, Front, inner);
            // The room, its back, and the shelf across it.
            Tunnel(plates, wide, low, high, inner, Back);
            plates.Add(new Vector3(-wide, low, Back), Vector3.right * (2f * wide), Vector3.up * (high - low));
            float edge = inner - ShelfSet;
            plates.Add(new Vector3(-wide, ShelfTop, edge), Vector3.right * (2f * wide), Vector3.back * (edge - Back));
            plates.Add(new Vector3(-wide, ShelfTop - ShelfThick, Back), Vector3.right * (2f * wide), Vector3.forward * (edge - Back));
            plates.Add(new Vector3(-wide, ShelfTop - ShelfThick, edge), Vector3.right * (2f * wide), Vector3.up * ShelfThick);
            return plates.ToMesh("SafeLining");
        }

        // Four plates round a way in, from "front" back to "back", seen from inside it.
        private static void Tunnel(Plates plates, float half, float low, float high, float front, float back)
        {
            float deep = front - back;
            plates.Add(new Vector3(-half, low, front), Vector3.back * deep, Vector3.up * (high - low));       // the side at -X, looking +X
            plates.Add(new Vector3(half, low, back), Vector3.forward * deep, Vector3.up * (high - low));      // the side at +X, looking -X
            plates.Add(new Vector3(-half, low, front), Vector3.right * (2f * half), Vector3.back * deep);     // the floor, looking up
            plates.Add(new Vector3(-half, high, back), Vector3.right * (2f * half), Vector3.forward * deep);  // the ceiling, looking down
        }

        // Flat plates in one mesh, each showing its share of the rusty plate.
        private sealed class Plates
        {
            private readonly List<Vector3> _points = new List<Vector3>(), _normals = new List<Vector3>();
            private readonly List<Vector2> _picture = new List<Vector2>();
            private readonly List<int> _corners = new List<int>();

            // From a corner along two of its edges: it is seen from the side on which "across" runs to the left when "up" is up.
            public void Add(Vector3 corner, Vector3 across, Vector3 up)
            {
                int first = _points.Count;
                Vector3 normal = Vector3.Cross(across, up).normalized;
                var share = new Vector2(Mathf.Min(1f, across.magnitude / PlateFor.x), Mathf.Min(1f, up.magnitude / PlateFor.y));
                foreach (Vector2 at in new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up })
                {
                    _points.Add(corner + across * at.x + up * at.y);
                    _normals.Add(normal);
                    _picture.Add(Plate.position + Vector2.Scale(Plate.size, Vector2.Scale(share, at)));
                }
                _corners.AddRange(new[] { first, first + 2, first + 3, first, first + 1, first + 2 });
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_points);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _picture);
                mesh.SetTriangles(_corners, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}

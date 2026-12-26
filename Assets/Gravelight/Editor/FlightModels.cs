using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What bows, crossbows and hands let fly, made ready for flight from two downloaded models (see CREDITS.md): "Wooden
    /// Arrow" (CC0) for the longbow and a volley, the same made short and stout for a crossbow's bolt, and "Throwing Knife"
    /// (CC-BY). Each lies on its own Z axis with its point ahead (+Z), at the size it really is; the downloaded files are untouched.
    /// (Plain rods stood in for all of them.)
    /// </summary>
    public static class FlightModels
    {
        /// <summary>How long an arrow is, a crossbow's bolt and a throwing knife, metres.</summary>
        public const float ArrowLength = 0.75f, BoltLength = 0.4f, KnifeLength = 0.25f;

        private const string ArrowFile = "Assets/Gravelight/Models/Decor/arrow.glb", KnifeFile = "Assets/Gravelight/Models/Decor/throwing_knife.glb";
        // Raised whenever a recipe below changes, so that all three are made again.
        private const string Stamp = "flight-v3";

        // The arrow along its length, from its point (0) to its end (1): where the head ends and where the feathers begin; and the same of the bolt.
        private const float HeadEnds = 0.0415f, FeathersBegin = 0.76f, BoltHeadEnds = 0.115f, BoltFeathersBegin = 0.7f;
        // How thick the bolt's shaft and its head are, for the arrow's, and how high its vanes stand.
        private const float Stouter = 1.55f, HeadStouter = 1.7f, Vanes = 0.82f;

        /// <summary>The arrow; null when its model is not in the project.</summary>
        public static GameObject Arrow() => Build("flight_arrow", ArrowFile, ArrowLength, HeadEnds, null);

        /// <summary>The bolt; null when the arrow's model is not in the project.</summary>
        public static GameObject Bolt() => Build("flight_bolt", ArrowFile, BoltLength, BoltHeadEnds, Shorten);

        /// <summary>The throwing knife; null when its model is not in the project.</summary>
        public static GameObject Knife() => Build("flight_knife", KnifeFile, KnifeLength, 0f, null);

        // "head" is how much of its length is its head, which is given steel of its own (the downloaded arrow's was sharpened wood).
        private static GameObject Build(string name, string file, float length, float head, System.Action<Vector3[], Vector3[]> reshape)
        {
            string path = $"{MadeModel.Folder}/{name}.prefab";
            if (MadeModel.IsMade(path, Stamp, out GameObject made)) return made;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            MeshFilter shown = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
            if (shown == null || shown.sharedMesh == null) return null;
            Mesh shape = Pointing(shown.sharedMesh, length, reshape, name);
            Material looks = shown.GetComponent<MeshRenderer>().sharedMaterial;
            Material[] materials = { looks };
            if (head > 0f)
            {
                SplitHead(shape, length * (0.5f - head));
                materials = new[] { looks, Step1GreyboxMenu.MaterialAsset("Arrow_Steel", new Color(0.36f, 0.35f, 0.34f), 0.92f, 0.52f) };
            }
            return MadeModel.SavePrefab(path, name, MadeModel.Save(shape, $"{MadeModel.Folder}/{name}_mesh.asset"), materials, Quaternion.identity, Vector3.one, Stamp);
        }

        // Its faces ahead of "from" become a second set, for a material of their own.
        private static void SplitHead(Mesh mesh, float from)
        {
            const float close = 1e-4f;
            Vector3[] points = mesh.vertices;
            int[] all = mesh.triangles;
            List<int> shaft = new List<int>(), head = new List<int>();
            for (int t = 0; t + 2 < all.Length; t += 3)
            {
                bool ahead = points[all[t]].z > from - close && points[all[t + 1]].z > from - close && points[all[t + 2]].z > from - close;
                (ahead ? head : shaft).AddRange(new[] { all[t], all[t + 1], all[t + 2] });
            }
            mesh.subMeshCount = 2;
            mesh.SetTriangles(shaft, 0);
            mesh.SetTriangles(head, 1);
        }

        /// <summary>
        /// <paramref name="mesh"/>, which lies along one of its own axes, turned so that it lies along Z with its point ahead,
        /// and drawn <paramref name="length"/> metres long about the middle of its length. (How its file stands it does not
        /// count: the arrow leans in its own.)
        /// </summary>
        /// <param name="reshape">Moves the points and turns the normals of the finished mesh, when it is to be another shape. Null keeps it.</param>
        public static Mesh Pointing(Mesh mesh, float length, System.Action<Vector3[], Vector3[]> reshape, string name)
        {
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Bounds box = mesh.bounds;
            Vector3 size = box.size, longest = size.x > size.y && size.x > size.z ? Vector3.right : size.y > size.z ? Vector3.up : Vector3.forward;
            // The end that is slimmer is the point.
            float half = Vector3.Dot(size, longest) * 0.5f, ahead = 0f, behind = 0f;
            Vector3 axis = Vector3.zero;
            int tips = 0;
            foreach (Vector3 p in points)
            {
                float along = Vector3.Dot(p - box.center, longest) / half, off = Vector3.ProjectOnPlane(p - box.center, longest).magnitude;
                if (along > 0.98f) ahead = Mathf.Max(ahead, off);
                if (along < -0.98f) behind = Mathf.Max(behind, off);
            }
            if (behind < ahead) longest = -longest;
            foreach (Vector3 p in points)
            {
                if (Vector3.Dot(p - box.center, longest) / half < 0.995f) continue;
                axis += Vector3.ProjectOnPlane(p, longest);   // its point is on its axis, whatever sticks out further back
                tips++;
            }
            axis = axis / Mathf.Max(1, tips) + longest * Vector3.Dot(box.center, longest);
            Quaternion turn = Quaternion.FromToRotation(longest, Vector3.forward);
            float scale = length / (half * 2f);
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = turn * (points[i] - axis) * scale;
                if (i < normals.Length) normals[i] = turn * normals[i];
                if (i >= tangents.Length) continue;
                Vector3 t = turn * (Vector3)tangents[i];
                tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
            }
            reshape?.Invoke(points, normals);
            var made = new Mesh { name = name, indexFormat = mesh.indexFormat };
            made.SetVertices(points);
            made.SetNormals(normals);
            if (tangents.Length == points.Length) made.SetTangents(tangents);
            made.SetUVs(0, mesh.uv);
            made.SetTriangles(mesh.triangles, 0);
            made.RecalculateBounds();
            return made;
        }

        // A bolt out of an arrow drawn at the bolt's length: its head and feathers take more of that length, its shaft less, and it is stouter.
        private static void Shorten(Vector3[] points, Vector3[] normals)
        {
            const float asLong = ArrowLength / BoltLength;   // the arrow was drawn this much too small to be as thick as an arrow
            float shaft = 0f;
            foreach (Vector3 p in points)
            {
                float from = 0.5f - p.z / BoltLength;
                if (from > HeadEnds && from < FeathersBegin * 0.98f) shaft = Mathf.Max(shaft, new Vector2(p.x, p.y).magnitude);
            }
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                float from = 0.5f - p.z / BoltLength, to, longer;
                if (from <= HeadEnds) (to, longer) = (from * BoltHeadEnds / HeadEnds, BoltHeadEnds / HeadEnds);
                else if (from <= FeathersBegin) (to, longer) = (Mathf.Lerp(BoltHeadEnds, BoltFeathersBegin, Mathf.InverseLerp(HeadEnds, FeathersBegin, from)), (BoltFeathersBegin - BoltHeadEnds) / (FeathersBegin - HeadEnds));
                else (to, longer) = (Mathf.Lerp(BoltFeathersBegin, 1f, Mathf.InverseLerp(FeathersBegin, 1f, from)), (1f - BoltFeathersBegin) / (1f - FeathersBegin));
                Vector2 off = new Vector2(p.x, p.y);
                float far = off.magnitude, wide = from <= HeadEnds ? HeadStouter : Stouter;
                float reach = (Mathf.Min(far, shaft) * wide + Mathf.Max(0f, far - shaft) * Vanes) * asLong;
                if (far > 1e-6f) off *= reach / far;
                points[i] = new Vector3(off.x, off.y, (0.5f - to) * BoltLength);
                normals[i] = new Vector3(normals[i].x / (wide * asLong), normals[i].y / (wide * asLong), normals[i].z / longer).normalized;
            }
        }
    }
}

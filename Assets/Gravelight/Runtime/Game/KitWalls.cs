using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Tells apart which walls of an undercity room look east or west. The stone is laid on all of them by where they stand in the
    /// world, and where a wall that looks east met one that looks north they often showed the same stones, one the mirror image of
    /// the other: in two corners of most rooms, and on the edges of the piers (2026-12-26). So those that look east or west wear their
    /// stone lifted by about half its picture (<see cref="KitStone.Lifted"/>): what stands side by side is never the same row of stones.
    /// </summary>
    public sealed class KitWalls
    {
        // A face looks along an axis when it does so this squarely (the cosine). The vaults never do.
        private const float Squarely = 0.99f;
        private readonly Dictionary<(Mesh, int), Mesh> _told = new Dictionary<(Mesh, int), Mesh>();

        /// <summary>
        /// Draws the walls of <paramref name="piece"/>, which wear the stone already, in two parts: what looks east or west is of the
        /// lifted one. Rooms of the same shape share what is made for them. What one bumps into stays as it is.
        /// </summary>
        public void TellApart(GameObject piece, KitStone stone)
        {
            if (stone.Lifted == null) return;
            foreach (MeshRenderer walls in piece.GetComponentsInChildren<MeshRenderer>())
            {
                if (!walls.enabled || walls.sharedMaterials.Length != 1 || walls.sharedMaterial != stone.Wall || !walls.TryGetComponent(out MeshFilter filter)) continue;
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || Application.isPlaying && !mesh.isReadable) continue;
                // Which way the mesh itself has the world's east. Pieces are only ever turned by quarters.
                Vector3 east = filter.transform.InverseTransformDirection(Vector3.right);
                int axis = Mathf.Abs(east.x) > Squarely ? 0 : Mathf.Abs(east.y) > Squarely ? 1 : Mathf.Abs(east.z) > Squarely ? 2 : -1;
                if (axis < 0) continue;
                if (!_told.TryGetValue((mesh, axis), out Mesh told)) _told.Add((mesh, axis), told = InTwo(mesh, axis));
                if (told == null) continue;
                filter.sharedMesh = told;
                walls.sharedMaterials = new[] { stone.Wall, stone.Lifted };
            }
        }

        // The mesh with those of its faces that look along an axis of its own as a second part; null when they are all or none of it.
        private static Mesh InTwo(Mesh mesh, int axis)
        {
            Vector3[] points = mesh.vertices;
            int[] corners = mesh.triangles;
            List<int> along = new List<int>(), others = new List<int>();
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 looks = Vector3.Cross(points[corners[i + 1]] - points[corners[i]], points[corners[i + 2]] - points[corners[i]]);
                (Mathf.Abs(looks[axis]) > Squarely * looks.magnitude ? along : others).AddRange(new[] { corners[i], corners[i + 1], corners[i + 2] });
            }
            if (along.Count == 0 || others.Count == 0) return null;
            Mesh told = Object.Instantiate(mesh);
            told.name = mesh.name;
            told.subMeshCount = 2;
            told.SetTriangles(others, 0);
            told.SetTriangles(along, 1);
            return told;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// A cord of the trapped coffer, made here in code: three strands twisted together with a knot at each end, held to the wood by
    /// two iron staples. (Smooth rods stood in for the four of them, and looked like lit tubes.) It is upright with its middle at 0;
    /// the wood it lies on is at z = 0 and the front is +Z. Its part called "Cord" is dyed where it is used.
    /// </summary>
    public static class TrapCord
    {
        /// <summary>How long the cord is from knot to knot, metres: it goes between the coffer's two ledges.</summary>
        public const float Length = 0.28f;
        /// <summary>Half the cord's thickness, metres.</summary>
        public const float Radius = Off + Strand;
        /// <summary>Where the made cord is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/trap_cord.prefab";

        // A strand's own radius, how far its middle is from the cord's, and how much of the cord one turn takes, metres.
        private const float Strand = 0.0031f, Off = 0.0029f, Pitch = 0.03f;
        private const int Strands = 3, Around = 6, PerTurn = 7;
        // The knots: how far from the ends, how long, and how much thicker than the cord.
        private const float KnotAt = 0.01f, KnotLong = 0.006f, KnotSwell = 0.75f;
        // The staples: how far from the ends, half their width, how high they stand over the wood, and their wire's radius.
        private const float StapleAt = 0.03f, StapleHalf = 0.0095f, StapleHigh = 0.0145f, Wire = 0.0019f;
        private const string Stamp = "trap-cord-v1";

        /// <summary>The cord, made when missing or out of date.</summary>
        public static GameObject Build(bool force = false)
        {
            Material fibre = Step1GreyboxMenu.MaterialAsset("Trap_Cord", Color.white, 0f, 0.12f);
            Material iron = JawTrap.BuiltIron();
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            Mesh cord = MadeModel.Save(Twist(), MadeModel.Folder + "/trap_cord_mesh.asset"), staples = MadeModel.Save(Staples(), MadeModel.Folder + "/trap_staples_mesh.asset");
            return MadeModel.SavePrefab(PrefabPath, Stamp,
                new MadeModel.Part("Cord", cord, new[] { fibre }, Vector3.forward * Radius, Quaternion.identity, Vector3.one),
                new MadeModel.Part("Staples", staples, new[] { iron }, Vector3.zero, Quaternion.identity, Vector3.one));
        }

        /// <summary>The cord's mesh, its axis on x = z = 0.</summary>
        public static Mesh Twist()
        {
            var tubes = new MeshPen();
            int steps = Mathf.CeilToInt(Length / Pitch * PerTurn);
            for (int s = 0; s < Strands; s++)
            {
                var path = new List<Vector3>();
                var thick = new List<float>();
                for (int i = 0; i <= steps; i++)
                {
                    float y = (i / (float)steps - 0.5f) * Length, toEnd = Length * 0.5f - Mathf.Abs(y);
                    float knot = (toEnd - KnotAt) / KnotLong, swell = 1f + KnotSwell * Mathf.Exp(-knot * knot);
                    float turn = (s / (float)Strands + y / Pitch) * 2f * Mathf.PI, end = Mathf.SmoothStep(0.15f, 1f, toEnd / 0.005f);
                    path.Add(new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (Off * swell * end) + Vector3.up * y);
                    thick.Add(Strand * swell * end);
                }
                tubes.Tube(path, thick, Around);
            }
            return tubes.ToMesh("TrapCord");
        }

        // Two wire arches over the cord, their feet in the wood.
        private static Mesh Staples()
        {
            var tubes = new MeshPen();
            const int Bend = 9;
            foreach (float side in new[] { -1f, 1f })
            {
                float y = side * (Length * 0.5f - StapleAt);
                var path = new List<Vector3> { new Vector3(StapleHalf, y, -0.01f) };
                for (int i = 0; i <= Bend; i++)
                {
                    float a = Mathf.PI * i / Bend;
                    path.Add(new Vector3(Mathf.Cos(a) * StapleHalf, y, Mathf.Sin(a) * StapleHigh));
                }
                path.Add(new Vector3(-StapleHalf, y, -0.01f));
                tubes.Tube(path, path.ConvertAll(_ => Wire), Around);
            }
            return tubes.ToMesh("TrapStaples");
        }
    }
}

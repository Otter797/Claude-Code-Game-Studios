using System.Collections.Generic;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The flask of holy water as the player pours it over the cursed relic: the one of its picture in the stash, its cork drawn and its cord
    /// in the fist. The fist is at 0, its lip up +Y. The flask's model is CC-BY: see CREDITS.md.
    /// </summary>
    public static class HeldFlask
    {
        /// <summary>Where it is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/held_flask.prefab";

        private const string Model = "Assets/Gravelight/Models/Items/holy_water.glb", Item = "holy_water", Stamp = "held-flask-v4";
        // How high it is without its cork, metres.
        private const float Tall = 0.115f;
        // In its neck stands water: so far under the lip, and so wide, as shares of its height.
        private const float WaterUnder = 0.02f, WaterWide = 0.17f;

        /// <summary>What its water looks like in the air: it catches more light than there is.</summary>
        public static Material Drops()
        {
            Material water = Step1GreyboxMenu.MaterialAsset("Holy_Water", new Color(0.55f, 0.68f, 0.76f), 0f, 0.93f);
            water.SetFloat("_UseEmissiveIntensity", 0f);
            water.SetColor("_EmissiveColor", new Color(0.42f, 0.62f, 0.8f).linear * 0.32f);
            water.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(water);
            EditorUtility.SetDirty(water);
            return water;
        }

        /// <summary>The flask, made when missing or out of date. Null when its model is not in the project.</summary>
        public static GameObject Build(bool force = false)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (model == null) return null;
            Material glass = null;
            foreach (Gravelight.Config.MaterialSwap swap in TrueColours.Swaps(Item, model)) glass = swap.With;
            if (glass == null) return null;
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;

            // Of its parts, which are all of one material, the flask with its cork is the one that reaches highest; it lies in its file.
            MeshFilter from = null;
            float highest = float.MinValue;
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>())
            {
                float reaches = Gravelight.Game.ModelFit.LocalBounds(model.transform, part.gameObject).max.z;
                if (reaches > highest) (from, highest) = (part, reaches);
            }
            if (from == null) return null;
            Matrix4x4 stands = Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f)) * model.transform.worldToLocalMatrix * from.transform.localToWorldMatrix;
            Mesh flask = Uncorked(from.sharedMesh, stands);
            var parts = new List<MadeModel.Part> { new MadeModel.Part("Flask", MadeModel.Save(flask, MadeModel.Folder + "/held_flask.asset"), new[] { glass }, Vector3.zero, Quaternion.identity, Vector3.one) };
            var pen = new MeshPen();
            float high = RelicRig.FlaskLong - WaterUnder * Tall;
            const int Round = 24;
            pen.Face(Vector3.up, System.Array.ConvertAll(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0, Round)),
                i => Quaternion.AngleAxis(360f * i / Round, Vector3.up) * Vector3.forward * (WaterWide * Tall) + Vector3.up * high));
            Material dark = Step1GreyboxMenu.MaterialAsset("Flask_Mouth", new Color(0.03f, 0.045f, 0.055f), 0f, 0.93f);
            parts.Add(new MadeModel.Part("Water", MadeModel.Save(pen.ToMesh("held_flask_water"), MadeModel.Folder + "/held_flask_water.asset"), new[] { dark }, Vector3.zero, Quaternion.identity, Vector3.one, casts: false));
            return MadeModel.SavePrefab(PrefabPath, Stamp, parts.ToArray());
        }

        // The model's flask without the piece that reaches highest, which is its cork; its lip is as far over 0 as the hand needs it.
        private static Mesh Uncorked(Mesh from, Matrix4x4 stands)
        {
            Vector3[] points = from.vertices, facing = from.normals;
            Vector2[] picture = from.uv;
            int[] sides = from.triangles;
            int[] of = Pieces(points, sides);
            int cork = 0;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = stands.MultiplyPoint3x4(points[i]);
                facing[i] = stands.MultiplyVector(facing[i]).normalized;
                if (points[i].y > points[cork].y) cork = i;
            }
            float low = float.MaxValue, high = float.MinValue;
            var middle = new Bounds();
            bool any = false;
            for (int i = 0; i < points.Length; i++)
            {
                if (of[i] == of[cork]) continue;
                (low, high) = (Mathf.Min(low, points[i].y), Mathf.Max(high, points[i].y));
                if (any) middle.Encapsulate(points[i]);
                else middle = new Bounds(points[i], Vector3.zero);
                any = true;
            }
            float size = Tall / (high - low);
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector3((points[i].x - middle.center.x) * size, (points[i].y - high) * size + RelicRig.FlaskLong, (points[i].z - middle.center.z) * size);
            var kept = new List<int>();
            for (int i = 0; i < sides.Length; i += 3)
                if (of[sides[i]] != of[cork]) kept.AddRange(new[] { sides[i], sides[i + 1], sides[i + 2] });
            var mesh = new Mesh { name = "held_flask", vertices = points, normals = facing, uv = picture, triangles = kept.ToArray() };
            mesh.RecalculateTangents();
            mesh.Optimize();   // the cork's points go with this
            mesh.RecalculateBounds();
            return mesh;
        }

        // For each point, which piece of the mesh it belongs to: what hangs together, or lies at the same place.
        private static int[] Pieces(Vector3[] points, int[] sides)
        {
            const float Same = 20000f;
            var piece = new int[points.Length];
            var first = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < piece.Length; i++) piece[i] = i;
            int Root(int i)
            {
                while (piece[i] != i) i = piece[i] = piece[piece[i]];
                return i;
            }
            for (int i = 0; i < points.Length; i++)
            {
                Vector3Int place = Vector3Int.RoundToInt(points[i] * Same);
                if (first.TryGetValue(place, out int other)) piece[Root(i)] = Root(other);
                else first[place] = i;
            }
            for (int i = 0; i < sides.Length; i += 3)
            {
                piece[Root(sides[i])] = Root(sides[i + 1]);
                piece[Root(sides[i + 1])] = Root(sides[i + 2]);
            }
            for (int i = 0; i < piece.Length; i++) piece[i] = Root(i);
            return piece;
        }
    }
}

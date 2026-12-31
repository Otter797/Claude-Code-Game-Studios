using System.Collections.Generic;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The legendary relic as the player holds it against a vault's ward: the golden amulet of its picture in the stash, its loop in the fist
    /// and its point ahead. In the picture its three plates have gaps between them; here a slab of dark glass is set in those, and lights up
    /// (the part called "Heart"). The fist is at 0, its point up +Y, its broad side to +Z. The amulet's model is CC-BY: see CREDITS.md.
    /// </summary>
    public static class HeldRelic
    {
        /// <summary>Where it is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/held_relic.prefab";
        /// <summary>From the fist to its point, metres.</summary>
        public const float Long = 0.138f;

        private const string Model = "Assets/Gravelight/Models/Items/legendary_relic.glb";
        private const string Stamp = "held-relic-v1";
        // How long the amulet is with its loop, metres.
        private const float Tall = 0.106f;
        // The glass: how thick it is, how far within the plates' rims it ends, and how much its edges are taken off; as shares of the amulet's length.
        private const float GlassThick = 0.036f, GlassWithin = 0.02f, GlassCut = 0.004f;
        // The amulet's outline from its loop to its point: how far from the point, and half as wide as it is there; as shares of its length.
        private static readonly Vector2[] Outline = { new Vector2(0.913f, 0.01f), new Vector2(0.698f, 0.376f), new Vector2(0.666f, 0.428f), new Vector2(0.233f, 0.428f), new Vector2(0.002f, 0.027f) };
        // The cord that it is worn on, wound up in the fist: how thick that is, how thick the cord, and from where to where it goes, metres.
        private const float WoundThick = 0.0104f, CordThick = 0.0016f, WoundFrom = -0.05f, WoundTo = 0.036f;

        /// <summary>The relic, made when missing or out of date.</summary>
        public static GameObject Build(bool force = false)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (model == null) return null;
            Material gold = Step1GreyboxMenu.MaterialAsset("Relic_Gold", new Color(0.93f, 0.68f, 0.27f), 1f, 0.5f), leather = Step1GreyboxMenu.MaterialAsset("Relic_Cord", new Color(0.13f, 0.075f, 0.04f), 0f, 0.34f);
            Material glass = Step1GreyboxMenu.MaterialAsset("Relic_Heart", new Color(0.02f, 0.045f, 0.12f), 0f, 0.92f);
            glass.SetFloat("_EmissiveExposureWeight", 0f);   // how it glows is said in the game, see WardWork
            HDMaterial.ValidateMaterial(glass);
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;

            var parts = new List<MadeModel.Part>();
            var holder = new GameObject("Relic").transform;
            try
            {
                GameObject placed = ModelFit.Place(model, holder, ModelFit.Measure.Height, Tall, 0f);
                holder.SetPositionAndRotation(Vector3.up * Long, Quaternion.Euler(0f, 0f, 180f));   // head down: its loop is in the fist
                foreach (MeshFilter shape in placed.GetComponentsInChildren<MeshFilter>())
                    parts.Add(new MadeModel.Part("Gold", shape.sharedMesh, new[] { gold }, shape.transform.position, shape.transform.rotation, shape.transform.lossyScale));
            }
            finally
            {
                Object.DestroyImmediate(holder.gameObject);
            }
            parts.Add(new MadeModel.Part("Heart", MadeModel.Save(Glass(), MadeModel.Folder + "/held_relic_heart.asset"), new[] { glass }, Vector3.zero, Quaternion.identity, Vector3.one));
            parts.Add(new MadeModel.Part("Cord", MadeModel.Save(Wound(), MadeModel.Folder + "/held_relic_cord.asset"), new[] { leather }, Vector3.zero, Quaternion.identity, Vector3.one));
            return MadeModel.SavePrefab(PrefabPath, Stamp, parts.ToArray());
        }

        private static Mesh Glass()
        {
            var pen = new MeshPen();
            var rows = new (float high, float left, float right)[Outline.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                float from = Outline[i].x + (i == 0 ? -GlassWithin : i == rows.Length - 1 ? GlassWithin : 0f), half = Mathf.Max(0.01f, Outline[i].y - (i == 0 ? 0f : GlassWithin));
                rows[i] = (Long - from * Tall, -half * Tall, half * Tall);
            }
            pen.Board(Vector3.zero, Vector3.right, Vector3.up, GlassThick * Tall, GlassCut * Tall, rows);
            return pen.ToMesh("RelicHeart");
        }

        private static Mesh Wound()
        {
            const int Round = 12;
            var pen = new MeshPen();
            pen.Rod(Vector3.up * WoundFrom, Vector3.up * WoundTo, WoundThick, 0.002f, Round);
            var path = new List<Vector3>();
            var thick = new List<float>();
            int steps = Mathf.RoundToInt((WoundTo - WoundFrom - 0.006f) / (CordThick * 2f)) * Round;
            for (int i = 0; i <= steps; i++)
            {
                float a = 2f * Mathf.PI * i / Round;
                path.Add(new Vector3(Mathf.Cos(a) * WoundThick, Mathf.Lerp(WoundFrom + 0.003f, WoundTo - 0.003f, i / (float)steps), Mathf.Sin(a) * WoundThick));
                thick.Add(CordThick);
            }
            pen.Tube(path, thick, 6);
            return pen.ToMesh("RelicCord");
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Gravelight.Player;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Weapons made for the player's hands: the longbow and the crossbows out of their models, with strings that can be drawn (a shape
    /// of the mesh called <see cref="WeaponView.DrawnShape"/>), the rogue's dagger without its scabbard, and a forged throwing knife.
    /// </summary>
    internal static class WeaponModels
    {
        /// <summary>Where the rogue's dagger is: its picture and its place in the lobby show the same one.</summary>
        internal const string DaggerPath = MadeModel.Folder + "/rogue_dagger.prefab";

        private const string Models = "Assets/Gravelight/Models/";
        // Raised whenever a recipe below changes, so that they are all made again.
        private const string Stamp = "weapons-v3";

        /// <summary>How far a point of a piece of a mesh goes when the string is drawn, in the mesh's own space.</summary>
        private delegate Vector3 Moves(Bounds piece, Vector3 at);

        /// <summary>The longbow; null when its model is not in the project.</summary>
        internal static GameObject Longbow() => Strung("held_longbow", "Items/longbow.glb", (piece, p) =>
        {
            // It lies along x with its string on the side of +y, 149 long.
            const float tip = 70.5f, root = 8f, pull = 26.7f, back = 7f, shorter = 3.4f;
            float out_ = Mathf.Abs(p.x), side = Mathf.Sign(p.x);
            bool both = piece.min.x < -5f && piece.max.x > 5f;
            if (both && piece.size.x > 130f) return String(out_ / tip, side, pull, back, shorter, Vector3.up);
            if (both) return Vector3.zero;   // the grip
            return Limb((out_ - root) / (tip - root), side, back, shorter, Vector3.up);
        });

        /// <summary>The crossbow; null when its model is not in the project.</summary>
        internal static GameObject Crossbow() => Strung("held_crossbow", "Decor/crossbow.glb", (piece, p) =>
        {
            // It points along +z, 1.62 long, its string at z 0.2 and the nut that holds it at -0.04.
            const float tip = 0.931f, pull = 0.215f, back = 0.06f, shorter = 0.025f;
            float out_ = Mathf.Abs(p.x), side = Mathf.Sign(p.x), middle = Mathf.Abs(piece.center.x);
            if (piece.size.x > 1.9f) return Limb(out_ / tip, side, back, shorter, Vector3.back);
            if (piece.center.z < 0.185f || piece.center.z > 0.225f) return Vector3.zero;
            if (piece.size.x > 0.8f || middle < 0.01f && piece.size.x < 0.1f && piece.min.y > 0.09f) return String(out_ / tip, side, pull, back, shorter, Vector3.back);
            return middle > 0.7f ? Limb(middle / tip, side, back, shorter, Vector3.back) : Vector3.zero;
        });

        /// <summary>The hand crossbow; null when its model is not in the project.</summary>
        internal static GameObject HandCrossbow() => Strung("held_hand_crossbow", "Decor/hand_crossbow.glb", (piece, p) =>
        {
            // This one points along -z, 2 long, its string at z -0.37 and the nut at 0.
            const float tip = 0.885f, pull = 0.34f, back = 0.07f, shorter = 0.03f;
            if (piece.size.x < 1.7f) return Vector3.zero;
            float out_ = Mathf.Abs(p.x), side = Mathf.Sign(p.x);
            return piece.min.z > -0.5f ? String(out_ / tip, side, pull, back, shorter, Vector3.forward) : Limb(out_ / tip, side, back, shorter, Vector3.forward);
        });

        // A string goes straight from the tips to where it is held.
        private static Vector3 String(float out_, float side, float pull, float back, float shorter, Vector3 way) =>
            way * Mathf.Lerp(pull, back, out_) + Vector3.left * (side * shorter * Mathf.Clamp01(out_));

        // A limb bends more the further out it is.
        private static Vector3 Limb(float out_, float side, float back, float shorter, Vector3 way)
        {
            float bend = Mathf.Max(0f, out_);
            bend *= bend;
            return way * (back * bend) + Vector3.left * (side * shorter * bend);
        }

        private static GameObject Strung(string name, string file, Moves moves)
        {
            string path = $"{MadeModel.Folder}/{name}.prefab";
            if (MadeModel.IsMade(path, Stamp, out GameObject made)) return made;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + file);
            if (model == null) return null;
            GameObject copy = Object.Instantiate(model);
            copy.name = name;
            try
            {
                int count = 0;
                foreach (MeshFilter shown in copy.GetComponentsInChildren<MeshFilter>(true))
                {
                    Vector3[] points = shown.sharedMesh.vertices, by = new Vector3[points.Length];
                    int[] piece = MadeModel.Pieces(points, shown.sharedMesh.triangles);
                    var boxes = new Dictionary<int, Bounds>();
                    for (int i = 0; i < points.Length; i++)
                    {
                        if (!boxes.TryGetValue(piece[i], out Bounds box)) box = new Bounds(points[i], Vector3.zero);
                        box.Encapsulate(points[i]);
                        boxes[piece[i]] = box;
                    }
                    for (int i = 0; i < points.Length; i++) by[i] = moves(boxes[piece[i]], points[i]);
                    if (by.All(b => b == Vector3.zero)) continue;

                    Mesh drawn = Drawn(shown.sharedMesh, by, $"{MadeModel.Folder}/{name}_{count++}.asset");
                    GameObject it = shown.gameObject;
                    Material[] looks = it.GetComponent<MeshRenderer>().sharedMaterials;
                    Object.DestroyImmediate(it.GetComponent<MeshRenderer>());
                    Object.DestroyImmediate(shown);
                    var skin = it.AddComponent<SkinnedMeshRenderer>();
                    skin.sharedMesh = drawn;
                    skin.sharedMaterials = looks;
                    skin.localBounds = drawn.bounds;
                }
                PrefabUtility.SaveAsPrefabAsset(copy, path);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
            AssetImporter importer = AssetImporter.GetAtPath(path);
            importer.userData = Stamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // Written straight into the file that is there (see ArmsModel).
        private static Mesh Drawn(Mesh from, Vector3[] by, string path)
        {
            var made = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool first = made == null;
            if (first) made = new Mesh();
            made.Clear();
            made.ClearBlendShapes();
            made.name = System.IO.Path.GetFileNameWithoutExtension(path);
            made.indexFormat = from.indexFormat;
            made.SetVertices(from.vertices);
            made.SetNormals(from.normals);
            if (from.tangents.Length == by.Length) made.SetTangents(from.tangents);
            made.SetUVs(0, from.uv);
            made.subMeshCount = from.subMeshCount;
            for (int s = 0; s < from.subMeshCount; s++) made.SetTriangles(from.GetTriangles(s), s);
            made.AddBlendShapeFrame(WeaponView.DrawnShape, 100f, by, null, null);
            made.bounds = from.bounds;   // of the undrawn one: it is put in the hand by its middle, and worked out anew this would be that of all its shapes
            ModelMaterials.Folder(MadeModel.Folder);
            if (first) AssetDatabase.CreateAsset(made, path);
            EditorUtility.SetDirty(made);
            AssetDatabase.SaveAssetIfDirty(made);
            return made;
        }

        /// <summary>The rogue's dagger; null when its model is not in the project.</summary>
        internal static GameObject Dagger()
        {
            if (MadeModel.IsMade(DaggerPath, Stamp, out GameObject made)) return made;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "DecorPH/ornate_medieval_dagger/ornate_medieval_dagger_2k.gltf");
            MeshFilter blade = model != null ? model.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => !f.name.Contains("scabbard")) : null;
            return blade == null ? null : MadeModel.SavePrefab(DaggerPath, "dagger", blade.sharedMesh, blade.GetComponent<MeshRenderer>().sharedMaterials, Quaternion.identity, Vector3.one, Stamp);
        }

        /// <summary>The round shield with a handle on its back; null when its model is not in the project.</summary>
        internal static GameObject Shield()
        {
            string path = $"{MadeModel.Folder}/held_shield.prefab";
            if (MadeModel.IsMade(path, Stamp, out GameObject made)) return made;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Decor/round_shield.glb");
            MeshFilter shown = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
            if (shown == null) return null;
            // It lies flat in its own mesh, 0.88 across, its face to -y: an iron handle stands off its back, wound with leather where the hand is.
            const float off = 0.1f, thick = 0.017f;
            Vector3 At(float along, float back) => new Vector3(0f, back, along);
            MeshPen iron = new MeshPen(), leather = new MeshPen();
            Vector3[] bent = { At(-0.27f, 0.018f), At(-0.24f, 0.026f), At(-0.19f, 0.07f), At(-0.15f, off), At(0.15f, off), At(0.19f, 0.07f), At(0.24f, 0.026f), At(0.27f, 0.018f) };
            iron.Tube(bent, bent.Select(_ => thick).ToArray(), 12);
            foreach (float end in new[] { -0.262f, 0.262f }) iron.Rod(At(end, 0.012f), At(end, 0.036f), 0.034f, 0.006f, 16);
            Vector3[] wound = Enumerable.Range(0, 37).Select(i => At(-0.108f + i * 0.006f, off)).ToArray();
            leather.Tube(wound, wound.Select((_, i) => thick + (i % 3 == 0 ? 0.0045f : 0.007f)).ToArray(), 14);
            Material[] painted = shown.GetComponent<MeshRenderer>().sharedMaterials;
            return MadeModel.SavePrefab(path, Stamp,
                new MadeModel.Part("shield", shown.sharedMesh, painted, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part("handle", MadeModel.Save(iron.ToMesh("held_shield_handle"), $"{MadeModel.Folder}/held_shield_handle.asset"),
                    new[] { Step1GreyboxMenu.MaterialAsset("Arrow_Steel", new Color(0.36f, 0.35f, 0.34f), 0.92f, 0.52f) }, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part("grip", MadeModel.Save(leather.ToMesh("held_shield_grip"), $"{MadeModel.Folder}/held_shield_grip.asset"),
                    new[] { Step1GreyboxMenu.MaterialAsset("Grip_Cord", new Color(0.2f, 0.13f, 0.08f), 0f, 0.22f) }, Vector3.zero, Quaternion.identity, Vector3.one));
        }

        /// <summary>The throwing knife, along z with its point ahead: a leaf of forged steel, its tang wound with cord and rolled into a ring.</summary>
        internal static GameObject ThrowingKnife()
        {
            string path = $"{MadeModel.Folder}/flight_knife.prefab";
            if (MadeModel.IsMade(path, Stamp, out GameObject made)) return made;
            const float ring = 0.0088f, wire = 0.0021f, cordFrom = 0.023f, cordTo = 0.111f, wound = 0.0058f, turn = 0.0032f, length = FlightModels.KnifeLength;
            MeshPen steel = new MeshPen(), cord = new MeshPen();
            Vector3[] circle = Enumerable.Range(0, 25).Select(i => new Vector3(Mathf.Sin(i / 12f * Mathf.PI), 1f - Mathf.Cos(i / 12f * Mathf.PI), 0f) * ring + Vector3.up * wire).ToArray();
            steel.Tube(circle, circle.Select(_ => wire).ToArray(), 8);
            steel.Board(Vector3.zero, Vector3.right, Vector3.up, 0.0042f, 0.0007f, (0.018f, -0.0035f, 0.0035f), (0.03f, -0.0045f, 0.0045f), (cordTo + 0.004f, -0.0072f, 0.0072f));
            var windings = new List<Vector2>();
            for (float y = cordFrom; y < cordTo; y += turn)
                windings.AddRange(new[] { new Vector2(wound, y), new Vector2(wound + 0.0008f, y + turn * 0.25f), new Vector2(wound + 0.0008f, y + turn * 0.7f) });
            cord.Turned(Vector3.zero, windings, 14);

            // Up the blade: how high, half its width, half its thickness.
            (float y, float wide, float thick)[] leaf =
            {
                (0.111f, 0.0072f, 0.0022f), (0.119f, 0.0098f, 0.0023f), (0.132f, 0.0112f, 0.0023f), (0.152f, 0.0124f, 0.0022f), (0.174f, 0.0131f, 0.002f),
                (0.194f, 0.0124f, 0.0018f), (0.212f, 0.0103f, 0.0015f), (0.228f, 0.0071f, 0.0011f), (0.241f, 0.0034f, 0.0007f), (length, 0.0001f, 0.0001f),
            };
            for (int i = 0; i + 1 < leaf.Length; i++)
                foreach (float x in new[] { 1f, -1f })
                    foreach (float z in new[] { 1f, -1f })
                    {
                        (Vector3, Vector3, Vector2) At((float y, float wide, float thick) row, bool edge)
                        {
                            Vector3 at = edge ? new Vector3(x * row.wide, row.y, 0f) : new Vector3(0f, row.y, z * row.thick);
                            return (at, new Vector3(x * row.thick, 0f, z * row.wide), new Vector2(row.y, at.x));
                        }
                        steel.Quad(At(leaf[i], false), At(leaf[i], true), At(leaf[i + 1], true), At(leaf[i + 1], false));
                    }

            Matrix4x4 lie = Matrix4x4.TRS(Vector3.back * (length * 0.5f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            Mesh a = steel.ToMesh("steel"), b = cord.ToMesh("cord"), both = new Mesh { name = "flight_knife" };
            both.CombineMeshes(new[] { new CombineInstance { mesh = a, transform = lie }, new CombineInstance { mesh = b, transform = lie } }, false);
            both.RecalculateTangents();
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
            Material[] looks =
            {
                Step1GreyboxMenu.MaterialAsset("Arrow_Steel", new Color(0.36f, 0.35f, 0.34f), 0.92f, 0.52f),
                Step1GreyboxMenu.MaterialAsset("Grip_Cord", new Color(0.2f, 0.13f, 0.08f), 0f, 0.22f),
            };
            return MadeModel.SavePrefab(path, "flight_knife", MadeModel.Save(both, $"{MadeModel.Folder}/flight_knife_mesh.asset"), looks, Quaternion.identity, Vector3.one, Stamp);
        }
    }
}

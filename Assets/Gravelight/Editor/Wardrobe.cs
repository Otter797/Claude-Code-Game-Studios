using System;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Core;
using Gravelight.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using static Gravelight.EditorTools.ArmourPen;
using Corner = Gravelight.EditorTools.CutMesh.Corner;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The pieces of armour as they hang before the lens for their pictures in the bag and on the shop's board; nothing of this is in the
    /// game itself. The plate is off the suit that stands in the manor, the leather jerkin and the boots are the thief's own, the mail
    /// shirt and leggings are cut like the cultist's clothes, the gloves are the player's own hands in them, and the cap and the mail
    /// hood are built here. Each faces the lens, which looks along +Z.
    /// </summary>
    internal static class Wardrobe
    {
        internal static readonly string[] Pieces =
        {
            "leather_cap", "leather_jerkin", "leather_gloves", "leather_boots",
            "mail_coif", "mail_hauberk", "mail_gauntlets", "mail_chausses",
            "great_helm", "steel_cuirass", "steel_gauntlets", "steel_greaves",
        };

        private const string Models = "Assets/Gravelight/Models/";

        /// <summary>Hangs a piece up in the open scene, and tells where the lens looks from. Null when the model that it is cut out of is not there.</summary>
        internal static GameObject Hang(string itemId, out Vector3 from)
        {
            from = new Vector3(0.42f, 0.3f, -1f);
            var piece = new GameObject(itemId);
            bool there = true;
            switch (itemId)
            {
                case "leather_cap": Cap(piece.transform); break;
                case "leather_jerkin": there = Jerkin(piece.transform); from = new Vector3(0.28f, 0.2f, -1f); break;
                case "leather_boots": there = Boots(piece.transform); from = new Vector3(0.75f, 0.5f, -1f); break;
                case "mail_coif": Coif(piece.transform); Darkness(piece.transform, 0.36f, 0.36f); break;
                case "mail_hauberk": there = Hauberk(piece.transform); from = new Vector3(0.28f, 0.2f, -1f); break;
                case "mail_chausses": there = Chausses(piece.transform); from = new Vector3(0.55f, 0.35f, -1f); break;
                case "leather_gloves": there = Pair(piece.transform, ArmourWeight.Leather); from = new Vector3(0.2f, 0.3f, -1f); break;
                case "mail_gauntlets": there = Pair(piece.transform, ArmourWeight.Mail); from = new Vector3(0.2f, 0.3f, -1f); break;
                case "steel_gauntlets": there = Pair(piece.transform, ArmourWeight.Plate); from = new Vector3(0.2f, 0.3f, -1f); break;
                case "great_helm": there = OffTheSuit(piece.transform, b => b.min.y > 1.5f && b.max.y > 1.75f); Darkness(piece.transform, 0.66f, 0.22f); break;
                case "steel_cuirass": there = Cuirass(piece.transform); break;
                case "steel_greaves": there = OffTheSuit(piece.transform, b => b.max.y < 0.5f); from = new Vector3(0.5f, 0.3f, -1f); break;
                default: there = false; break;
            }
            if (there) return piece;
            Object.DestroyImmediate(piece);
            return null;
        }

        private static void Show(Transform under, string name, Mesh mesh, params Material[] of)
        {
            var part = new GameObject(name);
            part.transform.SetParent(under, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterials = of;
        }

        // The same stuff, seen from within too: what is cut out of a figure is hollow.
        private static Material Hollow(Material of, Vector2? scale = null, Color? tint = null)
        {
            var made = new Material(of);
            if (scale != null) made.SetTextureScale("_BaseColorMap", scale.Value);
            if (tint != null) made.SetColor("_BaseColor", tint.Value);
            if (made.shader.name == "HDRP/Lit")
            {
                made.SetFloat("_DoubleSidedEnable", 1f);
                HDMaterial.ValidateMaterial(made);
            }
            return made;
        }

        // The dark inside of a helmet or a hood: something black that fills this share of its width, and so far up and down from its middle.
        private static void Darkness(Transform piece, float share, float high)
        {
            Renderer[] parts = piece.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) return;
            Bounds box = parts[0].bounds;
            foreach (Renderer r in parts) box.Encapsulate(r.bounds);
            GameObject inside = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inside.transform.SetParent(piece, false);
            inside.transform.position = box.center;
            inside.transform.localScale = new Vector3(box.size.x * share, box.size.y * high, box.size.z * share);
            var black = new Material(Shader.Find("HDRP/Lit"));
            black.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.02f));
            black.SetFloat("_Smoothness", 0f);
            inside.GetComponent<Renderer>().sharedMaterial = black;
        }

        // ---------- plate ----------

        // How high the suit stands, which its parts are told apart by, metres.
        private const float SuitTall = 1.88f;

        // The plates of the suit, upright and facing the lens, its middle over the ground's. Each is a piece of its own.
        private static List<List<Corner>> Suit(out Material of)
        {
            of = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Decor/Posed/armour_arms_down.prefab");
            if (prefab == null) return null;
            GameObject suit = Object.Instantiate(prefab);
            suit.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(-90f, 0f, 0f));
            MeshRenderer plates = suit.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("ArmourMain", StringComparison.Ordinal) && r.GetComponent<MeshFilter>().sharedMesh.vertexCount > 1000);
            List<List<Corner>> pieces = null;
            if (plates != null)
            {
                Bounds box = plates.bounds;
                float size = SuitTall / box.size.y;
                Matrix4x4 stand = Matrix4x4.Scale(Vector3.one * size) * Matrix4x4.Translate(-new Vector3(box.center.x, box.min.y, box.center.z)) * plates.transform.localToWorldMatrix;
                pieces = CutMesh.Pieces(plates.GetComponent<MeshFilter>().sharedMesh, stand);
                of = plates.sharedMaterial;
            }
            Object.DestroyImmediate(suit);
            return pieces;
        }

        private static bool OffTheSuit(Transform under, Func<Bounds, bool> wanted)
        {
            List<List<Corner>> suit = Suit(out Material of);
            if (suit == null) return false;
            Show(under, "Plates", CutMesh.Joined("plates", suit.Where(p => wanted(CutMesh.Box(p))).SelectMany(p => p).ToList()), Hollow(of));
            return true;
        }

        // Breast and back, the shoulders, the belts, and the plates and the quilted skirt that hang from them: without arms, legs and head.
        private static bool Cuirass(Transform under)
        {
            List<List<Corner>> suit = Suit(out Material of);
            if (suit == null) return false;
            var worn = new List<Corner>();
            foreach (List<Corner> piece in suit)
            {
                Bounds b = CutMesh.Box(piece);
                bool arm = Mathf.Abs(b.center.x) > 0.24f && b.max.y < 1.3f, padding = b.size.y > 1.2f;
                if (padding)
                {
                    // What is worn under it, as far as it is seen between the plates.
                    List<Corner> body = CutMesh.Until(CutMesh.Until(piece, Vector3.up, 1.56f), Vector3.down, -1.06f);
                    worn.AddRange(CutMesh.Until(CutMesh.Until(body, Vector3.right, 0.165f), Vector3.left, 0.165f));
                }
                else if (!arm && b.min.y > 0.6f && b.max.y < 1.7f) worn.AddRange(piece);
            }
            Show(under, "Plates", CutMesh.Joined("plates", worn), Hollow(of));
            return true;
        }

        // ---------- leather ----------

        // One face of what someone wears: where its middle is, which joint holds it most, and the colour of its middle.
        private readonly struct Face
        {
            internal readonly Vector3 At;
            internal readonly string Joint;
            internal readonly Color Colour;

            internal Face(Vector3 at, string joint, Color colour) => (At, Joint, Colour) = (at, joint, colour);
        }

        // A figure's clothes as they are worn, as loose faces: those that are wanted.
        private static List<Corner> Worn(SkinnedMeshRenderer skin, Texture2D picture, Func<Face, bool> wanted)
        {
            var baked = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            skin.BakeMesh(baked, true);
            Matrix4x4 stand = skin.transform.localToWorldMatrix;
            Vector3[] points = Array.ConvertAll(baked.vertices, stand.MultiplyPoint3x4), normals = Array.ConvertAll(baked.normals, n => stand.MultiplyVector(n).normalized);
            Vector4[] tangents = baked.tangents;
            Vector2[] uv = baked.uv;
            int[] corners = baked.triangles;
            BoneWeight[] held = skin.sharedMesh.boneWeights;
            string[] joints = Array.ConvertAll(skin.bones, b => b.name);
            Color32[] texels = ModelMaterials.Texels(picture);
            var kept = new List<Corner>();
            for (int t = 0; t < corners.Length; t += 3)
            {
                int a = corners[t], b = corners[t + 1], c = corners[t + 2];
                Vector2 middle = (uv[a] + uv[b] + uv[c]) / 3f;
                int x = Mathf.Min((int)(Mathf.Repeat(middle.x, 1f) * picture.width), picture.width - 1), y = Mathf.Min((int)(Mathf.Repeat(middle.y, 1f) * picture.height), picture.height - 1);
                if (!wanted(new Face((points[a] + points[b] + points[c]) / 3f, joints[held[a].boneIndex0], texels[y * picture.width + x]))) continue;
                foreach (int i in new[] { a, b, c })
                    kept.Add(new Corner { At = points[i], Normal = normals[i], Tangent = tangents.Length == points.Length ? CutMesh.WithHand(stand.MultiplyVector(tangents[i]).normalized, tangents[i].w) : new Vector4(1f, 0f, 0f, 1f), Uv = uv[i] });
            }
            Object.DestroyImmediate(baked);
            return kept;
        }

        private static SkinnedMeshRenderer Thief(out GameObject thief)
        {
            thief = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Enemies/Thief/Thief.fbx");
            if (prefab == null) return null;
            thief = Object.Instantiate(prefab);
            thief.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return thief.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.vertexCount).First();
        }

        private static Texture2D PictureOf(Material m) => (Texture2D)(m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : m.HasProperty("baseColorTexture") ? m.GetTexture("baseColorTexture") : m.mainTexture);

        // The thief's jerkin with its belts, the short sleeves and the skirt under it; without what else they wear, and without them.
        private static bool Jerkin(Transform under)
        {
            SkinnedMeshRenderer skin = Thief(out GameObject thief);
            if (skin == null) return false;
            Vector3 Of(string joint) => skin.bones.First(b => b.name.EndsWith(joint, StringComparison.Ordinal)).position;
            (Vector3 from, Vector3 to)[] legs = { (Of("LeftUpLeg"), Of("LeftLeg")), (Of("RightUpLeg"), Of("RightLeg")) };
            float Beside((Vector3 from, Vector3 to) limb, Vector3 p) => Vector3.Cross(p - limb.from, (limb.to - limb.from).normalized).magnitude;
            bool OnArm(Face f) => f.Joint.EndsWith("LeftArm", StringComparison.Ordinal) || f.Joint.EndsWith("RightArm", StringComparison.Ordinal);
            List<Corner> jerkin = Worn(skin, PictureOf(skin.sharedMaterial), f =>
            {
                if (f.At.y < 0.475f || f.At.y > 1.46f || f.Joint.Contains("Hand") || f.Joint.Contains("ForeArm") || OnArm(f)) return false;
                bool trousers = f.At.y < 0.66f && legs.Any(l => Beside(l, f.At) < 0.098f);
                bool skinOfTheNeck = f.At.y > 1.27f && Mathf.Abs(f.At.x) < 0.085f && f.Colour.r > 0.2f && f.Colour.r > f.Colour.b * 1.2f;
                return !trousers && !skinOfTheNeck;
            });
            foreach (string side in new[] { "Left", "Right" })
            {
                // Cut off straight a little below the shoulder's leather.
                Vector3 from = Of(side + "Arm"), to = Of(side + "ForeArm"), way = (to - from).normalized;
                jerkin.AddRange(CutMesh.Until(Worn(skin, PictureOf(skin.sharedMaterial), f => OnArm(f) && f.Joint.Contains(side)), way, Vector3.Dot(Vector3.Lerp(from, to, 0.64f), way)));
            }
            Show(under, "Jerkin", CutMesh.Joined("jerkin", jerkin), Hollow(skin.sharedMaterial));
            Object.DestroyImmediate(thief);
            return true;
        }

        // The thief's boots, set side by side.
        private static bool Boots(Transform under)
        {
            SkinnedMeshRenderer skin = Thief(out GameObject thief);
            if (skin == null) return false;
            foreach (float side in new[] { -1f, 1f })
            {
                List<Corner> boot = CutMesh.Until(Worn(skin, PictureOf(skin.sharedMaterial), f => f.At.x * side > 0f && f.At.y < 0.45f && (f.Joint.Contains("Leg") || f.Joint.Contains("Foot") || f.Joint.Contains("Toe"))), Vector3.up, 0.392f);
                for (int i = 0; i < boot.Count; i++)
                {
                    Corner c = boot[i];
                    c.At -= new Vector3(side * 0.085f, 0f, side * 0.03f);
                    boot[i] = c;
                }
                Show(under, "Boot", CutMesh.Joined("boot", boot), Hollow(skin.sharedMaterial));
            }
            Object.DestroyImmediate(thief);
            return true;
        }

        // How far a head's skin is from its middle, for how far round from its front, radians.
        private static float Oval(float turn, float front, float back, float side)
        {
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn), deep = c > 0f ? front : back;
            return 1f / Mathf.Sqrt(c * c / (deep * deep) + s * s / (side * side));
        }

        // So high up, upright, its front to the lens.
        private static ArmourFrame Level(float high) => new ArmourFrame(Vector3.up * high, Quaternion.LookRotation(Vector3.up, Vector3.back), 1f);

        private static float All(float share) => Mathf.Lerp(-180f, 180f, share);

        // A leather cap of six gores, with a riveted band, and flaps over the ears that are buckled under the chin.
        private static void Cap(Transform under)
        {
            const float front = 0.104f, back = 0.11f, side = 0.086f, tall = 0.118f;
            float Head(float turn) => Oval(turn, front, back, side);
            var pen = new ArmourPen();
            float Seam(float turn) { float off = Mathf.Abs(Mathf.DeltaAngle(turn * Mathf.Rad2Deg + 30f, Mathf.Round((turn * Mathf.Rad2Deg + 30f) / 60f) * 60f)) * Mathf.Deg2Rad * 0.1f; return Mathf.Exp(-off * off / (0.0022f * 0.0022f)); }
            ArmourNet dome = ArmourNet.Laid(180, true, 40, All, (turn, s) => Level(tall * Mathf.Sin(s * 1.5f) + 0.008f * s * s * s), (turn, s) =>
                Head(turn) * Mathf.Pow(Mathf.Cos(s * 1.5f), 0.92f) + 0.0022f * Seam(turn) * (1f - s) + 0.003f * (RingNoise.Layered(4.2f, (turn / (2f * Mathf.PI) + 0.5f) * 7f, s * 4f, 7, 997) - 0.5f));
            pen.Sheet(dome, Hide, 0.002f);
            pen.Rivet(dome, 0f, dome.On - 1, 0.011f, Strap);
            ArmourNet band = ArmourNet.Laid(120, true, 8, All, (turn, s) => Level(Mathf.Lerp(-0.012f, 0.024f, s)), (turn, s) => Head(turn) + 0.0036f - 0.001f * s);
            pen.Sheet(band, Strap, 0.0035f);
            pen.Bead(band, 0, 0.0024f, Strap);
            pen.Bead(band, band.On - 1, 0.0013f, Hide);
            for (int i = 0; i < 12; i++) pen.Rivet(band, -165f + 30f * i, 4, 0.0042f, Brass);

            foreach (float ear in new[] { -1f, 1f })
            {
                // A flap narrows downwards and lies in to the cheek, and its strap hangs from it.
                float Wide(float s) => Mathf.Lerp(33f, 13f, Mathf.SmoothStep(0f, 1f, s));
                ArmourNet flap = ArmourNet.Laid(28, false, 20, share => share, (turn, s) => Level(Mathf.Lerp(0f, -0.088f, s)), (turn, s) => 0f);
                for (int i = 0; i < flap.Round; i++)
                    for (int k = 0; k < flap.On; k++)
                    {
                        float s = k / (flap.On - 1f), turn = (ear * 86f + Mathf.Lerp(-1f, 1f, i / (flap.Round - 1f)) * Wide(s)) * Mathf.Deg2Rad;
                        float round = Mathf.Abs(i / (flap.Round - 1f) * 2f - 1f);
                        flap.From[i, k] = new ArmourFrame(Level(Mathf.Lerp(0f, -0.088f, s) + 0.016f * round * round * s).At + Level(0f).Way(turn) * (Head(turn) + 0.001f - 0.012f * s * s), Quaternion.LookRotation(Vector3.down, Level(0f).Way(turn)), 1f);
                    }
                pen.Sheet(flap, Hide, 0.0025f);
                Vector3 foot = flap.At(flap.Round / 2, flap.On - 3), out_ = Level(0f).Way(ear * 86f * Mathf.Deg2Rad);
                ArmourNet strap = ArmourNet.Laid(3, false, 14, share => share, (turn, s) => new ArmourFrame(foot + out_ * (0.0025f - 0.03f * s * s) + Vector3.down * (0.085f * s), Quaternion.LookRotation(Vector3.down, out_), 1f), (turn, s) => 0f);
                for (int i = 0; i < strap.Round; i++)
                    for (int k = 0; k < strap.On; k++)
                    {
                        ArmourFrame f = strap.From[i, k];
                        strap.From[i, k] = new ArmourFrame(f.At + Vector3.back * ((i - 1) * 0.0075f), Quaternion.LookRotation(Vector3.down, out_), 1f);
                    }
                pen.Sheet(strap, Strap, 0.0018f);
                pen.Rivet(flap, 0.5f, flap.On - 3, 0.003f, Brass);
                if (ear > 0f) pen.Buckle(strap, 0.5f, 0.02f, 10);
            }
            Mesh mesh = pen.ToMesh("cap", out int[] used);
            Material[] of = MadeOf(Hollow(ArmourCloth.Leather(), tint: new Color(1.32f, 1.27f, 1.22f)));
            Show(under, "Cap", mesh, Array.ConvertAll(used, m => of[m]));
        }

        // ---------- mail ----------

        // A hood of mail that falls over the shoulders, bound with leather round the face and with brass rings at its hem.
        private static void Coif(Transform under)
        {
            // How high, and how far off its middle in front, behind and at the sides, metres.
            (float y, float front, float back, float side)[] shape =
            {
                (0f, 0.165f, 0.17f, 0.215f), (0.035f, 0.15f, 0.155f, 0.196f), (0.07f, 0.125f, 0.13f, 0.155f), (0.1f, 0.102f, 0.108f, 0.108f), (0.13f, 0.094f, 0.1f, 0.088f), (0.17f, 0.1f, 0.102f, 0.086f),
                (0.22f, 0.112f, 0.112f, 0.09f), (0.28f, 0.116f, 0.12f, 0.092f), (0.33f, 0.108f, 0.118f, 0.089f), (0.365f, 0.09f, 0.102f, 0.077f), (0.388f, 0.066f, 0.076f, 0.058f), (0.401f, 0.036f, 0.042f, 0.032f), (0.405f, 0.002f, 0.002f, 0.002f),
            };
            float Folds(float turn, float y) => (RingNoise.Layered(5.7f, (turn / (2f * Mathf.PI) + 0.5f) * 9f, y * 6f, 9, 997) - 0.5f) * 0.022f * Mathf.SmoothStep(1f, 0.25f, y / 0.2f) + (RingNoise.Layered(2.9f, (turn / (2f * Mathf.PI) + 0.5f) * 6f, y * 14f, 6, 997) - 0.5f) * 0.007f;
            (float y, float off) At(float s, float turn)
            {
                float place = s * (shape.Length - 1);
                int a = Mathf.Min((int)place, shape.Length - 2);
                (float y, float front, float back, float side) P(int i) => shape[Mathf.Clamp(i, 0, shape.Length - 1)];
                float Through(Func<(float y, float front, float back, float side), float> of) => Smooth(of(P(a - 1)), of(P(a)), of(P(a + 1)), of(P(a + 2)), place - a);
                float y = Through(p => p.y), off = Oval(turn, Mathf.Max(0.004f, Through(p => p.front)), Mathf.Max(0.004f, Through(p => p.back)), Mathf.Max(0.004f, Through(p => p.side)));
                return (y, off + Folds(turn, y) * Mathf.Clamp01(off / 0.08f));
            }
            const int round = 200, along = 150;
            var pen = new ArmourPen();
            ArmourNet hood = ArmourNet.Laid(round, true, along, All, (turn, s) => Level(At(s, 0f).y), (turn, s) => At(s, turn).off);
            // The opening for the face: an egg, its blunt end up.
            Vector2 face = new Vector2(0f, 0.258f), half = new Vector2(0.06f, 0.084f);
            float Broad(float up) => half.x * (1f + 0.14f * up);
            bool Open(Vector3 p)
            {
                float up = (p.y - face.y) / half.y;
                return p.z < 0f && Mathf.Abs(up) < 1f && Mathf.Abs(p.x) < Broad(up) * Mathf.Sqrt(1f - up * up);
            }
            int neck = Enumerable.Range(0, along).First(k => hood.From[0, k].At.y > 0.115f);
            pen.Sheet(hood.Part(neck, along - 1), Mail, 0.0015f, lined: false, hole: Open);
            pen.Sheet(hood.Part(0, neck), Mail, 0.0015f, lined: false, wide: 0.15f);
            ArmourNet rim = ArmourNet.Laid(96, true, 1, All, (turn, s) =>
            {
                Vector2 on = face + new Vector2(Broad(Mathf.Cos(turn)) * Mathf.Sin(turn), half.y * Mathf.Cos(turn));
                // As far forward as the mail is there.
                int row = Enumerable.Range(0, along).OrderBy(k => Mathf.Abs(hood.From[0, k].At.y - on.y)).First();
                int column = Enumerable.Range(0, round).Where(i => Mathf.Cos(hood.Turn[i]) > 0f).OrderBy(i => Mathf.Abs(hood.At(i, row).x - on.x)).First();
                return new ArmourFrame(new Vector3(on.x, on.y, hood.At(column, row).z), Quaternion.LookRotation(Vector3.forward, Vector3.up), 1f);
            }, (turn, s) => 0f);
            pen.Bead(rim, 0, 0.0046f, Strap);
            pen.Sheet(hood.Lifted(0, 6, 0.0006f), Hide, 0.002f, wide: 0.15f);
            Mesh mesh = pen.ToMesh("coif", out int[] used);
            Material[] of = MadeOf(Hollow(ArmourCloth.Mail(), tint: new Color(1f, 0.74f, 0.36f)));
            Show(under, "Coif", mesh, Array.ConvertAll(used, m => of[m]));
        }

        // A smooth line through four values, between the second and the third.
        private static float Smooth(float a, float b, float c, float d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        // The cultist's clothes, facing the lens, in separate pieces.
        private static List<List<Corner>> Clothes(out Texture2D picture)
        {
            picture = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Enemies/Cultist/Cultist.glb");
            if (prefab == null) return null;
            GameObject cultist = Object.Instantiate(prefab);
            cultist.transform.position = Vector3.zero;
            cultist.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * cultist.transform.rotation;
            SkinnedMeshRenderer body = cultist.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.vertexCount).First();
            picture = PictureOf(body.sharedMaterial);
            var baked = new Mesh();
            body.BakeMesh(baked, true);
            List<List<Corner>> pieces = CutMesh.Pieces(baked, body.transform.localToWorldMatrix);
            Object.DestroyImmediate(baked);
            Object.DestroyImmediate(cultist);
            return pieces.OrderByDescending(p => p.Count).ToList();
        }

        // Its cloth becomes mail; what is painted brown where there can be leather stays that.
        private static void InMail(Transform under, List<Corner> faces, Texture2D picture, Func<Vector3, bool> canBeLeather, bool allOfIt)
        {
            Color32[] texels = ModelMaterials.Texels(picture);
            List<Corner> mail = new List<Corner>(), leather = new List<Corner>();
            for (int t = 0; t + 2 < faces.Count; t += 3)
            {
                Vector2 middle = (faces[t].Uv + faces[t + 1].Uv + faces[t + 2].Uv) / 3f;
                Color32 c = texels[Mathf.Clamp((int)(middle.y * picture.height), 0, picture.height - 1) * picture.width + Mathf.Clamp((int)(middle.x * picture.width), 0, picture.width - 1)];
                (canBeLeather((faces[t].At + faces[t + 1].At + faces[t + 2].At) / 3f) && (allOfIt || c.r - c.b > 0.24f * Mathf.Max(8, c.r)) ? leather : mail).AddRange(new[] { faces[t], faces[t + 1], faces[t + 2] });
            }
            if (mail.Count > 0) Show(under, "Mail", CutMesh.Joined("mail", mail), Hollow(ArmourCloth.Mail(), ArmourCloth.OnTheAtlas));
            if (leather.Count > 0) Show(under, "Leather", CutMesh.Joined("leather", leather), Gauntlets.LeatherOf(ArmourWeight.Mail));
        }

        // The shirt with sleeves to below the elbow, its arms hanging.
        private static bool Hauberk(Transform under)
        {
            List<List<Corner>> clothes = Clothes(out Texture2D picture);
            if (clothes == null) return false;
            const float sleeve = 0.52f, hanging = 62f;
            List<Corner> shirt = CutMesh.Until(CutMesh.Until(clothes[0], Vector3.right, sleeve), Vector3.left, sleeve);
            for (int i = 0; i < shirt.Count; i++)
            {
                Corner c = shirt[i];
                float side = Mathf.Sign(c.At.x);
                Quaternion turn = Quaternion.AngleAxis(-side * hanging * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.13f, 0.31f, Mathf.Abs(c.At.x))) * Mathf.InverseLerp(1.15f, 1.3f, c.At.y), Vector3.forward);
                var pivot = new Vector3(side * 0.175f, 1.4f, c.At.z);
                c.At = pivot + turn * (c.At - pivot);
                c.Normal = turn * c.Normal;
                c.Tangent = CutMesh.WithHand(turn * (Vector3)c.Tangent, c.Tangent.w);
                shirt[i] = c;
            }
            InMail(under, CutMesh.Until(shirt, Vector3.up, 1.54f), picture, p => p.y > 0.9f && p.y < 1.02f, false);      // its belt
            InMail(under, clothes.First(p => CutMesh.Box(p) is Bounds b && b.min.y > 0.8f && b.max.y < 1.1f), picture, p => true, true);   // the pouch on it
            return true;
        }

        // The leggings from the middle of the thigh, in their shoes.
        private static bool Chausses(Transform under)
        {
            List<List<Corner>> clothes = Clothes(out Texture2D picture);
            if (clothes == null) return false;
            List<Corner> legs = CutMesh.Until(clothes.First(p => CutMesh.Box(p).min.y < 0.05f), Vector3.up, 0.66f);
            foreach (List<Corner> p in clothes)
                if (CutMesh.Box(p).max.y < 0.4f) legs.AddRange(p);
            InMail(under, legs, picture, p => p.y < 0.345f, true);
            return true;
        }

        // ---------- gloves ----------

        // The player's own hands in them, without the sleeves, side by side with their backs to the lens.
        private static bool Pair(Transform under, ArmourWeight weight)
        {
            GameObject prefab = Gauntlets.Of(weight);
            if (prefab == null) return false;
            GameObject arms = Object.Instantiate(prefab);
            arms.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (ArmRig rig in arms.GetComponentsInChildren<ArmRig>())
            {
                var skin = rig.GetComponentInChildren<SkinnedMeshRenderer>();
                Material hide = Gauntlets.LeatherOf(weight);
                var baked = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                skin.BakeMesh(baked, true);
                float side = rig.Left ? -1f : 1f;
                // Fingers up, the back of the hand to the lens, and both leaning a little outwards.
                Quaternion turn = Quaternion.AngleAxis(-side * 8f, Vector3.forward) * Quaternion.LookRotation(Vector3.up, Vector3.back) * Quaternion.Inverse(rig.Hand.rotation);
                Matrix4x4 stand = Matrix4x4.TRS(new Vector3(side * 0.086f, 0f, side * 0.01f), turn, Vector3.one) * Matrix4x4.Translate(-rig.Hand.position) * skin.transform.localToWorldMatrix;
                Vector3[] points = baked.vertices;
                Vector3 hand = skin.transform.InverseTransformPoint(rig.Hand.position), ahead = skin.transform.InverseTransformDirection(rig.Hand.forward);
                float cuff = weight == ArmourWeight.Plate ? 0.1215f : weight == ArmourWeight.Mail ? 0.13f : 0.15f;
                Color32[] atlas = null;
                Texture2D picture = null;
                for (int m = 0; m < baked.subMeshCount; m++)
                {
                    int[] corners = baked.GetTriangles(m);
                    bool leather = skin.sharedMaterials[m] == hide;
                    if (leather) atlas = ModelMaterials.Texels(picture = PictureOf(hide));
                    Vector2[] uv = baked.uv;
                    var kept = new List<int>();
                    for (int t = 0; t < corners.Length; t += 3)
                    {
                        if (Enumerable.Range(t, 3).Any(i => Vector3.Dot(points[corners[i]] - hand, ahead) < -cuff)) continue;
                        if (leather)
                        {
                            // The sleeve under it is not leather; it is seen at the hem, where it is browner than elsewhere.
                            bool hem = Vector3.Dot((points[corners[t]] + points[corners[t + 1]] + points[corners[t + 2]]) / 3f - hand, ahead) < -0.124f;
                            Vector2 middle = (uv[corners[t]] + uv[corners[t + 1]] + uv[corners[t + 2]]) / 3f;
                            Color32 c = atlas[Mathf.Clamp((int)(middle.y * picture.height), 0, picture.height - 1) * picture.width + Mathf.Clamp((int)(middle.x * picture.width), 0, picture.width - 1)];
                            if (c.r - c.b < (hem ? 0.42f : 0.33f) * c.r) continue;
                        }
                        kept.AddRange(new[] { corners[t], corners[t + 1], corners[t + 2] });
                    }
                    baked.SetTriangles(kept, m);
                }
                for (int m = 0; m < baked.subMeshCount; m++)
                {
                    var one = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = baked.vertices, normals = baked.normals, tangents = baked.tangents, uv = baked.uv, triangles = baked.GetTriangles(m) };
                    if (one.triangles.Length > 0) Show(under, skin.name, CutMesh.Joined("glove", CutMesh.Pieces(one, stand).SelectMany(p => p).ToList()), skin.sharedMaterials[m]);
                    Object.DestroyImmediate(one);
                }
                Object.DestroyImmediate(baked);
            }
            Object.DestroyImmediate(arms);
            return true;
        }
    }
}

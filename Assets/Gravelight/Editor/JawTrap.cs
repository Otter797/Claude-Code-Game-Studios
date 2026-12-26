using System.Collections.Generic;
using Gravelight.Skills;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The ranger's snare, made here in code: an old iron trap that lies open and set. Two toothed half rings turn on one
    /// pin at either side; a leaf spring at each end drives them up; a round pan in the middle is held by a catch over one of
    /// them, and a short chain lies beside it. Its middle is at 0 and it lies on y = 0. (Eight blocks stood in for it.)
    /// The parts that move when it shuts are parts of their own, each about the place it turns on, under the names that
    /// <see cref="SprungSnare"/> looks for.
    /// </summary>
    public static class JawTrap
    {
        /// <summary>Where the made trap is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/jaw_trap.prefab";

        private const string Stamp = "jaw-trap-v2", IronStamp = "trap-iron-v1";
        // How far from the middle the jaws reach, the back one a bar's width less so that the teeth pass each other; how high the pin is that they turn on.
        private const float Jaw = 0.225f, Inner = Jaw - 0.02f, Pin = 0.034f;
        private const float JawWide = 0.017f, JawThick = 0.009f, Tooth = 0.036f, ToothLong = 0.017f;
        private const int Teeth = 9, Bend = 40;
        // Where the springs bend back on themselves, from the middle; how wide a leaf is and how thick.
        private const float SpringEnd = 0.452f, SpringBend = 0.014f, LeafWide = 0.034f, LeafThick = 0.006f;
        // How far down the springs are pressed while the jaws lie open over them, and how long and wide the eye is at the end of each.
        private const float Pressed = 0.0075f, EyeLong = 0.039f, EyeWide = 0.028f;
        // Where the catch is hung, outside the front jaw.
        private const float CatchHigh = 0.022f, CatchOut = Jaw + 0.031f;
        private const float Cut = 0.0014f;
        private const int IronSize = 512;
        private const float IronMetres = 0.25f;

        /// <summary>The trap, made when missing or out of date.</summary>
        public static GameObject Build(bool force = false)
        {
            Material iron = Iron();
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            Mesh Saved(string name, MeshPen pen) => MadeModel.Save(pen.ToMesh(name), $"{MadeModel.Folder}/jaw_trap_{name.ToLowerInvariant()}_mesh.asset");
            MadeModel.Part Of(string name, Mesh mesh, Vector3 at) => new MadeModel.Part(name, mesh, new[] { iron }, at, Quaternion.identity, Vector3.one);
            return MadeModel.SavePrefab(PrefabPath, Stamp,
                Of("Frame", Saved("Frame", Frame()), Vector3.zero),
                Of(SprungSnare.JawFront, Saved(SprungSnare.JawFront, HalfRing(Jaw, 1f)), Vector3.up * Pin),
                Of(SprungSnare.JawBack, Saved(SprungSnare.JawBack, HalfRing(Inner, -1f)), Vector3.up * Pin),
                Of(SprungSnare.SpringRight, Saved(SprungSnare.SpringRight, Leaf(1f)), new Vector3(SpringEnd, SpringBend * 2f + LeafThick * 0.5f, 0f)),
                Of(SprungSnare.SpringLeft, Saved(SprungSnare.SpringLeft, Leaf(-1f)), new Vector3(-SpringEnd, SpringBend * 2f + LeafThick * 0.5f, 0f)),
                Of(SprungSnare.Catch, Saved(SprungSnare.Catch, Catch()), new Vector3(0f, CatchHigh, CatchOut)));
        }

        // A jaw as it lies open, about the pin it turns on: a half ring out to "side" with teeth that stand up on it.
        private static MeshPen HalfRing(float reach, float side)
        {
            var pen = new MeshPen();
            Vector3 On(float share) => new Vector3(Mathf.Cos(share * Mathf.PI), 0f, Mathf.Sin(share * Mathf.PI) * side) * reach;
            var path = new List<Vector3>();
            for (int i = 0; i <= Bend; i++) path.Add(On(i / (float)Bend));
            pen.Bar(path, Vector3.up, JawWide, JawThick, Cut);
            foreach (float end in new[] { -1f, 1f }) Rod(pen, new Vector3(end * (reach - 0.009f), 0f, 0f), new Vector3(end * (reach + 0.009f), 0f, 0f), 0.0095f, 0.001f);   // the eye round the pin
            float step = 1f / (Teeth + 1.6f), shift = side > 0f ? 0f : 0.5f;   // those of one jaw go between those of the other
            for (int i = 0; i < Teeth; i++)
            {
                float at = (i + 1.05f + shift) * step;
                Vector3 foot = On(at) + Vector3.up * (JawThick * 0.5f - 0.001f), along = (On(at + 0.01f) - On(at - 0.01f)).normalized, outward = Vector3.Cross(along, Vector3.up);
                Spike(pen, foot, along * ToothLong, outward * (JawWide * 0.62f), Vector3.up * Tooth);
            }
            return pen;
        }

        // A tooth: four flat sides up to a blunted point.
        private static void Spike(MeshPen pen, Vector3 foot, Vector3 along, Vector3 across, Vector3 up)
        {
            Vector3 Corner(int k, float share, float high) => foot + up * high + ((k == 0 || k == 3 ? along : -along) + (k < 2 ? across : -across)) * (0.5f * share);
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4;
                Vector3 outward = Corner(k, 1f, 0f) + Corner(n, 1f, 0f) - foot * 2f;
                pen.Face(outward, Corner(k, 1f, 0f), Corner(n, 1f, 0f), Corner(n, 0.14f, 1f), Corner(k, 0.14f, 1f));
            }
            pen.Face(up, Corner(0, 0.14f, 1f), Corner(1, 0.14f, 1f), Corner(2, 0.14f, 1f), Corner(3, 0.14f, 1f));
        }

        private static void Rod(MeshPen pen, Vector3 from, Vector3 to, float radius, float cut) => pen.Rod(from, to, radius, cut, radius > 0.02f ? 36 : 14);

        // The upper leaf of a spring, about where it bends: in under the open jaws, with an eye at its end that lies round their feet.
        private static MeshPen Leaf(float side)
        {
            var pen = new MeshPen();
            const float far = SpringEnd - (Jaw + Inner) * 0.5f, eye = far - EyeLong + 0.006f;
            Vector3 At(float off, float down) => new Vector3(-side * off, -down, 0f);
            pen.Bar(new[] { At(-0.004f, 0f), At(eye * 0.3f, Pressed * 0.12f), At(eye * 0.65f, Pressed * 0.6f), At(eye, Pressed) }, Vector3.up, LeafWide, LeafThick, Cut);
            var ring = new List<Vector3>();
            for (int i = 0; i <= 32; i++) ring.Add(At(far, Pressed) + new Vector3(Mathf.Cos(i / 16f * Mathf.PI) * EyeLong, 0f, Mathf.Sin(i / 16f * Mathf.PI) * EyeWide));
            pen.Bar(ring, Vector3.up, 0.0105f, LeafThick, Cut, ring: true);
            return pen;
        }

        // The catch, about where it is hung: over the front jaw, and in to the pan's rim, which holds it down.
        private static MeshPen Catch()
        {
            var pen = new MeshPen();
            Vector3 At(float high, float away) => new Vector3(0f, high - CatchHigh, away - CatchOut);
            pen.Bar(new[] { At(CatchHigh, CatchOut), At(Pin + 0.0095f, Jaw + 0.012f), At(Pin + 0.0105f, Jaw - 0.02f), At(0.0436f, 0.045f) }, Vector3.up, 0.0115f, 0.005f, Cut);
            Rod(pen, new Vector3(-0.0095f, 0f, 0f), new Vector3(0.0095f, 0f, 0f), 0.0055f, 0.0008f);
            return pen;
        }

        // All that lies still: the two straps of the base, the posts with the pin, the pan with its catch, the springs' lower leaves and the chain.
        private static MeshPen Frame()
        {
            var pen = new MeshPen();
            const float strap = 0.0035f;   // how high the middle of a strap on the floor is
            foreach (float side in new[] { -1f, 1f })
            {
                // Half the long strap, which goes on as the lower leaf, round the bend.
                var path = new List<Vector3> { new Vector3(0f, strap, 0f), new Vector3(side * SpringEnd, strap, 0f) };
                for (int i = 1; i <= 10; i++)
                {
                    float a = i / 10f * Mathf.PI;
                    path.Add(new Vector3(side * (SpringEnd + Mathf.Sin(a) * SpringBend), LeafThick * 0.5f + SpringBend * (1f - Mathf.Cos(a)), 0f));
                }
                pen.Bar(path, Vector3.up, LeafWide, LeafThick, Cut);
                // A post either side of the jaws' eyes, and the pin through them.
                foreach (float x in new[] { Jaw + 0.0145f, Inner - 0.0145f })
                    pen.Bar(new[] { new Vector3(side * x, 0.004f, 0f), new Vector3(side * x, Pin + 0.014f, 0f) }, Vector3.right, 0.026f, 0.006f, Cut);
                Rod(pen, new Vector3(side * (Inner - 0.024f), Pin, 0f), new Vector3(side * (Jaw + 0.024f), Pin, 0f), 0.0052f, 0.001f);
            }
            pen.Bar(new[] { new Vector3(0f, strap + 0.0045f, -0.05f), new Vector3(0f, strap + 0.0045f, CatchOut + 0.012f) }, Vector3.up, 0.024f, 0.006f, Cut);
            // The pan on its stem, and the two ears the catch hangs between.
            Rod(pen, new Vector3(0f, 0.008f, 0f), new Vector3(0f, 0.0375f, 0f), 0.006f, 0.001f);
            Rod(pen, new Vector3(0f, 0.0365f, 0f), new Vector3(0f, 0.041f, 0f), 0.05f, 0.0012f);
            Rod(pen, new Vector3(0f, 0.0405f, 0f), new Vector3(0f, 0.0436f, 0f), 0.0075f, 0.0014f);
            foreach (float side in new[] { -1f, 1f })
                pen.Bar(new[] { new Vector3(side * 0.0088f, 0.008f, CatchOut), new Vector3(side * 0.0088f, CatchHigh + 0.0075f, CatchOut) }, Vector3.right, 0.015f, 0.0036f, 0.0008f);
            Chain(pen);
            return pen;
        }

        // Links that lie by turns flat and on edge, from the right spring's bend round to a ring.
        private static void Chain(MeshPen pen)
        {
            const int links = 9;
            const float wire = 0.0027f, longHalf = 0.017f, wideHalf = 0.0095f, apart = 0.0265f;
            Vector3 at = new Vector3(SpringEnd - 0.004f, 0f, -0.028f);
            float heading = 176f;
            for (int i = 0; i <= links; i++)
            {
                Vector3 along = Quaternion.Euler(0f, heading, 0f) * Vector3.forward, side = i % 2 == 0 ? Vector3.Cross(Vector3.up, along) : Vector3.up;
                bool last = i == links;
                float l = last ? 0.023f : longHalf, w = last ? 0.023f : wideHalf;
                Vector3 middle = at + Vector3.up * (i % 2 == 0 || last ? wire : w + wire);
                if (last) side = Vector3.Cross(Vector3.up, along);
                var loop = new List<Vector3>();
                for (int k = 0; k <= 20; k++)
                {
                    float a = k / 20f * 2f * Mathf.PI;
                    loop.Add(middle + along * (Mathf.Cos(a) * l) + side * (Mathf.Sin(a) * w));
                }
                pen.Tube(loop, loop.ConvertAll(_ => wire), 7);
                at += along * (i + 1 == links ? apart + 0.006f : apart);
                heading += 9.5f;
            }
        }

        /// <summary>The black iron it is made of, for other things forged in the house too: its picture is laid on in metres.</summary>
        internal static Material Iron()
        {
            Material iron = MadeSurface.Build("Assets/Gravelight/Materials/Decor/Trap_Iron.mat", MadeModel.Folder + "/jaw_trap_iron", IronStamp, IronAt, IronSize, IronSize, Vector2.one * IronMetres, TextureWrapMode.Repeat);
            if (iron == null) return null;
            iron.SetTextureScale("_BaseColorMap", Vector2.one / IronMetres);   // its parts are laid out in metres
            UnityEditor.EditorUtility.SetDirty(iron);
            return iron;
        }

        /// <summary>
        /// The iron of what is built into the house: bars, straps, brackets. The same, laid on by where it is in the world, and duller.
        /// (It was one flat grey, whatever it was on.)
        /// </summary>
        internal static Material BuiltIron()
        {
            Material iron = ModelMaterials.Copy(Iron(), "Assets/Gravelight/Materials/Manor_Iron.mat");
            if (iron == null) return Step1GreyboxMenu.MaterialAsset("Manor_Iron", new Color(0.12f, 0.11f, 0.1f), 0.9f, 0.35f);
            iron.SetTextureScale("_BaseColorMap", Vector2.one);
            iron.SetFloat("_UVBase", 5f);   // triplanar, world space
            iron.SetFloat("_TexWorldScale", 1f / IronMetres);
            iron.SetColor("_BaseColor", new Color(0.62f, 0.58f, 0.54f));
            iron.SetFloat("_SmoothnessRemapMax", 0.7f);
            UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(iron);
            UnityEditor.EditorUtility.SetDirty(iron);
            return iron;
        }

        /// <summary>The iron at a point of its picture, which repeats: hammered and dark, brown with rust in its hollows, bare where it is worn.</summary>
        public static (Color32 colour, Color32 mask, float height) IronAt(float u, float v)
        {
            float hammered = RingNoise.At(4.4f, u * 13f, v * 13f, 13, 13), clouds = RingNoise.Layered(9.3f, u * 5f, v * 5f, 5, 5), grain = RingNoise.Layered(17.8f, u * 90f, v * 90f, 90, 90);
            float pit = Mathf.Max(RingNoise.Pocks(u, v, 26, 0.3f, 500), 0.7f * RingNoise.Pocks(u, v, 60, 0.35f, 600));
            float rust = Ramp(0.47f, 0.64f, 0.6f * clouds + 0.28f * grain + 0.12f * (1f - hammered) + 0.25f * pit);
            float worn = Ramp(0.6f, 0.78f, hammered + 0.12f * (grain - 0.5f)) * (1f - rust);
            Vector3 dark = Vector3.Lerp(new Vector3(0.29f, 0.28f, 0.27f), new Vector3(0.52f, 0.5f, 0.48f), worn) * (0.88f + 0.24f * grain);
            Vector3 brown = Vector3.Lerp(new Vector3(0.24f, 0.135f, 0.085f), new Vector3(0.44f, 0.235f, 0.12f), grain);
            float height = 0.0006f * hammered + 0.00012f * grain - 0.0007f * pit + 0.00018f * rust * grain;
            return (Stored(Vector3.Lerp(dark, brown, rust)), new Color32(Byte(1f - rust), Byte(1f - 0.5f * pit), 0, Byte(Mathf.Lerp(0.4f + 0.25f * worn, 0.14f, rust))), height);
        }
    }
}

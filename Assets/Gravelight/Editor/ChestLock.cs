using System;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Raid;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.LockStudio;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The lock of the chests and of the locked door as one sees it who picks it (see <see cref="LockpickView"/>): an iron plate nailed
    /// on oak boards, a brass rose that turns in it with the keyhole, a pick and a wrench. It is made entirely here, and only to be
    /// photographed: what is saved are its pictures. All measures are those of the screen: to the right as one sees it, up, and toward one.
    /// </summary>
    public static class ChestLock
    {
        /// <summary>Where the pictures are saved.</summary>
        public const string FrontPath = Dir + "chest_front.jpg", RosePath = Dir + "chest_rose.png", CutsPath = Dir + "chest_rose_cuts.png",
            WrenchPath = Dir + "wrench.png", WrenchShadowPath = Dir + "wrench_shadow.png", PickPath = Dir + "pick.png", PickShadowPath = Dir + "pick_shadow.png";
        /// <summary>How far the round part of the keyhole reaches from its middle, and how far under that its slot ends.</summary>
        public const float HoleRadius = 27f, HoleFoot = 84f;

        private const string Dir = "Assets/Gravelight/Textures/Locks/";
        // Raised whenever the lock, its light or the filming changes, so that the pictures are taken again.
        private const string Stamp = "chest-lock-v4";

        // How many texels of the pictures there are for each unit of the screen, and how many round a shadow for its soft edge.
        private const float FrontFine = 1.6f, RoseFine = 512f / 244f, ToolFine = 2f;
        private const int Room = (int)(LockpickView.ShadowRoom * ToolFine) / 4;
        // How much finer than on a chest across the room the grain of the wood, of the wrench's handle and of the iron is seen from here.
        private const float NearWood = 3f, NearHandle = 7f, NearIron = 2f;
        private const int RosePixels = 1024, SteelPixels = 512;
        private const float SteelMetres = 0.05f;

        // How far the plate reaches from its middle, and stands off the boards, and the rose off the plate; the slot's half width at its head and at its foot, and how wide the hole's edge is worn.
        private const float PlateWide = 246f, PlateHigh = 252f, PlateThick = 14f, RoseOff = 7f, SlotHead = 9.5f, SlotFoot = 15f, Worn = 2.2f;

        private const float U = 1f / LockpickView.PerMetre;
        private static Vector3 At(float right, float up, float ahead) => new Vector3(-right, up, ahead) * U;   // who stands before it has +X on the left
        private static Vector3 Way(float right, float up, float ahead) => new Vector3(-right, up, ahead);

        /// <summary>Gives the lockpicking screen its pictures.</summary>
        public static void Fill(LockpickConfig config)
        {
            if (!Build()) return;
            config.Pictures = new LockpickPictures
            {
                Front = Of(FrontPath), Rose = Of(RosePath), Cuts = Of(CutsPath), Wrench = Of(WrenchPath), WrenchShadow = Of(WrenchShadowPath), Pick = Of(PickPath), PickShadow = Of(PickShadowPath),
            };
            EditorUtility.SetDirty(config);
        }

        /// <summary>Takes the pictures when they are missing or out of date. False when that cannot be done here.</summary>
        public static bool Build(bool force = false)
        {
            string[] all = { FrontPath, RosePath, CutsPath, WrenchPath, WrenchShadowPath, PickPath, PickShadowPath };
            if (!force && all.All(path => ModelMaterials.IsMade(path, Stamp))) return true;
            if (Strongbox.Build() == null || Blind) return false;   // its wood and its iron are the strongbox's
            Material Of(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);
            using var studio = new LockStudio("ChestLock");
            Material oak = studio.Near(Of(Strongbox.OakPath), NearWood), handle = studio.Near(Of(Strongbox.OakPath), NearHandle), iron = studio.Near(Of(Strongbox.IronPath), NearIron);
            Material brass = studio.Painted(RoseAt, RosePixels, 2f * LockpickView.RoseRadius * U, TextureWrapMode.Clamp), steel = studio.Painted(SteelAt, SteelPixels, SteelMetres, TextureWrapMode.Repeat);
            steel.SetTextureScale("_BaseColorMap", Vector2.one / SteelMetres);   // the tools are laid out in metres
            Quaternion ahead = Quaternion.Euler(90f, 0f, 0f);   // what is turned on a lathe stands up: laid down, its top is its front

            Color[] Shot(Transform thing, Rect place, float fine, bool turns, out int width, out int height)
            {
                (width, height) = (Mathf.RoundToInt(place.width * fine), Mathf.RoundToInt(place.height * fine));
                Color[] film = studio.Film(thing, Vector3.zero, new Rect(place.position * U, place.size * U), width, height, turns);
                thing.gameObject.SetActive(false);
                return film;
            }

            var parts = new List<(Mesh, Material, Vector3, Quaternion)>
            {
                (Boards(), oak, Vector3.zero, Quaternion.identity), (Plate(), iron, Vector3.zero, Quaternion.identity), (Ring(), iron, At(0f, 0f, PlateThick), ahead),
            };
            foreach (Vector2 p in new[] { new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f), new Vector2(-1f, 1f) })
                parts.Add((Nail(20 + parts.Count, 25f), iron, At(p.x * (PlateWide - 64f), p.y * (PlateHigh - 64f), PlateThick), ahead));
            foreach (Vector2 p in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
                parts.Add((Nail(20 + parts.Count, 10f), iron, At(p.x * (PlateWide - 65f), p.y * (PlateHigh - 65f), PlateThick), ahead));
            Transform front = studio.Bring("Front", parts.ToArray());
            Color[] shown = Shot(front, LockpickView.FrontPlace, FrontFine, false, out int wide, out int high);
            Save(FrontPath, wide, high, false, shown, Stamp);

            shown = Shot(studio.Bring("Rose", (Rose(), brass, Vector3.zero, Quaternion.identity)), LockpickView.RosePlace, RoseFine, true, out wide, out high);
            Save(RosePath, wide, high, true, shown, Stamp);
            // By itself what is cut into it, and the keyhole, which is what it leaves open: no light lies there on the screen.
            Save(CutsPath, wide, high, true, shown.Select((c, i) =>
            {
                Vector2 at = Seen(i, wide, high, LockpickView.RosePlace);
                float open = HoleAway(at) < 6f ? 1f - c.a : 0f, cut = Mathf.Clamp01(Cut(at) / LeafShade);
                return new Color(c.r * cut, c.g * cut, c.b * cut, Mathf.Max(open, c.a * cut));
            }).ToArray(), Stamp);

            void Tool(Transform tool, Rect place, string path, string shadowPath, Func<Vector2, float> lit)
            {
                Color[] film = Shot(tool, place, ToolFine, true, out int across, out int up);
                Save(shadowPath, ShadowPixels(across, Room), ShadowPixels(up, Room), true, Shadow(film, across, Room), Stamp);
                for (int i = 0; i < film.Length; i++)   // what is down in the lock gets no light
                {
                    float light = lit(Seen(i, across, up, place));
                    film[i] = new Color(film[i].r * light, film[i].g * light, film[i].b * light, film[i].a);
                }
                Save(path, across, up, true, film, Stamp);
            }
            Tool(studio.Bring("Wrench", (WrenchBar(), steel, Vector3.zero, Quaternion.identity), (WrenchHandle(), handle, Vector3.zero, Quaternion.identity)), LockpickView.WrenchPlace, WrenchPath, WrenchShadowPath, at => Ramp(-62f, -HoleFoot - 2f, at.y));
            Tool(studio.Bring("Pick", (Pick(), steel, Vector3.zero, Quaternion.identity)), LockpickView.PickPlace, PickPath, PickShadowPath, at => Ramp(12f, HoleRadius + 4f, at.magnitude));
            return true;
        }

        // Where on the screen a texel of a picture lies.
        private static Vector2 Seen(int texel, int width, int height, Rect place) =>
            place.position + new Vector2((texel % width + 0.5f) / width * place.width, (texel / width + 0.5f) / height * place.height);

        // ---------- the plate ----------

        private static Mesh Boards()
        {
            var pen = new MeshPen();
            // Two boards of the chest's front meet behind the lock.
            foreach ((float low, float high, int part) in new[] { (-640f, -42f, 1), (-42f, 560f, 2) })
            {
                Smithy.From(pen, part);
                float middle = (low + high) * 0.5f;
                pen.Bar(new[] { At(-640f, middle, -20f), At(640f, middle, -20f) }, Vector3.forward, (high - low) * U, 40f * U, 4f * U);
            }
            return pen.ToMesh("Boards");
        }

        // The plate: its four sides are hollow and its corners cut off, and a rim runs round it.
        private static Mesh Plate()
        {
            const float wide = PlateWide, high = PlateHigh, corner = 24f, hollow = 28f, filed = 3.5f;
            const int steps = 14;
            var outline = new List<Vector2>();
            foreach ((Vector2 from, Vector2 to) in new[]
            {
                (new Vector2(corner - wide, -high), new Vector2(wide - corner, -high)), (new Vector2(wide, corner - high), new Vector2(wide, high - corner)),
                (new Vector2(wide - corner, high), new Vector2(corner - wide, high)), (new Vector2(-wide, high - corner), new Vector2(-wide, corner - high)),
            })
            {
                Vector2 along = (to - from).normalized, inward = new Vector2(-along.y, along.x);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    outline.Add(Vector2.Lerp(from, to, t) + inward * (hollow * 4f * t * (1f - t)));
                }
            }
            var pen = new MeshPen();
            Smithy.From(pen, 10);
            Vector2[] edge = outline.ToArray(), near = Smithy.Inset(edge, filed);
            (Vector3, Vector3, Vector2) Point(Vector2 p, float off, Vector3 facing) => (At(p.x, p.y, off), facing, p * U);
            for (int i = 0; i < edge.Length; i++)
            {
                int next = (i + 1) % edge.Length;
                Vector2 along = edge[next] - edge[i];
                Vector3 aside = Way(along.y, -along.x, 0f).normalized;
                pen.Quad(Point(Vector2.zero, PlateThick, Vector3.forward), Point(near[i], PlateThick, Vector3.forward), Point(near[next], PlateThick, Vector3.forward));
                pen.Quad(Point(near[i], PlateThick, Vector3.forward + aside), Point(near[next], PlateThick, Vector3.forward + aside), Point(edge[next], PlateThick - filed, Vector3.forward + aside), Point(edge[i], PlateThick - filed, Vector3.forward + aside));
                pen.Quad(Point(edge[i], PlateThick - filed, aside), Point(edge[next], PlateThick - filed, aside), Point(edge[next], 0f, aside), Point(edge[i], 0f, aside));
            }
            Smithy.From(pen, 11);
            Vector2[] rim = Smithy.Inset(edge, 17f);
            pen.Tube(rim.Append(rim[0]).Select(p => At(p.x, p.y, PlateThick + 0.5f)).ToArray(), Enumerable.Repeat(5.2f * U, rim.Length + 1).ToArray(), 16);
            // Round the ring in which the rose turns lies a cord of two strands.
            const int twists = 38, points = twists * 10;
            foreach (float strand in new[] { 0f, Mathf.PI })
            {
                Smithy.From(pen, 13);
                pen.Tube(Enumerable.Range(0, points + 1).Select(i =>
                {
                    float round = 2f * Mathf.PI * i / points, twist = round * twists + strand, reach = 143f + 3.8f * Mathf.Cos(twist);
                    return At(Mathf.Sin(round) * reach, Mathf.Cos(round) * reach, PlateThick + 4f + 3.8f * Mathf.Sin(twist));
                }).ToArray(), Enumerable.Repeat(4.7f * U, points + 1).ToArray(), 10);
            }
            return pen.ToMesh("Plate");
        }

        private static Mesh Ring()
        {
            var pen = new MeshPen();
            Smithy.From(pen, 12);
            pen.Turned(Vector3.zero, Line((134.5f, 0f), (134.5f, 6f), (133.4f, 9.5f), (130.8f, 12.4f), (127f, 13.5f), (123.2f, 12.4f), (120.6f, 9.5f), (119.5f, 6f), (119.5f, 0f)), 96);
            return pen.ToMesh("Ring");
        }

        // The head of a nail, hammered round: none is quite as high as the next.
        private static Mesh Nail(int part, float wide)
        {
            var pen = new MeshPen();
            Smithy.From(pen, part);
            float high = wide * (0.44f + 0.14f * Smithy.Chance(part, 3));
            pen.Turned(Vector3.zero, Line((wide, -1f), (wide * 0.98f, high * 0.24f), (wide * 0.89f, high * 0.5f), (wide * 0.72f, high * 0.75f), (wide * 0.47f, high * 0.92f), (wide * 0.2f, high * 0.99f), (0.01f, high)), 32);
            return pen.ToMesh("Nail");
        }

        // How far something turned on the lathe reaches out, and how high that is.
        private static Vector2[] Line(params (float reach, float high)[] line) => line.Select(p => new Vector2(p.reach, p.high) * U).ToArray();

        // ---------- the rose ----------

        // The keyhole's edge, against the clock: round at its head, with a slot down from it that grows wider.
        private static Vector2[] Keyhole()
        {
            const int round = 80, down = 16, across = 8, turn = 4;
            const float cut = 4f;
            float side = Mathf.Asin(SlotHead / HoleRadius);
            var hole = new List<Vector2>();
            for (int i = 0; i <= round; i++)
            {
                float a = Mathf.Lerp(side - Mathf.PI * 0.5f, Mathf.PI * 1.5f - side, i / (float)round);
                hole.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * HoleRadius);
            }
            var head = new Vector2(-SlotHead, -HoleRadius * Mathf.Cos(side));
            var foot = new Vector2(-SlotFoot, cut - HoleFoot);
            var left = new List<Vector2>();
            for (int i = 1; i <= down; i++) left.Add(Vector2.Lerp(head, foot, i / (float)down));
            for (int i = 1; i <= turn; i++) left.Add(new Vector2(cut - SlotFoot, cut - HoleFoot) - new Vector2(Mathf.Cos(i * Mathf.PI * 0.5f / turn), Mathf.Sin(i * Mathf.PI * 0.5f / turn)) * cut);
            hole.AddRange(left);
            for (int i = 1; i < across; i++) hole.Add(new Vector2(Mathf.Lerp(cut - SlotFoot, SlotFoot - cut, i / (float)across), -HoleFoot));
            hole.AddRange(Enumerable.Reverse(left).Select(p => new Vector2(-p.x, p.y)));
            return hole.ToArray();
        }

        // How far a point is from the keyhole: less than nothing in it.
        private static float HoleAway(Vector2 at)
        {
            float half = Mathf.Lerp(SlotHead, SlotFoot, Mathf.InverseLerp(-HoleRadius, -HoleFoot, at.y));
            float slot = Mathf.Max(Mathf.Abs(at.x) - half, -HoleFoot - at.y, at.y + HoleRadius * 0.5f);
            return Mathf.Min(at.magnitude - HoleRadius, slot);
        }

        // A disc with the keyhole cut through it. Its picture is laid on upright, as one sees it.
        private static Mesh Rose()
        {
            const float edge = 3f, front = PlateThick + RoseOff, reach = LockpickView.RoseRadius;
            var pen = new MeshPen();
            Vector2[] hole = Keyhole();
            int n = hole.Length;
            Vector2[] aside = hole.Select((p, i) => { Vector2 along = hole[(i + 1) % n] - hole[(i + n - 1) % n]; return new Vector2(along.y, -along.x).normalized; }).ToArray();
            (Vector3, Vector3, Vector2) Point(Vector2 p, float off, Vector3 facing) => (At(p.x, p.y, front + off), facing, new Vector2(0.5f, 0.5f) + p / (2f * reach));
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector2 a = hole[i] + aside[i] * Worn, b = hole[next] + aside[next] * Worn, outA = a.normalized, outB = b.normalized;
                Vector3 In(int k) => Vector3.forward - Way(aside[k].x, aside[k].y, 0f);
                pen.Quad(Point(a, 0f, Vector3.forward), Point(b, 0f, Vector3.forward), Point(outB * (reach - edge), 0f, Vector3.forward), Point(outA * (reach - edge), 0f, Vector3.forward));
                pen.Quad(Point(a, 0f, In(i)), Point(b, 0f, In(next)), Point(hole[next], -Worn, In(next)), Point(hole[i], -Worn, In(i)));
                pen.Quad(Point(outA * (reach - edge), 0f, Vector3.forward + Way(outA.x, outA.y, 0f)), Point(outB * (reach - edge), 0f, Vector3.forward + Way(outB.x, outB.y, 0f)),
                    Point(outB * reach, -edge, Vector3.forward + Way(outB.x, outB.y, 0f)), Point(outA * reach, -edge, Vector3.forward + Way(outA.x, outA.y, 0f)));
            }
            return pen.ToMesh("Rose");
        }

        // The rose at a point of its picture: old brass with a flower cut into it. The keyhole's slot stands for its sixth petal.
        private static (Color32 colour, Color32 mask, float height) RoseAt(float u, float v)
        {
            const float across = 2f * LockpickView.RoseRadius, half = 0.5f * LockpickView.PerMetre / 1000f;   // half a millimetre
            var at = new Vector2(u - 0.5f, v - 0.5f) * across;
            float cut = Cut(at), beside = Cut(at + new Vector2(half, -half * 0.8f)) + Cut(at - new Vector2(half, -half * 0.8f));
            float rubbed = 0.2f * Ramp(104f, 117f, at.magnitude) + 0.3f * Ramp(16f, 3f, HoleAway(at));   // by the ring, and by keys that missed the hole
            return Smithy.Brass(u * 0.7f, v * 0.7f, at.magnitude * U, cut, beside, rubbed);
        }

        // How far a line half as wide as "half" covers a point this far from its middle, 0..1.
        private static float Covers(float away, float half) => Mathf.Clamp01((half - away) / (2f * LockpickView.RoseRadius / RosePixels) + 0.5f);

        // How dark a leaf is between its ribs, of what a line is.
        private const float LeafShade = 0.36f;

        // Whether something is cut into the rose at a point of it, 0..1.
        private static float Cut(Vector2 at)
        {
            float reach = at.magnitude, hole = HoleAway(at);
            float cut = Mathf.Max(Covers(Mathf.Abs(reach - 113.5f), 0.9f), Covers(Mathf.Abs(reach - 102f), 1.1f), Covers(Mathf.Abs(hole - 9f), 0.9f));
            if (hole < 10f) return cut;
            // A row of dots struck with a punch between the two rings.
            const float dot = 2f * Mathf.PI / 44f;
            float round = Mathf.Atan2(at.x, at.y), off = (round / dot - Mathf.Round(round / dot)) * dot;
            cut = Mathf.Max(cut, Covers(new Vector2(off * reach, reach - 107.7f).magnitude, 1.9f));
            // Five leaves for petals, each between two arcs, with their ribs; and between them small rings.
            const float sixth = Mathf.PI / 3f, from = 41f, to = 97f, wide = 17f, long2 = (to - from) * 0.5f, arc = (long2 * long2 + wide * wide) / (2f * wide);
            float petal = Mathf.Round(round / sixth) * sixth, gap = (Mathf.Floor(round / sixth) + 0.5f) * sixth;
            if (Mathf.Abs(Mathf.Abs(petal) - Mathf.PI) > 0.1f)
            {
                float along = at.x * Mathf.Sin(petal) + at.y * Mathf.Cos(petal), side = Mathf.Abs(at.x * Mathf.Cos(petal) - at.y * Mathf.Sin(petal));
                float within = new Vector2(along - (from + to) * 0.5f, side + arc - wide).magnitude - arc;   // less than nothing inside
                const float every = 6.4f;
                float rib = (along - side * 0.9f) / every, inside = Ramp(0f, -1.5f, within);
                cut = Mathf.Max(cut, Covers(Mathf.Abs(within), 1.2f), LeafShade * inside, Covers(side, 0.9f) * inside);
                cut = Mathf.Max(cut, 0.85f * Covers(Mathf.Abs(rib - Mathf.Round(rib)) * every * 0.74f, 0.6f) * inside);
            }
            float ring = Vector2.Distance(at, new Vector2(Mathf.Sin(gap), Mathf.Cos(gap)) * 82f);
            return Mathf.Max(cut, Covers(Mathf.Abs(ring - 6.5f), 1f), Covers(ring, 1.9f));
        }

        // ---------- the tools ----------

        // The tools' steel at a point of its picture: filed bright once, and grey since from hands and pockets.
        private static (Color32 colour, Color32 mask, float height) SteelAt(float u, float v)
        {
            float clouds = RingNoise.Layered(41.2f, u * 7f, v * 7f, 7, 7), grain = RingNoise.Layered(44.6f, u * 130f, v * 130f, 130, 130), filed = RingNoise.At(47.9f, u * 120f, v * 9f, 120, 9);
            float grey = Ramp(0.38f, 0.75f, clouds + 0.25f * (grain - 0.5f));
            Vector3 colour = Vector3.Lerp(new Vector3(0.72f, 0.7f, 0.67f), new Vector3(0.5f, 0.47f, 0.43f), grey) * (0.93f + 0.07f * filed + 0.06f * grain);
            return (Stored(colour), new Color32(255, 255, 0, Byte(Mathf.Lerp(0.52f, 0.36f, grey))), 0.00001f * filed + 0.000008f * grain);
        }

        // A flat bar, beaten out a little where it goes into the lock.
        private static Mesh WrenchBar()
        {
            var pen = new MeshPen();
            Smithy.From(pen, 40);
            pen.Board(At(0f, 0f, 0f), Vector3.left, Vector3.up, 9f * U, 3.6f * U,
                new[] { (-214f, 8.6f), (-160f, 7.3f), (-112f, 7f), (-88f, 7.4f), (-70f, 8.2f), (-56f, 8.6f) }.Select(r => (r.Item1 * U, -r.Item2 * U, r.Item2 * U)).ToArray());
            pen.Turned(At(0f, -216f, 0f), Line((10.5f, 0f), (12.6f, 2f), (12.6f, 5f), (11f, 6.5f), (11f, 13f), (12.4f, 14.5f), (12.4f, 17f), (10f, 19f), (0.01f, 19f)), 28);
            return pen.ToMesh("Bar");
        }

        // Its handle, turned from a piece of oak.
        private static Mesh WrenchHandle()
        {
            var pen = new MeshPen();
            Smithy.From(pen, 41);
            pen.Turned(At(0f, -310f, 0f), Line((0.01f, 0f), (6f, 0.7f), (11f, 3.5f), (14.5f, 9f), (16f, 17f), (15.4f, 28f), (13.2f, 42f), (11.6f, 56f), (11.4f, 68f), (12.8f, 80f), (13.4f, 88f), (12f, 94f), (0.01f, 94f)), 32);
            Mesh handle = pen.ToMesh("Handle");
            handle.SetUVs(0, handle.uv.Select(p => new Vector2(p.y, p.x)).ToArray());   // the grain runs along it, not round it
            handle.RecalculateTangents();
            return handle;
        }

        // A rod that was left square for a hand's breadth and twisted hot, with a ring to hold it by.
        private static Mesh Pick()
        {
            var pen = new MeshPen();
            void Rod(params (float up, float thick)[] at) => pen.Tube(at.Select(p => At(0f, p.up, 0f)).ToArray(), at.Select(p => p.thick * U).ToArray(), 18);
            void Collar(float up) => pen.Turned(At(0f, up - 5f, 0f), Line((4.5f, 0f), (7.6f, 1.6f), (8.7f, 5f), (7.6f, 8.4f), (4.5f, 10f)), 24);
            Smithy.From(pen, 50);
            Rod((-16f, 1.5f), (-13f, 3.8f), (-8f, 4.7f), (50f, 4.8f), (112f, 5.4f));
            Collar(112f);
            Smithy.From(pen, 51);
            const float low = 114f, top = 212f, half = 5.4f, turns = 2.5f;
            const int steps = 60;
            (Vector3, Vector3, Vector2) Point(int i, int side, float end)
            {
                float t = i / (float)steps, facing = Mathf.PI * (2f * turns * t + 0.5f * side), corner = facing + end * Mathf.PI * 0.25f, up = Mathf.Lerp(low, top, t), reach = half * Mathf.Sqrt(2f);
                return (At(Mathf.Cos(corner) * reach, up, Mathf.Sin(corner) * reach), Way(Mathf.Cos(facing), 0f, Mathf.Sin(facing)), new Vector2(Mathf.Cos(corner) * reach + side * 40f, up) * U);
            }
            for (int i = 0; i < steps; i++)
                for (int side = 0; side < 4; side++) pen.Quad(Point(i, side, -1f), Point(i, side, 1f), Point(i + 1, side, 1f), Point(i + 1, side, -1f));
            Collar(214f);
            Smithy.From(pen, 52);
            Rod((214f, 5.4f), (226f, 5f), (234f, 5.6f), (240f, 6.4f));
            const int round = 40;
            const float ring = 26f, wire = 5.4f, middle = LockpickView.PickReach - ring - wire;
            pen.Tube(Enumerable.Range(0, round + 1).Select(k => At(ring * Mathf.Sin(2f * Mathf.PI * k / round), middle - ring * Mathf.Cos(2f * Mathf.PI * k / round), 0f)).ToArray(), Enumerable.Repeat(wire * U, round + 1).ToArray(), 16);
            return pen.ToMesh("Pick");
        }
    }
}

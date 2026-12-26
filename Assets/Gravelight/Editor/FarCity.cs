using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The far side of the city, as one sees it over the churchyard's wall and from the terrace (see <see cref="WaysOut"/>): a
    /// picture on a ring round the house. It is no painting but a photograph. A whole city is put up for it, row behind row of the
    /// street's own houses up the hills round the house, with churches, a cathedral, a castle and a wall round it all. It stands in
    /// the map's own moonlight and is filmed all round from the middle of the house: once as it looks, and once to tell how far
    /// off everything is, for the mist that lies between. Then it is taken down. So the map has a city to its horizon for the
    /// price of one picture.
    /// </summary>
    internal static class FarCity
    {
        private const string MaterialPath = "Assets/Gravelight/Materials/City_Skyline.mat", PicturePath = "Assets/Gravelight/Textures/City_Skyline.png";
        // Raised whenever the city below changes, or how it is filmed, so that it is filmed again.
        private const string Stamp = "far-city-v6";
        private const int Wide = 6144, High = 768;
        // It is filmed in so many pieces side by side, with so many samples to a pixel, across and up.
        private const int Pieces = 16, Fine = 2;
        // What the mist looks like where one sees nothing else, a share of the screen's white; how far off half of a thing is lost in it, metres; and how deep it lies in the low places.
        private static readonly Vector3 Mist = new Vector3(0.08f, 0.1f, 0.148f);
        private const float MistFrom = 60f, MistHalf = 110f, MistLow = 0.5f, MistDeep = 5f;
        // The photographed sky has black hills in it, up to twenty degrees high. The mist lies before them too: so much of it at the foot of the sky, and up to there half gone (degrees).
        private const float Veil = 0.45f, VeilHigh = 13f;
        // A film ends at white, and the pale walls in this moon are far above it: so they are filmed so much darker (stops). In the picture they get this share of their brightness back:
        // a whole city as bright as one wall in the moon would outshine the room one sees it from. What lies in the dark keeps more of the little it has.
        private const float Darker = 2f, Moonlit = 0.95f, InShade = 0.012f;

        // Half as wide as the street that leads straight through all the houses to the cathedral's door. The churchyard's gate looks up it: both
        // lie in line with the chapel's door, which is a little to the west of the middle of the house (see WaysOut.SkylineMiddle).
        private const float Street = 6.5f;
        // How far off each row of houses stands, metres from the middle of the house, and the city's wall behind them.
        private static readonly float[] Rows = { 96f, 111f, 127f, 144f, 162f, 181f, 201f, 222f };
        private const float WallAt = 244f;
        // Where its great buildings stand: the bearing (degrees, 0 = north, 90 = east) and how far off, and how much room there is round them.
        private static readonly (float bearing, float away, float room) Castle = (84f, 226f, 52f), Cathedral = (-1.8f, 168f, 36f);
        private static readonly (float bearing, float away)[] Churches = { (105f, 150f), (52f, 184f), (-24f, 196f), (-52f, 150f) };

        /// <summary>What the ring shows. The city is put up and filmed for it when there is no picture of it, or one from another recipe. Null outside HDRP, and where there is no city.</summary>
        internal static Material Make(ManorConfig layout, ArenaMaterials m, AtmosphereConfig a, CityConfig c, PropModels props)
        {
            Shader unlit = Shader.Find("HDRP/Unlit");
            if (unlit == null || c == null || !c.Build || m.LimePlaster == null || a == null) return null;
            Texture2D picture = ModelMaterials.IsMade(PicturePath, Stamp) ? AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath) : Film(layout, m, a, c, props);
            var skyline = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (skyline == null)
            {
                skyline = new Material(unlit);
                AssetDatabase.CreateAsset(skyline, MaterialPath);
            }
            skyline.shader = unlit;
            skyline.SetTexture("_UnlitColorMap", picture);
            skyline.SetColor("_UnlitColor", Color.white);
            skyline.SetFloat("_AlphaCutoffEnable", 0f);
            skyline.SetFloat("_SurfaceType", 1f);   // 1 = one sees through it, as much as the picture says
            skyline.SetFloat("_BlendMode", 0f);
            skyline.SetFloat("_EnableFogOnTransparent", 1f);
            skyline.SetFloat("_TransparentSortPriority", -50f);   // drawn before all else that one sees through: it is behind it
            HDMaterial.ValidateMaterial(skyline);
            EditorUtility.SetDirty(skyline);
            return skyline;
        }

        // ---------------------------------------------------------------- the filming

        private static Texture2D Film(ManorConfig layout, ArenaMaterials m, AtmosphereConfig a, CityConfig c, PropModels props)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;   // or the first pieces show what is not compiled yet
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var stage = new GameObject("FarCity");
            CityConfig far = Object.Instantiate(c);
            var measures = new List<Material>();
            try
            {
                far.LitWindows = 0.27f;   // most of them sleep
                stage.transform.position = WaysOut.SkylineMiddle(layout);
                Night(stage.transform, a, profile);
                var site = new Site { Root = stage.transform, M = m, C = far, Props = props };
                PutUp(site);

                var colours = new Color[Wide * High];
                var measured = new Color[Wide * High];
                Shoot(stage.transform, colours, HDAdditionalCameraData.ClearColorMode.Sky, 12);
                foreach ((Transform part, float away) in site.Parts)
                {
                    // Red says that there is something, green how far off it is, blue that it is a window with a light behind it.
                    Material Measure(float lit)
                    {
                        var made = new Material(Shader.Find("HDRP/Unlit"));
                        made.SetColor("_UnlitColor", new Color(1f, away / 256f, lit));
                        measures.Add(made);
                        return made;
                    }
                    Material measure = Measure(0f), window = Measure(1f);
                    foreach (Renderer r in part.GetComponentsInChildren<Renderer>())
                    {
                        Material[] all = r.sharedMaterials;
                        for (int i = 0; i < all.Length; i++) all[i] = all[i] == m.WindowLit ? window : measure;
                        r.sharedMaterials = all;
                    }
                }
                Shoot(stage.transform, measured, HDAdditionalCameraData.ClearColorMode.Color, 3);
                Texture2D picture = Develop(colours, measured);
                Debug.Log($"[Gravelight] The far city: {site.Parts.Count} parts, {stage.GetComponentsInChildren<Renderer>().Length} pieces, filmed in {clock.Elapsed.TotalSeconds:0} s.");
                return picture;
            }
            finally
            {
                Object.DestroyImmediate(stage);
                Object.DestroyImmediate(far);
                Object.DestroyImmediate(profile);
                measures.ForEach(Object.DestroyImmediate);
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        // The map's own night (see ManorAtmosphere and ManorLighting), without its fog and without what a camera does to a picture.
        private static void Night(Transform root, AtmosphereConfig a, VolumeProfile profile)
        {
            profile.Add<Exposure>(true).mode.Override(ExposureMode.Fixed);
            if (profile.TryGet(out Exposure exposure)) exposure.fixedExposure.Override(a.ExposureEv100 + Darker);
            profile.Add<Fog>(true).enabled.Override(false);
            VisualEnvironment around = profile.Add<VisualEnvironment>(true);
            around.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            around.skyType.Override((int)SkyType.HDRI);
            HDRISky sky = profile.Add<HDRISky>(true);
            sky.hdriSky.Override(a.NightSky);
            sky.exposure.Override(a.NightSkyExposure);
            sky.rotation.Override(a.NightSkyRotation);
            profile.Add<IndirectLightingController>(true).indirectDiffuseLightingMultiplier.Override(a.AmbientBoost);
            HDShadowSettings shadows = profile.Add<HDShadowSettings>(true);
            shadows.maxShadowDistance.Override(420f);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.None);
            profile.Add<Bloom>(true).intensity.Override(0f);
            var go = new GameObject("Night");
            go.transform.SetParent(root, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1000f;
            volume.sharedProfile = profile;

            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(root, false);
            moon.transform.rotation = Quaternion.Euler(a.MoonEuler);
            moon.type = LightType.Directional;
            moon.gameObject.AddComponent<HDAdditionalLightData>().lightlayersMask = FireHolder.Everything;   // without this the light is given the strength of the sun
            moon.lightUnit = LightUnit.Lux;
            moon.intensity = a.MoonLux;
            moon.color = a.MoonColor;
            moon.shadows = LightShadows.Soft;
        }

        // Films all round from the middle, piece by piece, and lays each on the ring: "onto" is the picture, from its lower left.
        private static void Shoot(Transform middle, Color[] onto, HDAdditionalCameraData.ClearColorMode behind, int first)
        {
            const float all = (WaysOut.SkylineTo - WaysOut.SkylineFrom) * Mathf.Deg2Rad;
            float perPixel = all / Wide, half = all / Pieces * 0.5f, side = Mathf.Tan(half) + 0.004f;
            float top = (WaysOut.SkylineFoot + WaysOut.SkylineHigh - WaysOut.SkylineEyes) / WaysOut.SkylineAway / Mathf.Cos(half) + 0.004f;
            int width = Mathf.CeilToInt(side * 2f / perPixel * Fine / 8f) * 8, height = Mathf.CeilToInt(top * 2f / perPixel * Fine / 8f) * 8;
            side = top * width / height;

            var eye = new GameObject("Eye");
            eye.transform.SetParent(middle, false);
            eye.transform.localPosition = Vector3.up * WaysOut.SkylineEyes;
            var cam = eye.AddComponent<Camera>();
            cam.fieldOfView = 2f * Mathf.Atan(top) * Mathf.Rad2Deg;
            cam.nearClipPlane = 5f;
            cam.farClipPlane = 500f;
            var hd = eye.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = behind;
            hd.backgroundColorHDR = Color.black;
            hd.volumeLayerMask = ~0;
            hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
            var film = new RenderTexture(width, height, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            var read = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true);
            cam.targetTexture = film;
            for (int piece = 0; piece < Pieces; piece++)
            {
                float bearing = WaysOut.SkylineFrom * Mathf.Deg2Rad + all * (piece + 0.5f) / Pieces;
                eye.transform.rotation = Quaternion.Euler(0f, bearing * Mathf.Rad2Deg, 0f);
                for (int i = 0; i < (piece == 0 ? first : 3); i++) cam.Render();
                RenderTexture.active = film;
                read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                read.Apply();
                RenderTexture.active = null;
                Color[] seen = read.GetPixels();
                Color At(float u, float v)
                {
                    float x = Mathf.Clamp(u * width - 0.5f, 0f, width - 1.001f), y = Mathf.Clamp(v * height - 0.5f, 0f, height - 1.001f);
                    int i = (int)x, k = (int)y;
                    return Color.LerpUnclamped(Color.LerpUnclamped(seen[k * width + i], seen[k * width + i + 1], x - i), Color.LerpUnclamped(seen[(k + 1) * width + i], seen[(k + 1) * width + i + 1], x - i), y - k);
                }
                int from = Wide / Pieces * piece;
                for (int px = from; px < from + Wide / Pieces; px++)
                    for (int py = 0; py < High; py++)
                    {
                        Color sum = Color.clear;
                        for (int k = 0; k < Fine * Fine; k++)
                        {
                            // The ring bends round, the film is flat: what is to the side is further off on it.
                            float off = (px + (k % Fine + 0.5f) / Fine - from) * perPixel - half, y = WaysOut.SkylineFoot + WaysOut.SkylineHigh * (py + (k / Fine + 0.5f) / Fine) / High;
                            float up = (y - WaysOut.SkylineEyes) / WaysOut.SkylineAway / Mathf.Cos(off);
                            sum += At(Mathf.Tan(off) / side * 0.5f + 0.5f, up / top * 0.5f + 0.5f);
                        }
                        onto[py * Wide + px] = sum / (Fine * Fine);
                    }
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(eye);
            Object.DestroyImmediate(film);
            Object.DestroyImmediate(read);
        }

        // Puts the mist between the houses, and saves the picture. Where there is only sky, that is all there is on it: one sees the map's own sky through it.
        private static Texture2D Develop(Color[] colours, Color[] measured)
        {
            var texels = new Color32[colours.Length];
            for (int i = 0; i < texels.Length; i++)
            {
                float there = Mathf.Clamp01(measured[i].r), y = WaysOut.SkylineFoot + WaysOut.SkylineHigh * (i / Wide + 0.5f) / High;
                float up = Mathf.Atan2(y - WaysOut.SkylineEyes, WaysOut.SkylineAway) * Mathf.Rad2Deg / VeilHigh;
                float veil = Veil * Mathf.Exp(-Mathf.Max(0f, up) * Mathf.Max(0f, up)) * Mathf.InverseLerp(High, High * 0.88f, i / Wide);
                Vector3 c = Mist;
                if (there > 0.02f)
                {
                    c = new Vector3(Mathf.Max(0f, colours[i].r), Mathf.Max(0f, colours[i].g), Mathf.Max(0f, colours[i].b)) * Mathf.Pow(2f, Darker);
                    float most = Mathf.Max(1e-4f, Mathf.Max(c.x, Mathf.Max(c.y, c.z))), lit = Mathf.Clamp01(measured[i].b / measured[i].r), away = measured[i].g / measured[i].r * 256f;
                    c = Vector3.Lerp(c * (Moonlit + InShade * (1f - Mathf.Exp(-most / 0.02f)) / most), c / Mathf.Max(1f, most), lit);   // a lit window keeps its colour, however bright it is
                    float clear = Mathf.Pow(0.5f, Mathf.Max(0f, away - MistFrom) / MistHalf) * (1f - MistLow * Mathf.Exp(-Mathf.Max(0f, y) / MistDeep));
                    c = Vector3.Lerp(Mist, c, Mathf.Lerp(clear, Mathf.Sqrt(clear), lit));
                }
                float all = there + (1f - there) * veil;
                c = Vector3.Lerp(Mist, c, all > 0f ? there / all : 0f);
                texels[i] = new Color(Mathf.LinearToGammaSpace(c.x), Mathf.LinearToGammaSpace(c.y), Mathf.LinearToGammaSpace(c.z), all);
            }
            ModelMaterials.SavePicture(PicturePath, texels, Wide, High, colour: true, cover: true, TextureWrapMode.Clamp, Stamp, fine: true);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PicturePath);
            importer.maxTextureSize = 8192;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath);
        }

        // ---------------------------------------------------------------- the city

        private sealed class Site
        {
            public Transform Root;
            public ArenaMaterials M;
            public CityConfig C;
            public PropModels Props;
            // What has been put up, and how far off it is, metres.
            public readonly List<(Transform part, float away)> Parts = new List<(Transform, float)>();

            public Transform Part(string name, float away)
            {
                var part = new GameObject(name).transform;
                part.SetParent(Root, false);
                Parts.Add((part, away));
                return part;
            }
        }

        // How high the ground lies out there, metres. In the east it falls to the lower town first; on all sides it climbs to the city's wall.
        private static float Ground(float bearing, float away)
        {
            float east = Mathf.Exp(-(bearing - 100f) * (bearing - 100f) / (2f * 34f * 34f));
            float hills = 0.5f + 0.5f * Mathf.Sin(bearing * 0.071f + 1.1f) * Mathf.Sin(bearing * 0.029f - 0.6f);
            float low = Mathf.Lerp(-4.5f, -11.5f, east), high = Mathf.Lerp(16f, 27f, hills), share = Mathf.InverseLerp(85f, 245f, away);
            float castle = Near(Castle, bearing, away) / Castle.room;
            return low + (high - low) * (0.55f * share + 0.45f * share * share) + 7f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.7f, 1.25f, castle));
        }

        private static Vector3 On(float bearing, float away, float up = 0f) =>
            new Vector3(Mathf.Sin(bearing * Mathf.Deg2Rad) * away, Ground(bearing, away) + up, Mathf.Cos(bearing * Mathf.Deg2Rad) * away);

        // How far a place is from one of the great buildings, metres.
        private static float Near((float bearing, float away, float room) building, float bearing, float away)
        {
            float a = (bearing - building.bearing) * Mathf.Deg2Rad;
            return Mathf.Sqrt(away * away + building.away * building.away - 2f * away * building.away * Mathf.Cos(a));
        }

        private static void PutUp(Site s)
        {
            const float block = 25f;   // so long is a row of houses before the next stands a little otherwise
            Vector3 middle = s.Root.position;
            for (int row = 0; row < Rows.Length; row++)
            {
                float away = Rows[row], turn = block / away * Mathf.Rad2Deg;
                Transform part = s.Part("Row", away);
                // From the street to the cathedral outward, to both sides.
                foreach (int side in new[] { -1, 1 })
                    for (int number = 0; number * block < away * Mathf.PI; number++)
                    {
                        int own = row * 1000 + number + (side > 0 ? 500 : 0);
                        float reach = block * (0.46f - 0.09f * Chance(own, 4)), gap = number == 0 ? 0f : block * 0.08f * Chance(own, 1);
                        float at = Cathedral.bearing + side * (Street + number * block + reach + gap) / away * Mathf.Rad2Deg, off = away + 5f * (Chance(own, 2) - 0.5f);
                        if (at < WaysOut.SkylineFrom - turn || at > WaysOut.SkylineTo + turn) break;
                        if (Near(Castle, at, off) < Castle.room || Near(Cathedral, at, off) < Cathedral.room || Array.Exists(Churches, k => Near((k.bearing, k.away, 0f), at, off) < 21f) || Chance(own, 3) < 0.05f) continue;
                        Vector3 facing = -new Vector3(Mathf.Sin(at * Mathf.Deg2Rad), 0f, Mathf.Cos(at * Mathf.Deg2Rad)), along = Vector3.Cross(Vector3.up, -facing);
                        CityBuilder.Houses(part, s.M, s.C, s.Props, own + 7, middle + On(at, off, -1.2f), facing, along, -reach, reach, s.C.HouseDepth, near: false);
                    }
                Ring(part, row == 0 ? 52f : (Rows[row - 1] + away) * 0.5f, row + 1 < Rows.Length ? (away + Rows[row + 1]) * 0.5f : WallAt + 14f, s.M.Earth != null ? s.M.Earth : s.M.Street);
                Trees(s, part, row, away + 11f);
            }
            foreach ((float bearing, float away) in Churches)
                CityBuilder.Church(s.Part("Church", away), s.M, s.C, middle + On(bearing, away, -1f), -On(bearing, 1f, -Ground(bearing, 1f)));
            Walls(s);
            BuildCathedral(s, Place(s, "Cathedral", Cathedral));
            BuildCastle(s, Place(s, "Castle", Castle));
        }

        // The ground between two distances, all round.
        private static void Ring(Transform part, float from, float to, Material stuff)
        {
            const int steps = 180;
            var points = new List<Vector3>();
            var corners = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float bearing = Mathf.Lerp(WaysOut.SkylineFrom - 6f, WaysOut.SkylineTo + 6f, (float)i / steps);
                points.Add(On(bearing, from));
                points.Add(On(bearing, to));
                if (i < steps) corners.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 3, i * 2, i * 2 + 3, i * 2 + 2 });
            }
            Shape(part, "Ground", points, corners, Vector3.zero, stuff);
        }

        private static Mesh[] _trees;

        private static void Trees(Site s, Transform part, int row, float away)
        {
            if (s.M.Bark == null) return;
            if (_trees == null || _trees[0] == null) _trees = new[] { BareTree.Grow("FarOak", 21, 10f, 0.4f), BareTree.Grow("FarElm", 34, 12f, 0.38f) };
            for (int i = 0; i < 16; i++)
            {
                int own = row * 100 + i;
                float bearing = Mathf.Lerp(WaysOut.SkylineFrom, WaysOut.SkylineTo, (i + Chance(own, 31)) / 16f);
                if (Mathf.Abs(bearing - Cathedral.bearing) * Mathf.Deg2Rad * away < Street + 3f) continue;
                var go = new GameObject("Tree");
                go.transform.SetParent(part, false);
                go.transform.localPosition = On(bearing, away);
                go.transform.localRotation = Quaternion.Euler(0f, 360f * Chance(own, 32), 0f);
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.4f, Chance(own, 33));
                go.AddComponent<MeshFilter>().sharedMesh = _trees[i % 2];
                go.AddComponent<MeshRenderer>().sharedMaterial = s.M.Bark;
            }
        }

        // The city's wall on the crest of the hills, with a tower every so often.
        private static void Walls(Site s)
        {
            Transform part = s.Part("Wall", WallAt);
            const float step = 9f;   // degrees from tower to tower
            for (float bearing = WaysOut.SkylineFrom - 3f; bearing < WaysOut.SkylineTo + step; bearing += step)
            {
                Vector3 a = On(bearing, WallAt), b = On(bearing + step, WallAt), way = b - a;
                var run = new GameObject("Run").transform;
                run.SetParent(part, false);
                run.localPosition = (a + b) * 0.5f;
                run.localRotation = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up), Vector3.up);
                float level = Mathf.Min(a.y, b.y) - run.localPosition.y;
                Stone(s, run, new Vector3(0f, level + 1f, 0f), new Vector3(way.magnitude, 16f, 2.2f));
                Teeth(s, run, new Vector3(0f, level + 9f, -0.9f), way.magnitude, 1.7f, 1.3f, 0.5f);
                var tower = new GameObject("Tower").transform;
                tower.SetParent(part, false);
                tower.localPosition = a;
                tower.localRotation = Quaternion.Euler(0f, bearing, 0f);
                bool roofed = Chance(Mathf.RoundToInt(bearing), 41) < 0.4f;
                Tower(s, tower, Vector3.zero, 8f, roofed ? 14f : 15.5f, roofed ? 8f : 0f);
            }
        }

        // ---------------------------------------------------------------- its great buildings; x to the right as one looks at them, z away

        private static Transform Place(Site s, string name, (float bearing, float away, float room) where)
        {
            Transform part = s.Part(name, where.away);
            part.localPosition = On(where.bearing, where.away);
            part.localRotation = Quaternion.Euler(0f, where.bearing, 0f);
            return part;
        }

        // Two towers with spires on both sides of a round window, a long roof behind, and a slender spire where nave and transept cross.
        private static void BuildCathedral(Site s, Transform at)
        {
            Material slate = s.M.Slate;
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * 9.5f, tall = side < 0f ? 27f : 28.5f;
                Stone(s, at, new Vector3(x, tall * 0.5f - 2f, 5f), new Vector3(9f, tall + 4f, 9f));
                foreach (float bx in new[] { -1f, 1f })
                    foreach (float bz in new[] { -1f, 1f })
                    {
                        Stone(s, at, new Vector3(x + bx * 4.6f, tall * 0.42f - 2f, 5f + bz * 4.6f), new Vector3(1.6f, tall * 0.84f + 4f, 1.6f));
                        Cone(s, at, new Vector3(x + bx * 3.9f, tall, 5f + bz * 3.9f), 4, 0.95f, 5f, slate);
                    }
                Stone(s, at, new Vector3(x, tall + 0.3f, 5f), new Vector3(9.8f, 0.6f, 9.8f));
                Cone(s, at, new Vector3(x, tall + 0.4f, 5f), 8, 4.1f, side < 0f ? 17f : 15f, slate);
                foreach (float bx in new[] { -1.5f, 1.5f }) Dark(s, at, new Vector3(x + bx, tall - 5.5f, 0.46f), new Vector3(1.5f, 6.5f, 0.1f));
                Dark(s, at, new Vector3(x, tall - 15f, 0.46f), new Vector3(1.6f, 6f, 0.1f));
            }
            Stone(s, at, new Vector3(0f, 9.5f, 4f), new Vector3(12f, 23f, 5f));
            Roof(s, at, new Vector3(0f, 21f, 30f), 14f, 57f, 10f, slate);
            Stone(s, at, new Vector3(0f, 9.5f, 31f), new Vector3(13.6f, 23f, 55f));
            Stone(s, at, new Vector3(0f, 4f, 31f), new Vector3(27f, 12f, 52f));
            Stone(s, at, new Vector3(0f, 9f, 38f), new Vector3(36f, 22f, 12f));
            Transform across = Roof(s, at, new Vector3(0f, 20f, 38f), 12f, 38f, 9f, slate);
            across.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Cone(s, at, new Vector3(0f, 29f, 38f), 8, 1.5f, 15f, slate);
            // The window over its doors is lit from inside.
            GameObject rose = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Lay(rose, at, new Vector3(0f, 15.5f, 1.45f), new Vector3(6.4f, 0.05f, 6.4f), s.M.WindowLit);
            rose.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 6; i++) Turned(s, at, new Vector3(0f, 15.5f, 1.36f), new Vector3(6.6f, 0.28f, 0.12f), i * 30f);
            foreach (float x in new[] { -4.1f, 0f, 4.1f }) Pane(s, at, new Vector3(x, x == 0f ? 3.5f : 3f, 1.44f), new Vector3(x == 0f ? 3f : 1.9f, x == 0f ? 7f : 6f, 0.1f), x == 0f);
            foreach (float x in new[] { -3.6f, -1.2f, 1.2f, 3.6f }) Pane(s, at, new Vector3(x, 9.6f, 1.44f), new Vector3(1.1f, 3.4f, 0.1f), true);
        }

        // A keep with turrets on its corners, a hall, and a wall round them with towers and a gatehouse.
        private static void BuildCastle(Site s, Transform at)
        {
            const float half = 31f, deep = 19f;
            foreach (float z in new[] { -deep, deep })
            {
                Stone(s, at, new Vector3(0f, 1f, z), new Vector3(half * 2f, 20f, 2.4f));
                Teeth(s, at, new Vector3(0f, 11f, z - 0.9f), half * 2f, 1.7f, 1.3f, 0.6f);
            }
            foreach (float x in new[] { -half, half })
            {
                Stone(s, at, new Vector3(x, 1f, 0f), new Vector3(2.4f, 20f, deep * 2f));
                Round(s, at, new Vector3(x, 0f, -deep), 4.8f, 17f, x < 0f ? 9f : 0f);
                Round(s, at, new Vector3(x, 0f, deep), 4.6f, 19f, 9.5f);
            }
            foreach (float x in new[] { 8f, 19f }) Round(s, at, new Vector3(x, 0f, -deep - 1f), 3.8f, 15.5f, 0f);
            foreach ((float x, float y, float z) in new[] { (-half, 12.5f, -deep - 4.82f), (half, 13.5f, -deep - 4.82f), (8f, 9.5f, -deep - 4.82f) }) Pane(s, at, new Vector3(x, y, z), new Vector3(0.8f, 1.9f, 0.1f), true);
            Stone(s, at, new Vector3(13.5f, 4f, -deep), new Vector3(9f, 22f, 6f));
            Dark(s, at, new Vector3(13.5f, 3f, -deep - 3.06f), new Vector3(4f, 7f, 0.1f));

            var keep = new Vector3(-9f, 0f, 3f);
            Tower(s, at, keep, 18f, 31f, 0f);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f }) Tower(s, at, keep + new Vector3(x * 8.4f, 0f, z * 8.4f), 5f, x < 0f && z > 0f ? 40f : 35f, x < 0f && z > 0f ? 7f : 0f);
            foreach ((float x, float y, bool lit) in new[] { (-3.4f, 24f, true), (3.4f, 24f, true), (0f, 17f, false), (-3.4f, 17f, true), (3.4f, 11f, false) })
                Pane(s, at, keep + new Vector3(x, y, -9.06f), new Vector3(1.1f, 2.6f, 0.1f), lit);

            Stone(s, at, new Vector3(14f, 6f, 7f), new Vector3(24f, 20f, 11f));
            Transform hall = Roof(s, at, new Vector3(14f, 16f, 7f), 11.6f, 25f, 8.5f, s.M.Slate);
            hall.localRotation = Quaternion.Euler(0f, 90f, 0f);
            for (int i = 0; i < 5; i++) Pane(s, at, new Vector3(5.6f + i * 4.2f, 13f, 1.44f), new Vector3(1.3f, 4f, 0.1f), i != 3);
        }

        // ---------------------------------------------------------------- their parts

        private static Material Rough(Site s) => s.M.OuterStone != null ? s.M.OuterStone : s.M.LimePlaster;

        private static void Lay(GameObject part, Transform on, Vector3 at, Vector3 size, Material stuff)
        {
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(on, false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = stuff;
        }

        private static void Stone(Site s, Transform on, Vector3 at, Vector3 size) => Lay(GameObject.CreatePrimitive(PrimitiveType.Cube), on, at, size, Rough(s));

        private static void Turned(Site s, Transform on, Vector3 at, Vector3 size, float roll)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Lay(bar, on, at, size, Rough(s));
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
        }

        private static void Pane(Site s, Transform on, Vector3 at, Vector3 size, bool lit) => Lay(GameObject.CreatePrimitive(PrimitiveType.Cube), on, at, size, lit ? s.M.WindowLit : s.M.WindowDark);
        private static void Dark(Site s, Transform on, Vector3 at, Vector3 size) => Pane(s, on, at, size, false);

        // The teeth along the top of a wall: so long each, with such gaps.
        private static void Teeth(Site s, Transform on, Vector3 middle, float length, float tooth, float gap, float thick)
        {
            int many = Mathf.Max(1, Mathf.RoundToInt(length / (tooth + gap)));
            for (int i = 0; i < many; i++) Stone(s, on, middle + new Vector3(((i + 0.5f) / many - 0.5f) * length, 0.75f, 0f), new Vector3(tooth, 1.5f, thick));
        }

        // A square tower: teeth round its top, or a pointed roof "roof" metres high.
        private static void Tower(Site s, Transform on, Vector3 foot, float wide, float high, float roof)
        {
            Stone(s, on, foot + Vector3.up * (high * 0.5f - 4f), new Vector3(wide, high + 8f, wide));
            Stone(s, on, foot + Vector3.up * (high - 0.4f), new Vector3(wide + 0.8f, 1f, wide + 0.8f));
            if (roof > 0f)
            {
                Cone(s, on, foot + Vector3.up * high, 4, (wide + 1.2f) * 0.7071f, roof, s.M.Slate);
                return;
            }
            int many = Mathf.Max(2, Mathf.RoundToInt(wide / 2.6f));
            for (int side = 0; side < 4; side++)
                for (int i = 0; i < many; i++)
                {
                    Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                    GameObject tooth = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Lay(tooth, on, foot + Vector3.up * (high + 0.8f) + turn * new Vector3(((i + 0.5f) / many - 0.5f) * wide, 0f, -wide * 0.5f), new Vector3(wide / many * 0.56f, 1.5f, 0.6f), Rough(s));
                    tooth.transform.localRotation = turn;
                }
        }

        // A round tower, the same way.
        private static void Round(Site s, Transform on, Vector3 foot, float radius, float high, float roof)
        {
            Lay(GameObject.CreatePrimitive(PrimitiveType.Cylinder), on, foot + Vector3.up * (high * 0.5f - 4f), new Vector3(radius * 2f, high * 0.5f + 4f, radius * 2f), Rough(s));
            Lay(GameObject.CreatePrimitive(PrimitiveType.Cylinder), on, foot + Vector3.up * (high - 0.4f), new Vector3(radius * 2f + 0.9f, 0.5f, radius * 2f + 0.9f), Rough(s));
            if (roof > 0f)
            {
                Cone(s, on, foot + Vector3.up * high, 20, radius + 0.7f, roof, s.M.Slate);
                return;
            }
            int many = Mathf.RoundToInt(Mathf.PI * 2f * radius / 2.6f);
            for (int i = 0; i < many; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 360f * i / many, 0f);
                GameObject tooth = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Lay(tooth, on, foot + Vector3.up * (high + 0.8f) + turn * Vector3.back * radius, new Vector3(1.4f, 1.5f, 0.6f), Rough(s));
                tooth.transform.localRotation = turn;
            }
        }

        // A pointed roof with so many flat sides; four of them stand square to the wall under them.
        private static void Cone(Site s, Transform on, Vector3 at, int sides, float radius, float high, Material stuff)
        {
            var points = new List<Vector3>();
            var corners = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                Vector3 P(int k) => Quaternion.Euler(0f, 360f * (k + 0.5f) / sides, 0f) * Vector3.forward * radius;
                corners.AddRange(new[] { points.Count, points.Count + 1, points.Count + 2 });
                points.AddRange(new[] { P(i + 1), Vector3.up * high, P(i) });
            }
            Shape(on, "Spire", points, corners, at, stuff);
        }

        // A roof with two slopes over a box that is "wide" across (x) and "length" long (z); "at" is the middle of the box's top.
        private static Transform Roof(Site s, Transform on, Vector3 at, float wide, float length, float high, Material stuff)
        {
            float x = wide * 0.5f + 0.5f, z = length * 0.5f, low = -high * 0.5f / (wide * 0.5f);
            var points = new List<Vector3>();
            var corners = new List<int>();
            void Face(params Vector3[] ring)
            {
                int first = points.Count;
                points.AddRange(ring);
                for (int i = 2; i < ring.Length; i++) corners.AddRange(new[] { first, first + i - 1, first + i });
            }
            Vector3 a = new Vector3(-x, low, -z), b = new Vector3(0f, high, -z), c = new Vector3(x, low, -z), back = Vector3.forward * length;
            Face(a, a + back, b + back, b);
            Face(b, b + back, c + back, c);
            Face(a, b, c);
            Face(c + back, b + back, a + back);
            return Shape(on, "Roof", points, corners, at, stuff);
        }

        private static Transform Shape(Transform on, string name, List<Vector3> points, List<int> corners, Vector3 at, Material stuff)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(on, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = stuff;
            return go.transform;
        }

        // Always the same number for something, 0..1.
        private static float Chance(int a, int b) => RingNoise.At(b, a, 7f, 9973, 9973);
    }
}

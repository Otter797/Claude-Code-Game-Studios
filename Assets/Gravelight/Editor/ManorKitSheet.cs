using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Renders one picture of every model that could rebuild Ashford Manor (both dungeon kits and the
    /// props), for a contact sheet. Unity.exe -projectPath . -executeMethod
    /// Gravelight.EditorTools.ManorKitSheet.RenderFromCommandLine [-previewDir dir]
    /// </summary>
    public static class ManorKitSheet
    {
        private const string Models = "Assets/Gravelight/Models/";

        /// <summary>Renders every candidate model to a PNG, then quits the editor.</summary>
        public static void RenderFromCommandLine()
        {
            string dir = "production/qa/evidence/manor-kit";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-previewDir") dir = args[i + 1];
            Directory.CreateDirectory(dir);
            SetUpStage();

            var log = new System.Text.StringBuilder();
            // Kit A: 4 m wall, floor and door modules (the manor's rectangular rooms).
            GameObject kitA = First(Models + "UndergroundDungeonKit");
            if (kitA != null)
                foreach (string part in new[] { "Brick_wall", "Brick_wall_corner", "Brick_wall_doorway", "Tile_floor", "Dirt_ground", "Bars", "Door", "Wall_Torch", "Chest_Body" })
                    ShootPart(kitA, part, dir, "A-" + part, log);
            if (kitA != null) ShootPart(kitA, null, dir, "A-whole_kit_as_shipped", log);

            // Kit B: 12 m vaulted rooms and tunnels (used for the undercity).
            foreach (string piece in new[] { "Room.X", "Room.T", "Room.L", "Room.I", "RoomCap", "Hall.X", "Hall.T", "Hall.L", "HallI", "Doorway", "Stairs", "StairsL" })
            {
                GameObject prefab = DungeonKitSplitter.Piece(piece);
                if (prefab != null) ShootPrefab(prefab, dir, "B-" + piece, log);
            }

            // Props already in the game.
            foreach (string prop in new[] { "WoodenDoor", "CityGate", "WallTorch", "WoodenLantern", "WoodenCandlestick", "TreasureChest", "OldIronSafe", "WoodenBarrels", "WoodenCrate", "AlchemyTable", "HumanSkull" })
            {
                GameObject prefab = First(Models + prop);
                if (prefab != null) ShootPrefab(prefab, dir, "C-" + prop, log);
            }

            File.WriteAllText(Path.Combine(dir, "sizes.txt"), log.ToString());
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// Renders every loose treasure as the game fits it (its Height, tilt and fit from RaidConfig),
        /// one PNG each, to production/qa/evidence/treasures (or -previewDir). Then quits the editor.
        /// </summary>
        public static void RenderTreasuresFromCommandLine()
        {
            string dir = "production/qa/evidence/treasures";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-previewDir") dir = args[i + 1];
            Directory.CreateDirectory(dir);
            SetUpStage();   // first: a new scene unloads assets loaded before it
            var raid = AssetDatabase.LoadAssetAtPath<Gravelight.Config.RaidConfig>("Assets/Gravelight/Config/RaidConfig.asset");
            var log = new System.Text.StringBuilder();
            if (raid == null)
            {
                Object main = AssetDatabase.LoadMainAssetAtPath("Assets/Gravelight/Config/RaidConfig.asset");
                log.AppendLine($"RaidConfig.asset not loaded as RaidConfig; main asset is {(main != null ? main.GetType().FullName : "null")}");
            }
            else log.AppendLine($"{raid.LooseTreasures?.Length ?? 0} loose treasures");
            if (raid != null && raid.LooseTreasures != null)
                foreach (Gravelight.Config.TreasureItem t in raid.LooseTreasures)
                {
                    if (t.Model == null) { log.AppendLine($"{t.ItemId}: no model"); continue; }
                    var holder = new GameObject(t.ItemId);
                    GameObject fitted = Gravelight.Game.ModelFit.Place(t.Model, holder.transform,
                        t.FitLongestSide ? Gravelight.Game.ModelFit.Measure.Longest : Gravelight.Game.ModelFit.Measure.Height,
                        t.Height, 0f, tilt: t.ModelTilt);
                    Gravelight.Game.ModelFit.Swap(fitted, t.Swaps);
                    if (t.ModelTint.a > 0f) Gravelight.Game.ModelFit.ApplyColor(fitted, t.ModelTint);
                    Shoot(holder, fitted.GetComponentsInChildren<Renderer>(), dir, t.ItemId, log);
                    Object.DestroyImmediate(holder);
                }
            File.WriteAllText(Path.Combine(dir, "sizes.txt"), log.ToString());
            EditorApplication.Exit(0);
        }

        // How each gear model is turned for its picture, degrees. Others are shot as imported.
        private static readonly Dictionary<string, Vector3> ItemTilts = new Dictionary<string, Vector3>
        {
            { "longbow", new Vector3(0f, 0f, -40f) },      // long thin things lie across the picture
            { "staff", new Vector3(0f, 0f, -40f) },
            { "arrows", new Vector3(0f, 70f, -25f) },      // the quiver's broad side
            { "cursed_relic", new Vector3(0f, 180f, 0f) }, // the skull's face, not the back of its head
        };

        // Models whose picture shows only some of their parts (named by the part's node). The arrows
        // model is a quiver on a strap with twelve arrows inside it and three loose beside it; laid flat
        // the quiver read as a brown plank with a wire over it, so the picture is the three loose arrows.
        private static readonly Dictionary<string, string[]> ItemOnlyParts = new Dictionary<string, string[]>
        {
            { "arrows", new[] { "Box001", "Box009", "Box013" } },
        };

        // Of a wide scatter of parts a picture shows so many, those around the topmost: a heap that can still be made out in one cell.
        private static readonly Dictionary<string, int> ItemHeaps = new Dictionary<string, int> { { Gravelight.Core.LootBox.Coins, 15 } };

        // Hides every part the picture leaves out and returns the parts it keeps.
        private static Renderer[] OnlyParts(string itemId, Renderer[] parts)
        {
            if (ItemHeaps.TryGetValue(itemId, out int most) && parts.Length > most)
            {
                Renderer top = parts[0];
                foreach (Renderer r in parts)
                    if (r.bounds.max.y > top.bounds.max.y) top = r;
                Vector3 middle = top.bounds.center;
                System.Array.Sort(parts, (a, b) => Vector3.SqrMagnitude(a.bounds.center - middle).CompareTo(Vector3.SqrMagnitude(b.bounds.center - middle)));
                for (int i = most; i < parts.Length; i++) parts[i].enabled = false;
                System.Array.Resize(ref parts, most);
                return parts;
            }
            if (!ItemOnlyParts.TryGetValue(itemId, out string[] keep)) return parts;
            var kept = new List<Renderer>();
            foreach (Renderer r in parts)
            {
                bool wanted = System.Array.IndexOf(keep, r.name) >= 0
                    || (r.transform.parent != null && System.Array.IndexOf(keep, r.transform.parent.name) >= 0);
                r.enabled = wanted;
                if (wanted) kept.Add(r);
            }
            return kept.Count > 0 ? kept.ToArray() : parts;
        }

        // Flat cases whose broad side is a closed lid: their picture looks into the open end instead.
        private static readonly HashSet<string> OpenCases = new HashSet<string> { "lockpick" };

        // Base colours for the picture: modern red grips that do not belong in a manor.
        private static readonly Dictionary<string, Color> ItemTints = new Dictionary<string, Color>
        {
            { "disarm_kit", new Color(0.2f, 0.19f, 0.18f) },
            { "pry_bar", new Color(0.2f, 0.19f, 0.18f) },
        };

        /// <summary>
        /// Renders every gear and relic model (Models/Items/&lt;item_id&gt;.glb, and the longsword) for its
        /// inventory picture, one PNG each, to production/qa/evidence/items (or -previewDir). Then quits.
        /// </summary>
        public static void RenderItemsFromCommandLine()
        {
            string dir = "production/qa/evidence/items";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-previewDir") dir = args[i + 1];
            Directory.CreateDirectory(dir);
            SetUpStage();   // first: a new scene unloads assets loaded before it
            var raid = AssetDatabase.LoadAssetAtPath<Gravelight.Config.RaidConfig>("Assets/Gravelight/Config/RaidConfig.asset");
            var log = new System.Text.StringBuilder();
            log.AppendLine(raid != null ? $"{raid.ItemSizes?.Length ?? 0} item sizes" : "RaidConfig.asset not loaded");
            var models = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("longsword", Models + "Longsword/Longsword.glb") };
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { Models + "Items" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                models.Add(new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(path), path));
            }
            foreach (KeyValuePair<string, string> m in models)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(m.Value);
                if (prefab == null) { log.AppendLine($"{m.Key}: no model at {m.Value}"); continue; }
                var holder = new GameObject(m.Key);
                int w = 1, h = 1;
                if (raid != null) raid.SizeOf(m.Key, out w, out h);
                bool laid = w != h;
                Vector3 tilt = Vector3.zero;
                if (!laid) ItemTilts.TryGetValue(m.Key, out tilt);
                GameObject fitted = Gravelight.Game.ModelFit.Place(prefab, holder.transform, Gravelight.Game.ModelFit.Measure.Longest, 1f, 0f, tilt: tilt);
                Gravelight.Game.ModelFit.Swap(fitted, TrueColours.ForThePhotograph(m.Key, prefab));
                if (ItemTints.TryGetValue(m.Key, out Color tint)) Gravelight.Game.ModelFit.ApplyColor(fitted, tint);
                Renderer[] parts = OnlyParts(m.Key, fitted.GetComponentsInChildren<Renderer>());
                // A long block: lay the item's longest side along the picture and its broad side to the lens.
                Vector3 from = laid ? LaidView : PhotoView;
                if (laid) LayAlong(holder.transform, parts, from, w > h);
                Shoot(holder, parts, dir, m.Key, log, fill: true, width: CellPixels * w, height: CellPixels * h, from: from);
                Object.DestroyImmediate(holder);
            }
            File.WriteAllText(Path.Combine(dir, "sizes.txt"), log.ToString());
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// Photographs every gear item, relic and loose treasure on a clear background, cropped close and
        /// evened out in brightness, and saves each as its inventory picture (Icons/Items/&lt;id&gt;.png,
        /// Icons/Treasures/&lt;id&gt;.png), replacing the file in place so every reference to it holds.
        /// The picture is as many cells wide and high as the item's block in the grids. Then quits.
        /// Unity.exe -batchmode -projectPath . -executeMethod Gravelight.EditorTools.ManorKitSheet.RenderIconsFromCommandLine
        /// Add -iconsOnly &lt;id&gt;,&lt;id&gt; to take only those pictures again.
        /// </summary>
        public static void RenderIconsFromCommandLine()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int only = System.Array.IndexOf(args, "-iconsOnly");
            RenderIcons(only >= 0 && only < args.Length - 1 ? args[only + 1].Split(',') : null);
            EditorApplication.Exit(0);
        }

        /// <summary>Takes the pictures of these items (of all with <paramref name="wanted"/> null), and tells RaidConfig of the new ones.</summary>
        public static void RenderIcons(string[] wanted)
        {
            SetUpStage(linear: true);   // first: a new scene unloads assets loaded before it
            var raid = AssetDatabase.LoadAssetAtPath<Gravelight.Config.RaidConfig>("Assets/Gravelight/Config/RaidConfig.asset");
            var log = new System.Text.StringBuilder();
            var written = new List<string>();
            var shots = new List<(string id, string model, string dir, Vector3 tilt, Color tint, Gravelight.Config.MaterialSwap[] swaps)>
            {
                ("longsword", Models + "Longsword/Longsword.glb", ModelAssets.ItemIconDir, Vector3.zero, Color.clear, null),
            };
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { Models + "Items" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string id = Path.GetFileNameWithoutExtension(path);
                if (id == "daggers") path = WeaponModels.DaggerPath;   // the one that is held
                ItemTilts.TryGetValue(id, out Vector3 tilt);
                ItemTints.TryGetValue(id, out Color tint);
                shots.Add((id, path, ModelAssets.ItemIconDir, tilt, tint, TrueColours.ForThePhotograph(id, AssetDatabase.LoadAssetAtPath<GameObject>(path))));
            }
            shots.Add((Gravelight.Core.LootBox.Coins, Models + "Decor/coin_pile.glb", ModelAssets.ItemIconDir, Vector3.zero, Color.clear, null));
            if (raid != null && raid.LooseTreasures != null)
                foreach (Gravelight.Config.TreasureItem t in raid.LooseTreasures)
                    if (t.Model != null)
                        shots.Add((t.ItemId, AssetDatabase.GetAssetPath(t.Model), ModelAssets.TreasureIconDir, t.ModelTilt, t.ModelTint, t.Swaps));
            if (wanted != null) shots.RemoveAll(s => System.Array.IndexOf(wanted, s.id) < 0);

            foreach (var s in shots)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(s.model);
                if (prefab == null) { log.AppendLine($"{s.id}: no model at {s.model}"); continue; }
                int w = 1, h = 1;
                if (raid != null) raid.SizeOf(s.id, out w, out h);
                // Gear that is longer than high lies along its picture. A treasure stands or lies as it does in the world.
                bool laid = w > h && s.dir == ModelAssets.ItemIconDir;
                var holder = new GameObject(s.id);
                GameObject fitted = Gravelight.Game.ModelFit.Place(prefab, holder.transform, Gravelight.Game.ModelFit.Measure.Longest, 1f, 0f,
                    tilt: laid ? Vector3.zero : s.tilt);
                Gravelight.Game.ModelFit.Swap(fitted, s.swaps);
                if (s.tint.a > 0f) Gravelight.Game.ModelFit.ApplyColor(fitted, s.tint);
                Renderer[] parts = OnlyParts(s.id, fitted.GetComponentsInChildren<Renderer>());
                Vector3 from = laid ? LaidView : SeenFromAbove.Contains(s.id) ? AboveView : PhotoView;
                if (laid) LayAlong(holder.transform, parts, from, w > h);
                if (OpenCases.Contains(s.id))
                {
                    // Tipped onto its back with the open end toward the lens, seen from above: the picks inside show.
                    holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(90f, 0f, 0f) * holder.transform.rotation;
                    from = new Vector3(0.6f, 0.9f, -1f);
                }
                Texture2D icon = Photograph(parts, CellPixels * w, CellPixels * h, from, out string note);
                string file = s.dir + s.id + ".png";
                File.WriteAllBytes(file, icon.EncodeToPNG());
                Object.DestroyImmediate(icon);
                Object.DestroyImmediate(holder);
                written.Add(file);
                log.AppendLine($"{s.id}: {w}x{h} cells, {note}");
            }

            foreach (string id in Wardrobe.Pieces)
            {
                if (wanted != null && System.Array.IndexOf(wanted, id) < 0) continue;
                GameObject piece = Wardrobe.Hang(id, out Vector3 from);
                if (piece == null) { log.AppendLine($"{id}: nothing to cut it out of"); continue; }
                int w = 1, h = 1;
                if (raid != null) raid.SizeOf(id, out w, out h);
                Texture2D icon = Photograph(piece.GetComponentsInChildren<Renderer>(), CellPixels * w, CellPixels * h, from, out string note);
                string file = ModelAssets.ItemIconDir + id + ".png";
                File.WriteAllBytes(file, icon.EncodeToPNG());
                Object.DestroyImmediate(icon);
                Object.DestroyImmediate(piece);
                written.Add(file);
                log.AppendLine($"{id}: {w}x{h} cells, {note}");
            }

            AssetDatabase.Refresh();
            foreach (string file in written)
            {
                if (!(AssetImporter.GetAtPath(file) is TextureImporter importer)) continue;
                if (importer.alphaIsTransparency && importer.textureType == TextureImporterType.Sprite) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            ModelAssets.FillItemIcons(raid);
            AssetDatabase.SaveAssetIfDirty(raid);
            Debug.Log("[Gravelight] Item pictures:\n" + log);
        }

        // Rendered this many times larger, then averaged down: smooth edges without the camera's own smoothing.
        private const int Supersample = 3;
        // Each picture is brightened or darkened until its bright parts reach this (linear) level.
        private const float TargetBright = 0.62f;
        // The most a picture is brightened, and darkened (shiny metal catches the lights many times over).
        private const float MaxGain = 3.5f, MinGain = 0.03f;

        // A round thing does not reach the corners of its box: once it is in the picture it is framed again by what is seen of it.
        private static void FrameWhatIsSeen(Camera cam, HDAdditionalCameraData hd, RenderTexture rt)
        {
            Color[] black = Capture(cam, hd, rt, Color.black), white = Capture(cam, hd, rt, Color.white);
            float back = Mathf.Max(1e-6f, Background(white, rt.width, rt.height));
            int left = rt.width, right = -1, bottom = rt.height, top = -1;
            for (int y = 0; y < rt.height; y++)
                for (int x = 0; x < rt.width; x++)
                {
                    Color k = black[y * rt.width + x], w = white[y * rt.width + x];
                    if ((w.r - k.r + w.g - k.g + w.b - k.b) / (3f * back) > 0.5f) continue;     // the background shows
                    (left, right, bottom, top) = (Mathf.Min(left, x), Mathf.Max(right, x), Mathf.Min(bottom, y), Mathf.Max(top, y));
                }
            if (right < left) return;
            float pixel = 2f * cam.orthographicSize / rt.height;
            cam.transform.position += cam.transform.right * ((left + right + 1 - rt.width) * 0.5f * pixel) + cam.transform.up * ((bottom + top + 1 - rt.height) * 0.5f * pixel);
            cam.orthographicSize = Mathf.Max(top + 1 - bottom, (right + 1 - left) * (float)rt.height / rt.width) * pixel * 0.5f * 1.06f;
        }

        /// <summary>
        /// Films <paramref name="renderers"/> straight-on (orthographic) from <paramref name="from"/>,
        /// framed close, twice: over black and over white. Where the two differ the background shows
        /// through, which gives each pixel's coverage, so the picture has a clear background with smooth
        /// edges. Returns a width x height RGBA picture (sRGB).
        /// </summary>
        private static Texture2D Photograph(Renderer[] renderers, int width, int height, Vector3 from, out string note)
        {
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            var camGo = new GameObject("IconCamera");
            var cam = camGo.AddComponent<Camera>();
            var hd = camGo.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.volumeLayerMask = ~0;
            hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
            float radius = Mathf.Max(b.extents.magnitude, 0.01f);
            Vector3 view = from.normalized;
            float distance = radius * 4f;
            camGo.transform.position = b.center + view * distance;
            camGo.transform.rotation = Quaternion.LookRotation(-view, Vector3.up);
            cam.nearClipPlane = Mathf.Max(0.01f, distance - radius * 1.5f);
            cam.farClipPlane = distance + radius * 2f;
            Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
            foreach (Renderer r in renderers)
            {
                Bounds own = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = own.center + Vector3.Scale(own.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 seen = camGo.transform.InverseTransformPoint(r.transform.TransformPoint(corner));
                    min = Vector2.Min(min, seen);
                    max = Vector2.Max(max, seen);
                }
            }
            Vector2 middle = (min + max) * 0.5f, size = max - min;
            camGo.transform.position += camGo.transform.right * middle.x + camGo.transform.up * middle.y;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(size.y, size.x * height / width) * 0.5f * 1.04f;

            int sw = width * Supersample, sh = height * Supersample;
            var rt = new RenderTexture(sw, sh, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            cam.targetTexture = rt;
            FrameWhatIsSeen(cam, hd, rt);
            Color[] over = Capture(cam, hd, rt, Color.black);
            // The clear colour is scaled by the exposure: find the white that comes out at about 1.
            Color[] probe = Capture(cam, hd, rt, Color.white);
            float seen1 = Mathf.Max(1e-6f, Background(probe, sw, sh));
            Color[] white = Capture(cam, hd, rt, Color.white * (1f / seen1));
            float bg = Mathf.Max(1e-6f, Background(white, sw, sh));
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(rt);

            // Down to size: average coverage and (pre-multiplied) colour over each block of samples.
            var colour = new Color[width * height];
            var alpha = new float[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Color sum = Color.clear;
                    float cover = 0f;
                    for (int j = 0; j < Supersample; j++)
                        for (int i = 0; i < Supersample; i++)
                        {
                            int at = (y * Supersample + j) * sw + x * Supersample + i;
                            Color k = over[at], w = white[at];
                            float through = ((w.r - k.r) + (w.g - k.g) + (w.b - k.b)) / (3f * bg);
                            cover += Mathf.Clamp01(1f - through);
                            sum += new Color(Mathf.Max(0f, k.r), Mathf.Max(0f, k.g), Mathf.Max(0f, k.b), 0f);
                        }
                    float n = Supersample * Supersample;
                    alpha[y * width + x] = cover / n;
                    colour[y * width + x] = sum / n;
                }

            // Even out the brightness: lift the picture until its bright parts (the 90th percentile) reach TargetBright.
            var lums = new List<float>();
            for (int i = 0; i < alpha.Length; i++)
                if (alpha[i] > 0.5f) lums.Add(Luminance(colour[i] / alpha[i]));
            lums.Sort();
            float bright = lums.Count > 0 ? lums[(int)(lums.Count * 0.9f)] : TargetBright;
            float gain = Mathf.Clamp(TargetBright / Mathf.Max(bright, 1e-4f), MinGain, MaxGain);
            note = $"bright {bright:0.000}, scaled x{gain:0.00}, {lums.Count} solid pixels";

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                float a = alpha[i];
                if (a < 1f / 255f) { pixels[i] = new Color32(0, 0, 0, 0); continue; }
                Color c = colour[i] / a * gain;
                pixels[i] = new Color32(Gamma(c.r), Gamma(c.g), Gamma(c.b), (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static byte Gamma(float linear) => (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.LinearToGammaSpace(Mathf.Clamp01(linear))) * 255f);

        private static float Luminance(Color c) => c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;

        // The background's level: the middle value of the four corners (the item rarely reaches them).
        private static float Background(Color[] image, int w, int h)
        {
            float[] corners = { image[0].g, image[w - 1].g, image[(h - 1) * w].g, image[h * w - 1].g };
            System.Array.Sort(corners);
            return (corners[1] + corners[2]) * 0.5f;
        }

        // What a camera sees before a ground of this colour, in linear light, from the lower left.
        internal static Color[] Capture(Camera cam, HDAdditionalCameraData hd, RenderTexture rt, Color background)
        {
            hd.backgroundColorHDR = background;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBAHalf, false, true);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Color[] pixels = tex.GetPixels();
            Object.DestroyImmediate(tex);
            return pixels;
        }

        private static void SetUpStage(bool linear = false)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var volumeGo = new GameObject("SheetVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            // Daylight numbers: the project's default sky still lights the scene, so expose for it.
            Exposure exposure = profile.Add<Exposure>(true);
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.value = 13.2f;
            if (linear)
            {
                // A straight (linear) picture, so the over-black and over-white films can be compared.
                Tonemapping tone = profile.Add<Tonemapping>(true);
                tone.mode.value = TonemappingMode.None;
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.intensity.value = 0f;
                Fog fog = profile.Add<Fog>(true);
                fog.enabled.value = false;
            }
            volume.sharedProfile = profile;

            MakeLight(new Vector3(40f, -35f, 0f), 60000f);
            MakeLight(new Vector3(25f, 150f, 0f), 15000f);
            MakeLight(new Vector3(80f, 60f, 0f), 10000f);
        }

        private static GameObject MakeLight(Vector3 euler, float lux)
        {
            var go = new GameObject("SheetLight");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.lightUnit = LightUnit.Lux;
            light.intensity = lux;
            light.shadows = LightShadows.None;
            go.transform.rotation = Quaternion.Euler(euler);
            return go;
        }

        private static GameObject First(string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null) return go;
            }
            return null;
        }

        private static void ShootPrefab(GameObject prefab, string dir, string name, System.Text.StringBuilder log)
        {
            GameObject model = Object.Instantiate(prefab);
            Shoot(model, model.GetComponentsInChildren<Renderer>(), dir, name, log);
            Object.DestroyImmediate(model);
        }

        // Shows only the part of that name (null = everything).
        private static void ShootPart(GameObject prefab, string part, string dir, string name, System.Text.StringBuilder log)
        {
            GameObject model = Object.Instantiate(prefab);
            Renderer[] show = model.GetComponentsInChildren<Renderer>();
            if (part != null)
            {
                Transform found = null;
                foreach (Transform t in model.GetComponentsInChildren<Transform>())
                    if (t.name == part) { found = t; break; }
                if (found == null) { Object.DestroyImmediate(model); return; }
                foreach (Renderer r in show) r.enabled = false;
                show = found.GetComponentsInChildren<Renderer>();
                foreach (Renderer r in show) r.enabled = true;
            }
            Shoot(model, show, dir, name, log);
            Object.DestroyImmediate(model);
        }

        // fill: frame the model's own outline (a flat, straight-on lens) so thin things fill the picture.
        // Pixels per inventory cell in an item photo.
        private const int CellPixels = 256;
        // Where the lens looks from: a three-quarter view, and a nearly straight-on one for long items laid flat.
        private static readonly Vector3 PhotoView = new Vector3(0.75f, 0.62f, -1f), LaidView = new Vector3(0.22f, 0.3f, -1f);
        // And one from above, for what is flat and shows its face to the ceiling.
        private static readonly Vector3 AboveView = new Vector3(0.3f, 1.5f, -1f);
        private static readonly HashSet<string> SeenFromAbove = new HashSet<string> { "ruby_brooch", "ancient_coin" };

        // Turns the holder so the parts' longest side runs across the lens (down it when !across)
        // and their second-longest side runs up it, so the broad face looks at the lens.
        private static void LayAlong(Transform holder, Renderer[] parts, Vector3 from, bool across)
        {
            if (parts.Length == 0) return;
            Bounds b = parts[0].bounds;
            foreach (Renderer r in parts) b.Encapsulate(r.bounds);
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            float[] lengths = { b.size.x, b.size.y, b.size.z };
            System.Array.Sort(lengths, axes);                  // shortest first
            Vector3 longest = axes[2], second = axes[1];
            Quaternion seen = Quaternion.LookRotation(-from.normalized, Vector3.up);
            Quaternion own = Quaternion.LookRotation(Vector3.Cross(longest, second), second);   // right = longest, up = second
            Quaternion turn = seen * Quaternion.Inverse(own);
            if (!across) turn = seen * Quaternion.Euler(0f, 0f, 90f) * Quaternion.Inverse(own);
            holder.rotation = turn * holder.rotation;
        }

        private static void Shoot(GameObject model, Renderer[] renderers, string dir, string name, System.Text.StringBuilder log, bool fill = false,
            int width = 640, int height = 480, Vector3? from = null)
        {
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            log.AppendLine($"{name}: {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00}");

            var camGo = new GameObject("SheetCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 30f;
            var hd = camGo.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = new Color(0.05f, 0.055f, 0.065f);
            hd.volumeLayerMask = ~0;
            float radius = Mathf.Max(b.extents.magnitude, 0.01f);
            Vector3 view = (from ?? PhotoView).normalized;
            float distance = radius / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.05f;
            camGo.transform.position = b.center + view * distance;
            camGo.transform.rotation = Quaternion.LookRotation(-view, Vector3.up);
            cam.nearClipPlane = Mathf.Max(0.01f, distance - radius * 1.5f);
            cam.farClipPlane = distance + radius * 2f;
            if (fill)
            {
                // The model's corners as the camera sees them: centre on them and fit the wider of the two sides.
                Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
                foreach (Renderer r in renderers)
                {
                    // Each part's own box, turned with it: tighter than the upright box around a tilted bow.
                    Bounds own = r.localBounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = own.center + Vector3.Scale(own.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                        Vector3 seen = camGo.transform.InverseTransformPoint(r.transform.TransformPoint(corner));
                        min = Vector2.Min(min, seen);
                        max = Vector2.Max(max, seen);
                    }
                }
                Vector2 middle = (min + max) * 0.5f, size = max - min;
                camGo.transform.position += camGo.transform.right * middle.x + camGo.transform.up * middle.y;
                cam.orthographic = true;
                cam.orthographicSize = Mathf.Max(size.y, size.x * height / width) * 0.5f * 1.12f;
            }
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}

using System.IO;
using Gravelight.Config;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Build step 6 surfaces: generates tileable PBR textures (albedo, normal, mask) for flagstone
    /// floors, ashlar walls and dark wood, once, into Assets/Gravelight/Textures, and puts them on the
    /// greybox materials with world-space triplanar mapping so they tile at true scale on any box.
    /// Stand-ins until the Megascans surfaces from design/model-list.md are imported.
    /// </summary>
    internal static class ManorArt
    {
        private const string Dir = "Assets/Gravelight/Textures";
        private const int Size = 1024;
        /// <summary>Metres covered by one texture tile.</summary>
        private const float TileMetres = 4f;

        private enum Surface { Flagstone, Ashlar, Wood, Plaster }

        /// <summary>Applies the generated surfaces to the floor, wall, pillar, roof and chest materials.</summary>
        public static void ApplySurfaces(ArenaMaterials m)
        {
            Step1GreyboxMenu.EnsureFolder(Dir);
            Apply(m.Floor, Surface.Flagstone, 1f, 1.2f);
            if (FloorBoards.Make()) ApplyScanned(m.Floor, FloorBoards.Set, FloorBoards.Metres, 1f);   // the flagstones stay if the scan of the boards is missing
            Apply(m.Wall, Surface.Ashlar, 1f, 1.1f);
            Apply(m.Pillar, Surface.Ashlar, 2f, 1.1f);   // half-size blocks, close to the kit's bricks
            Apply(m.Roof, Surface.Wood, 1f, 1f);
            Apply(m.Chest, Surface.Wood, 4f, 0.8f);
            Apply(m.Plaster, Surface.Plaster, 1f, 0.6f);
            ApplyScanned(m.CeilingBoards, "dark_wooden_planks", 2f, 1f);
            // Beams and posts are solid oak. (Without the boards it is made from they get the old door's.)
            string oak = HewnOak.Make() ? HewnOak.Set : "medieval_wood";
            ApplyScanned(m.CeilingTimber, oak, 2f, 1f, quarterTurn: true);   // grain along the beams
            ApplyScanned(m.CeilingTimberUp, oak, 2f, 1f);   // and along the undersides of those that run north and south (see Timbers)
            ApplyScanned(m.CeilingStone, "castle_wall_slates", 2.5f, 1f);
            Texture2D even = VaultSlates.Colours();
            if (even != null && m.CeilingStone != null)
            {
                m.CeilingStone.SetTexture("_BaseColorMap", even);
                EditorUtility.SetDirty(m.CeilingStone);
            }
            Tint(m.CeilingStone, new Color(0.86f, 0.88f, 0.92f));   // nearer the grey of the walls it stands on
            ApplyScanned(m.LimePlaster, "plastered_wall_04", 3f, 1f);
            ApplyScanned(m.Street, "cobblestone_floor_08", 3f, 1.2f);
            ApplyScanned(m.OuterStone, "old_stone_wall", 3f, 1.2f);
            ApplyScanned(m.FrameTimber, oak, 2f, 1f);
            ApplyScanned(m.FrameTimberLevel, oak, 2f, 1f, quarterTurn: true);
            ApplyScanned(m.BraceTimber, oak, 2f, 1f, ownMeasure: true);
            // The rooms under stone vaults: blocks and flagstones; the door frames, plinths and ribs are of the altar's stone.
            bool flags = Flagstones.Make();
            foreach (Material floor in new[] { m.StoneFloor, m.PaleStoneFloor }) ApplyScanned(floor, flags ? Flagstones.Set : "monastery_stone_floor", flags ? Flagstones.Metres : 3f, 1f);
            foreach (Material wall in new[] { m.StoneWall, m.PaleStoneWall }) ApplyScanned(wall, "rock_wall_08", 3f, 1.2f);
            Tint(m.DressedStone, new Color(0.74f, 0.71f, 0.68f));
            Tint(m.PaleStoneFloor, new Color(1.18f, 1.16f, 1.12f));
            Tint(m.PaleStoneWall, new Color(1.3f, 1.26f, 1.2f));
            Tint(m.PaleDressedStone, new Color(1.12f, 1.1f, 1.06f));
            ApplyScanned(m.CatacombWall, "mossy_stone_wall", 3f, 1.3f);
            ApplyScanned(m.CatacombShaft, "mossy_stone_wall", 3f, 1.3f, ownMeasure: true);
            ApplyScanned(m.CatacombLifted, "mossy_stone_wall", 3f, 1.3f);
            UndercityStone.Lift(m.CatacombLifted, "mossy_stone_wall");
            ApplyScanned(m.CatacombFloor, "monastery_stone_floor", 3f, 1.2f);
            // Piers and ribs are of squared blocks: the flagstones, upright. (They were of rubble, which one saw on no wall that stands.)
            ApplyScanned(m.CatacombTrim, flags ? Flagstones.Set : "old_stone_wall", flags ? 3f : 2f, 1.1f);
            if (flags) Tint(m.CatacombTrim, new Color(1.08f, 1.1f, 1f));
            ApplyScanned(m.Slate, "roof_slates_02", 2.5f, 1.2f);
            ApplyScanned(m.Thatch, "thatch_roof_angled", 3f, 1.2f);
            ApplyScanned(m.Planks, "weathered_planks", 2.5f, 1f);
            // Old lime and smoke-dark oak: the scans as shot are bright enough to glare beside a torch.
            Tint(m.LimePlaster, new Color(0.6f, 0.56f, 0.5f));
            foreach (Material frame in new[] { m.FrameTimber, m.FrameTimberLevel, m.BraceTimber }) Tint(frame, new Color(0.55f, 0.48f, 0.42f));
            AssetDatabase.SaveAssets();
        }

        /// <summary>The oak of the house's timbers on something with a picture of its own, in metres, whose grain runs along u.</summary>
        internal static void Oak(Material mat, Color tint)
        {
            if (!HewnOak.Make()) return;
            ApplyScanned(mat, HewnOak.Set, 2f, 1f, quarterTurn: true, ownMeasure: true);
            Tint(mat, tint);
        }

        /// <summary>
        /// Tints the pillar's stone to the average colour of the kit wall's bricks, so free-standing
        /// pillars sit with the clad walls. (The kit's texture is an unwrapped atlas, not a tiling
        /// pattern, so it cannot be wrapped round a box itself.) Leaves the material as it is when the
        /// kit or its texture is missing.
        /// </summary>
        public static void MatchKit(Material pillar, GameObject kitWall)
        {
            if (pillar == null || kitWall == null) return;
            Renderer renderer = kitWall.GetComponentInChildren<Renderer>();
            Material source = renderer != null ? renderer.sharedMaterial : null;
            Texture albedo = source != null ? FindTexture(source, "basecolor", "maintex", "albedo") : null;
            if (albedo == null)
            {
                Debug.LogWarning("[Gravelight] Pillars keep their own colour: no kit wall texture found.");
                return;
            }
            Color tint = AverageColour(albedo);
            if (source.HasProperty("baseColorFactor")) tint *= source.GetColor("baseColorFactor");
            tint.a = 1f;
            // The stone texture is mid-grey on average; lift the tint so the product lands on the kit's colour.
            Color stone = AverageColour(pillar.GetTexture("_BaseColorMap"));
            var lift = new Color(tint.r / Mathf.Max(0.05f, stone.r), tint.g / Mathf.Max(0.05f, stone.g), tint.b / Mathf.Max(0.05f, stone.b), 1f);
            pillar.SetColor("_BaseColor", lift);
            HDMaterial.ValidateMaterial(pillar);
            EditorUtility.SetDirty(pillar);
            Debug.Log($"[Gravelight] Pillars tinted to the kit bricks' average colour {tint} (stone average {stone}, tint {lift}).");
        }

        private static Texture FindTexture(Material m, params string[] keys)
        {
            foreach (string name in m.GetTexturePropertyNames())
            {
                string lower = name.ToLowerInvariant();
                foreach (string key in keys)
                    if (lower.Contains(key) && m.GetTexture(name) != null) return m.GetTexture(name);
            }
            return null;
        }

        /// <summary>Average colour of a texture (sRGB values), read through a small render texture so it need not be readable.</summary>
        private static Color AverageColour(Texture texture)
        {
            if (texture == null) return Color.white;
            const int size = 64;
            RenderTexture rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(texture, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            read.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            read.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Color sum = Color.clear;
            Color[] pixels = read.GetPixels();
            foreach (Color c in pixels) sum += c;
            Object.DestroyImmediate(read);
            return sum / pixels.Length;
        }

        /// <summary>
        /// Loads (or creates) the audio config and fills any empty clip slot from
        /// Assets/Gravelight/Audio (made by tools/audio/gen_sfx.py).
        /// </summary>
        public static AudioConfig AudioAsset()
        {
            AudioConfig a = Step1GreyboxMenu.LoadOrCreate<AudioConfig>("AudioConfig");
            AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Gravelight/Audio/{name}.wav");
            a.Swing = a.Swing != null ? a.Swing : Clip("sword_swing");
            if (a.Footsteps == null || a.Footsteps.Length == 0)
                a.Footsteps = new[] { Clip("footstep_stone_1"), Clip("footstep_stone_2"), Clip("footstep_stone_3") };
            a.HitFlesh = a.HitFlesh != null ? a.HitFlesh : Clip("hit_flesh");
            a.BlockClang = a.BlockClang != null ? a.BlockClang : Clip("block_clang");
            AudioClip[] Three(AudioClip[] there, params string[] names) => there != null && there.Length > 0 ? there : System.Array.ConvertAll(names, name => name != null ? Clip(name) : null);
            a.ArmourStruck = Three(a.ArmourStruck, "struck_leather", "struck_mail", "struck_plate");
            a.ArmourSteps = Three(a.ArmourSteps, null, "steps_mail", "steps_plate");      // leather makes no sound
            a.ArmourPutOn = Three(a.ArmourPutOn, "dress_leather", "dress_mail", "dress_plate");
            a.HoundGrowl = a.HoundGrowl != null ? a.HoundGrowl : Clip("hound_growl");
            a.GhoulScreech = a.GhoulScreech != null ? a.GhoulScreech : Clip("ghoul_screech");
            a.BoltCast = a.BoltCast != null ? a.BoltCast : Clip("bolt_cast");
            a.Coins = a.Coins != null ? a.Coins : Clip("coins");
            a.BagRustle = a.BagRustle != null ? a.BagRustle : Clip("bag_rustle");
            a.FindShows = a.FindShows != null ? a.FindShows : Clip("find_shows");
            a.LockOpen = a.LockOpen != null ? a.LockOpen : Clip("lock_open");
            a.HubMusic = a.HubMusic != null ? a.HubMusic : Clip("Music/the_old_tower_inn_loop");
            a.TorchCrackle = a.TorchCrackle != null ? a.TorchCrackle : Clip("torch_crackle");
            a.Drip = a.Drip != null ? a.Drip : Clip("drip");
            a.Bell = a.Bell != null ? a.Bell : Clip("bell_toll");
            a.LockClick = a.LockClick != null ? a.LockClick : Clip("lock_click");
            a.PickStrain = a.PickStrain != null ? a.PickStrain : Clip("pick_strain");
            a.PickSnap = a.PickSnap != null ? a.PickSnap : Clip("pick_snap");
            a.DialTick = a.DialTick != null ? a.DialTick : Clip("dial_tick");
            a.DialClick = a.DialClick != null ? a.DialClick : Clip("dial_click");
            a.DialReset = a.DialReset != null ? a.DialReset : Clip("dial_reset");
            a.TautCord = a.TautCord != null ? a.TautCord : Clip("cord_taut");
            a.SlackCord = a.SlackCord != null ? a.SlackCord : Clip("cord_slack");
            a.Snip = a.Snip != null ? a.Snip : Clip("shears_snip");
            a.MatchLit = a.MatchLit != null ? a.MatchLit : Clip("match_lit");
            a.MatchBurns = a.MatchBurns != null ? a.MatchBurns : Clip("match_burns");
            a.Bang = a.Bang != null ? a.Bang : Clip("powder_bang");
            a.LidRises = a.LidRises != null ? a.LidRises : Clip("lid_rises");
            a.HandSlides = a.HandSlides != null ? a.HandSlides : Clip("hand_slides");
            a.PressSolid = a.PressSolid != null ? a.PressSolid : Clip("press_solid");
            a.PressGives = a.PressGives != null ? a.PressGives : Clip("press_gives");
            a.PressLoose = a.PressLoose != null ? a.PressLoose : Clip("press_loose");
            a.CatchSprings = a.CatchSprings != null ? a.CatchSprings : Clip("catch_springs");
            a.StonesSlide = a.StonesSlide != null ? a.StonesSlide : Clip("stones_slide");
            a.RuneTone = a.RuneTone != null ? a.RuneTone : Clip("rune_tone");
            a.WardBreaks = a.WardBreaks != null ? a.WardBreaks : Clip("ward_breaks");
            a.WardFlares = a.WardFlares != null ? a.WardFlares : Clip("ward_flares");
            if (a.SkullWhispers == null || a.SkullWhispers.Length == 0 || System.Array.Exists(a.SkullWhispers, w => w == null))
                a.SkullWhispers = new[] { Clip("skull_monk"), Clip("skull_knight"), Clip("skull_maiden"), Clip("skull_king") };
            a.CandleSet = a.CandleSet != null ? a.CandleSet : Clip("candle_set");
            a.FlameLeaps = a.FlameLeaps != null ? a.FlameLeaps : Clip("flame_leaps");
            a.FlameDies = a.FlameDies != null ? a.FlameDies : Clip("flame_dies");
            a.WinchTicks = a.WinchTicks != null ? a.WinchTicks : Clip("winch_ticks");
            a.WinchHauls = a.WinchHauls != null ? a.WinchHauls : Clip("winch_hauls");
            a.WinchSlips = a.WinchSlips != null ? a.WinchSlips : Clip("winch_slips");
            a.GateUp = a.GateUp != null ? a.GateUp : Clip("gate_up");
            a.BoxTurns = a.BoxTurns != null ? a.BoxTurns : Clip("box_turns");
            a.BoxSun = a.BoxSun != null ? a.BoxSun : Clip("box_sun");
            a.BoxOpens = a.BoxOpens != null ? a.BoxOpens : Clip("box_opens");
            a.JarTaken = a.JarTaken != null ? a.JarTaken : Clip("jar_taken");
            a.JarPours = a.JarPours != null ? a.JarPours : Clip("jar_pours");
            a.SealDrinks = a.SealDrinks != null ? a.SealDrinks : Clip("seal_drinks");
            a.SealBreaks = a.SealBreaks != null ? a.SealBreaks : Clip("seal_breaks");
            a.SealFumes = a.SealFumes != null ? a.SealFumes : Clip("seal_fumes");
            a.RelicHisses = a.RelicHisses != null ? a.RelicHisses : Clip("relic_hisses");
            a.RelicWakes = a.RelicWakes != null ? a.RelicWakes : Clip("relic_wakes");
            a.RelicBeats = a.RelicBeats != null ? a.RelicBeats : Clip("relic_beats");
            a.RelicWrithes = a.RelicWrithes != null ? a.RelicWrithes : Clip("relic_writhes");
            a.RelicYields = a.RelicYields != null ? a.RelicYields : Clip("relic_yields");
            a.RelicFalls = a.RelicFalls != null ? a.RelicFalls : Clip("relic_falls");
            a.PurseSwings = a.PurseSwings != null ? a.PurseSwings : Clip("purse_swings");
            a.SleeperBreathes = a.SleeperBreathes != null ? a.SleeperBreathes : Clip("sleeper_breathes");
            a.PurseCaught = a.PurseCaught != null ? a.PurseCaught : Clip("purse_caught");
            a.PurseCut = a.PurseCut != null ? a.PurseCut : Clip("purse_cut");
            a.PurseMissed = a.PurseMissed != null ? a.PurseMissed : Clip("purse_missed");
            EditorUtility.SetDirty(a);
            return a;
        }

        /// <summary>The torch flame: dark, strongly emissive amber.</summary>
        public static Material FlameMaterial(AtmosphereConfig a)
        {
            Material mat = Step1GreyboxMenu.MaterialAsset("Manor_Flame", new Color(0.05f, 0.03f, 0.01f), 0f, 0.1f);
            Color c = new Color(1f, 0.55f, 0.18f).linear * a.FlameNits;
            mat.SetColor("_EmissiveColor", c);
            if (mat.HasProperty("_EmissiveColorLDR")) mat.SetColor("_EmissiveColorLDR", new Color(1f, 0.55f, 0.18f));
            if (mat.HasProperty("_EmissiveIntensity")) mat.SetFloat("_EmissiveIntensity", a.FlameNits);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Apply(Material mat, Surface surface, float densityScale, float normalScale)
        {
            if (mat == null) return;
            string name = surface.ToString();
            Texture2D albedo = LoadOrGenerate(surface, $"{Dir}/{name}_Albedo.png", Kind.Albedo);
            Texture2D normal = LoadOrGenerate(surface, $"{Dir}/{name}_Normal.png", Kind.Normal);
            Texture2D mask = LoadOrGenerate(surface, $"{Dir}/{name}_Mask.png", Kind.Mask);

            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseColorMap", albedo);
            mat.SetTexture("_NormalMap", normal);
            mat.SetFloat("_NormalScale", normalScale);
            mat.SetTexture("_MaskMap", mask);
            mat.SetFloat("_UVBase", 5f);   // triplanar, world space
            mat.SetFloat("_TexWorldScale", densityScale / TileMetres);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
        }

        private const string ScanDir = "Assets/Gravelight/Textures/Ceilings";
        // The city's Poly Haven sets (CC0), one folder each.
        private const string ScansDir = "Assets/Gravelight/Textures/Scans";

        /// <summary>
        /// Puts a downloaded Poly Haven set (CC0, 2K: <c>_diff</c>, <c>_nor_gl</c>, <c>_arm</c>) from
        /// Textures/Ceilings on <paramref name="mat"/>, triplanar at its real size. HDRP's mask map
        /// wants smoothness in alpha, so the AO/rough/metal map is repacked once into <c>_mask.png</c>.
        /// With <paramref name="quarterTurn"/> the set is turned 90 degrees first (into <c>_turned_*.png</c>):
        /// triplanar mapping keeps a texture's up on world up, so wood whose grain runs up the image
        /// would stand on end along a beam's sides. Leaves the material as it is when the set is missing.
        /// </summary>
        internal static void Tint(Material mat, Color colour)
        {
            if (mat == null || mat.GetTexture("_BaseColorMap") == null) return;
            mat.SetColor("_BaseColor", colour);
            HDMaterial.ValidateMaterial(mat);   // it keeps a second copy of colour and picture: left old, the next run renews it and the file has changed
            EditorUtility.SetDirty(mat);
        }

        internal static void ApplyScanned(Material mat, string set, float tileMetres, float normalScale, bool quarterTurn = false, bool ownMeasure = false)
        {
            if (mat == null) return;
            string stem = System.IO.File.Exists($"{ScanDir}/{set}_diff_2k.jpg") ? $"{ScanDir}/{set}" : $"{ScansDir}/{set}/{set}";
            Texture2D albedo, normal, mask;
            if (quarterTurn)
            {
                albedo = Turned($"{stem}_diff_2k.jpg", $"{stem}_turned_diff.png", Kind.Albedo);
                normal = Turned($"{stem}_nor_gl_2k.jpg", $"{stem}_turned_nor.png", Kind.Normal);
                mask = Turned($"{stem}_arm_2k.jpg", $"{stem}_turned_mask.png", Kind.Mask);
            }
            else
            {
                albedo = ImportScan($"{stem}_diff_2k.jpg", Kind.Albedo);
                normal = ImportScan($"{stem}_nor_gl_2k.jpg", Kind.Normal);
                mask = RepackMask($"{stem}_arm_2k.jpg", $"{stem}_mask.png");
            }
            if (albedo == null || normal == null || mask == null)
            {
                Debug.LogWarning($"[Gravelight] {mat.name} keeps its flat colour: the {set} textures are missing from {ScanDir}.");
                return;
            }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseColorMap", albedo);
            mat.SetTexture("_NormalMap", normal);
            mat.SetFloat("_NormalScale", normalScale);
            mat.SetTexture("_MaskMap", mask);
            mat.SetFloat("_UVBase", ownMeasure ? 0f : 5f);   // the mesh's own UVs, in metres; or triplanar, world space
            mat.SetFloat("_TexWorldScale", 1f / tileMetres);
            mat.SetTextureScale("_BaseColorMap", ownMeasure ? Vector2.one / tileMetres : Vector2.one);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
        }

        private static Texture2D ImportScan(string path, Kind kind, bool readable = false)
        {
            if (!File.Exists(path)) return null;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { AssetDatabase.ImportAsset(path); importer = (TextureImporter)AssetImporter.GetAtPath(path); }
            TextureImporterType type = kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type || importer.sRGBTexture != (kind == Kind.Albedo) || importer.isReadable != readable
                || importer.wrapMode != TextureWrapMode.Repeat || importer.anisoLevel != 8)
            {
                importer.textureType = type;
                importer.sRGBTexture = kind == Kind.Albedo;
                importer.isReadable = readable;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Repacks Poly Haven's ARM map (R occlusion, G roughness, B metal) as HDRP's mask (R metal, G occlusion, B detail, A smoothness).</summary>
        private static Texture2D RepackMask(string armPath, string maskPath)
        {
            if (!File.Exists(maskPath))
            {
                Texture2D arm = ImportScan(armPath, Kind.Mask, readable: true);
                if (arm == null) return null;
                Color[] src = arm.GetPixels();
                var dst = new Color[src.Length];
                for (int i = 0; i < src.Length; i++)
                    dst[i] = new Color(src[i].b, src[i].r, 1f, 1f - src[i].g);
                var tex = new Texture2D(arm.width, arm.height, TextureFormat.RGBA32, false, true);
                tex.SetPixels(dst);
                tex.Apply();
                File.WriteAllBytes(maskPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(maskPath);
            }
            return ImportScan(maskPath, Kind.Mask);
        }

        /// <summary>
        /// Writes <paramref name="source"/> turned a quarter (pixel (x, y) takes the source's (y, n-1-x)),
        /// once. A normal map's tangent vector turns with it, (x, y) to (-y, x); an ARM map is repacked
        /// as HDRP's mask on the way, as in <see cref="RepackMask"/>.
        /// </summary>
        private static Texture2D Turned(string source, string path, Kind kind)
        {
            if (!File.Exists(path))
            {
                if (!File.Exists(source)) return null;
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, kind != Kind.Albedo);
                src.LoadImage(File.ReadAllBytes(source));
                int n = src.width;
                Color[] s = src.GetPixels();
                var d = new Color[s.Length];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Color c = s[(n - 1 - x) * n + y];
                    d[y * n + x] = kind switch
                    {
                        Kind.Normal => new Color(1f - c.g, c.r, c.b, 1f),
                        Kind.Mask => new Color(c.b, c.r, 1f, 1f - c.g),
                        _ => c,
                    };
                }
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, kind != Kind.Albedo);
                tex.SetPixels(d);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }
            return ImportScan(path, kind);
        }

        private enum Kind { Albedo, Normal, Mask }

        private static Texture2D LoadOrGenerate(Surface surface, string path, Kind kind)
        {
            if (!File.Exists(path))
            {
                Maps maps = Generate(surface);
                Color[] pixels = kind == Kind.Albedo ? maps.Albedo : kind == Kind.Normal ? maps.Normal : maps.Mask;
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, kind != Kind.Albedo);
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = kind == Kind.Albedo;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private struct Maps
        {
            public Color[] Albedo, Normal, Mask;
        }

        private static Surface _cachedSurface = (Surface)(-1);
        private static Maps _cached;

        private static Maps Generate(Surface surface)
        {
            if (_cachedSurface == surface && _cached.Albedo != null) return _cached;
            var height = new float[Size * Size];
            var albedo = new Color[Size * Size];
            var mask = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x * TileMetres / Size, v = y * TileMetres / Size;
                Sample s = surface switch
                {
                    Surface.Flagstone => Flagstone(u, v),
                    Surface.Ashlar => Ashlar(u, v),
                    Surface.Plaster => Plaster(u, v),
                    _ => Wood(u, v),
                };
                int i = y * Size + x;
                height[i] = s.Height;
                albedo[i] = s.Albedo;
                // Mask: R metallic, G occlusion, B detail mask, A smoothness.
                mask[i] = new Color(0f, s.Occlusion, 1f, s.Smoothness);
            }

            var normal = new Color[Size * Size];
            float strength = surface == Surface.Wood ? 6f : surface == Surface.Plaster ? 4f : 10f;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = height[y * Size + (x + 1) % Size] - height[y * Size + (x - 1 + Size) % Size];
                float dy = height[((y + 1) % Size) * Size + x] - height[((y - 1 + Size) % Size) * Size + x];
                Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                normal[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            _cachedSurface = surface;
            _cached = new Maps { Albedo = albedo, Normal = normal, Mask = mask };
            return _cached;
        }

        private struct Sample
        {
            public float Height, Occlusion, Smoothness;
            public Color Albedo;
        }

        // Irregular flagstones: rows of 1 m with random offsets, stones 1.33 m long,
        // bevelled edges, dark mortar, and damp patches that shine.
        private static Sample Flagstone(float u, float v)
        {
            int row = Mathf.FloorToInt(v);
            float offset = Hash(row, 7) * 1.33f;
            float x = Mod(u + offset, TileMetres);
            const float w = TileMetres / 3f;
            int col = Mathf.FloorToInt(x / w);
            float lx = x - col * w, ly = v - row;
            float edge = Mathf.Min(Mathf.Min(lx, w - lx), Mathf.Min(ly, 1f - ly));
            float id = Hash(col + 31, row + 3);
            float grain = Fbm(u, v, 4, 5);
            float damp = Mathf.SmoothStep(0.55f, 0.7f, Fbm(u + 11f, v + 5f, 1, 3));
            var s = new Sample();
            if (edge < 0.035f)
            {
                s.Height = 0.1f * grain;
                s.Albedo = new Color(0.12f, 0.115f, 0.11f) * (0.8f + 0.4f * grain);
                s.Occlusion = 0.55f;
                s.Smoothness = 0.15f + 0.4f * damp;
                return s;
            }
            float bevel = Mathf.SmoothStep(0.035f, 0.1f, edge);
            float tone = 0.82f + 0.32f * id;
            s.Height = bevel * (0.75f + 0.25f * grain) + 0.05f * Fbm(u, v, 16, 3);
            Color baseColor = Color.Lerp(new Color(0.3f, 0.3f, 0.3f), new Color(0.34f, 0.31f, 0.27f), Hash(col, row + 91));
            s.Albedo = baseColor * tone * (0.82f + 0.3f * grain) * Mathf.Lerp(1f, 0.7f, damp);
            s.Albedo.a = 1f;
            s.Occlusion = Mathf.Lerp(0.7f, 1f, bevel);
            s.Smoothness = Mathf.Lerp(0.22f, 0.78f, damp) * (0.85f + 0.15f * grain);
            return s;
        }

        // Ashlar: 1 m x 0.5 m blocks in a running bond, pitted faces, thin mortar.
        private static Sample Ashlar(float u, float v)
        {
            int row = Mathf.FloorToInt(v / 0.5f);
            float x = Mod(u + (row % 2) * 0.5f, TileMetres);
            int col = Mathf.FloorToInt(x);
            float lx = x - col, ly = v - row * 0.5f;
            float edge = Mathf.Min(Mathf.Min(lx, 1f - lx), Mathf.Min(ly, 0.5f - ly));
            float grain = Fbm(u, v, 4, 5);
            float pits = Mathf.SmoothStep(0.62f, 0.75f, Fbm(u + 3f, v + 9f, 16, 3));
            var s = new Sample();
            if (edge < 0.022f)
            {
                s.Height = 0.05f;
                s.Albedo = new Color(0.2f, 0.195f, 0.18f) * (0.8f + 0.3f * grain);
                s.Occlusion = 0.6f;
                s.Smoothness = 0.12f;
                return s;
            }
            float bevel = Mathf.SmoothStep(0.022f, 0.07f, edge);
            float tone = 0.8f + 0.35f * Hash(col + 5, row + 17);
            s.Height = bevel * (0.8f + 0.2f * grain) - 0.15f * pits;
            s.Albedo = new Color(0.4f, 0.39f, 0.36f) * tone * (0.8f + 0.3f * grain) * (1f - 0.35f * pits);
            s.Albedo.a = 1f;
            s.Occlusion = Mathf.Lerp(0.72f, 1f, bevel) * (1f - 0.3f * pits);
            s.Smoothness = 0.2f + 0.08f * grain;
            return s;
        }

        // Dark old wood: 0.25 m planks running along v, wavy grain, worn gaps.
        private static Sample Wood(float u, float v)
        {
            const float w = 0.25f;
            int plank = Mathf.FloorToInt(u / w);
            float lx = u - plank * w;
            float edge = Mathf.Min(lx, w - lx);
            float id = Hash(plank, 13);
            float warp = Fbm(u * 0.5f, v * 0.08f, 2, 3);
            float rings = Mathf.Sin((u * 60f + warp * 18f + id * 10f)) * 0.5f + 0.5f;
            float knots = Mathf.SmoothStep(0.72f, 0.8f, Fbm(u + 2f, v + 7f, 8, 2));
            var s = new Sample();
            if (edge < 0.008f)
            {
                s.Height = 0f;
                s.Albedo = new Color(0.04f, 0.03f, 0.02f);
                s.Occlusion = 0.5f;
                s.Smoothness = 0.1f;
                return s;
            }
            float tone = 0.75f + 0.4f * id;
            s.Height = 0.6f + 0.15f * rings - 0.3f * knots + 0.1f * Fbm(u, v, 16, 2);
            s.Albedo = Color.Lerp(new Color(0.2f, 0.12f, 0.07f), new Color(0.3f, 0.19f, 0.1f), rings) * tone * (1f - 0.4f * knots);
            s.Albedo.a = 1f;
            s.Occlusion = 0.85f + 0.15f * rings;
            s.Smoothness = 0.28f + 0.12f * rings;
            return s;
        }

        // Old lime plaster: warm off-white, trowel ripples, smoke stains and a few hairline cracks.
        private static Sample Plaster(float u, float v)
        {
            float trowel = Fbm(u, v, 8, 4);
            float smoke = Mathf.SmoothStep(0.45f, 0.75f, Fbm(u + 21f, v + 13f, 2, 3));
            float crackField = Mathf.Abs(Fbm(u + 5f, v + 31f, 4, 4) - 0.5f);
            float crack = 1f - Mathf.SmoothStep(0.004f, 0.012f, crackField);
            crack *= Mathf.SmoothStep(0.55f, 0.7f, Fbm(u + 41f, v + 3f, 2, 2));   // only in some patches
            var s = new Sample();
            s.Height = 0.5f + 0.25f * trowel - 0.4f * crack;
            Color baseColor = new Color(0.62f, 0.58f, 0.5f) * (0.9f + 0.15f * trowel);
            s.Albedo = Color.Lerp(baseColor, new Color(0.3f, 0.27f, 0.23f), smoke * 0.55f) * (1f - 0.45f * crack);
            s.Albedo.a = 1f;
            s.Occlusion = 1f - 0.4f * crack;
            s.Smoothness = 0.12f + 0.06f * trowel;
            return s;
        }

        private static float Mod(float a, float m) => a - m * Mathf.Floor(a / m);

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        // Value noise that repeats every TileMetres (lattice wraps at period cells).
        private static float Noise(float u, float v, int cellsPerTile)
        {
            float x = u / TileMetres * cellsPerTile, y = v / TileMetres * cellsPerTile;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int p = cellsPerTile;
            int ax = ((x0 % p) + p) % p, bx = (ax + 1) % p, ay = ((y0 % p) + p) % p, by = (ay + 1) % p;
            float a = Hash(ax, ay + 1000 * p), b = Hash(bx, ay + 1000 * p);
            float c = Hash(ax, by + 1000 * p), d = Hash(bx, by + 1000 * p);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Fbm(float u, float v, int baseCells, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int cells = baseCells;
            for (int o = 0; o < octaves; o++)
            {
                sum += Noise(u, v, cells) * amp;
                norm += amp;
                amp *= 0.5f;
                cells *= 2;
            }
            return sum / norm;
        }
    }
}

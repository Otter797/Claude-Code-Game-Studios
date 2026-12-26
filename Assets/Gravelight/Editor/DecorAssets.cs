using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Build step 35: writes the decor catalogue (which model each furniture id uses and how big it
    /// stands), the runtime effect library (smoke, fire, caltrops) and hands the loot props their
    /// models. Models that are not in the project are left out, so their spots stay empty.
    /// </summary>
    internal static class DecorAssets
    {
        private const string Sf = "Assets/Gravelight/Models/Decor/";
        private const string Ph = "Assets/Gravelight/Models/DecorPH/";
        private const string Vfx = "Assets/Gravelight/Textures/Vfx/";
        private const ModelFit.Measure H = ModelFit.Measure.Height;
        private const ModelFit.Measure L = ModelFit.Measure.LongestHorizontal;
        private const ModelFit.Measure Any = ModelFit.Measure.Longest;
        // The piles' books are old tomes: a fifth larger than the model's (a 28 cm cover).
        private const float BookPileScale = 1.2f;
        // How much of the brick pile's height is its scanned ground: set under the floor wherever the pile is used.
        private const float BricksGround = 0.3f;
        // The stone heap against a wall: how wide, and how much of its depth is set into the wall so its back stones touch it.
        private const float HeapWidth = 1.1f, HeapInset = 0.12f;

        private static GameObject SfModel(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Sf + name + ".glb");

        private static GameObject PhModel(string name, string res = "1k") => AssetDatabase.LoadAssetAtPath<GameObject>($"{Ph}{name}/{name}_{res}.gltf");

        /// <summary>Writes the catalogue and puts it on <paramref name="props"/>.</summary>
        public static void FillCatalog(PropModels props)
        {
            if (props == null) return;
            DecorCatalog catalog = Step1GreyboxMenu.LoadOrCreate<DecorCatalog>("DecorCatalog");
            var list = new List<DecorEntry>();
            void Add(string id, GameObject model, ModelFit.Measure measure, float size, bool solid = false, string part = null, float yaw = 0f, Vector3 tilt = default,
                float sink = 0f, float underfoot = 0f)
            {
                if (model == null) return;
                list.Add(new DecorEntry { Id = id, Model = model, Part = part ?? "", Measure = measure, Size = size, Yaw = yaw, Tilt = tilt, Solid = solid, Sink = sink, Underfoot = underfoot });
            }

            // Poly Haven (CC0)
            Add("table_long", PhModel("painted_wooden_table"), H, 0.85f, true);
            Add("kitchen_table", PhModel("WoodenTable_03"), H, 0.85f, true);
            Add("counting_table", PhModel("WoodenTable_01"), H, 0.7f, true);
            Add("chair_plain", PhModel("painted_wooden_chair_01"), H, 0.96f, true);
            Add("bench", PhModel("painted_wooden_bench"), H, 0.89f, true);
            Add("stool", PhModel("painted_wooden_stool"), H, 0.5f, true);
            Add("shelves", PhModel("painted_wooden_shelves"), H, 1.3f, true);
            Add("nightstand", PhModel("painted_wooden_nightstand"), H, 0.62f, true);
            Add("cabinet", PhModel("painted_wooden_cabinet"), H, 1.18f, true);
            Add("cabinet_tall", PhModel("painted_wooden_cabinet_02"), H, 2.2f, true);
            Add("gothic_cabinet", PhModel("GothicCabinet_01"), H, 2.2f, true);
            Add("gothic_bed", PhModel("GothicBed_01"), H, 1.53f, true);
            Add("bookshelf_worn", PhModel("wooden_bookshelf_worn"), H, 2.1f, true, null, 180f);
            Add("frame_fancy", PhModel("fancy_picture_frame_01"), H, 0.9f);
            Add("frame_tall", PhModel("hanging_picture_frame_01"), H, 1.2f);
            Add("frame_wide", PhModel("hanging_picture_frame_02"), H, 0.8f);
            Add("bust", PhModel("marble_bust_01"), H, 0.6f);
            Add("statue", PhModel("gothic_statue"), H, 1.9f, true);
            Add("brass_pot", PhModel("brass_pot_01"), H, 0.26f);
            Add("brass_pan", PhModel("brass_pan_01"), Any, 0.42f);
            Add("ceramic_pot", PhModel("ceramic_pot"), H, 0.3f);
            Add("jug", SfModel("tavern_props"), H, 0.3f, false, "#7");   // jug_01 is painted china with tulips
            Add("goblets", PhModel("brass_goblets"), H, 0.2f);
            Add("bucket_tall", PhModel("wooden_bucket_01"), H, 0.42f, true);
            Add("bucket_wide", PhModel("wooden_bucket_02"), H, 0.32f, true);
            // A broom does not stand on its bristles: one leans (its spot needs a wall 0.2 m behind it), the other lies on the floor.
            Add("broom", PhModel("wooden_broom"), H, 1.42f, tilt: new Vector3(-14f, 0f, 0f));
            Add("broom_lying", PhModel("wooden_broom"), L, 1.45f, tilt: new Vector3(90f, 0f, 0f));
            Add("wine_barrel", PhModel("wine_barrel_01"), H, 1.0f, true);
            Add("barrel_old", PhModel("wine_barrel_01"), H, 0.9f, true);   // Barrel_01 is a modern oil drum
            Add("crate_long", PhModel("wooden_crate_02"), H, 0.46f, true);
            Add("manhole", PhModel("water_manhole_cover"), L, 0.8f);
            Add("war_hammer_flat", PhModel("ornate_war_hammer", "2k"), Any, 0.7f, false, null, 0f, new Vector3(90f, 0f, 0f));
            // Poly Haven (CC0), added 2026-12-14 to fill the rooms out.
            Add("treasure_chest", PhModel("treasure_chest"), L, 0.9f, true);
            Add("crate", PhModel("wooden_crate_01"), H, 0.6f, true);
            Add("lantern_wood", PhModel("wooden_lantern_01"), H, 0.42f);
            Add(CandleFlames.Lantern, CandleFlames.Build(CandleFlames.Lantern), H, 0.42f);
            Add("candlestick_wood", PhModel("wooden_candlestick"), H, 0.3f);
            Add("candleholders", PhModel("brass_candleholders"), H, 0.84f);   // three of them; the tallest stands so high as modelled
            Add("basket", PhModel("wicker_basket_02"), H, 0.35f);
            Add("bowl_a", PhModel("wooden_bowl_01"), L, 0.22f);
            Add("bowl_b", PhModel("wooden_bowl_02"), L, 0.26f);
            Add("plate_carved", PhModel("carved_wooden_plate"), L, 0.3f);
            Add("spoon", PhModel("wooden_spoon"), L, 0.28f);
            Add("cutting_board", PhModel("wooden_cutting_board"), L, 0.4f);
            Add("vase_antique", PhModel("antique_ceramic_vase_01"), H, 0.45f);
            // Axes are modelled with their handles upright and their edges to the front: these are laid on their sides. (The
            // "hatchet" of the same makers is a camper's, black steel with orange grips: a short axe is laid down for it.)
            var onItsSide = new Vector3(0f, 0f, 90f);
            Add("hatchet", PhModel("wooden_axe"), Any, 0.5f, tilt: onItsSide);
            Add("axe_wood", PhModel("wooden_axe"), Any, 0.8f, tilt: onItsSide);
            Add("axe_old", PhModel("wooden_axe_03"), Any, 0.75f, tilt: onItsSide);
            // The yard's block, and the axe struck into it: the edge down in the wood, the handle up at a slant.
            Add(ChoppingBlock.Id, ChoppingBlock.Build(), H, ChoppingBlock.Height, true);
            Add("axe_struck", PhModel("wooden_axe"), Any, 0.68f, tilt: new Vector3(120f, 0f, 0f), sink: 0.065f);
            Add("spinning_wheel", PhModel("spinning_wheel_01"), H, 1.0f, true);
            Add("stool_rough", PhModel("wooden_stool_02"), H, 0.48f, true);
            Add("stool_folding", PhModel("folding_wooden_stool"), H, 0.45f, true);
            Add("chair_wood", PhModel("WoodenChair_01"), H, 1.5f, true);   // high backs, both of these: lower, their seats were a child's
            Add("drawers_old", PhModel("vintage_wooden_drawer_01"), H, 0.85f, true);
            Add("gothic_table", PhModel("gothic_coffee_table"), H, 0.5f, true);
            Add("mirror", PhModel("ornate_mirror_01"), H, 1.1f);
            Add("frame_small", PhModel("hanging_picture_frame_03"), H, 0.6f);
            Add("horse_statue", PhModel("horse_statue_01"), H, 0.45f);
            // The rock set's stones heaped up (see StoneHeap). Its stones are bedded under its own floor, so it is sunk by that much.
            GameObject stoneHeap = StoneHeap.Build();
            Add(StoneHeap.Id, stoneHeap, L, 1.2f, true, sink: StoneHeap.Buried(stoneHeap));
            // As modelled each rock set is a row of rocks to pick from: placed whole it reads as rocks laid out on a
            // counter. Its rocks are scattered instead (see StoneHeap), bedded like the heap's; the set itself stands in
            // only if the scatter cannot be made.
            GameObject looseA = StoneHeap.Build(StoneHeap.LooseA), looseB = StoneHeap.Build(StoneHeap.LooseB);
            Add(StoneHeap.LooseA, looseA != null ? looseA : PhModel("rock_moss_set_01"), L, 1.4f, true, sink: StoneHeap.Buried(looseA));
            Add(StoneHeap.LooseB, looseB != null ? looseB : PhModel("rock_moss_set_02"), L, 1.4f, true, sink: StoneHeap.Buried(looseB));
            Add("stone", PhModel("stone_01"), L, 0.9f, true);
            Add("boulder", PhModel("boulder_01"), L, 1.6f, true);
            Add("tree_stump", PhModel("tree_stump_01"), L, 0.9f, true);   // it brings a square of forest floor along: no map has it on paving now
            Add("iron_gate", PhModel("large_iron_gate"), H, 3.0f, true);
            Add("street_rat", PhModel("street_rat"), L, 0.3f);

            // Sketchfab (CC-BY 4.0)
            Add("armour", ArmourPose.Build() ?? SfModel("armour"), H, 1.85f, true, null, 90f);   // the file faces -X (playtest 2026-12-13: -90 showed its back)
            Add("bed_plain", SfModel("bed"), L, 2.0f, true);
            Add("bed_cell", SfModel("bed"), L, 2.0f, true);   // the same after years in a gaol (stained below)
            Add("anvil", SfModel("blacksmith"), H, 0.8f, true, "^Anvil");
            // The set's forge and bench are modelled at about half the size of the rest of it. The chimney tops the yard's wall.
            Add("forge", SfModel("blacksmith"), H, 4.8f, true, "^Forge");
            Add("grindstone", SfModel("blacksmith"), H, 1.1f, true, "^Grindstone");
            Add("quench_trough", SfModel("blacksmith"), H, 0.5f, true, "^Quench");
            Add("workbench", SfModel("blacksmith"), H, 1.75f, true, "^Workbench");   // its top is at 0.94 m
            Add("smith_hammers", SfModel("blacksmith"), Any, 0.6f, false, "^Hammers");
            Add("bookcase_tall", SfModel("bookcases"), H, 2.1f, true, "^Victorian Bookcase Tall");
            Add("bookcase_small", SfModel("bookcases"), H, 1.3f, true, "^Victorian Bookcase Small");
            // Single books laid flat, one on another (see BookPiles). The model's shelf rows, used before, are
            // textured on their spines only and stood on a table as striped blocks.
            foreach (string id in BookPiles.Ids)
            {
                GameObject pile = BookPiles.Build(id);
                if (pile != null) Add(id, pile, H, BookPiles.Height(pile) * BookPileScale);
            }
            // A scan, lifted with the pale ground it lay on: that disc goes under the floor. Scraps of it still show and a
            // garden hose lies in the pile, so no map places it now: rubble is the stone heap (see StoneHeap).
            Add("bricks_pile", SfModel("bricks_pile"), L, 1.3f, true, sink: BricksGround);
            GameObject candelabra = CandleFlames.Build(CandleFlames.Candelabra);   // the file's flames are plain white cards
            Add("candelabra", candelabra != null ? candelabra : SfModel("candelabra"), H, 1.7f, true);
            Add("candles_a", SfModel("candles_pack"), H, 0.28f, false, "Object_3");
            Add("candles_b", SfModel("candles_pack"), H, 0.24f, false, "Object_4");
            Add(FlatCarpet.Id, FlatCarpet.Build() ?? SfModel("carpet"), L, FlatCarpet.Length, underfoot: FlatCarpet.Surface);
            Add("cauldron", SfModel("cauldron"), H, 0.7f, true);
            Add("chair_medieval", SfModel("chair"), H, 1.4f, true);
            Add("chandelier", SfModel("chandelier"), H, 1.2f);
            Add(StoneAltar.Id, StoneAltar.Build(), L, StoneAltar.Length, true);
            Add("fireplace", SfModel("fireplace"), H, 2.4f, true);
            // The file stands two coffins on end: keep one and lay it on its back.
            Add("coffin", SfModel("coffins"), L, 2.2f, true, "coffin1", 0f, new Vector3(-90f, 0f, 0f));
            Add("coin_pile", SfModel("coin_pile"), L, 0.55f);
            Add("crystal_ball", SfModel("crystal_ball"), H, 0.32f);
            Add("wall_alcove", SfModel("dungeon_props"), H, 2.1f, false, "^Alcove");
            Add("gravestone_a", SfModel("gravestones"), H, 1.1f, true, "grave_stone_01");
            Add("gravestone_b", SfModel("gravestones"), H, 1.0f, true, "grave_stone_02");
            Add("gravestone_c", SfModel("gravestones"), H, 1.5f, true, "grave_stone_03");
            Add("gravestone_d", SfModel("gravestones"), H, 0.9f, true, "grave_stone_04");
            Add("gravestone_e", SfModel("gravestones"), H, 1.7f, true, "grave_stone_05");
            Add("iron_chest", SfModel("iron_chest"), L, 1.1f, true);
            Add("lectern", SfModel("lectern"), H, 1.4f, true);
            Add("ornate_box", SfModel("ornate_container"), L, 0.3f);
            Add("pedestal", SfModel("pedestal"), H, 1.0f, true, "#0");
            Add("pew", SfModel("pew"), H, 1.05f, true, null, 180f);   // the file faces -Z; it seats three
            Add("rat", SfModel("rat"), Any, 0.34f);
            Add("sack", SfModel("sack"), L, 0.8f, true);
            // The file is three tombs in a row (see StoneTombs): fitted to the length of one, the whole row stood knee-high.
            foreach (string id in StoneTombs.Ids) Add(id, StoneTombs.Build(id), L, 2.1f, true, null, 90f);   // their long side to the front
            GameObject candleStand = CandleFlames.Build(CandleFlames.CandleStand);   // the file's candles have no flames
            Add("candlestand", candleStand != null ? candleStand : SfModel("study_props"), H, 1.63f, true, candleStand != null ? null : "#2");
            Add("globe", SfModel("study_props"), H, 0.5f, false, "#5");
            Add("scales", SfModel("study_props"), H, 0.38f, false, "#4");
            GameObject hourglass = Glassware.Hourglass();   // the set's own has bulbs of black marble
            Add("hourglass", hourglass != null ? hourglass : SfModel("study_props"), H, 0.24f, false, hourglass != null ? null : "#0");
            Add("tavern_mug", SfModel("tavern_props"), H, 0.15f, false, "#8");   // #7 is the jug
            Add("tavern_plate", SfModel("tavern_props"), Any, 0.26f, false, "#9");
            Add("tavern_bottle", SfModel("tavern_props"), H, 0.28f, false, "#17");
            Add("throne", SfModel("throne"), H, 1.8f, true, null, 90f);    // the file faces -X
            Add("war_banner", SfModel("war_banner"), H, 3.2f, true, null, 180f);   // the file's painted side is -Z
            Add("wardrobe", SfModel("wardrobe"), H, 2.0f, true);
            Add("wash_tub", SfModel("wash_tub"), L, 1.0f, true);
            Add("weapon_rack", SfModel("weapon_rack"), H, 2.2f, true, null, -90f);   // the file faces +X
            Add("web_a", SfModel("webs"), Any, 1.3f, false, "Web1");
            Add("web_b", SfModel("webs"), Any, 1.3f, false, "Web2");
            Add("web_c", SfModel("webs"), Any, 1.3f, false, "Web6");
            Add("writing_desk", SfModel("writing_desk"), L, 1.8f, true);   // smaller, there was no room under it for knees

            // Made here, each at the size it was drawn: oak for tables and benches, candles that burn, firewood, and what bears
            // the arms of the house.
            void Made(string id, GameObject model, bool solid) => Add(id, model, H, MadeModel.Tall(model), solid);
            foreach (string id in OakFurniture.Ids) Made(id, OakFurniture.Build(id), true);
            foreach (string id in Candles.Ids) Made(id, Candles.Build(id), false);
            foreach (string id in WallCloth.Ids) Made(id, WallCloth.Build(id), false);
            foreach (string id in HouseShield.Ids) Made(id, HouseShield.Build(id), false);
            Made(Firewood.Id, Firewood.Build(), true);
            // And what belongs under the city: bones stacked in the bays, a cell of the old prison, drains and a basin, the smugglers' wine.
            Made(BoneWall.Wall, BoneWall.Build(BoneWall.Wall), true);
            Made(BoneWall.Loose, BoneWall.Build(BoneWall.Loose), false);
            Made(CellCage.Id, CellCage.Build(), true);
            foreach (string id in WaterWorks.Ids) Made(id, WaterWorks.Build(id), true);
            Made(CaskRack.Id, CaskRack.Build(), true);

            // Picture frames whose pane of glass draws as a black slab get clear glass; the one whose
            // canvas is the maker's blank placeholder card gets a painting (a cut of Poly Haven's CC0 landscape).
            void Swap(string id, string named, Material material)
            {
                int i = list.FindIndex(x => x.Id == id);
                if (i < 0 || material == null) return;
                DecorEntry entry = list[i];
                var swaps = new List<MaterialSwap>(entry.Swaps ?? new MaterialSwap[0]) { new MaterialSwap { Named = named, With = material } };
                entry.Swaps = swaps.ToArray();
                list[i] = entry;
            }
            // The mirror's own maps leave blocks in its reflection: MirrorGlass makes it a clean pane.
            Swap("mirror", "ornate_mirror_01", MirrorGlass.Build());
            // Black, so that it gives back no light but its shine: white, a pane hung beside a torch laid a mist over its painting.
            Material glass = Glassware.Glass("Glass_Clear", null, new Color(0f, 0f, 0f, 0.03f), 0.92f);
            foreach (string id in new[] { "frame_tall", "frame_wide", "frame_small" }) Swap(id, "_glass", glass);
            // The tall frame's canvas uses u 0.165..0.835, v 0.002..0.998 of its picture; the landscape fills
            // u 0.032..0.969, v 0.18..0.875 of its own. Cut: the left of it, the house among the trees.
            const string landscape = Ph + "fancy_picture_frame_01/textures/fancy_picture_frame_01_canvas_diff_1k.jpg";
            Swap("frame_tall", "_artwork", Painting("Painting_House", landscape,
                new Rect(0.165f, 0.002f, 0.67f, 0.996f), new Rect(0.06f, 0.18f, 0.469f, 0.695f)));
            // The wide frame came with a picture of a palace of a later age and the small one with a castle of
            // another land: both get cuts of the same landscape. Wide (canvas 0.605 x 0.354 m): the road over the
            // hill, right of the house. Small (0.256 x 0.354 m): the two walkers on the bridge.
            // This one hangs nearest to the torches, and its sky burned white in them: it is brown with old varnish and soot.
            Swap("frame_wide", "_artwork", Painting("Painting_Hill", landscape,
                new Rect(0.007f, 0.199f, 0.986f, 0.578f), new Rect(0.40f, 0.33f, 0.569f, 0.333f), new Color(0.6f, 0.54f, 0.46f)));
            Swap("frame_small", "_artwork", Painting("Painting_Bridge", landscape,
                new Rect(0.144f, 0.003f, 0.713f, 0.991f), new Rect(0.38f, 0.292f, 0.30f, 0.415f)));
            // The wide frame is painted white, like a frame of today: stained dark instead. Listed last: its
            // name is also the start of its glass's and its picture's, which the swaps above have taken.
            Swap("frame_wide", "hanging_picture_frame_02", Stained("Frame_DarkWood", PhModel("hanging_picture_frame_02"),
                "hanging_picture_frame_02", new Color(0.36f, 0.23f, 0.13f)));
            // The plain chair is painted a clean white, the one piece of the painted set with no wear to it:
            // by torchlight it shone like a chair of today. Stained an oak brown, its paint's grain kept.
            Swap("chair_plain", "painted_wooden_chair_01", Stained("Chair_OakStain", PhModel("painted_wooden_chair_01"),
                "painted_wooden_chair_01", new Color(0.42f, 0.29f, 0.18f)));
            // So are the rest of the set's pale pieces: the stool and the cabinet were white too, and the great hall's long table
            // a pale blue. (The blue takes a stronger brown to cover it: a stain can only darken what is there.)
            Swap("stool", "painted_wooden_stool", Stained("Stool_OakStain", PhModel("painted_wooden_stool"), "painted_wooden_stool", new Color(0.5f, 0.35f, 0.22f)));
            Swap("cabinet", "painted_wooden_cabinet", Stained("Cabinet_OakStain", PhModel("painted_wooden_cabinet"), "painted_wooden_cabinet", new Color(0.5f, 0.35f, 0.22f)));
            Swap("table_long", "painted_wooden_table", Stained("Table_OakStain", PhModel("painted_wooden_table"), "painted_wooden_table", new Color(1.15f, 0.72f, 0.44f)));

            foreach (MaterialSwap worn in TrueColours.Spears(SfModel("weapon_rack"))) Swap("weapon_rack", worn.Named, worn.With);
            // Its frame is of new pine, as yellow as butter beside the house's oak.
            Swap("weapon_rack", "standardSurface4SG", Stained("Rack_OakStain", SfModel("weapon_rack"), "standardSurface4SG", new Color(0.42f, 0.34f, 0.28f)));

            // The lantern's panes came painted black, with its candle hidden behind them.
            Swap("bed_cell", "material", Stained("Bed_Grime", SfModel("bed"), "material", new Color(0.46f, 0.37f, 0.3f)));
            foreach (string lantern in new[] { "lantern_wood", CandleFlames.Lantern }) Swap(lantern, "_glass", Glassware.LanternPanes());

            // Materials their makers marked see-through though nothing they show is clear, or only their torn edges are:
            // a copy of each that is drawn solid, or cut out by its picture.
            Material Of(string id, string named) => ModelMaterials.Named(list.Find(x => x.Id == id).Model, named);
            foreach ((string id, string named) in ModelMaterials.DecorDrawnSolid)
                Swap(id, named, ModelMaterials.Solid(Of(id, named), $"{DecorMaterials}/{named}_Solid.mat"));
            foreach ((string id, string named) in ModelMaterials.DecorPaintedOnBlack)
                Swap(id, named, ModelMaterials.OffBlack(Of(id, named), $"{DecorMaterials}/{named}_Clear.mat", $"{MadeModel.Folder}/{named}.png"));
            foreach ((string id, string named, float cut) in ModelMaterials.DecorCutOut)
                Swap(id, named, ModelMaterials.CutOut(Of(id, named), $"{DecorMaterials}/{named}_Cut.mat", cut));

            // Flames and embers that shine, and that light the room around them (what they give here is about three times
            // what such candles would: the manor's torches are stronger than real ones by more than that).
            var night = AssetDatabase.LoadAssetAtPath<AtmosphereConfig>("Assets/Gravelight/Config/AtmosphereConfig.asset");
            float white = night != null ? night.WhiteNits : 1f;
            foreach ((string id, string named, float whites) in ModelMaterials.DecorAglow)
            {
                int i = list.FindIndex(x => x.Id == id);
                if (i < 0) continue;
                Material made = System.Array.Find(list[i].Swaps ?? new MaterialSwap[0], s => s.Named == named).With;
                if (made != null) ModelMaterials.Kindle(made, white * whites);   // copied afresh from the model above
                else Swap(id, named, ModelMaterials.Aglow(Of(id, named), $"{DecorMaterials}/{named}_Lit.mat", white * whites));
            }
            void Fire(string id, Vector3 at, float lumens, float range, float ownLumens, Color colour)
            {
                int i = list.FindIndex(x => x.Id == id);
                if (i < 0) return;
                DecorEntry entry = list[i];
                entry.Fire = new DecorFire { At = at, Lumens = lumens, Range = range, OwnLumens = ownLumens, Color = colour };
                list[i] = entry;
            }
            var candlelight = new Color(1f, 0.72f, 0.45f);
            Fire("candelabra", new Vector3(0.5f, 0.86f, 0.5f), 420f, 5f, 24f, candlelight);
            Fire("chandelier", new Vector3(0.5f, 0.42f, 0.5f), 420f, 6f, 24f, candlelight);
            Fire("candlestand", new Vector3(0.5f, 1f, 0.5f), 180f, 4f, 10f, candlelight);
            Fire("candleholders", new Vector3(0.62f, 0.95f, 0.45f), 360f, 4f, 16f, candlelight);
            Fire(Candles.Stick, new Vector3(0.5f, 0.95f, 0.5f), 100f, 3f, 3f, candlelight);
            Fire(Candles.Cluster, new Vector3(0.5f, 1f, 0.5f), 200f, 3.5f, 8f, candlelight);
            Fire(CandleFlames.Lantern, new Vector3(0.5f, 1.35f, 0.5f), 500f, 4.5f, 10f, candlelight);   // over it: from inside, its light would burn what it stands on white
            Fire("forge", new Vector3(0.5f, 0.16f, 1.05f), 700f, 5f, 90f, new Color(1f, 0.42f, 0.14f));

            catalog.Entries = list.ToArray();
            catalog.Water = WaterWorks.Puddles();
            EditorUtility.SetDirty(catalog);
            props.Decor = catalog;
            EditorUtility.SetDirty(props);
        }

        /// <summary>Gives the loot interactions their prop models (empty slots only).</summary>
        public static void FillLoot(LootConfig l)
        {
            if (l == null) return;
            l.BookshelfModel = l.BookshelfModel != null ? l.BookshelfModel : SfModel("bookcases");
            l.PortraitModel = l.PortraitModel != null ? l.PortraitModel : PhModel("fancy_picture_frame_01");
            l.TapestryModel = l.TapestryModel != null ? l.TapestryModel : SfModel("carpet");
            // Loose stones are the made heap. (The brick scan stood in for it: a heap of pale bricks on its own patch of ground.)
            GameObject heap = StoneHeap.Build();
            if (heap != null && (l.LooseStonesModel == null || l.LooseStonesModel == SfModel("bricks_pile")))
            {
                l.LooseStonesModel = heap;
                l.LooseStonesWidth = HeapWidth;
                l.LooseStonesInset = HeapInset;
            }
            if (heap != null && l.LooseStonesModel == heap) l.LooseStonesSink = StoneHeap.Buried(heap);   // follows the heap when it is remade
            l.CacheStone = l.CacheStone != null ? l.CacheStone : StoneAltar.Stone();
            l.PedestalModel = l.PedestalModel != null ? l.PedestalModel : SfModel("pedestal");
            // The puzzle box and the coffer are made from models that do not open: one stood open for good, the other was shut for good.
            GameObject box = PuzzleBox.Build(), coffer = TrapCoffer.Build();
            if (box != null && (l.PuzzleBoxModel == null || l.PuzzleBoxModel == SfModel("ornate_container")))
            {
                l.PuzzleBoxModel = box;
                l.PuzzleBoxSize = PuzzleBox.Wide;   // of the bowl: it was that of bowl and lid side by side
            }
            if (coffer != null && (l.TrapChestModel == null || l.TrapChestModel == SfModel("old_chest"))) l.TrapChestModel = coffer;
            l.PuzzleBoxModel = l.PuzzleBoxModel != null ? l.PuzzleBoxModel : SfModel("ornate_container");
            l.ShrineTableModel = l.ShrineTableModel != null ? l.ShrineTableModel : SfModel("sacrifice_table");
            l.RelicAltarModel = l.RelicAltarModel != null ? l.RelicAltarModel : SfModel("roman_altar");
            l.TrapChestModel = l.TrapChestModel != null ? l.TrapChestModel : SfModel("old_chest");
            if (l.SafeModel == null || l.SafeModel == ModelAssets.Safe())
            {
                l.SafeLining = SafeLining.Build(ModelAssets.Safe());
                l.SafeSwaps = TrueColours.Worn(ModelAssets.Safe());
            }
            // The altar's marble is as white as new, and its candle stands right before it: dark with age and smoke instead.
            Material marble = l.RelicAltarModel == SfModel("roman_altar") ? Stained("Altar_OldMarble", l.RelicAltarModel, "Colonna_Altar", new Color(0.78f, 0.74f, 0.68f)) : null;
            l.RelicAltarSwaps = marble != null ? new[] { new MaterialSwap { Named = "Colonna_Altar", With = marble } } : new MaterialSwap[0];
            l.TrapCordModel = TrapCord.Build();
            l.CluePaper = CluePaper.Build();
            l.WinchModel = l.WinchModel != null ? l.WinchModel : SfModel("winch");
            l.VaultDoorModel = l.VaultDoorModel != null ? l.VaultDoorModel : PhModel("large_castle_door");
            l.RelicIdolModel = l.RelicIdolModel != null ? l.RelicIdolModel : AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravelight/Models/Items/cursed_relic.glb");
            if (l.ShrineTableParts == "Table_low,Bone,Jaw") l.ShrineTableParts = "Table_low,Bone,Jaw,Skull";   // the table's own skulls rest on it; loose ones hung in the air
            SigilAssets.Fill(l);
            EditorUtility.SetDirty(l);
        }

        /// <summary>Writes Resources/Fx/FxLibrary with the flipbook materials and the caltrop and bomb models.</summary>
        public static void FillFx()
        {
            const string dir = "Assets/Gravelight/Resources/Fx";
            if (!AssetDatabase.IsValidFolder("Assets/Gravelight/Resources")) AssetDatabase.CreateFolder("Assets/Gravelight", "Resources");
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Gravelight/Resources", "Fx");
            string path = dir + "/FxLibrary.asset";
            var fx = AssetDatabase.LoadAssetAtPath<FxLibrary>(path);
            if (fx == null)
            {
                fx = ScriptableObject.CreateInstance<FxLibrary>();
                AssetDatabase.CreateAsset(fx, path);
            }
            fx.Smoke = Flipbook(dir + "/Fx_Smoke.mat", Vfx + "WispySmoke01_8x8.tga", false, 0f);
            // This one of the downloaded fireballs is all licking flames; the heart of the first was a plain white disc, whatever its glow.
            fx.Fireball = Flipbook(dir + "/Fx_Fireball.mat", Vfx + "FireBall02_8x8.tga", true, 2.5f, new Color(1f, 0.8f, 0.6f));
            fx.Explosion = Flipbook(dir + "/Fx_Explosion.mat", Vfx + "Explosion00_5x5.tga", false, 0.3f);
            if (Mathf.Approximately(fx.FireballLumens, 900f)) fx.FireballLumens = 2500f;   // set when this light did not work yet
            if (Mathf.Approximately(fx.FireballSize, 4f)) fx.FireballSize = 2.4f;          // the size for the picture used before
            fx.TorchFlame = Flame(dir + "/Fx_TorchFlame.mat", FlameSheet.Torch(), TorchGlow);
            fx.CandleFlame = Flame(dir + "/Fx_CandleFlame.mat", FlameSheet.Candle(), CandleGlow);
            fx.FlameColumns = FlameSheet.Columns;
            fx.FlameRows = FlameSheet.Rows;
            fx.Glow = Glow(dir + "/Fx_Glow.mat", Vfx + "glow_soft.png");
            fx.Caltrop = fx.Caltrop != null ? fx.Caltrop : SfModel("caltrop");
            fx.Bomb = fx.Bomb != null ? fx.Bomb : SfModel("bomb");
            fx.Arrow = fx.Arrow != null ? fx.Arrow : FlightModels.Arrow();
            fx.Ice = IceShards.Build();
            fx.Frost = IceShards.Frost();
            fx.Snare = JawTrap.Build();
            fx.Splats = Splats.Build();
            fx.SplatColumns = Splats.Columns;
            EditorUtility.SetDirty(fx);
        }

        private const string DecorMaterials = "Assets/Gravelight/Materials/Decor";

        private static Material LitMaterial(string name)
        {
            Shader lit = Shader.Find("HDRP/Lit");
            if (lit == null) return null;
            if (!AssetDatabase.IsValidFolder(DecorMaterials)) AssetDatabase.CreateFolder("Assets/Gravelight/Materials", "Decor");
            string path = $"{DecorMaterials}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            return mat;
        }

        // A matt picture: the part "cut" of the texture at "texturePath", shown on a canvas whose own mapping covers "canvas" (both in 0..1 of the picture, from its bottom left).
        private static Material Painting(string name, string texturePath, Rect canvas, Rect cut, Color? varnish = null)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            Material mat = texture != null ? LitMaterial(name) : null;
            if (mat == null) return null;
            var scale = new Vector2(cut.width / canvas.width, cut.height / canvas.height);
            mat.SetTexture("_BaseColorMap", texture);
            mat.SetTextureScale("_BaseColorMap", scale);
            mat.SetTextureOffset("_BaseColorMap", new Vector2(cut.x - canvas.x * scale.x, cut.y - canvas.y * scale.y));
            mat.SetColor("_BaseColor", varnish ?? Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.2f);
            mat.SetFloat("_DoubleSidedEnable", 1f);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // A copy of the material called "named" in "model" with another base colour (a glTF material's colour
        // multiplies its picture: white paint times brown is stained wood, grain and all).
        private static Material Stained(string name, GameObject model, string named, Color colour)
        {
            string modelPath = model != null ? AssetDatabase.GetAssetPath(model) : null;
            if (string.IsNullOrEmpty(modelPath)) return null;
            Material source = null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                if (o is Material m && m.name == named) { source = m; break; }
            if (source == null || !source.HasProperty("baseColorFactor")) return null;
            if (!AssetDatabase.IsValidFolder(DecorMaterials)) AssetDatabase.CreateFolder("Assets/Gravelight/Materials", "Decor");
            string path = $"{DecorMaterials}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(source);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = source.shader;
            mat.CopyPropertiesFromMaterial(source);
            mat.SetColor("baseColorFactor", colour);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// How bright a soft round glow is at <paramref name="r"/> (0 = its middle, 1 = its rim): a bright
        /// core that fades and is gone by the rim, so the picture's square edge never shows.
        /// </summary>
        public static float GlowAt(float r)
        {
            const float core = 0.45f, fadeFrom = 0.7f;
            if (r >= 1f) return 0f;
            float bell = Mathf.Exp(-(r / core) * (r / core));
            return bell * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeFrom, 1f, r)));
        }

        // The soft glow as an additive material: its picture is made here (white on black, so the black adds
        // nothing) and lit through the emissive colour, which each renderer sets to its own.
        private static Material Glow(string path, string texturePath)
        {
            if (!System.IO.File.Exists(texturePath))
            {
                const int size = 128;
                var made = new Texture2D(size, size, TextureFormat.RGB24, false);
                var texels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float r = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                        byte v = (byte)Mathf.RoundToInt(255f * Mathf.LinearToGammaSpace(GlowAt(r)));   // stored as a colour picture is
                        texels[y * size + x] = new Color32(v, v, v, 255);
                    }
                made.SetPixels32(texels);
                System.IO.File.WriteAllBytes(texturePath, made.EncodeToPNG());
                Object.DestroyImmediate(made);
                AssetDatabase.ImportAsset(texturePath);
            }
            Material mat = Flipbook(path, texturePath, true, 1f);
            if (mat == null) return null;
            mat.SetColor("_UnlitColor", Color.black);   // all its light is the emissive colour, which no exposure dims
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// How much brighter than white the hottest of a torch's and of a candle's flame is. Much brighter and all of it is one
        /// white blot; much less and it is lost against the wall it lights. The little flames of a candle stand are seen from
        /// across a room, a few dots of the screen each, and take more.
        /// </summary>
        internal const float TorchGlow = 4f, CandleGlow = 3.4f, StandGlow = 8f;

        // A flame's picture as a material. It covers what is behind it (added on, it would not show on a wall its own light has
        // made white) and is drawn before the other see-through things, so a lantern's glass is always in front of the flame in it.
        internal static Material Flame(string path, string texturePath, float glow)
        {
            Material mat = Flipbook(path, texturePath, false, glow);
            if (mat == null) return null;
            mat.SetFloat("_TransparentSortPriority", -1f);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // An HDRP Unlit transparent material showing a flipbook sheet; additive for fire on black.
        private static Material Flipbook(string path, string texturePath, bool additive, float glow, Color? tint = null)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) return null;
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer != null && (importer.wrapMode != TextureWrapMode.Clamp || !importer.alphaIsTransparency == !additive))
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = !additive;
                importer.SaveAndReimport();
            }
            Shader unlit = Shader.Find("HDRP/Unlit");
            if (unlit == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(unlit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = unlit;
            mat.SetTexture("_UnlitColorMap", texture);
            Color color = tint ?? Color.white;
            mat.SetColor("_UnlitColor", color);
            mat.SetFloat("_SurfaceType", 1f);
            mat.SetFloat("_BlendMode", additive ? 1f : 0f);
            mat.SetFloat("_DoubleSidedEnable", 1f);
            if (glow > 0f)
            {
                mat.SetTexture("_EmissiveColorMap", texture);
                mat.SetColor("_EmissiveColor", color.linear * glow);   // the colour of a glow is taken as it is
                mat.SetFloat("_EmissiveExposureWeight", 0f);
            }
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

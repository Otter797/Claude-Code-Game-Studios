using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Raid;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Builds the greybox Ashford Manor from a <see cref="ManorConfig"/>: one floor slab, walls
    /// generated from the room rects with gaps for doors and exits, pillars, moonlight, the
    /// fighter, bandit groups that path through doors, chests, four candidate exits and the
    /// raid loop. Works in edit mode (the editor menu saves it as a scene) and in play mode (tests).
    /// <example><code>
    /// ArenaRefs refs = ManorBuilder.Build(configs, materials);   // configs.Manor must be set
    /// </code></example>
    /// </summary>
    public static class ManorBuilder
    {
        private const float Epsilon = 0.01f;

        /// <summary>A straight run of wall on one line (x = const when AlongZ, else z = const).</summary>
        public struct WallSegment
        {
            public bool AlongZ;
            public float Line;
            public float From;
            public float To;
            /// <summary>Extend this end by half the wall thickness (a corner, not a door edge).</summary>
            public bool ExtendFrom;
            public bool ExtendTo;
        }

        /// <summary>Builds the whole manor under a new root object.</summary>
        public static ArenaRefs Build(ArenaConfigs c, ArenaMaterials m)
        {
            ManorConfig layout = c.Manor;
            var refs = new ArenaRefs { Root = new GameObject("AshfordManor") };
            Transform root = refs.Root.transform;

            var navGo = new GameObject("ManorNavigator");
            navGo.transform.SetParent(root, false);
            refs.Navigator = navGo.AddComponent<ManorNavigator>();
            refs.Navigator.Configure(layout);

            BuildStructure(root, layout, m, c.Props, c.Atmosphere);
            if (c.City != null && c.City.Build)
                CityBuilder.Build(root, root.Find("Structure"), layout, m, c.Atmosphere, c.City, c.Props);
            if (c.Atmosphere != null) ManorLighting.Build(root, layout, c.Atmosphere, m, c.Props);
            else ArenaBuilder.BuildLight(root, c.Arena);
            WaysOut.Build(root, layout, m, c.Props, c.City);
            var walls = new AgainstWalls(root.Find("Structure"));
            List<LootBarrel> barrels = BuildDressing(root, layout, c.Props, m, walls);
            DecorBuilder.Build(root, layout.Decor, c.Props != null ? c.Props.Decor : null, walls);
            if (c.Props != null && c.Props.Decor != null) StandingWater.Build(root, layout.Puddles, c.Props.Decor.Water, c.Props.Decor.CullDistance);
            walls.Dispose();
            Physics.SyncTransforms();

            refs.Player = ArenaBuilder.BuildPlayer(root, c, m, layout.PlayerSpawn, layout.PlayerYaw);

            var banditParent = new GameObject("Bandits").transform;
            banditParent.SetParent(root, false);
            var bySpawn = new Enemies.BanditAI[layout.Bandits.Length];
            for (int i = 0; i < layout.Bandits.Length; i++)
            {
                EnemyKind kind = layout.BanditKinds != null && i < layout.BanditKinds.Length ? layout.BanditKinds[i] : EnemyKind.Bandit;
                if (kind == EnemyKind.None) continue;
                BanditConfig type = (c.Enemies != null ? c.Enemies.For(kind) : null) ?? c.Bandit;
                bySpawn[i] = ArenaBuilder.SpawnBandit(type, c.Arena, refs.Player, ClearOfStructure(layout.Bandits[i], layout, refs.Navigator), banditParent, m.Bandit, m.Sword, false, refs.Navigator);
                refs.Bandits.Add(bySpawn[i]);
            }

            ArenaBuilder.BuildHudAndSession(root, c, m, refs, banditParent, refs.Navigator);
            refs.Session.SetExtraSpawns(layout.ExtraBanditSpawns);

            if (c.Raid != null && c.Lockpick != null)
            {
                var parent = new GameObject("Raid").transform;
                parent.SetParent(root, false);
                var chests = new LockedChest[layout.Chests.Length];
                for (int i = 0; i < chests.Length; i++)
                    chests[i] = ArenaBuilder.BuildChest(parent, "LockedChest" + i, layout.Chests[i], m, c.Props);

                var exits = new ExitPoint[layout.Exits.Length];
                // One stands in the thickness of the wall at most, and does not put one's head out past it: where the wall is thin, one is stopped sooner.
                bool kit = layout.KitTiles != null && layout.KitTiles.Length > 0;
                float stops = kit ? 0.75f : Mathf.Min(0.75f, layout.WallThickness * 0.5f + 0.15f);
                for (int i = 0; i < exits.Length; i++)
                {
                    ManorOpening e = layout.Exits[i];
                    var pos = new Vector3(e.Position.x, 0f, e.Position.y);
                    exits[i] = ArenaBuilder.BuildExit(parent, e.Name, pos, InwardYaw(layout, e.Position), layout.WidthOf(e), m,
                        c.Raid.ExitColor, layout.ClosedExitColor, stops);
                    // A lantern on the floor beside each exit.
                    if (c.Atmosphere != null && c.Props != null && c.Props.Lantern != null)
                        ManorLighting.BuildLantern(parent, pos + Quaternion.Euler(0f, InwardYaw(layout, e.Position), 0f)
                            * new Vector3(layout.WidthOf(e) * 0.5f + 0.45f, 0f, 0.7f), c.Atmosphere, c.Props, m, i);
                }
                refs.Raid = ArenaBuilder.BuildRaidSession(root, c, refs, chests, exits, refs.Navigator);
                refs.Raid.SetFreeLoot(barrels.ToArray(), BuildTreasures(parent, layout, c.Raid, m, walls));

                if (c.Loot != null && layout.LootSpots != null && layout.LootSpots.Length > 0)
                {
                    var sleepers = new List<Enemies.BanditAI>();
                    foreach (int i in layout.SleepingBandits)
                        if (i >= 0 && i < bySpawn.Length && bySpawn[i] != null)
                        {
                            bySpawn[i].Sleep();
                            sleepers.Add(bySpawn[i]);
                        }
                    var lootParent = new GameObject("Loot").transform;
                    lootParent.SetParent(root, false);
                    Loot.LootBuilder.Result loot = Loot.LootBuilder.Build(lootParent, OnCladWalls(layout, c.Props), c.Loot, sleepers,
                        layout.PortcullisDoor, layout.PortcullisOpening, true);
                    refs.Raid.SetLoot(c.Loot, loot.Loot.ToArray(), loot.Clues.ToArray());
                }

                // Postern doors: locked doors anyone with a lockpick can open.
                if (layout.PosternDoors != null && layout.PosternDoors.Length > 0)
                {
                    var doors = new LockedDoor[layout.PosternDoors.Length];
                    for (int i = 0; i < doors.Length; i++) doors[i] = BuildPostern(parent, layout.PosternDoors[i], layout, m, c.Props);
                    refs.Raid.SetDoors(doors);
                }

                // Hunters: built now, hidden until the bells toll.
                if (layout.HunterSpawns != null && layout.HunterSpawns.Length > 0)
                {
                    BanditConfig hunterType = (c.Enemies != null ? c.Enemies.For(layout.HunterKind) : null) ?? c.Bandit;
                    var hunterParent = new GameObject("Hunters").transform;
                    hunterParent.SetParent(root, false);
                    var hunters = new Enemies.BanditAI[layout.HunterSpawns.Length];
                    for (int i = 0; i < hunters.Length; i++)
                    {
                        hunters[i] = ArenaBuilder.SpawnBandit(hunterType, c.Arena, refs.Player, ClearOfStructure(layout.HunterSpawns[i], layout, refs.Navigator), hunterParent,
                            m.Bandit, m.Sword, false, refs.Navigator);
                        hunters[i].name = "Hunter" + i;
                    }
                    refs.Raid.SetHunters(hunters);
                }
            }

            HangOnWalls(root, layout, c.Props);
            WallNiche.CutAll(root, m, c.Loot, (at, looks) => m.StoneOf(StoneAt(layout, at)).WallThat(looks));

            // Colliders were moved after creation: make physics see them before the first raycast.
            Physics.SyncTransforms();
            return refs;
        }

        // A heavy wooden door with iron bands in the doorway, hinged on one side, locked.
        // A structure made of modular kit pieces (walls and floors come with their own colliders).
        // A tile without a prefab (tests, or the kit not imported) gets a plain floor so it can be walked.
        private static void BuildKitTiles(Transform structure, ManorConfig layout, ArenaMaterials m)
        {
            Mesh shafts = null;
            var walls = new KitWalls();
            foreach (KitTile tile in layout.KitTiles)
            {
                if (tile.Prefab != null)
                {
                    // A holder carries the place and turn, so the squeeze below is across the tunnel whatever
                    // the piece's own axes are.
                    var holder = new GameObject(tile.Prefab.name).transform;
                    holder.SetParent(structure, false);
                    holder.localRotation = Quaternion.Euler(0f, tile.Yaw, 0f);
                    holder.localPosition = tile.Position;
                    GameObject piece = Object.Instantiate(tile.Prefab, holder);
                    piece.name = "Piece";
                    KitStone stone = m.StoneOf(tile.Stone);
                    Resurface(piece, stone);
                    if (!tile.Hall) walls.TellApart(piece, stone);
                    if (!tile.Hall && stone.Shaft != null) PillarShafts.Put(holder, shafts = shafts != null ? shafts : PillarShafts.Make(), stone.Shaft);
                    if (tile.Hall)
                    {
                        // Tunnel and room pieces overlap at a doorway and share surfaces there: offset the tunnel's.
                        holder.localPosition += Vector3.up * layout.KitHallLift;
                        if (tile.Shape == Gravelight.Core.PieceShape.Straight) holder.localScale = layout.KitHallSeamScale;
                    }
                    continue;
                }
                float size = UndercityLayout.Cell;
                ArenaBuilder.Primitive(PrimitiveType.Cube, "TileFloor", structure, tile.Position + new Vector3(0f, -0.25f, 0f),
                    new Vector3(size, 0.5f, size), m.Floor, true);
            }
        }

        /// <summary>
        /// Swaps the dungeon kit's game-art surfaces for scanned stone, by what each kit material is (its
        /// name): walls, floors and trims. Torches, chests and anything else keep theirs.
        /// </summary>
        public static void Resurface(GameObject piece, KitStone stone)
        {
            if (stone.Wall == null) return;
            foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    Material swap = n.Contains("trim") ? stone.Trim
                        : n.Contains("floor") || n.Contains("sand") || n.Contains("tile") ? stone.Floor
                        : n.Contains("brick") || n.Contains("wall") ? stone.Wall : null;
                    if (swap == null) continue;
                    mats[i] = swap;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        // What the kit piece at a place is built of.
        internal static StoneKind StoneAt(ManorConfig layout, Vector3 at)
        {
            foreach (KitTile tile in layout.KitTiles)
                if (Mathf.Max(Mathf.Abs(at.x - tile.Position.x), Mathf.Abs(at.z - tile.Position.z)) <= UndercityLayout.Cell * 0.5f) return tile.Stone;
            return StoneKind.Mossy;
        }

        // On a kit map the rooms have pillars the layout does not know about: move a spawn that is in or
        // against one to the nearest clear spot in the same room.
        private static Vector3 ClearOfStructure(Vector3 at, ManorConfig layout, ManorNavigator nav)
        {
            if (layout.KitTiles == null || layout.KitTiles.Length == 0) return at;
            float r = layout.KitSpawnClearance;
            string room = nav.RoomName(at);
            for (float ring = 0f; ring <= 4.01f; ring += 0.4f)
            {
                int steps = ring <= 0f ? 1 : 16;
                for (int i = 0; i < steps; i++)
                {
                    float a = i * Mathf.PI * 2f / steps;
                    Vector3 p = at + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * ring;
                    if (nav.RoomName(p) != room) continue;
                    if (!Physics.CheckCapsule(p + Vector3.up * (r + 0.3f), p + Vector3.up * (r + 0.7f), r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        return p;
                }
            }
            Debug.LogWarning($"[Gravelight] No clear spot near {at} in {room}.");
            return at;
        }

        // Barrels and crates. Every barrel can be searched; with no prop models they are greybox shapes.
        private static List<LootBarrel> BuildDressing(Transform root, ManorConfig layout, PropModels props, ArenaMaterials m, AgainstWalls walls)
        {
            var barrels = new List<LootBarrel>();
            if (layout.Dressing == null) return barrels;
            var parent = new GameObject("Dressing").transform;
            parent.SetParent(root, false);
            foreach (DressingSpot spot in layout.Dressing)
            {
                bool barrel = spot.Kind == DressingKind.Barrel;
                GameObject prefab = props == null ? null : barrel ? props.Barrels : props.Crate;
                float size = barrel ? (props != null ? props.BarrelHeight : 0.95f) : (props != null ? props.CrateWidth : 0.95f);
                var go = new GameObject(barrel ? "Barrel" : "Crate");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = spot.Position;
                // Fitted square to the world, then turned: measured turned, a crate came out too small and a barrel's box too wide.
                if (prefab != null)
                {
                    GameObject model = barrel
                        ? ModelFit.Place(prefab, go.transform, ModelFit.Measure.Height, size, 0f, keepOnly: props.BarrelPart)
                        : ModelFit.Place(prefab, go.transform, ModelFit.Measure.Width, size, 0f);
                    Bounds b = ModelFit.LocalBounds(go.transform, model);
                    var box = go.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = b.size;
                }
                else if (barrel)
                    ArenaBuilder.Primitive(PrimitiveType.Cylinder, "Body", go.transform, new Vector3(0f, size * 0.5f, 0f), new Vector3(0.6f, size * 0.5f, 0.6f), m.Chest, true);
                else
                    ArenaBuilder.Primitive(PrimitiveType.Cube, "Body", go.transform, new Vector3(0f, size * 0.5f, 0f), Vector3.one * size, m.Chest, true);
                // A barrel is round: turned by itself, inside its box, it has no corners one cannot see sticking out into the room.
                Quaternion turn = Quaternion.Euler(0f, spot.Yaw, 0f);
                if (!barrel) go.transform.localRotation = turn;
                else
                    foreach (Transform part in go.transform)
                    {
                        part.localPosition = turn * part.localPosition;
                        part.localRotation = turn * part.localRotation;
                    }
                walls.IntoCorner(go.transform, go);
                if (!barrel) continue;
                var loot = go.AddComponent<LootBarrel>();
                loot.Configure(size);
                barrels.Add(loot);
            }
            return barrels;
        }

        /// <summary><paramref name="item"/>'s model under <paramref name="parent"/> as it lies in the open: fitted, turned and coloured as its entry says.</summary>
        public static GameObject PlaceTreasure(TreasureItem item, Transform parent)
        {
            GameObject model = ModelFit.Place(item.Model, parent, item.FitLongestSide ? ModelFit.Measure.Longest : ModelFit.Measure.Height,
                Mathf.Max(0.02f, item.Height), 0f, tilt: item.ModelTilt);
            ModelFit.Swap(model, item.Swaps);
            ModelFit.Recolor(model, item.ModelTint);
            return model;
        }

        /// <summary>How bright the glint over <paramref name="item"/> is: the raid's, less what the item goes without (<see cref="TreasureItem.GlintCut"/>).</summary>
        public static float GlintLumens(RaidConfig raid, TreasureItem item) => raid.TreasureGlintLumens * (1f - Mathf.Clamp01(item.GlintCut));

        /// <summary>The small light over a treasure in the open, <paramref name="over"/>, by which it is found in the dark. Null when the raid has none for it.</summary>
        public static Light Glint(RaidConfig raid, TreasureItem item, Transform over)
        {
            if (GlintLumens(raid, item) <= 0f) return null;
            var go = new GameObject("Glint");
            go.transform.SetParent(over, false);
            // Never closer to the ground than this: over a ring it would be, and light the ground twice as brightly as over a goblet.
            go.transform.localPosition = new Vector3(0.15f, Mathf.Max(0.45f, item.Height + 0.3f), 0.15f);
            var glint = go.AddComponent<Light>();
            glint.type = LightType.Point;
            glint.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
            glint.intensity = GlintLumens(raid, item);
            glint.color = raid.TreasureGlintColor;
            glint.range = 1.6f;
            glint.shadows = LightShadows.None;
            go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>().volumetricDimmer = 0f;
            return glint;
        }

        // Treasure lying in the open: each rests on whatever is under its spot (a crate top, the floor).
        private static TreasurePickup[] BuildTreasures(Transform parent, ManorConfig layout, RaidConfig raid, ArenaMaterials m, AgainstWalls walls)
        {
            if (layout.TreasureSpots == null || layout.TreasureSpots.Length == 0) return new TreasurePickup[0];
            Physics.SyncTransforms();
            var holder = new GameObject("LooseTreasure").transform;
            holder.SetParent(parent, false);
            var pickups = new List<TreasurePickup>();
            foreach (TreasureSpot spot in layout.TreasureSpots)
            {
                TreasureItem? found = raid.LooseTreasure(spot.ItemId);
                if (found == null) continue;
                TreasureItem item = found.Value;
                Vector3 at = walls.Follow(spot.Position);   // with the crate it lies on
                if (Physics.Raycast(new Vector3(at.x, 2.2f, at.z), Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                    at.y = hit.point.y;
                var go = new GameObject("Treasure_" + item.ItemId);
                go.transform.SetParent(holder, false);
                go.transform.position = at;
                go.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f);
                float h = Mathf.Max(0.02f, item.Height);
                if (item.Model != null) PlaceTreasure(item, go.transform);
                else
                {
                    // Greybox stand-in: no collider, so it never trips the player or an enemy.
                    bool tall = item.Greybox == PrimitiveType.Cylinder || item.Greybox == PrimitiveType.Capsule;
                    float w = item.Greybox == PrimitiveType.Cube ? Mathf.Max(h * 2.2f, 0.08f) : Mathf.Max(h * 0.55f, 0.06f);
                    Vector3 scale = tall ? new Vector3(w, h * 0.5f, w) : item.Greybox == PrimitiveType.Sphere ? Vector3.one * Mathf.Max(h, 0.08f) : new Vector3(w, h, w * 0.75f);
                    float lift = item.Greybox == PrimitiveType.Sphere ? Mathf.Max(h, 0.08f) * 0.5f : h * 0.5f;
                    ArenaBuilder.Primitive(item.Greybox, "Body", go.transform, new Vector3(0f, lift, 0f), scale, m.Gold, false);
                }
                Glint(raid, item, go.transform);
                var pickup = go.AddComponent<TreasurePickup>();
                pickup.Configure(item.ItemId, string.IsNullOrEmpty(item.DisplayName) ? item.ItemId.Replace('_', ' ') : item.DisplayName);
                pickups.Add(pickup);
            }
            return pickups.ToArray();
        }

        private static LockedDoor BuildPostern(Transform parent, ManorOpening o, ManorConfig layout, ArenaMaterials m, PropModels props = null)
        {
            o.Width = layout.WidthOf(o);
            bool alongX = IsOnXWall(layout, o.Position);
            var go = new GameObject(o.Name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(o.Position.x, 0f, o.Position.y);
            go.transform.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);

            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(go.transform, false);
            hinge.localPosition = new Vector3(-o.Width * 0.5f, 0f, 0f);
            float height = Mathf.Min(2.4f, layout.WallHeight - 0.2f);
            GameObject panel = ArenaBuilder.Primitive(PrimitiveType.Cube, "Panel", hinge, new Vector3(o.Width * 0.5f, height * 0.5f, 0f),
                new Vector3(o.Width, height, 0.14f), m.Roof != null ? m.Roof : m.Chest, true);
            if (props != null && props.Door != null)
            {
                // The real door: the box stays as the collider that blocks the doorway.
                panel.GetComponent<Renderer>().enabled = false;
                var holder = new GameObject("DoorModel").transform;
                holder.SetParent(hinge, false);
                holder.localPosition = new Vector3(o.Width * 0.5f, 0f, 0f);
                ModelFit.Place(props.Door, holder, ModelFit.Measure.Width, o.Width, props.DoorYaw);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    ArenaBuilder.Primitive(PrimitiveType.Cube, "Band" + i, hinge, new Vector3(o.Width * 0.5f, 0.35f + i * (height - 0.7f) * 0.5f, 0f),
                        new Vector3(o.Width, 0.08f, 0.18f), m.Iron != null ? m.Iron : m.Sword, false);
                ArenaBuilder.Primitive(PrimitiveType.Cube, "Lock", hinge, new Vector3(o.Width - 0.2f, 1.1f, 0f),
                    new Vector3(0.14f, 0.2f, 0.22f), m.Gold, false);
            }

            var door = go.AddComponent<LockedDoor>();
            door.Configure(hinge, layout.PosternTier, "Postern door");
            return door;
        }

        // True when the opening sits on a wall that runs along x (a z = const line).
        private static bool IsOnXWall(ManorConfig layout, Vector2 p)
        {
            foreach (ManorRoom r in layout.Rooms)
            {
                float minZ = r.Center.y - r.Size.y * 0.5f, maxZ = r.Center.y + r.Size.y * 0.5f;
                if (Mathf.Abs(p.y - minZ) < Epsilon || Mathf.Abs(p.y - maxZ) < Epsilon) return true;
            }
            return false;
        }

        /// <summary>
        /// The wall runs for a layout: every room edge, merged where rooms share a wall,
        /// minus the door and exit gaps. Exposed for tests and tools.
        /// </summary>
        public static List<WallSegment> WallSegments(ManorConfig layout)
        {
            // Collect intervals per wall line.
            var lines = new Dictionary<(bool, int), List<(float, float)>>();
            foreach (ManorRoom r in layout.Rooms)
            {
                float minX = r.Center.x - r.Size.x * 0.5f, maxX = r.Center.x + r.Size.x * 0.5f;
                float minZ = r.Center.y - r.Size.y * 0.5f, maxZ = r.Center.y + r.Size.y * 0.5f;
                Add(lines, false, minZ, minX, maxX);
                Add(lines, false, maxZ, minX, maxX);
                Add(lines, true, minX, minZ, maxZ);
                Add(lines, true, maxX, minZ, maxZ);
            }

            // Gaps: each opening cuts the line it sits on.
            var cuts = new Dictionary<(bool, int), List<(float, float)>>();
            void Cut(ManorOpening o)
            {
                float half = layout.WidthOf(o) * 0.5f;
                foreach (KeyValuePair<(bool, int), List<(float, float)>> line in lines)
                {
                    (bool alongZ, int key) = line.Key;
                    float coord = key / 100f;
                    float on = alongZ ? o.Position.x : o.Position.y;
                    float along = alongZ ? o.Position.y : o.Position.x;
                    if (Mathf.Abs(on - coord) > 0.3f) continue;
                    bool inside = false;
                    foreach ((float a, float b) in line.Value) inside |= along >= a - Epsilon && along <= b + Epsilon;
                    if (!inside) continue;
                    if (!cuts.TryGetValue(line.Key, out List<(float, float)> list)) cuts[line.Key] = list = new List<(float, float)>();
                    list.Add((along - half, along + half));
                    return;
                }
            }
            foreach (ManorOpening d in layout.AllDoors()) Cut(d);
            foreach (ManorOpening e in layout.Exits) Cut(e);

            var result = new List<WallSegment>();
            foreach (KeyValuePair<(bool, int), List<(float, float)>> line in lines)
            {
                List<(float, float)> merged = Merge(line.Value);
                cuts.TryGetValue(line.Key, out List<(float, float)> gaps);
                foreach ((float a, float b) in merged)
                {
                    // Subtract gaps from [a, b], remembering which ends are door edges.
                    float start = a;
                    bool startIsCorner = true;
                    if (gaps != null)
                    {
                        gaps.Sort((p, q) => p.Item1.CompareTo(q.Item1));
                        foreach ((float g0, float g1) in gaps)
                        {
                            if (g1 <= start || g0 >= b) continue;
                            if (g0 > start + Epsilon)
                                result.Add(new WallSegment { AlongZ = line.Key.Item1, Line = line.Key.Item2 / 100f, From = start, To = g0, ExtendFrom = startIsCorner, ExtendTo = false });
                            start = Mathf.Max(start, g1);
                            startIsCorner = false;
                        }
                    }
                    if (b > start + Epsilon)
                        result.Add(new WallSegment { AlongZ = line.Key.Item1, Line = line.Key.Item2 / 100f, From = start, To = b, ExtendFrom = startIsCorner, ExtendTo = true });
                }
            }
            return result;
        }

        private static void Add(Dictionary<(bool, int), List<(float, float)>> lines, bool alongZ, float coord, float a, float b)
        {
            var key = (alongZ, Mathf.RoundToInt(coord * 100f));
            if (!lines.TryGetValue(key, out List<(float, float)> list)) lines[key] = list = new List<(float, float)>();
            list.Add((Mathf.Min(a, b), Mathf.Max(a, b)));
        }

        private static List<(float, float)> Merge(List<(float, float)> intervals)
        {
            var sorted = new List<(float, float)>(intervals);
            sorted.Sort((p, q) => p.Item1.CompareTo(q.Item1));
            var merged = new List<(float, float)>();
            foreach ((float a, float b) in sorted)
            {
                if (merged.Count > 0 && a <= merged[merged.Count - 1].Item2 + Epsilon)
                {
                    (float pa, float pb) = merged[merged.Count - 1];
                    merged[merged.Count - 1] = (pa, Mathf.Max(pb, b));
                }
                else merged.Add((a, b));
            }
            return merged;
        }

        private static void BuildStructure(Transform root, ManorConfig layout, ArenaMaterials m, PropModels props, AtmosphereConfig atmosphere)
        {
            var structure = new GameObject("Structure").transform;
            structure.SetParent(root, false);
            if (layout.KitTiles != null && layout.KitTiles.Length > 0)
            {
                BuildKitTiles(structure, layout, m);
                return;
            }

            // One floor slab under every room (no seams between rooms).
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (ManorRoom r in layout.Rooms)
            {
                minX = Mathf.Min(minX, r.Center.x - r.Size.x * 0.5f);
                maxX = Mathf.Max(maxX, r.Center.x + r.Size.x * 0.5f);
                minZ = Mathf.Min(minZ, r.Center.y - r.Size.y * 0.5f);
                maxZ = Mathf.Max(maxZ, r.Center.y + r.Size.y * 0.5f);
            }
            const float margin = 3f;
            GameObject slab = ArenaBuilder.Primitive(PrimitiveType.Cube, "Floor", structure,
                new Vector3((minX + maxX) * 0.5f, -0.25f, (minZ + maxZ) * 0.5f),
                new Vector3(maxX - minX + margin * 2f, 0.5f, maxZ - minZ + margin * 2f), m.Floor, true);
            bool framed = layout.TimberFramed && m.LimePlaster != null;
            if (framed)
            {
                slab.GetComponent<Renderer>().enabled = false;
                BuildTownhouse(structure, layout, m, atmosphere);
            }
            else if (props != null && props.KitWall != null)
            {
                // The slab and the plain walls below stay as what you walk on and bump into; the kit is what you see.
                // The slab is hidden: roofed rooms get their own plank floor (unless the kit floors them too),
                // and rooms open to the sky keep the kit's ground, which the slab would poke through.
                if (props.KitFloor != null) slab.GetComponent<Renderer>().enabled = false;
                BuildCladding(structure, layout, props, atmosphere);
                if (props.KitFloor == null || !props.KitFloorIndoors)
                {
                    var floors = new GameObject("PlankFloors").transform;
                    floors.SetParent(structure, false);
                    foreach (ManorRoom room in layout.Rooms)
                    {
                        bool open = atmosphere != null && atmosphere.OpenRooms != null && System.Array.IndexOf(atmosphere.OpenRooms, room.Name) >= 0;
                        if (open && (props.KitOpenFloor != null || props.KitFloor != null)) continue;
                        // Out to the middle of each wall, so the planks carry on through the doorways.
                        ArenaBuilder.Primitive(PrimitiveType.Cube, "Floor_" + room.Name, floors, new Vector3(room.Center.x, -0.02f, room.Center.y),
                            new Vector3(room.Size.x + layout.WallThickness, 0.04f, room.Size.y + layout.WallThickness), m.Floor, false);
                    }
                }
            }

            float h = layout.WallHeight, t = layout.WallThickness;
            int n = 0;
            foreach (WallSegment s in WallSegments(layout))
            {
                bool alongZ = s.AlongZ;
                float line = s.Line;
                Vector3 At(float along) => alongZ ? new Vector3(line, h * 0.5f, along) : new Vector3(along, h * 0.5f, line);
                Vector3 across = alongZ ? Vector3.right : Vector3.forward, ahead = alongZ ? Vector3.forward : Vector3.right;
                // A wall with no roofed room either side (the yard's own walls) is stone; a house wall,
                // even one facing the yard, is plastered (and framed, see BuildTownhouse).
                Vector3 middle = At((s.From + s.To) * 0.5f);
                bool stone = framed && m.OuterStone != null && !IsRoofed(layout, atmosphere, middle + across * t) && !IsRoofed(layout, atmosphere, middle - across * t);
                // Walls run on through each other's corners. Stone stops inside the house's wall, though: right through
                // it, its end would lie in one plane with the plaster and show in the room behind.
                float from = s.From - (s.ExtendFrom && !(stone && IsRoofed(layout, atmosphere, At(s.From) - ahead * t)) ? t * 0.5f : 0f);
                float to = s.To + (s.ExtendTo && !(stone && IsRoofed(layout, atmosphere, At(s.To) + ahead * t)) ? t * 0.5f : 0f);
                Vector3 scale = alongZ ? new Vector3(t, h, to - from) : new Vector3(to - from, h, t);
                ArenaBuilder.Primitive(PrimitiveType.Cube, "Wall" + n++, structure, At((from + to) * 0.5f), scale, stone ? m.OuterStone : framed ? m.LimePlaster : m.Wall, true);
            }

            for (int i = 0; i < layout.Pillars.Length; i++)
            {
                Vector2 p = layout.Pillars[i];
                if (framed && props != null && props.Pier != null) BuildPier(structure, "Pillar" + i, p, layout, props);
                else
                    ArenaBuilder.Primitive(PrimitiveType.Cube, "Pillar" + i, structure,
                        new Vector3(p.x, layout.PillarSize.y * 0.5f, p.y), layout.PillarSize,
                        framed && m.FrameTimber != null ? m.FrameTimber : framed && m.CeilingTimber != null ? m.CeilingTimber : m.Pillar, true);
            }
        }

        // A pier under a hall's girder, as high as what it carries. It stops one where it is seen to stand: at its square foot, and
        // above that at its shaft, which has eight sides and so is as good as round.
        private static void BuildPier(Transform structure, string name, Vector2 at, ManorConfig layout, PropModels props)
        {
            Transform pier = new GameObject(name).transform;
            pier.SetParent(structure, false);
            pier.localPosition = new Vector3(at.x, 0f, at.y);
            float top = ManorCeilings.PierTop(layout, at);
            Transform model = Object.Instantiate(props.Pier, pier).transform;
            model.name = "Pier";
            Vector3 size = ModelFit.LocalBounds(pier, model.gameObject).size;
            model.localScale = Vector3.Scale(model.localScale, new Vector3(layout.PillarSize.x / size.x, top / size.y, layout.PillarSize.z / size.z));

            var foot = pier.gameObject.AddComponent<BoxCollider>();
            foot.center = Vector3.up * (props.PierFootHeight * 0.5f);
            foot.size = new Vector3(layout.PillarSize.x, props.PierFootHeight, layout.PillarSize.z);
            var shaft = pier.gameObject.AddComponent<CapsuleCollider>();
            // Between a circle inside the eight sides and one through their corners.
            shaft.radius = props.PierShaftWidth * 0.5f * 1.04f;
            shaft.height = top + shaft.radius * 2f;   // its round ends are under the floor and in the ceiling
            shaft.center = Vector3.up * (top * 0.5f);
        }

        // Kit modules on the inside of every room: a floor of square modules, and along each wall a
        // doorway module at every door or exit with wall modules filling the runs between, squeezed
        // along their length to fit. They stand just in front of the plain walls, which show only as
        // the sides of each doorway.
        private static void BuildCladding(Transform structure, ManorConfig layout, PropModels kit, AtmosphereConfig atmosphere)
        {
            var parent = new GameObject("Cladding").transform;
            parent.SetParent(structure, false);
            float module = kit.KitModule;
            float inset = layout.WallThickness * 0.5f + kit.KitWallGap + kit.KitWallBack;
            var openings = new List<ManorOpening>(layout.AllDoors());
            openings.AddRange(layout.Exits);

            foreach (ManorRoom room in layout.Rooms)
            {
                bool open = atmosphere != null && atmosphere.OpenRooms != null && System.Array.IndexOf(atmosphere.OpenRooms, room.Name) >= 0;
                GameObject floor = open && kit.KitOpenFloor != null ? kit.KitOpenFloor : open || kit.KitFloorIndoors ? kit.KitFloor : null;
                if (floor != null)
                {
                    int nx = Count(room.Size.x, module), nz = Count(room.Size.y, module);
                    float stepX = room.Size.x / nx, stepZ = room.Size.y / nz;
                    Vector2 min = room.Center - room.Size * 0.5f;
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                            Clad(floor, parent, new Vector3(min.x + (i + 0.5f) * stepX, 0f, min.y + (j + 0.5f) * stepZ), 0f,
                                new Vector3(stepX / module, 1f, stepZ / module));
                }

                var centre = new Vector3(room.Center.x, 0f, room.Center.y);
                for (int side = 0; side < 4; side++)
                {
                    float yaw = side * 90f;
                    Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 outward = turn * Vector3.forward, along = turn * Vector3.right;
                    bool northSouth = side % 2 == 0;
                    float half = (northSouth ? room.Size.x : room.Size.y) * 0.5f;
                    Vector3 edge = centre + outward * ((northSouth ? room.Size.y : room.Size.x) * 0.5f);

                    var doorways = new List<float>();
                    foreach (ManorOpening o in openings)
                    {
                        Vector3 d = new Vector3(o.Position.x, 0f, o.Position.y) - edge;
                        if (Mathf.Abs(Vector3.Dot(d, outward)) < 0.3f && Mathf.Abs(Vector3.Dot(d, along)) <= half) doorways.Add(Vector3.Dot(d, along));
                    }
                    doorways.Sort();

                    Vector3 line = edge - outward * inset;
                    float cursor = -half;
                    foreach (float at in doorways)
                    {
                        Fill(kit.KitWall, parent, line, along, yaw, cursor, at - module * 0.5f, module);
                        Clad(kit.KitDoorway != null ? kit.KitDoorway : kit.KitWall, parent, line + along * at, yaw, Vector3.one);
                        cursor = at + module * 0.5f;
                    }
                    Fill(kit.KitWall, parent, line, along, yaw, cursor, half, module);
                }
            }
        }

        // Whether a place of a kind lies beyond the side of a room that faces this way.
        internal static bool Beyond(ManorConfig layout, ManorRoom room, Vector2 way, System.Func<Vector3, bool> isThere)
        {
            Vector2 beyond = room.Center + Vector2.Scale(way, room.Size * 0.5f + Vector2.one * layout.WallThickness), along = new Vector2(way.y, way.x);
            float half = (way.x != 0f ? room.Size.y : room.Size.x) * 0.5f - layout.WallThickness;
            for (float at = -half; at <= half; at += 0.5f)
                if (isThere(new Vector3(beyond.x + along.x * at, 0f, beyond.y + along.y * at))) return true;
            return false;
        }

        // The number of the room built of stone a place is in, or -1.
        private static int StoneRoomAt(ManorConfig layout, Vector3 point)
        {
            for (int i = 0; i < layout.Rooms.Length; i++)
            {
                ManorRoom r = layout.Rooms[i];
                if (Mathf.Abs(point.x - r.Center.x) <= r.Size.x * 0.5f && Mathf.Abs(point.z - r.Center.y) <= r.Size.y * 0.5f) return layout.IsStone(r.Name, out bool _) ? i : -1;
            }
            return -1;
        }

        // Inside a room that has a roof (any room not open to the sky).
        internal static bool IsRoofed(ManorConfig layout, AtmosphereConfig atmosphere, Vector3 point)
        {
            foreach (ManorRoom r in layout.Rooms)
                if (Mathf.Abs(point.x - r.Center.x) <= r.Size.x * 0.5f && Mathf.Abs(point.z - r.Center.y) <= r.Size.y * 0.5f)
                    return !IsOpen(layout, atmosphere, point);
            return false;
        }

        private static bool IsOpen(ManorConfig layout, AtmosphereConfig atmosphere, Vector3 point)
        {
            if (atmosphere == null || atmosphere.OpenRooms == null) return false;
            foreach (ManorRoom r in layout.Rooms)
                if (System.Array.IndexOf(atmosphere.OpenRooms, r.Name) >= 0
                    && Mathf.Abs(point.x - r.Center.x) <= r.Size.x * 0.5f && Mathf.Abs(point.z - r.Center.y) <= r.Size.y * 0.5f)
                    return true;
            return false;
        }

        /// <summary>
        /// The manor as a medieval townhouse: board floors (cobbles where a room is open to the sky),
        /// walls filled in above each doorway, and inside every roofed room an oak frame standing proud
        /// of the plaster: a sill and a wall plate, a rail at waist height, upright studs between them,
        /// and a post-and-lintel frame round every doorway. The frame is looks only; the plain walls collide.
        /// Rooms under a stone vault (<see cref="ManorConfig.StoneRooms"/>) have flagstones and walls of stone instead (see <see cref="StoneWalls"/>).
        /// </summary>
        private static void BuildTownhouse(Transform structure, ManorConfig layout, ArenaMaterials m, AtmosphereConfig atmosphere)
        {
            var floors = new GameObject("Floors").transform;
            floors.SetParent(structure, false);
            var frame = new GameObject("TimberFrame").transform;
            frame.SetParent(structure, false);
            var stoneWork = new GameObject(StoneWalls.Group).transform;
            stoneWork.SetParent(structure, false);
            Timbers.Wood wood = Timbers.Beams(m), posts = Timbers.Frames(m);
            float h = layout.WallHeight, t = layout.WallThickness, doorH = Mathf.Min(layout.DoorHeight, h - 0.3f);
            const float Post = 0.24f, Proud = 0.1f, BeamDepth = 0.22f, RailAt = 1.05f;
            // The timbers that lie across the posts stand this much behind them, and end this far inside the last: in one plane
            // the two would show through each other.
            const float Behind = 0.015f;
            var openings = new List<ManorOpening>(layout.AllDoors());
            openings.AddRange(layout.Exits);

            // Fill the wall in above every doorway (both faces share one box).
            var filled = new HashSet<Vector2>();
            foreach (ManorOpening o in openings)
            {
                if (!filled.Add(o.Position)) continue;
                bool alongZ = false, found = false;
                foreach (ManorRoom r in layout.Rooms)
                {
                    float dx = Mathf.Abs(Mathf.Abs(o.Position.x - r.Center.x) - r.Size.x * 0.5f);
                    float dz = Mathf.Abs(Mathf.Abs(o.Position.y - r.Center.y) - r.Size.y * 0.5f);
                    if (dx < 0.3f && Mathf.Abs(o.Position.y - r.Center.y) <= r.Size.y * 0.5f) { alongZ = true; found = true; break; }
                    if (dz < 0.3f && Mathf.Abs(o.Position.x - r.Center.x) <= r.Size.x * 0.5f) { alongZ = false; found = true; break; }
                }
                if (!found) continue;
                var at = new Vector3(o.Position.x, (doorH + h) * 0.5f, o.Position.y);
                Vector3 size = alongZ ? new Vector3(t, h - doorH, o.Width) : new Vector3(o.Width, h - doorH, t);
                bool house = IsRoofed(layout, atmosphere, at + (alongZ ? Vector3.right : Vector3.forward) * t)
                    || IsRoofed(layout, atmosphere, at - (alongZ ? Vector3.right : Vector3.forward) * t);
                ArenaBuilder.Primitive(PrimitiveType.Cube, "DoorHead_" + o.Name, structure, at, size,
                    !house && m.OuterStone != null ? m.OuterStone : m.LimePlaster, true);
            }

            for (int number = 0; number < layout.Rooms.Length; number++)
            {
                ManorRoom room = layout.Rooms[number];
                bool open = atmosphere != null && atmosphere.OpenRooms != null && System.Array.IndexOf(atmosphere.OpenRooms, room.Name) >= 0;
                bool stone = layout.IsStone(room.Name, out bool pale) && !open && m.StoneWall != null && m.StoneFloor != null && m.DressedStone != null;
                pale &= m.PaleStoneWall != null && m.PaleStoneFloor != null && m.PaleDressedStone != null;
                // A floor goes out to the far faces of the walls, and so on through the doorways. A yard's stops where a wall of the
                // house begins: the boards inside run through that wall's doorway, and in one plane the two would show through each
                // other. So do boards where a room of stone begins, whose flags are its threshold; of two of those one gives way.
                bool GivesWay(Vector3 there)
                {
                    if (open && IsRoofed(layout, atmosphere, there)) return true;
                    int other = m.StoneFloor != null ? StoneRoomAt(layout, there) : -1;
                    return other >= 0 && (!stone || other < number);
                }
                Vector2 least = room.Center - (room.Size + Vector2.one * t) * 0.5f, most = room.Center + (room.Size + Vector2.one * t) * 0.5f;
                if (Beyond(layout, room, Vector2.left, GivesWay)) least.x += t;
                if (Beyond(layout, room, Vector2.down, GivesWay)) least.y += t;
                if (Beyond(layout, room, Vector2.right, GivesWay)) most.x -= t;
                if (Beyond(layout, room, Vector2.up, GivesWay)) most.y -= t;
                Material ground = open && m.Street != null ? m.Street : !stone ? m.Floor : pale ? m.PaleStoneFloor : m.StoneFloor;
                ArenaBuilder.Primitive(PrimitiveType.Cube, "Floor_" + room.Name, floors, new Vector3((least.x + most.x) * 0.5f, -0.02f, (least.y + most.y) * 0.5f),
                    new Vector3(most.x - least.x, 0.04f, most.y - least.y), ground, false);
                var centre = new Vector3(room.Center.x, 0f, room.Center.y);
                for (int side = 0; side < 4; side++)
                {
                    Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                    Vector3 outward = turn * Vector3.forward, along = turn * Vector3.right;
                    bool northSouth = side % 2 == 0;
                    float half = (northSouth ? room.Size.x : room.Size.y) * 0.5f;
                    Vector3 edge = centre + outward * ((northSouth ? room.Size.y : room.Size.x) * 0.5f);
                    Vector3 Middle(float deep) => edge - outward * (t * 0.5f + deep * 0.5f);   // of a timber that stands this far proud of the plaster

                    // A room open to the sky (the yard) frames only the stretch of its side that is the house's front.
                    float lo = -half, hi = half;
                    if (open)
                    {
                        lo = float.MaxValue; hi = float.MinValue;
                        for (float x = -half + 0.125f; x < half; x += 0.25f)
                            if (IsRoofed(layout, atmosphere, edge + along * x + outward * (t + 0.3f)))
                            {
                                lo = Mathf.Min(lo, x - 0.125f);
                                hi = Mathf.Max(hi, x + 0.125f);
                            }
                        if (lo > hi) continue;
                    }

                    var gaps = new List<(float from, float to)>();
                    foreach (ManorOpening o in openings)
                    {
                        Vector3 d = new Vector3(o.Position.x, 0f, o.Position.y) - edge;
                        if (Mathf.Abs(Vector3.Dot(d, outward)) < 0.3f && Vector3.Dot(d, along) >= lo && Vector3.Dot(d, along) <= hi)
                        {
                            float c = Vector3.Dot(d, along);
                            gaps.Add((c - o.Width * 0.5f, c + o.Width * 0.5f));
                        }
                    }
                    gaps.Sort((a, b) => a.from.CompareTo(b.from));

                    if (stone)
                    {
                        // A doorway's frame goes right through the wall, or meets that of another room of stone in the middle of it.
                        List<StoneWalls.Doorway> doorways = gaps.ConvertAll(g => new StoneWalls.Doorway(g.from, g.to,
                            StoneRoomAt(layout, edge + along * ((g.from + g.to) * 0.5f) + outward * t) >= 0 ? t * 0.5f + StoneWalls.Short : t));
                        StoneWalls.Build(stoneWork, $"{room.Name}_{side}", edge - outward * (t * 0.5f), outward, along, half - t * 0.5f, h, doorH, doorways, northSouth,
                            pale ? m.PaleStoneWall : m.StoneWall, pale ? m.PaleDressedStone : m.DressedStone);
                        continue;
                    }

                    void AddBeam(string name, float from, float to, float y, float height, float deep = Proud - Behind)
                    {
                        if (!northSouth)
                        {
                            // In a corner it stops against the timber of the wall it meets.
                            float corner = half - t * 0.5f - deep;
                            (from, to) = (Mathf.Max(from, -corner), Mathf.Min(to, corner));
                        }
                        if (to - from < 0.05f) return;
                        Vector3 at = Middle(deep) + along * ((from + to) * 0.5f) + Vector3.up * y;
                        Timbers.Make(name, frame, at, northSouth ? new Vector3(to - from, height, deep) : new Vector3(deep, height, to - from), wood);
                    }
                    void Upright(string name, float x, float bottom, float top)
                    {
                        Vector3 at = Middle(Proud) + along * x + Vector3.up * ((bottom + top) * 0.5f);
                        Timbers.Make(name, frame, at, northSouth ? new Vector3(Post, top - bottom, Proud) : new Vector3(Proud, top - bottom, Post), posts);
                    }

                    // Wall plate along the top, unbroken; sill and rail broken by the doorways.
                    AddBeam($"Plate_{room.Name}_{side}", lo, hi, h - BeamDepth * 0.5f, BeamDepth, Proud);
                    float cursor = lo;
                    var runs = new List<(float from, float to)>();
                    foreach ((float from, float to) g in gaps) { runs.Add((cursor, g.from)); cursor = g.to; }
                    runs.Add((cursor, hi));
                    int k = 0;
                    foreach ((float from, float to) r in runs)
                    {
                        AddBeam($"Sill_{room.Name}_{side}_{k}", r.from + Behind, r.to - Behind, BeamDepth * 0.5f, BeamDepth);
                        AddBeam($"Rail_{room.Name}_{side}_{k}", r.from + Behind, r.to - Behind, RailAt, BeamDepth * 0.8f);
                        int studs = Mathf.Max(1, Mathf.RoundToInt((r.to - r.from) / layout.StudSpacing));
                        for (int i = 0; i <= studs; i++)
                        {
                            float x = Mathf.Lerp(r.from + Post * 0.5f, r.to - Post * 0.5f, i / (float)studs);
                            Upright($"Stud_{room.Name}_{side}_{k}_{i}", x, BeamDepth, h - BeamDepth);
                        }
                        k++;
                    }
                    // A door frame: jambs both sides and a lintel at the head.
                    foreach ((float from, float to) g in gaps)
                    {
                        Upright($"Jamb_{room.Name}_{side}_{g.from:0.0}", g.from - Post * 0.5f, 0f, doorH + BeamDepth);
                        Upright($"Jamb_{room.Name}_{side}_{g.to:0.0}", g.to + Post * 0.5f, 0f, doorH + BeamDepth);
                        AddBeam($"Lintel_{room.Name}_{side}_{g.from:0.0}", g.from - Post + Behind, g.to + Post - Behind, doorH + BeamDepth * 0.5f, BeamDepth);
                    }
                }
            }
        }

        // True when the walls wear the kit's bricks in front of their own faces.
        private static bool IsClad(ManorConfig layout, PropModels kit) =>
            !layout.TimberFramed && kit != null && kit.KitWall != null && (layout.KitTiles == null || layout.KitTiles.Length == 0);

        /// <summary>
        /// Pictures, mirrors and the loot that hangs on a wall are laid out against bare walls: this sits each
        /// one on the wall behind it and clear of the timber frame (see <see cref="WallHang"/>). Walls dressed
        /// in kit bricks or built from kit pieces are left alone: their loot is placed by other means.
        /// </summary>
        public static void HangOnWalls(Transform root, ManorConfig layout, PropModels kit)
        {
            Transform structure = root.Find("Structure");
            if (structure == null || IsClad(layout, kit)) return;
            var walls = new List<Bounds>();
            foreach (Transform t in structure)
                if ((t.name.StartsWith("Wall") || t.name.StartsWith("DoorHead_")) && t.TryGetComponent(out Renderer r)) walls.Add(r.bounds);
            if (walls.Count == 0) return;
            Transform stoneWork = structure.Find(StoneWalls.Group);
            var timbers = new List<Bounds>();
            Transform frame = structure.Find("TimberFrame");
            if (frame != null)
                foreach (Transform t in frame)
                    if (t.TryGetComponent(out Renderer r)) timbers.Add(r.bounds);
            void Settle(Transform piece)
            {
                // In a room of stone its blocks stand in front of the wall, and nothing on them that could be in the way. (Only its
                // own: those of the room behind the wall are as near.)
                string room = LootRules.RoomAt(layout, piece.position + piece.forward * layout.WallThickness);
                var blocks = new List<Bounds>();
                if (stoneWork != null && room != null)
                    foreach (Transform t in stoneWork)
                        if (t.name.StartsWith($"{StoneWalls.Lining}{room}_") && t.TryGetComponent(out Renderer r)) blocks.Add(r.bounds);
                if (blocks.Count == 0 || !WallHang.Settle(piece, blocks, null)) WallHang.Settle(piece, walls, timbers);
            }

            Transform decor = root.Find("Decor");
            if (decor != null)
                foreach (Transform piece in decor)
                    if (WallHang.IsHung(piece.name) && WallHang.Hangs(piece)) Settle(piece);
            Transform loot = root.Find("Loot");
            if (loot != null)
                foreach (Transform piece in loot)
                    if (piece.TryGetComponent(out Loot.LootInteractable l) && l.Kind == LootKind.HiddenMechanism && WallHang.Hangs(piece)) Settle(piece);
        }

        // The loot spots, with the ones that hang on a wall moved out to the face of the kit's bricks.
        private static LootSpot[] OnCladWalls(ManorConfig layout, PropModels kit)
        {
            bool clad = IsClad(layout, kit);
            if (!clad) return layout.LootSpots;
            var spots = (LootSpot[])layout.LootSpots.Clone();
            for (int i = 0; i < spots.Length; i++)
                if (spots[i].Kind == LootKind.HiddenMechanism || spots[i].Kind == LootKind.AlchemistSeal)
                    spots[i].Position += Quaternion.Euler(0f, spots[i].Yaw, 0f) * Vector3.forward * (kit.KitWallGap + kit.KitWallRelief);
            return spots;
        }

        // Wall modules side by side from one point on a wall line to another, squeezed to fit exactly.
        private static void Fill(GameObject wall, Transform parent, Vector3 line, Vector3 along, float yaw, float from, float to, float module)
        {
            float length = to - from;
            if (length < 0.05f) return;
            int n = Count(length, module);
            float step = length / n;
            for (int i = 0; i < n; i++)
                Clad(wall, parent, line + along * (from + (i + 0.5f) * step), yaw, new Vector3(step / module, 1f, 1f));
        }

        // How many modules cover a length without stretching any of them.
        private static int Count(float length, float module) => Mathf.Max(1, Mathf.CeilToInt(length / module - 0.01f));

        private static void Clad(GameObject prefab, Transform parent, Vector3 at, float yaw, Vector3 scale)
        {
            GameObject piece = Object.Instantiate(prefab, parent);
            piece.name = prefab.name;
            piece.transform.localPosition = at;
            piece.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            piece.transform.localScale = scale;
            foreach (Collider c in piece.GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        // Yaw that points an exit's local +Z into the room it belongs to.
        internal static float InwardYaw(ManorConfig layout, Vector2 at)
        {
            int best = -1;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < layout.Rooms.Length; i++)
            {
                ManorRoom r = layout.Rooms[i];
                var rect = new Core.RoomRect(r.Name, r.Center.x - r.Size.x * 0.5f, r.Center.y - r.Size.y * 0.5f,
                    r.Center.x + r.Size.x * 0.5f, r.Center.y + r.Size.y * 0.5f);
                float sqr = rect.SqrDistance(at.x, at.y);
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            if (best < 0) return 0f;
            ManorRoom room = layout.Rooms[best];
            float minX = room.Center.x - room.Size.x * 0.5f, maxX = room.Center.x + room.Size.x * 0.5f;
            float minZ = room.Center.y - room.Size.y * 0.5f, maxZ = room.Center.y + room.Size.y * 0.5f;
            if (Mathf.Abs(at.x - minX) < 0.3f) return 90f;
            if (Mathf.Abs(at.x - maxX) < 0.3f) return -90f;
            if (Mathf.Abs(at.y - maxZ) < 0.3f) return 180f;
            return 0f;
        }
    }
}

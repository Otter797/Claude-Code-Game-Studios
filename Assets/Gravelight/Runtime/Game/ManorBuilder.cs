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

            BuildStructure(root, layout, m);
            if (c.Atmosphere != null) ManorLighting.Build(root, layout, c.Atmosphere, m);
            else ArenaBuilder.BuildLight(root, c.Arena);

            refs.Player = ArenaBuilder.BuildPlayer(root, c, m, layout.PlayerSpawn, layout.PlayerYaw);

            var banditParent = new GameObject("Bandits").transform;
            banditParent.SetParent(root, false);
            var bySpawn = new Enemies.BanditAI[layout.Bandits.Length];
            for (int i = 0; i < layout.Bandits.Length; i++)
            {
                EnemyKind kind = layout.BanditKinds != null && i < layout.BanditKinds.Length ? layout.BanditKinds[i] : EnemyKind.Bandit;
                if (kind == EnemyKind.None) continue;
                BanditConfig type = (c.Enemies != null ? c.Enemies.For(kind) : null) ?? c.Bandit;
                bySpawn[i] = ArenaBuilder.SpawnBandit(type, c.Arena, refs.Player, layout.Bandits[i], banditParent, m.Bandit, m.Sword, false, refs.Navigator);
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
                    chests[i] = ArenaBuilder.BuildChest(parent, "LockedChest" + i, layout.Chests[i], m);

                var exits = new ExitPoint[layout.Exits.Length];
                for (int i = 0; i < exits.Length; i++)
                {
                    ManorOpening e = layout.Exits[i];
                    var pos = new Vector3(e.Position.x, 0f, e.Position.y);
                    exits[i] = ArenaBuilder.BuildExit(parent, e.Name, pos, InwardYaw(layout, e.Position), e.Width, m,
                        c.Raid.ExitColor, layout.ClosedExitColor);
                }
                refs.Raid = ArenaBuilder.BuildRaidSession(root, c, refs, chests, exits, refs.Navigator);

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
                    Loot.LootBuilder.Result loot = Loot.LootBuilder.Build(lootParent, layout.LootSpots, c.Loot, sleepers,
                        layout.PortcullisDoor, layout.PortcullisWidth, true);
                    refs.Raid.SetLoot(c.Loot, loot.Loot.ToArray(), loot.Clues.ToArray());
                }

                // Postern doors: locked doors anyone with a lockpick can open.
                if (layout.PosternDoors != null && layout.PosternDoors.Length > 0)
                {
                    var doors = new LockedDoor[layout.PosternDoors.Length];
                    for (int i = 0; i < doors.Length; i++) doors[i] = BuildPostern(parent, layout.PosternDoors[i], layout, m);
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
                        hunters[i] = ArenaBuilder.SpawnBandit(hunterType, c.Arena, refs.Player, layout.HunterSpawns[i], hunterParent,
                            m.Bandit, m.Sword, false, refs.Navigator);
                        hunters[i].name = "Hunter" + i;
                    }
                    refs.Raid.SetHunters(hunters);
                }
            }

            // Colliders were moved after creation: make physics see them before the first raycast.
            Physics.SyncTransforms();
            return refs;
        }

        // A heavy wooden door with iron bands in the doorway, hinged on one side, locked.
        private static LockedDoor BuildPostern(Transform parent, ManorOpening o, ManorConfig layout, ArenaMaterials m)
        {
            bool alongX = IsOnXWall(layout, o.Position);
            var go = new GameObject(o.Name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(o.Position.x, 0f, o.Position.y);
            go.transform.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);

            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(go.transform, false);
            hinge.localPosition = new Vector3(-o.Width * 0.5f, 0f, 0f);
            float height = Mathf.Min(2.4f, layout.WallHeight - 0.2f);
            ArenaBuilder.Primitive(PrimitiveType.Cube, "Panel", hinge, new Vector3(o.Width * 0.5f, height * 0.5f, 0f),
                new Vector3(o.Width, height, 0.14f), m.Roof != null ? m.Roof : m.Chest, true);
            for (int i = 0; i < 3; i++)
                ArenaBuilder.Primitive(PrimitiveType.Cube, "Band" + i, hinge, new Vector3(o.Width * 0.5f, 0.35f + i * (height - 0.7f) * 0.5f, 0f),
                    new Vector3(o.Width, 0.08f, 0.18f), m.Iron != null ? m.Iron : m.Sword, false);
            ArenaBuilder.Primitive(PrimitiveType.Cube, "Lock", hinge, new Vector3(o.Width - 0.2f, 1.1f, 0f),
                new Vector3(0.14f, 0.2f, 0.22f), m.Gold, false);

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
                float half = o.Width * 0.5f;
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

        private static void BuildStructure(Transform root, ManorConfig layout, ArenaMaterials m)
        {
            var structure = new GameObject("Structure").transform;
            structure.SetParent(root, false);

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
            ArenaBuilder.Primitive(PrimitiveType.Cube, "Floor", structure,
                new Vector3((minX + maxX) * 0.5f, -0.25f, (minZ + maxZ) * 0.5f),
                new Vector3(maxX - minX + margin * 2f, 0.5f, maxZ - minZ + margin * 2f), m.Floor, true);

            float h = layout.WallHeight, t = layout.WallThickness;
            int n = 0;
            foreach (WallSegment s in WallSegments(layout))
            {
                float from = s.From - (s.ExtendFrom ? t * 0.5f : 0f);
                float to = s.To + (s.ExtendTo ? t * 0.5f : 0f);
                float mid = (from + to) * 0.5f, len = to - from;
                Vector3 pos = s.AlongZ ? new Vector3(s.Line, h * 0.5f, mid) : new Vector3(mid, h * 0.5f, s.Line);
                Vector3 scale = s.AlongZ ? new Vector3(t, h, len) : new Vector3(len, h, t);
                ArenaBuilder.Primitive(PrimitiveType.Cube, "Wall" + n++, structure, pos, scale, m.Wall, true);
            }

            for (int i = 0; i < layout.Pillars.Length; i++)
            {
                Vector2 p = layout.Pillars[i];
                ArenaBuilder.Primitive(PrimitiveType.Cube, "Pillar" + i, structure,
                    new Vector3(p.x, layout.PillarSize.y * 0.5f, p.y), layout.PillarSize, m.Pillar, true);
            }
        }

        // Yaw that points an exit's local +Z into the room it belongs to.
        private static float InwardYaw(ManorConfig layout, Vector2 at)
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

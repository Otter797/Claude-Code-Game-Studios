using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>The configs a step-1 arena is built from.</summary>
    public struct ArenaConfigs
    {
        public FighterConfig Fighter;
        public LongswordConfig Longsword;
        public BanditConfig Bandit;
        public OverwhelmedConfig Overwhelmed;
        public ArenaConfig Arena;
        public HudConfig Hud;
        /// <summary>Step-2 raid loop. Leave null (with Lockpick) for a plain step-1 arena.</summary>
        public RaidConfig Raid;
        /// <summary>Lockpicking tuning, used with Raid.</summary>
        public LockpickConfig Lockpick;
        /// <summary>Greybox manor layout, used by ManorBuilder only.</summary>
        public ManorConfig Manor;
        /// <summary>Playable classes (step 3). Null = fighter only, no skills.</summary>
        public ClassRoster Roster;
        public VanishConfig Vanish;
        public BlinkConfig Blink;
        public FighterSkillsConfig FighterSkills;
        public PerkConfig Perks;
        public RogueSkillsConfig RogueSkills;
        public WizardSpellsConfig WizardSpells;
        public RangerSkillsConfig RangerSkills;
        /// <summary>Loot interactions (manor only).</summary>
        public LootConfig Loot;
        /// <summary>Enemy types by kind (manor only). Null = every spawn is a bandit.</summary>
        public EnemyRoster Enemies;
        /// <summary>Night lighting, fog and torches (manor only). Null = the plain greybox moonlight.</summary>
        public AtmosphereConfig Atmosphere;
        /// <summary>The city seen beyond the yard (manor only). Null = no city.</summary>
        public CityConfig City;
        /// <summary>Sound effects and ambience. Null = silent.</summary>
        public AudioConfig Audio;
        /// <summary>The shop and unlock prices (step 7). Null = no shop, everything unlocked.</summary>
        public ShopConfig Shop;
        /// <summary>Real models for props (sword, chests, torches...). Null or empty slots keep the greybox shapes.</summary>
        public PropModels Props;
    }

    /// <summary>Greybox materials. Any may be null (the primitive's default material is kept).</summary>
    public struct ArenaMaterials
    {
        public Material Floor;
        public Material Wall;
        public Material Pillar;
        public Material Bandit;
        public Material Sword;
        public Material Chest;
        public Material Gold;
        public Material Exit;
        /// <summary>Barred (closed) exits, manor only.</summary>
        public Material ClosedExit;
        /// <summary>Roof beams and torch handles (manor only, step 6).</summary>
        public Material Roof;
        /// <summary>Torch brackets (manor only, step 6).</summary>
        public Material Iron;
        /// <summary>Emissive torch flames (manor only, step 6).</summary>
        public Material Flame;
        /// <summary>Plaster ceiling panels (manor only).</summary>
        public Material Plaster;
        /// <summary>Ceiling boards between the beams (manor only; falls back to <see cref="Roof"/>).</summary>
        public Material CeilingBoards;
        /// <summary>Ceiling beams, joists, girders and coffer ribs (manor only; falls back to <see cref="Roof"/>).</summary>
        public Material CeilingTimber;
        /// <summary><see cref="CeilingTimber"/> with its grain running up the picture, for the undersides of beams that run north and south (manor only; see <see cref="Timbers"/>).</summary>
        public Material CeilingTimberUp;
        /// <summary>The stone web of the vaults (manor only; falls back to <see cref="Pillar"/>).</summary>
        public Material CeilingStone;
        /// <summary>Lime plaster for timber-framed walls (manor only; null = the kit's bricks).</summary>
        public Material LimePlaster;
        /// <summary>Cobbles under the open sky (manor only).</summary>
        public Material Street;
        /// <summary>Rough stone for walls that face the open sky (manor only).</summary>
        public Material OuterStone;
        /// <summary>Upright oak (posts, studs, pillars): grain running up, unlike <see cref="CeilingTimber"/>.</summary>
        public Material FrameTimber;
        /// <summary><see cref="FrameTimber"/> with its grain lying level, for sills, rails and lintels (manor only; see <see cref="Timbers"/>).</summary>
        public Material FrameTimberLevel;
        /// <summary><see cref="FrameTimber"/> laid on by a timber's own measure, for braces (manor only; see <see cref="Timbers"/>).</summary>
        public Material BraceTimber;
        /// <summary>Rooms of stone in the house (manor only; null = plaster and oak there too): their walls, their floors, and the dressed stone of door frames, plinths and ribs, which is laid on in metres. Each also in the pale stone of the chapel.</summary>
        public Material StoneWall, StoneFloor, DressedStone, PaleStoneWall, PaleStoneFloor, PaleDressedStone;
        /// <summary>The catacombs' scanned stone, put over the dungeon kit's own walls, floors and trims (undercity only; null = the kit's look).</summary>
        public Material CatacombWall, CatacombFloor, CatacombTrim, CatacombShaft, CatacombLifted;
        /// <summary>What the undercity's rooms are built of, by the number of their <see cref="StoneKind"/> (undercity only; see <see cref="StoneOf"/>).</summary>
        public KitStone[] KitStones;
        /// <summary>The night as it is seen from under the ground, and water that stands in a drain (undercity only; see <see cref="WaysOut"/>).</summary>
        public Material Night, StillWater;
        /// <summary>What there is outside the manor's gates: bare earth, grass, the bark of a tree, rope, linen, and the far side of the city as it stands against the sky (manor only; see <see cref="WaysOut"/>).</summary>
        public Material Earth, Grass, Bark, Rope, Linen, Skyline;
        /// <summary>The city's roofs, back walls and window glass (manor only; see <see cref="CityBuilder"/>).</summary>
        public Material Slate, Thatch, Planks, WindowLit, WindowDark;

        /// <summary>What a kit room built of <paramref name="kind"/> is drawn with. Where that kind has none of its own, it is the catacombs' stone.</summary>
        public KitStone StoneOf(StoneKind kind)
        {
            KitStone own = KitStones != null && (int)kind < KitStones.Length ? KitStones[(int)kind] : default;
            return new KitStone(own.Wall != null ? own.Wall : CatacombWall, own.Floor != null ? own.Floor : CatacombFloor, own.Trim != null ? own.Trim : CatacombTrim,
                own.Wall != null ? own.Shaft : CatacombShaft, own.Wall != null ? own.Lifted : CatacombLifted);   // these two are of what the walls are
        }
    }

    /// <summary>The stone of a kit room: its walls and vaults, its floor, the feet and heads of its piers, its ribs and its door frames, the shafts of its free pillars, and the stone of its walls lifted, for those that look east or west (see <see cref="KitWalls"/>).</summary>
    public readonly struct KitStone
    {
        public readonly Material Wall, Floor, Trim, Shaft, Lifted;

        public KitStone(Material wall, Material floor, Material trim, Material shaft = null, Material lifted = null)
        {
            Wall = wall;
            Floor = floor;
            Trim = trim;
            Shaft = shaft;
            Lifted = lifted;
        }

        /// <summary>The stone of a wall that looks <paramref name="looks"/>.</summary>
        public Material WallThat(Vector3 looks) => Lifted != null && Mathf.Abs(looks.x) > Mathf.Abs(looks.z) ? Lifted : Wall;
    }

    /// <summary>What <see cref="ArenaBuilder.Build"/> created.</summary>
    public sealed class ArenaRefs
    {
        public GameObject Root;
        public FighterController Player;
        public CombatHud Hud;
        public Step1Session Session;
        /// <summary>The raid loop, or null for a plain step-1 arena.</summary>
        public RaidSession Raid;
        /// <summary>The room-and-door map, manor only.</summary>
        public ManorNavigator Navigator;
        public readonly List<BanditAI> Bandits = new List<BanditAI>();
    }

    /// <summary>
    /// Builds the step-1 greybox room (floor, walls, pillars, moonlight), the fighter,
    /// the bandits, the HUD and the session controller from placeholder cubes and capsules.
    /// Works in edit mode (the editor menu saves the result as a scene) and in play mode
    /// (PlayMode tests build a fresh arena).
    /// </summary>
    public static class ArenaBuilder
    {
        /// <summary>Builds the whole arena under a new root object.</summary>
        public static ArenaRefs Build(ArenaConfigs c, ArenaMaterials m)
        {
            var refs = new ArenaRefs { Root = new GameObject("Step1Arena") };
            Transform root = refs.Root.transform;
            ArenaConfig a = c.Arena;

            BuildRoom(root, a, m);
            BuildLight(root, a);

            refs.Player = BuildPlayer(root, c, m, a.PlayerSpawn, 0f);

            var banditParent = new GameObject("Bandits").transform;
            banditParent.SetParent(root, false);
            foreach (Vector3 spawn in a.BanditSpawns)
                refs.Bandits.Add(SpawnBandit(c.Bandit, a, refs.Player, spawn, banditParent, m.Bandit, m.Sword, false));

            BuildHudAndSession(root, c, m, refs, banditParent, null);

            if (c.Raid != null && c.Lockpick != null)
            {
                var parent = new GameObject("Raid").transform;
                parent.SetParent(root, false);
                var chests = new LockedChest[c.Raid.Chests.Length];
                for (int i = 0; i < chests.Length; i++) chests[i] = BuildChest(parent, "LockedChest" + i, c.Raid.Chests[i], m, c.Props);
                ExitPoint exit = BuildExit(parent, "Exit", c.Raid.ExitPosition, c.Raid.ExitYaw, 2.2f, m, c.Raid.ExitColor, c.Raid.ExitColor);
                refs.Raid = BuildRaidSession(root, c, refs, chests, new[] { exit }, null);
            }

            // Colliders were moved after creation: make physics see them before the first raycast.
            Physics.SyncTransforms();
            return refs;
        }

        /// <summary>Adds the combat HUD and the step-1 session (debug keys) to <paramref name="root"/>.</summary>
        internal static void BuildHudAndSession(Transform root, ArenaConfigs c, ArenaMaterials m, ArenaRefs refs,
            Transform banditParent, ManorNavigator navigator)
        {
            var hudGo = new GameObject("HUD");
            hudGo.transform.SetParent(root, false);
            refs.Hud = hudGo.AddComponent<CombatHud>();
            refs.Hud.Configure(refs.Player, c.Hud);
            if (c.Audio != null) hudGo.AddComponent<GameAudio>().Configure(c.Audio, refs.Player);

            var sessionGo = new GameObject("Step1Session");
            sessionGo.transform.SetParent(root, false);
            refs.Session = sessionGo.AddComponent<Step1Session>();
            refs.Session.Configure(c.Arena, c.Bandit, refs.Player, banditParent, m.Bandit, m.Sword);
            refs.Session.SetNavigator(navigator);
        }

        /// <summary>Adds the raid loop (stash, lockpicking, exits) wired to the given chests and exits.</summary>
        internal static RaidSession BuildRaidSession(Transform root, ArenaConfigs c, ArenaRefs refs,
            LockedChest[] chests, ExitPoint[] exits, ManorNavigator navigator)
        {
            var sessionGo = new GameObject("RaidSession");
            sessionGo.transform.SetParent(root, false);
            var raid = sessionGo.AddComponent<RaidSession>();
            raid.Configure(c.Raid, c.Lockpick, refs.Player, refs.Hud, refs.Session, chests, exits);
            raid.SetShop(c.Shop);
            var pause = sessionGo.AddComponent<UI.PauseMenu>();
            pause.Configure(refs.Player, raid, refs.Session);
            sessionGo.AddComponent<UI.InventoryScreen>().Configure(refs.Player, raid, c.Raid, c.Shop, pause);
            raid.SetNavigator(navigator);
            return raid;
        }

        /// <summary>A greybox chest with a hinged lid and hidden treasure. The lock faces local +Z.</summary>
        internal static LockedChest BuildChest(Transform parent, string name, ChestSpot spot, ArenaMaterials m, PropModels props = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = spot.Position;
            go.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f);
            if (props != null && props.Chest != null)
            {
                // The real chest: an invisible box keeps the collider; the model's own clip opens the lid.
                GameObject box = Primitive(PrimitiveType.Cube, "Body", go.transform, new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.6f, 0.7f), m.Chest, true);
                box.GetComponent<Renderer>().enabled = false;
                GameObject model = ModelFit.Place(props.Chest, go.transform, ModelFit.Measure.Width, props.ChestWidth, props.ChestYaw,
                    measurePart: props.ChestBodyPart, keepAnimation: true);
                var treasure = new List<GameObject>();
                string[] hidden = (props.ChestTreasureParts ?? "").Split(',');
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                    foreach (string h in hidden)
                        if (h.Length > 0 && r.name.IndexOf(h.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            r.gameObject.SetActive(false);
                            treasure.Add(r.gameObject);
                        }
                var clip = model.GetComponentInChildren<Animation>();
                if (clip != null) clip.playAutomatically = false;
                var modelChest = go.AddComponent<LockedChest>();
                modelChest.Configure(null, null);
                modelChest.SetModel(clip, treasure.ToArray());
                return modelChest;
            }
            Primitive(PrimitiveType.Cube, "Body", go.transform, new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.6f, 0.7f), m.Chest, true);
            // The lid hinges along the back edge (local -Z).
            var hinge = new GameObject("LidHinge").transform;
            hinge.SetParent(go.transform, false);
            hinge.localPosition = new Vector3(0f, 0.6f, -0.35f);
            Primitive(PrimitiveType.Cube, "Lid", hinge, new Vector3(0f, 0.08f, 0.35f), new Vector3(1.14f, 0.16f, 0.74f), m.Chest);
            Primitive(PrimitiveType.Cube, "Lock", go.transform, new Vector3(0f, 0.5f, 0.36f), new Vector3(0.16f, 0.2f, 0.04f), m.Sword);
            GameObject gold = Primitive(PrimitiveType.Cube, "Treasure", go.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.8f, 0.08f, 0.45f), m.Gold);
            var chest = go.AddComponent<LockedChest>();
            chest.Configure(hinge, gold);
            return chest;
        }

        /// <summary>
        /// An exit gate: a timber doorway (two posts and a lintel, strapped with iron) across a wall gap
        /// of <paramref name="width"/>, with a lantern on each post whose glass glows while the exit is
        /// open. Local X runs along the wall and local +Z points into the room. An invisible blocker
        /// <paramref name="stops"/> metres behind it stops the player walking out; bars close the gap while the exit is shut.
        /// </summary>
        internal static ExitPoint BuildExit(Transform parent, string name, Vector3 position, float yaw, float width,
            ArenaMaterials m, Color openColor, Color closedColor, float stops = 0.75f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            float half = width * 0.5f - 0.2f;
            // Playtest 2026-12-14: the glowing green slabs read as greybox. The doorway is now timber
            // and iron; only the lantern glass carries the exit's colour.
            Timbers.Wood timber = m.FrameTimber != null ? Timbers.Frames(m) : new Timbers.Wood(m.Chest != null ? m.Chest : m.Exit, null);
            Material iron = m.Iron != null ? m.Iron : m.Sword;
            const float Post = 0.26f, Height = 2.6f;
            Timbers.Make("PostLeft", go.transform, new Vector3(-half, Height * 0.5f, 0f), new Vector3(Post, Height, Post), timber);
            Timbers.Make("PostRight", go.transform, new Vector3(half, Height * 0.5f, 0f), new Vector3(Post, Height, Post), timber);
            Timbers.Make("Lintel", go.transform, new Vector3(0f, Height + 0.14f, 0f), new Vector3(half * 2f + Post + 0.3f, 0.28f, Post + 0.04f), timber);
            ExitIron.Fittings(go.transform, half, Post, Height, iron);
            var glow = new List<Renderer>();
            foreach (float side in new[] { -1f, 1f })
            {
                // A lantern hangs from a hook on the room side of each post.
                var lantern = new GameObject(side < 0f ? "LanternLeft" : "LanternRight").transform;
                lantern.SetParent(go.transform, false);
                lantern.localPosition = new Vector3(side * half, 1.95f, Post * 0.5f + ExitIron.LanternOff);
                ExitIron.Lantern(lantern, iron);
                glow.Add(Primitive(PrimitiveType.Cube, "Glass", lantern, Vector3.zero, new Vector3(0.14f, 0.26f, 0.14f), m.Exit).GetComponent<Renderer>());
            }

            GameObject blocker = Primitive(PrimitiveType.Cube, "Blocker", go.transform, new Vector3(0f, 1.5f, -stops - 0.15f), new Vector3(width + 0.5f, 3f, 0.3f), null, true);
            blocker.GetComponent<Renderer>().enabled = false;

            var bars = new GameObject("Bars").transform;
            bars.SetParent(go.transform, false);
            Primitive(PrimitiveType.Cube, "BarCollider", bars, new Vector3(0f, 1.3f, 0f), new Vector3(half * 2f, 2.6f, 0.1f), null, true)
                .GetComponent<Renderer>().enabled = false;
            ExitIron.Gate(bars, half - Post * 0.5f, iron);

            var exit = go.AddComponent<ExitPoint>();
            exit.Configure(name, glow.ToArray(), openColor, closedColor, bars.gameObject);
            return exit;
        }

        /// <summary>Creates one bandit facing the target. <paramref name="alert"/> makes it aware at once.</summary>
        public static BanditAI SpawnBandit(BanditConfig config, ArenaConfig arena, FighterController target,
            Vector3 position, Transform parent, Material bodyMaterial, Material steelMaterial, bool alert,
            ManorNavigator navigator = null)
        {
            var go = new GameObject(config.Kind == EnemyKind.Bandit ? "Bandit" : config.Kind.ToString());
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * config.BodyScale;
            if (target != null)
            {
                Vector3 look = target.transform.position - position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(look);
            }

            var cc = go.AddComponent<CharacterController>();
            cc.radius = 0.35f;
            // At high frame rates a frame's step is under the 1 mm default and would be dropped.
            cc.minMoveDistance = 0f;
            float h = config.BodyHeight;
            cc.height = h;
            cc.center = new Vector3(0f, h * 0.5f, 0f);
            RebuildCapsule(cc);

            GameObject body;
            GameObject head = null;
            Transform arm;
            if (config.Quadruped)
            {
                // The dire hound: a low body lying along its length, a head, jaws.
                body = Primitive(PrimitiveType.Capsule, "Body", go.transform, new Vector3(0f, h * 0.55f, 0f), new Vector3(0.5f, 0.6f, 0.5f), bodyMaterial);
                body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                head = Primitive(PrimitiveType.Cube, "Head", go.transform, new Vector3(0f, h * 0.75f, 0.6f), new Vector3(0.3f, 0.3f, 0.4f), bodyMaterial);
                arm = new GameObject("WeaponArm").transform;
                arm.SetParent(go.transform, false);
                arm.localPosition = new Vector3(0f, h * 0.6f, 0.75f);
                Primitive(PrimitiveType.Cube, "Jaws", arm, new Vector3(0f, 0f, 0.1f), new Vector3(0.18f, 0.06f, 0.2f), steelMaterial);
            }
            else
            {
                body = Primitive(PrimitiveType.Capsule, "Body", go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), bodyMaterial);
                if (config.Kind == EnemyKind.Ghoul) body.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);   // hunched
                Primitive(PrimitiveType.Cube, "Visor", go.transform, new Vector3(0f, 1.55f, 0.3f), new Vector3(0.32f, 0.08f, 0.1f), steelMaterial);
                arm = new GameObject("WeaponArm").transform;
                arm.SetParent(go.transform, false);
                arm.localPosition = new Vector3(0.42f, 1.3f, 0.1f);
                if (config.Staff)
                    Primitive(PrimitiveType.Cube, "Staff", arm, new Vector3(0f, 0.2f, 0.2f), new Vector3(0.06f, 0.06f, 1.5f), steelMaterial);
                else if (config.Kind != EnemyKind.Ghoul && config.WeaponModel != null)
                {
                    GameObject blade = Object.Instantiate(config.WeaponModel, arm);
                    blade.name = "BladeModel";
                    blade.transform.localPosition = new Vector3(0f, 0f, 0.1f);
                    blade.transform.localRotation = Quaternion.Euler(config.WeaponModelEuler);
                    blade.transform.localScale = Vector3.one * config.WeaponModelScale;
                    foreach (Animation anim in blade.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(anim);
                }
                else if (config.Kind != EnemyKind.Ghoul)
                    Primitive(PrimitiveType.Cube, "Blade", arm, new Vector3(0f, 0f, 0.5f), new Vector3(0.05f, 0.05f, 0.9f), steelMaterial);
                if (config.Shield && config.ShieldModel != null)
                {
                    var holder = new GameObject("Shield").transform;
                    holder.SetParent(go.transform, false);
                    holder.localPosition = new Vector3(-0.42f, 0.62f, 0.3f);
                    ModelFit.Place(config.ShieldModel, holder, ModelFit.Measure.Height, config.ShieldModelHeight, config.ShieldModelYaw);
                }
                else if (config.Shield)
                    Primitive(PrimitiveType.Cube, "Shield", go.transform, new Vector3(-0.45f, 1.1f, 0.25f), new Vector3(0.08f, 0.7f, 0.55f), steelMaterial);
            }

            var ai = go.AddComponent<BanditAI>();
            Color bodyColor = config.BodyColor.a > 0f ? config.BodyColor : arena.BanditColor;
            Renderer[] tinted = head != null
                ? new[] { body.GetComponent<Renderer>(), head.GetComponent<Renderer>() }
                : new[] { body.GetComponent<Renderer>() };
            ai.Configure(config, target, tinted, arm, bodyColor, arena.BanditTelegraphColor);
            if (config.Model != null)
                EnemyModel.Attach(ai, config, go.GetComponentsInChildren<Renderer>());
            ai.SetNavigator(navigator);
            if (alert) ai.Alert();
            return ai;
        }

        private static void BuildRoom(Transform root, ArenaConfig a, ArenaMaterials m)
        {
            var room = new GameObject("GreyboxRoom").transform;
            room.SetParent(root, false);
            float w = a.RoomSize.x, d = a.RoomSize.y, h = a.WallHeight, t = a.WallThickness;

            Primitive(PrimitiveType.Cube, "Floor", room, new Vector3(0f, -0.25f, 0f), new Vector3(w + 2f * t, 0.5f, d + 2f * t), m.Floor, true);
            Primitive(PrimitiveType.Cube, "WallNorth", room, new Vector3(0f, h * 0.5f, d * 0.5f + t * 0.5f), new Vector3(w + 2f * t, h, t), m.Wall, true);
            Primitive(PrimitiveType.Cube, "WallSouth", room, new Vector3(0f, h * 0.5f, -d * 0.5f - t * 0.5f), new Vector3(w + 2f * t, h, t), m.Wall, true);
            Primitive(PrimitiveType.Cube, "WallEast", room, new Vector3(w * 0.5f + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), m.Wall, true);
            Primitive(PrimitiveType.Cube, "WallWest", room, new Vector3(-w * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), m.Wall, true);

            for (int i = 0; i < a.Pillars.Length; i++)
            {
                Vector2 p = a.Pillars[i];
                Primitive(PrimitiveType.Cube, "Pillar" + i, room, new Vector3(p.x, a.PillarSize.y * 0.5f, p.y), a.PillarSize, m.Pillar, true);
            }
        }

        internal static void BuildLight(Transform root, ArenaConfig a)
        {
            var go = new GameObject("Moonlight");
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.Euler(a.SunEuler);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = a.SunColor;
            light.intensity = a.SunIntensity;
            light.shadows = LightShadows.Soft;

            if (a.FillIntensity <= 0f) return;
            var fillGo = new GameObject("FillLight");
            fillGo.transform.SetParent(root, false);
            fillGo.transform.rotation = Quaternion.Euler(a.FillEuler);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = a.FillColor;
            fill.intensity = a.FillIntensity;
            fill.shadows = LightShadows.None;
        }

        internal static FighterController BuildPlayer(Transform root, ArenaConfigs c, ArenaMaterials m, Vector3 spawn, float yaw)
        {
            FighterConfig f = c.Fighter;
            var go = new GameObject("Player");
            go.transform.SetParent(root, false);
            go.transform.position = spawn;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.radius = 0.35f;
            // At high frame rates a frame's step is under the 1 mm default and would be dropped.
            cc.minMoveDistance = 0f;
            cc.height = f.StandingHeight;
            cc.center = new Vector3(0f, f.StandingHeight * 0.5f, 0f);
            cc.stepOffset = 0.3f;
            RebuildCapsule(cc);

            var registry = go.AddComponent<EngagementRegistry>();

            var eyes = new GameObject("Eyes").transform;
            eyes.SetParent(go.transform, false);
            eyes.localPosition = new Vector3(0f, f.StandingHeight - f.EyeOffsetFromTop, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(eyes, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = Core.ViewAngle.Vertical(90f, Core.ViewAngle.ReferenceAspect);
            // Without this HDRP draws no anti-aliasing at all and every edge stair-steps.
            var hd = camGo.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
            hd.antialiasing = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            hd.SMAAQuality = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.SMAAQualityLevel.High;
            camGo.AddComponent<AudioListener>();

            // Placeholder longsword until the P1 model arrives: grip, crossguard, blade.
            var viewModel = new GameObject("SwordViewModel").transform;
            viewModel.SetParent(camGo.transform, false);
            viewModel.localPosition = new Vector3(0.32f, -0.38f, 0.55f);
            viewModel.localRotation = Quaternion.Euler(35f, 0f, -15f);
            if (c.Props != null && c.Props.Longsword != null)
            {
                GameObject swordModel = Object.Instantiate(c.Props.Longsword, viewModel);
                swordModel.name = "LongswordModel";
                swordModel.transform.localPosition = c.Props.LongswordOffset;
                swordModel.transform.localRotation = Quaternion.Euler(c.Props.LongswordEuler);
                swordModel.transform.localScale = Vector3.one * c.Props.LongswordScale;
                foreach (Animation anim in swordModel.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(anim);
            }
            else
            {
                ViewModelPart("Grip", viewModel, new Vector3(0f, -0.08f, 0f), new Vector3(0.035f, 0.2f, 0.035f), m.Sword);
                ViewModelPart("Crossguard", viewModel, new Vector3(0f, 0.04f, 0f), new Vector3(0.24f, 0.035f, 0.05f), m.Sword);
                ViewModelPart("Blade", viewModel, new Vector3(0f, 0.6f, 0f), new Vector3(0.055f, 1.05f, 0.012f), m.Sword);
            }

            var sword = go.AddComponent<LongswordAttack>();
            var fighter = go.AddComponent<FighterController>();
            fighter.Configure(f, c.Overwhelmed, eyes, sword, registry);
            sword.Configure(c.Longsword, fighter, viewModel);
            var ranged = go.AddComponent<RangedAttack>();
            ranged.enabled = false;   // a bow class turns it on
            var caster = go.AddComponent<SkillCaster>();
            caster.Configure(fighter, viewModel, c.Roster, c.Vanish, c.Blink, c.FighterSkills, c.Perks, c.RogueSkills, c.WizardSpells, c.RangerSkills);
            return fighter;
        }

        private static void ViewModelPart(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var part = Primitive(PrimitiveType.Cube, name, parent, pos, scale, mat);
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>
        /// Switches a CharacterController off and on so physics rebuilds its capsule from the size just set.
        /// Without it the capsule sometimes kept its default centre (sunk into the floor), so shots at
        /// head height passed over enemies.
        /// </summary>
        internal static void RebuildCapsule(CharacterController cc)
        {
            cc.enabled = false;
            cc.enabled = true;
        }

        internal static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos,
            Vector3 scale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}

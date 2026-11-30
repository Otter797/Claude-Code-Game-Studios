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
                for (int i = 0; i < chests.Length; i++) chests[i] = BuildChest(parent, "LockedChest" + i, c.Raid.Chests[i], m);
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
            raid.SetNavigator(navigator);
            return raid;
        }

        /// <summary>A greybox chest with a hinged lid and hidden treasure. The lock faces local +Z.</summary>
        internal static LockedChest BuildChest(Transform parent, string name, ChestSpot spot, ArenaMaterials m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = spot.Position;
            go.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f);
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
        /// A greybox exit gate: two posts and a lintel across a wall gap of <paramref name="width"/>.
        /// Local X runs along the wall and local +Z points into the room. An invisible blocker
        /// just outside stops the player walking out; bars close the gap while the exit is shut.
        /// </summary>
        internal static ExitPoint BuildExit(Transform parent, string name, Vector3 position, float yaw, float width,
            ArenaMaterials m, Color openColor, Color closedColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            float half = width * 0.5f - 0.2f;
            var glow = new List<Renderer>
            {
                Primitive(PrimitiveType.Cube, "PostLeft", go.transform, new Vector3(-half, 1.3f, 0f), new Vector3(0.25f, 2.6f, 0.25f), m.Exit).GetComponent<Renderer>(),
                Primitive(PrimitiveType.Cube, "PostRight", go.transform, new Vector3(half, 1.3f, 0f), new Vector3(0.25f, 2.6f, 0.25f), m.Exit).GetComponent<Renderer>(),
                Primitive(PrimitiveType.Cube, "Lintel", go.transform, new Vector3(0f, 2.7f, 0f), new Vector3(half * 2f + 0.25f, 0.25f, 0.25f), m.Exit).GetComponent<Renderer>(),
            };

            GameObject blocker = Primitive(PrimitiveType.Cube, "Blocker", go.transform, new Vector3(0f, 1.5f, -0.9f), new Vector3(width + 0.5f, 3f, 0.3f), null, true);
            blocker.GetComponent<Renderer>().enabled = false;

            var bars = new GameObject("Bars").transform;
            bars.SetParent(go.transform, false);
            Material barMat = m.ClosedExit != null ? m.ClosedExit : m.Sword;
            Primitive(PrimitiveType.Cube, "BarCollider", bars, new Vector3(0f, 1.3f, 0f), new Vector3(half * 2f, 2.6f, 0.1f), null, true)
                .GetComponent<Renderer>().enabled = false;
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(-half + 0.25f, half - 0.25f, i / 4f);
                Primitive(PrimitiveType.Cube, "Bar" + i, bars, new Vector3(x, 1.3f, 0f), new Vector3(0.08f, 2.6f, 0.08f), barMat);
            }
            Primitive(PrimitiveType.Cube, "Crossbar", bars, new Vector3(0f, 1.6f, 0f), new Vector3(half * 2f, 0.1f, 0.1f), barMat);

            var exit = go.AddComponent<ExitPoint>();
            exit.Configure(name, glow.ToArray(), openColor, closedColor, bars.gameObject);
            return exit;
        }

        /// <summary>Creates one bandit facing the target. <paramref name="alert"/> makes it aware at once.</summary>
        public static BanditAI SpawnBandit(BanditConfig config, ArenaConfig arena, FighterController target,
            Vector3 position, Transform parent, Material bodyMaterial, Material steelMaterial, bool alert,
            ManorNavigator navigator = null)
        {
            var go = new GameObject("Bandit");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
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
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var body = Primitive(PrimitiveType.Capsule, "Body", go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), bodyMaterial);
            Primitive(PrimitiveType.Cube, "Visor", go.transform, new Vector3(0f, 1.55f, 0.3f), new Vector3(0.32f, 0.08f, 0.1f), steelMaterial);

            var arm = new GameObject("WeaponArm").transform;
            arm.SetParent(go.transform, false);
            arm.localPosition = new Vector3(0.42f, 1.3f, 0.1f);
            Primitive(PrimitiveType.Cube, "Blade", arm, new Vector3(0f, 0f, 0.5f), new Vector3(0.05f, 0.05f, 0.9f), steelMaterial);

            var ai = go.AddComponent<BanditAI>();
            ai.Configure(config, target, new[] { body.GetComponent<Renderer>() }, arm, arena.BanditColor, arena.BanditTelegraphColor);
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

            var registry = go.AddComponent<EngagementRegistry>();

            var eyes = new GameObject("Eyes").transform;
            eyes.SetParent(go.transform, false);
            eyes.localPosition = new Vector3(0f, f.StandingHeight - f.EyeOffsetFromTop, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(eyes, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 75f;
            camGo.AddComponent<AudioListener>();

            // Placeholder longsword until the P1 model arrives: grip, crossguard, blade.
            var viewModel = new GameObject("SwordViewModel").transform;
            viewModel.SetParent(camGo.transform, false);
            viewModel.localPosition = new Vector3(0.32f, -0.38f, 0.55f);
            viewModel.localRotation = Quaternion.Euler(35f, 0f, -15f);
            ViewModelPart("Grip", viewModel, new Vector3(0f, -0.08f, 0f), new Vector3(0.035f, 0.2f, 0.035f), m.Sword);
            ViewModelPart("Crossguard", viewModel, new Vector3(0f, 0.04f, 0f), new Vector3(0.24f, 0.035f, 0.05f), m.Sword);
            ViewModelPart("Blade", viewModel, new Vector3(0f, 0.6f, 0f), new Vector3(0.055f, 1.05f, 0.012f), m.Sword);

            var sword = go.AddComponent<LongswordAttack>();
            var fighter = go.AddComponent<FighterController>();
            fighter.Configure(f, c.Overwhelmed, eyes, sword, registry);
            sword.Configure(c.Longsword, fighter, viewModel);
            var caster = go.AddComponent<SkillCaster>();
            caster.Configure(fighter, viewModel, c.Roster, c.Vanish, c.Blink);
            return fighter;
        }

        private static void ViewModelPart(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var part = Primitive(PrimitiveType.Cube, name, parent, pos, scale, mat);
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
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

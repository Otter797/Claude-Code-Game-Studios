using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// The pictures, the mirror and the loot portraits of the built manor. Each rests on its wall,
    /// on the plaster or on the timbers, and none is sunk into either. (They once were: the
    /// portraits and the mirror stood inside their walls and the frames hung off them.)
    /// </summary>
    public class WallHungPiecesTests
    {
        private ArenaRefs _manor;
        private ArenaConfigs _configs;
        private ArenaMaterials _materials;
        private readonly List<Object> _owned = new List<Object>();

        private T Make<T>() where T : ScriptableObject
        {
            T made = ScriptableObject.CreateInstance<T>();
            _owned.Add(made);
            return made;
        }

        // A flat board stands in for a picture model. It waits under the floor, out of everything's way.
        private GameObject Board(string name, float width)
        {
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = name;
            Object.DestroyImmediate(board.GetComponent<Collider>());
            board.transform.position = new Vector3(0f, -50f, 0f);
            board.transform.localScale = new Vector3(width, 1f, 0.06f);
            _owned.Add(board);
            return board;
        }

        private static DecorEntry Entry(string id, GameObject model, float height) =>
            new DecorEntry { Id = id, Model = model, Measure = ModelFit.Measure.Height, Size = height };

        [SetUp]
        public void SetUp()
        {
            GameObject board = Board("Board", 0.75f), wide = Board("WideBoard", 3f);
            var decor = Make<DecorCatalog>();
            // A board for each picture and mirror the manor hangs up, whatever they are: a list of names here once missed new ones.
            decor.Entries = ManorDecor.Default().Select(spot => spot.Id).Where(id => id.StartsWith("frame_") || id == "mirror").Distinct()
                .Select(id => id == "frame_wide" ? Entry(id, wide, 0.7f)   // 2.1 m across: wider than the plaster between two studs
                    : Entry(id, board, 1f)).ToArray();
            var props = Make<PropModels>();
            props.Decor = decor;
            _configs = new ArenaConfigs
            {
                Fighter = Make<FighterConfig>(),
                Longsword = Make<LongswordConfig>(),
                Bandit = Make<BanditConfig>(),
                Overwhelmed = Make<OverwhelmedConfig>(),
                Arena = Make<ArenaConfig>(),
                Hud = Make<HudConfig>(),
                Manor = Make<ManorConfig>(),
                Raid = Make<RaidConfig>(),
                Lockpick = Make<LockpickConfig>(),
                Roster = Make<ClassRoster>(),
                Loot = Make<LootConfig>(),
                Props = props,
            };
            var fighter = Make<ClassConfig>();
            fighter.Class = PlayerClass.Fighter;
            fighter.Weapon = _configs.Longsword;
            fighter.WeaponItemId = "longsword";
            _configs.Roster.Classes = new[] { fighter };
            _configs.Loot.PortraitModel = board;
            _configs.Loot.PortraitYaw = 0f;
            // Lime plaster is what makes the builder raise the timber frame, as it does in the game.
            var plaster = new Material(board.GetComponent<Renderer>().sharedMaterial) { name = "Plaster" };
            _owned.Add(plaster);
            _materials = new ArenaMaterials { LimePlaster = plaster };
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            foreach (Object o in _owned) Object.Destroy(o);
            _owned.Clear();
        }

        [Test]
        public void PicturesTheMirrorAndThePortraits_RestOnTheirWalls_NotInsideThem()
        {
            _manor = ManorBuilder.Build(_configs, _materials);
            Transform root = _manor.Root.transform;

            Transform structure = root.Find("Structure");
            Assert.IsNotNull(structure, "the manor has walls");
            var solid = new List<(string name, Bounds bounds)>();
            foreach (Transform t in structure)
                if ((t.name.StartsWith("Wall") || t.name.StartsWith("DoorHead_")) && t.TryGetComponent(out Renderer r)) solid.Add((t.name, r.bounds));
            Transform frame = structure.Find("TimberFrame");
            Assert.IsNotNull(frame, "the manor's walls are timber-framed");
            foreach (Transform t in frame)
                if (t.TryGetComponent(out Renderer r)) solid.Add((t.name, r.bounds));

            var hung = new List<(string name, Bounds bounds)>();
            Transform decor = root.Find("Decor");
            Assert.IsNotNull(decor, "the pictures were placed");
            foreach (Transform piece in decor)
                if (WallHang.TryBounds(piece, out Bounds b)) hung.Add(($"{piece.name} at {piece.position}", b));
            int pictures = hung.Count;
            foreach (Transform piece in root.Find("Loot"))
            {
                if (!piece.TryGetComponent(out LootInteractable loot) || loot.Kind != LootKind.HiddenMechanism) continue;
                foreach (Transform part in piece.GetComponentsInChildren<Transform>())
                    if (part != piece && part.name == "Portrait" && WallHang.TryBounds(part, out Bounds b)) hung.Add(($"the loot '{loot.DisplayName}'", b));
            }
            Assert.GreaterOrEqual(pictures, 6, "the manor's pictures and mirror");
            Assert.GreaterOrEqual(hung.Count - pictures, 2, "the gallery's portrait and the great hall's nailed one");

            var problems = new List<string>();
            foreach ((string name, Bounds bounds) in hung)
            {
                // Sunk in: something solid reaches more than 2 mm into the piece.
                Bounds inner = bounds;
                inner.Expand(-0.004f);
                // Resting: something solid within a centimetre of it (the plaster or a timber's face behind).
                Bounds outer = bounds;
                outer.Expand(0.02f);
                bool rests = false;
                foreach ((string solidName, Bounds s) in solid)
                {
                    if (s.Intersects(inner)) problems.Add($"{name} is sunk into {solidName}");
                    rests |= s.Intersects(outer);
                }
                if (!rests) problems.Add($"{name} hangs in the air, off its wall");
            }
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }
    }
}

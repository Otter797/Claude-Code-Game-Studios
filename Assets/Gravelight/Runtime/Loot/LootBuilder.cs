using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// Builds the greybox loot objects of build step 4 from <see cref="LootSpot"/>s: placeholder
    /// shapes, the interaction component, a glint, clue notes and the treasury portcullis.
    /// </summary>
    public static class LootBuilder
    {
        /// <summary>Everything built.</summary>
        public sealed class Result
        {
            public readonly List<LootInteractable> Loot = new List<LootInteractable>();
            public readonly List<ClueNote> Clues = new List<ClueNote>();
            public Portcullis Portcullis;
        }

        /// <summary>
        /// Builds every spot under <paramref name="parent"/>. A portcullis is built across
        /// <paramref name="portcullisDoor"/> (width <paramref name="doorWidth"/>) when a winch is placed.
        /// Pickpocket spots attach to the sleeping bandits (one each, in order).
        /// </summary>
        public static Result Build(Transform parent, LootSpot[] spots, LootConfig config, IList<BanditAI> sleepers,
            Vector3 portcullisDoor, float doorWidth, bool doorAlongX)
        {
            var result = new Result();
            int sleeper = 0;
            foreach (LootSpot spot in spots)
            {
                if (spot.Kind == LootKind.Winch && result.Portcullis == null)
                    result.Portcullis = BuildPortcullis(parent, portcullisDoor, doorWidth, doorAlongX, config);

                if (spot.Kind == LootKind.Pickpocket)
                {
                    if (sleepers == null || sleeper >= sleepers.Count) continue;
                    BanditAI victim = sleepers[sleeper++];
                    var holder = new GameObject("Pickpocket_" + victim.name);
                    holder.transform.SetParent(parent, false);
                    var p = holder.AddComponent<LootInteractable>();
                    p.Configure(LootKind.Pickpocket, spot.Name, false, null, null, victim: victim);
                    result.Loot.Add(p);
                    continue;
                }

                var go = new GameObject(spot.Name);
                go.transform.SetParent(parent, false);
                go.transform.position = spot.Position;
                go.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f);
                Transform visual = BuildVisual(go.transform, spot, config);
                Renderer glint = BuildGlint(go.transform, config.GlintColor);

                ClueNote clue = null;
                if ((spot.Kind == LootKind.AlchemistSeal || spot.Kind == LootKind.RitualSkulls) && spot.CluePosition != Vector3.zero)
                {
                    var noteGo = new GameObject("ClueNote_" + spot.Name);
                    noteGo.transform.SetParent(parent, false);
                    noteGo.transform.position = spot.CluePosition;
                    Part(noteGo.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.02f, 0.22f), Vector3.zero, new Color(0.85f, 0.8f, 0.65f), false);
                    clue = noteGo.AddComponent<ClueNote>();
                    result.Clues.Add(clue);
                }

                var loot = go.AddComponent<LootInteractable>();
                loot.Configure(spot.Kind, spot.Name, spot.Nailed, glint, visual,
                    spot.Kind == LootKind.Winch ? result.Portcullis : null, null, clue);
                result.Loot.Add(loot);
            }
            return result;
        }

        private static Transform BuildVisual(Transform root, LootSpot spot, LootConfig config)
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root, false);
            switch (spot.Kind)
            {
                case LootKind.Safe:
                    GameObject body = Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.7f), Vector3.zero, new Color(0.22f, 0.23f, 0.25f), true);
                    if (config.SafeModel != null)
                    {
                        // The real safe (step 6); the cube stays as its collider.
                        body.GetComponent<Renderer>().enabled = false;
                        Game.ModelFit.Place(config.SafeModel, visual, Game.ModelFit.Measure.Height, 1.1f, config.SafeModelYaw);
                    }
                    else
                        Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 0.65f, 0.37f), new Vector3(0.22f, 0.03f, 0.22f), new Vector3(90f, 0f, 0f), new Color(0.7f, 0.65f, 0.5f), false);
                    break;
                case LootKind.TrappedChest:
                    Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.6f, 0.7f), Vector3.zero, new Color(0.3f, 0.2f, 0.12f), true);
                    for (int i = 0; i < 4; i++)
                        Part(visual, PrimitiveType.Cube, new Vector3(-0.3f + i * 0.2f, 0.45f, 0.36f), new Vector3(0.02f, 0.25f, 0.02f), Vector3.zero,
                            new[] { Color.red, Color.blue, Color.green, Color.yellow }[i], false);
                    break;
                case LootKind.HiddenMechanism:
                    if (spot.Name.ToLowerInvariant().Contains("book"))
                        Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.2f, -0.1f), new Vector3(1.8f, 2.4f, 0.4f), Vector3.zero, new Color(0.35f, 0.24f, 0.14f), true);
                    else
                    {
                        Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.7f, -0.2f), new Vector3(1.2f, 0.9f, 0.08f), Vector3.zero, new Color(0.55f, 0.42f, 0.18f), false);
                        Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.7f, -0.15f), new Vector3(1.0f, 0.7f, 0.04f), Vector3.zero, new Color(0.25f, 0.3f, 0.35f), false);
                    }
                    break;
                case LootKind.AlchemistSeal:
                {
                    Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 1.2f, -0.2f), new Vector3(0.9f, 0.05f, 0.9f), new Vector3(90f, 0f, 0f), new Color(0.35f, 0.55f, 0.3f), false);
                    GameObject bench = Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0.2f), new Vector3(1.2f, 0.9f, 0.5f), Vector3.zero, new Color(0.3f, 0.28f, 0.26f), true);
                    if (config.AlchemyTableModel != null)
                    {
                        bench.GetComponent<Renderer>().enabled = false;
                        var holder = new GameObject("TableModel").transform;
                        holder.SetParent(visual, false);
                        holder.localPosition = new Vector3(0f, 0f, 0.25f);
                        Game.ModelFit.Place(config.AlchemyTableModel, holder, Game.ModelFit.Measure.LongestHorizontal, 1.5f, config.AlchemyTableYaw);
                    }
                    break;
                }
                case LootKind.RitualSkulls:
                    Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.8f, 0.6f), Vector3.zero, new Color(0.25f, 0.24f, 0.23f), true);
                    for (int i = 0; i < 4; i++)
                    {
                        if (config.SkullModel == null)
                        {
                            Part(visual, PrimitiveType.Sphere, new Vector3(-0.6f + i * 0.4f, 0.95f, 0f), Vector3.one * 0.25f, Vector3.zero, new Color(0.85f, 0.82f, 0.72f), false);
                            continue;
                        }
                        var holder = new GameObject("Skull" + i).transform;
                        holder.SetParent(visual, false);
                        holder.localPosition = new Vector3(-0.6f + i * 0.4f, 0.8f, 0f);
                        Game.ModelFit.Place(config.SkullModel, holder, Game.ModelFit.Measure.Height, 0.24f, config.SkullYaw + (i - 1.5f) * 12f);
                        holder.gameObject.AddComponent<Game.DistanceCull>().Configure(16f);
                    }
                    break;
                case LootKind.PuzzleBox:
                    Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.45f, 0.5f), Vector3.zero, new Color(0.3f, 0.29f, 0.28f), true);
                    Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), new Vector3(0.3f, 0.2f, 0.3f), new Vector3(0f, 30f, 0f), new Color(0.6f, 0.45f, 0.2f), false);
                    break;
                case LootKind.Winch:
                {
                    GameObject drum = Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 0.4f, 0.6f), new Vector3(0f, 0f, 90f), new Color(0.3f, 0.3f, 0.32f), true);
                    if (config.GateModel != null)
                    {
                        drum.GetComponent<Renderer>().enabled = false;
                        Game.ModelFit.Place(config.GateModel, visual, Game.ModelFit.Measure.Height, 1.2f, config.GateGrateYaw, keepOnly: config.GateWinchPart);
                    }
                    else
                        Part(visual, PrimitiveType.Cube, new Vector3(0.5f, 0.9f, 0.3f), new Vector3(0.08f, 0.08f, 0.6f), Vector3.zero, new Color(0.45f, 0.3f, 0.18f), false);
                    break;
                }
                case LootKind.RuneVault:
                    Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.3f, 0f), new Vector3(2.2f, 2.6f, 0.4f), Vector3.zero, new Color(0.28f, 0.3f, 0.38f), true);
                    Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 1.4f, 0.22f), new Vector3(0.9f, 0.02f, 0.9f), new Vector3(90f, 0f, 0f), new Color(0.45f, 0.6f, 0.9f), false);
                    break;
                case LootKind.CursedRelic:
                    Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1.0f, 0.8f), Vector3.zero, new Color(0.35f, 0.33f, 0.3f), true);
                    Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(0.25f, 0.3f, 0.25f), new Vector3(0f, 45f, 0f), new Color(0.4f, 0.75f, 0.35f), false);
                    break;
            }
            return visual;
        }

        private static Renderer BuildGlint(Transform root, Color color)
        {
            GameObject g = Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.45f, 0.45f), Vector3.one * 0.08f, Vector3.zero, color, false);
            g.name = "Glint";
            var r = g.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.enabled = false;
            return r;
        }

        private static Portcullis BuildPortcullis(Transform parent, Vector3 door, float width, bool alongX, LootConfig config = null)
        {
            var go = new GameObject("Portcullis");
            go.transform.SetParent(parent, false);
            go.transform.position = door;
            go.transform.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
            var bars = new GameObject("Bars").transform;
            bars.SetParent(go.transform, false);
            if (config != null && config.GateModel != null)
            {
                // The gate model's grate, as tall as the gap; its sides sink into the walls.
                Game.ModelFit.Place(config.GateModel, bars, Game.ModelFit.Measure.Height, 3.2f, config.GateGrateYaw, keepOnly: config.GateGratePart);
            }
            else
            {
                for (int i = 0; i < 7; i++)
                    Part(bars, PrimitiveType.Cube, new Vector3(-width * 0.5f + 0.15f + i * (width - 0.3f) / 6f, 1.6f, 0f), new Vector3(0.08f, 3.2f, 0.08f), Vector3.zero, new Color(0.25f, 0.25f, 0.27f), false);
                for (int i = 0; i < 3; i++)
                    Part(bars, PrimitiveType.Cube, new Vector3(0f, 0.6f + i * 1f, 0f), new Vector3(width, 0.08f, 0.08f), Vector3.zero, new Color(0.25f, 0.25f, 0.27f), false);
            }
            GameObject blocker = Part(go.transform, PrimitiveType.Cube, new Vector3(0f, 1.6f, 0f), new Vector3(width + 0.2f, 3.2f, 0.25f), Vector3.zero, Color.clear, true);
            blocker.GetComponent<Renderer>().enabled = false;
            var portcullis = go.AddComponent<Portcullis>();
            portcullis.Configure(blocker.GetComponent<Collider>(), bars, 3.2f);
            return portcullis;
        }

        private static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Color color, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<GreyboxTint>().SetColor(color);   // survives saving the scene
            return go;
        }
    }
}

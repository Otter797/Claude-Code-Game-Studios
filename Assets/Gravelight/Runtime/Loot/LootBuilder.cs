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
        /// <summary>Where loot that hangs on a wall expects the wall's face: this far behind its spot, metres.</summary>
        public const float WallBehind = 0.15f;
        /// <summary>How wide the trapped coffer is, metres.</summary>
        public const float CofferWide = 1.1f;

        /// <summary>
        /// True when the cache at <paramref name="spot"/> is hidden by a heap on the floor (loose stones) and not by
        /// something hung on its wall. A heap reaches out into the room.
        /// </summary>
        public static bool IsHeap(LootSpot spot) =>
            spot.Kind == LootKind.HiddenMechanism && spot.Name != null && spot.Name.ToLowerInvariant().Contains("stone");
        // A clue note lies as it was dropped: turned a little, degrees, and clear of the floor by a hair, metres, so that the two do not flicker.
        private const float NoteTurn = 24f, NoteLift = 0.002f;
        /// <summary>What the alchemist's table is under.</summary>
        public const string TableName = "TableModel";
        // Where the back of the alchemist's table stands: this far behind its spot, metres, just clear of the wall's timbers.
        private const float TableBack = 0.02f;
        // The same for the bookcases before a hidden cache. (They stood 12 cm inside the wall.)
        private const float CaseBack = WallBehind - 0.105f;
        /// <summary>Where the vault door's back stands: this far behind its spot, metres (just proud of a timber frame 0.35 m behind).</summary>
        public const float VaultBack = 0.245f;
        // How high the board behind the vault's doors is, as a share of the doors: past their windows, and short of where they begin to arch.
        private const float VaultBoard = 0.75f;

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
                Renderer glint = BuildGlint(go.transform, visual, config);

                ClueNote clue = null;
                if ((spot.Kind == LootKind.AlchemistSeal || spot.Kind == LootKind.RitualSkulls) && spot.CluePosition != Vector3.zero)
                {
                    var noteGo = new GameObject("ClueNote_" + spot.Name);
                    noteGo.transform.SetParent(parent, false);
                    noteGo.transform.position = spot.CluePosition;
                    if (config.CluePaper != null)
                    {
                        Game.ModelFit.Place(config.CluePaper, noteGo.transform, Game.ModelFit.Measure.LongestHorizontal, config.CluePaperLength, 0f)
                            .transform.localPosition += Vector3.up * NoteLift;
                        noteGo.transform.rotation = Quaternion.Euler(0f, NoteTurn, 0f);
                    }
                    else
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
                {
                    GameObject body = Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.8f, 0.55f), Vector3.zero, new Color(0.3f, 0.2f, 0.12f), true);
                    if (config.SafeModel == null)
                    {
                        Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 0.46f, 0.29f), new Vector3(0.2f, 0.02f, 0.2f), new Vector3(90f, 0f, 0f), new Color(0.7f, 0.65f, 0.5f), false);
                        break;
                    }
                    body.GetComponent<Renderer>().enabled = false;
                    GameObject box = Game.ModelFit.Place(config.SafeModel, visual, Game.ModelFit.Measure.Height, config.SafeHeight, 0f);
                    box.transform.localPosition += Vector3.forward * config.SafeAhead;
                    Bounds size = Game.ModelFit.LocalBounds(visual, box);
                    body.transform.localPosition = size.center;   // the block that is bumped into is the model's size
                    body.transform.localScale = size.size;
                    break;
                }
                case LootKind.TrappedChest:
                {
                    GameObject coffer = Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.6f, 0.7f), Vector3.zero, new Color(0.3f, 0.2f, 0.12f), true);
                    float front = 0.35f;
                    if (config.TrapChestModel != null)
                    {
                        coffer.GetComponent<Renderer>().enabled = false;
                        GameObject chest = Game.ModelFit.Place(config.TrapChestModel, visual, Game.ModelFit.Measure.LongestHorizontal, CofferWide, config.TrapChestYaw);
                        if (config.TrapCordModel != null)
                        {
                            TieCords(visual, chest, config);
                            break;
                        }
                        front = Game.ModelFit.LocalBounds(visual, chest).max.z;
                    }
                    // The trap's four cords, taut down the coffer's front.
                    for (int i = 0; i < 4; i++)
                        Part(visual, PrimitiveType.Cylinder, new Vector3(-0.3f + i * 0.2f, 0.45f, front + 0.008f), new Vector3(0.012f, 0.125f, 0.012f), Vector3.zero,
                            new[] { Color.red, Color.blue, Color.green, Color.yellow }[i], false).name = LootInteractable.CordName + i;
                    break;
                }
                case LootKind.HiddenMechanism:
                {
                    // What hides the cache is told by the spot's name: a bookshelf, a tapestry, loose stones, or a picture.
                    string called = spot.Name.ToLowerInvariant();
                    if (called.Contains("book"))
                    {
                        GameObject shelf = Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.2f, -0.1f), new Vector3(1.8f, 2.4f, 0.4f), Vector3.zero, new Color(0.35f, 0.24f, 0.14f), true);
                        if (config.BookshelfModel != null)
                        {
                            // Two bookcases side by side. The right-hand one is a door: it hangs by the front of its outer
                            // side, so that it opens clear of the wall, of whatever stands beside it and of the candle.
                            shelf.GetComponent<Renderer>().enabled = false;
                            for (int i = 0; i < 2; i++)
                            {
                                bool opens = i == 1;
                                var holder = new GameObject(opens ? LootInteractable.CaseDoorName : "Bookcase").transform;
                                holder.SetParent(visual, false);
                                holder.localPosition = new Vector3(-0.6f + i * 1.2f, 0f, -0.05f);
                                GameObject bookcase = Game.ModelFit.Place(config.BookshelfModel, holder, Game.ModelFit.Measure.Height, 2.3f, config.BookshelfYaw, keepOnly: config.BookshelfPart);
                                holder.localPosition += Vector3.back * (CaseBack + Game.ModelFit.LocalBounds(visual, bookcase).min.z);
                                Bounds size = Game.ModelFit.LocalBounds(visual, bookcase);
                                if (!opens)
                                {
                                    shelf.transform.localPosition = size.center;   // the block that is bumped into is the bookcase's size
                                    shelf.transform.localScale = size.size;
                                    continue;
                                }
                                var hinge = new Vector3(size.max.x, 0f, size.max.z);
                                bookcase.transform.localPosition += holder.localPosition - hinge;
                                holder.localPosition = hinge;
                                var blocks = holder.gameObject.AddComponent<BoxCollider>();
                                blocks.center = size.center - hinge;
                                blocks.size = size.size;
                            }
                        }
                    }
                    else if (called.Contains("tapestry") && config.TapestryModel != null)
                    {
                        // Hung flat on the wall, and hinged on its left edge like the pictures: it is drawn aside.
                        var holder = new GameObject("Tapestry").transform;
                        holder.SetParent(visual, false);
                        GameObject cloth = Game.ModelFit.Place(config.TapestryModel, holder, Game.ModelFit.Measure.Height, config.TapestryHeight, config.TapestryYaw,
                            tilt: config.TapestryTilt);
                        Vector3 size = Game.ModelFit.LocalBounds(visual, cloth).size;
                        visual.localPosition = new Vector3(-size.x * 0.5f, 0f, -WallBehind);
                        holder.localPosition = new Vector3(size.x * 0.5f, config.TapestryBottom, size.z * 0.5f + Game.WallHang.Gap);
                    }
                    else if (IsHeap(spot) && config.LooseStonesModel != null)
                    {
                        // A heap on the floor, heaped against the wall: part of it is set into the wall, where it does not show.
                        // Opened, it is dragged aside (see LootInteractable.SlideHeap).
                        var holder = new GameObject(LootInteractable.HeapName).transform;
                        holder.SetParent(visual, false);
                        GameObject heap = Game.ModelFit.Place(config.LooseStonesModel, holder, Game.ModelFit.Measure.Width, config.LooseStonesWidth, config.LooseStonesYaw);
                        Game.ModelFit.Sink(heap, config.LooseStonesSink);
                        Vector3 size = Game.ModelFit.LocalBounds(visual, heap).size;
                        holder.localPosition = new Vector3(0f, 0f, -WallBehind + Game.WallHang.Gap + size.z * (0.5f - config.LooseStonesInset));
                    }
                    else if (config.PortraitModel != null)
                    {
                        // Back to the wall, and hinged on its left edge: it swings out into the room, not through the wall.
                        var holder = new GameObject("Portrait").transform;
                        holder.SetParent(visual, false);
                        GameObject framed = spot.Nailed && config.NailedPortraitModel != null ? config.NailedPortraitModel : config.PortraitModel;
                        GameObject picture = Game.ModelFit.Place(framed, holder, Game.ModelFit.Measure.Height, 1.0f, config.PortraitYaw);
                        Vector3 size = Game.ModelFit.LocalBounds(visual, picture).size;
                        visual.localPosition = new Vector3(-size.x * 0.5f, 0f, -WallBehind);
                        holder.localPosition = new Vector3(size.x * 0.5f, 1.2f, size.z * 0.5f + Game.WallHang.Gap);
                    }
                    else
                    {
                        Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.7f, -0.2f), new Vector3(1.2f, 0.9f, 0.08f), Vector3.zero, new Color(0.55f, 0.42f, 0.18f), false);
                        Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.7f, -0.15f), new Vector3(1.0f, 0.7f, 0.04f), Vector3.zero, new Color(0.25f, 0.3f, 0.35f), false);
                    }
                    break;
                }
                case LootKind.AlchemistSeal:
                {
                    GameObject bench = Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0.2f), new Vector3(1.2f, 0.9f, 0.5f), Vector3.zero, new Color(0.3f, 0.28f, 0.26f), true);
                    var top = new Vector3(0f, 0.9f, 0.2f);
                    float across = 0.45f;
                    if (config.AlchemyTableModel != null)
                    {
                        bench.GetComponent<Renderer>().enabled = false;
                        var holder = new GameObject(TableName).transform;
                        holder.SetParent(visual, false);
                        GameObject table = Game.ModelFit.Place(config.AlchemyTableModel, holder, Game.ModelFit.Measure.Height, config.AlchemyTableHeight, config.AlchemyTableYaw);
                        holder.localPosition = new Vector3(0f, 0f, -TableBack - Game.ModelFit.LocalBounds(visual, table).min.z);
                        Bounds tb = Game.ModelFit.LocalBounds(visual, table);
                        bench.transform.localPosition = tb.center;   // the block that is bumped into is the table's size
                        bench.transform.localScale = tb.size;
                        top = new Vector3(tb.center.x, tb.max.y, tb.center.z);
                        across = tb.size.z * 0.85f;
                    }
                    // The seal: a circle glowing on the table top.
                    Sigil(visual, top + Vector3.up * 0.012f, new Vector3(90f, 0f, 0f), across, config.SealSigil, new Color(0.35f, 0.55f, 0.3f));
                    break;
                }
                case LootKind.RitualSkulls:
                {
                    GameObject slab = Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.8f, 0.6f), Vector3.zero, new Color(0.25f, 0.24f, 0.23f), true);
                    float top = 0.8f, row = 1.2f;
                    bool ownSkulls = false;
                    if (config.ShrineTableModel != null)
                    {
                        Object.DestroyImmediate(slab);
                        string itself = string.IsNullOrEmpty(config.ShrineTableParts) ? "Table" : config.ShrineTableParts.Split(',')[0];   // "table" is in the name of every bone on it
                        GameObject table = Game.ModelFit.Place(config.ShrineTableModel, visual, Game.ModelFit.Measure.Width, config.ShrineTableWidth, config.ShrineTableYaw,
                            keepOnly: config.ShrineTableParts, measurePart: itself);
                        // The table stands on steps, which are climbed: what is walked on is their own shape.
                        foreach (MeshFilter part in table.GetComponentsInChildren<MeshFilter>())
                            if (part.name.IndexOf(itself, System.StringComparison.OrdinalIgnoreCase) >= 0) part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                        // A table that keeps its own skulls has them where its maker laid them, resting on it.
                        foreach (Renderer r in table.GetComponentsInChildren<Renderer>())
                            if (r.name.IndexOf("skull", System.StringComparison.OrdinalIgnoreCase) >= 0) { ownSkulls = true; break; }
                        Bounds tb = Game.ModelFit.LocalBounds(visual, table, itself);
                        top = tb.max.y;
                        row = Mathf.Min(row, tb.size.x * 0.5f);   // any others stay well inside its edges
                    }
                    for (int i = 0; i < 4 && !ownSkulls; i++)
                    {
                        float x = (i - 1.5f) * row / 3f;
                        if (config.SkullModel == null)
                        {
                            Part(visual, PrimitiveType.Sphere, new Vector3(x, top + 0.12f, 0f), Vector3.one * 0.25f, Vector3.zero, new Color(0.85f, 0.82f, 0.72f), false);
                            continue;
                        }
                        var holder = new GameObject("Skull" + i).transform;
                        holder.SetParent(visual, false);
                        holder.localPosition = new Vector3(x, top, 0f);
                        Game.ModelFit.Place(config.SkullModel, holder, Game.ModelFit.Measure.Height, 0.24f, config.SkullYaw + (i - 1.5f) * 12f);
                        holder.gameObject.AddComponent<Game.DistanceCull>().Configure(16f);
                    }
                    break;
                }
                case LootKind.PuzzleBox:
                {
                    GameObject plinth = Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.45f, 0.5f), Vector3.zero, new Color(0.3f, 0.29f, 0.28f), true);
                    GameObject box = Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), new Vector3(0.3f, 0.2f, 0.3f), new Vector3(0f, 30f, 0f), new Color(0.6f, 0.45f, 0.2f), false);
                    GameObject pedestal = null;
                    if (config.PedestalModel != null)
                    {
                        plinth.GetComponent<Renderer>().enabled = false;
                        pedestal = Game.ModelFit.Place(config.PedestalModel, visual, Game.ModelFit.Measure.Height, 0.9f, 0f, keepOnly: config.PedestalPart);
                    }
                    if (config.PuzzleBoxModel != null)
                    {
                        box.GetComponent<Renderer>().enabled = false;
                        var holder = new GameObject("Box").transform;
                        holder.SetParent(visual, false);
                        holder.localPosition = new Vector3(0f, 0.9f, 0f);
                        Game.ModelFit.Place(config.PuzzleBoxModel, holder, Game.ModelFit.Measure.LongestHorizontal, config.PuzzleBoxSize, config.PuzzleBoxYaw);
                        if (pedestal != null) Game.ModelFit.Rest(holder, pedestal);
                    }
                    break;
                }
                case LootKind.Winch:
                {
                    GameObject drum = Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 0.4f, 0.6f), new Vector3(0f, 0f, 90f), new Color(0.3f, 0.3f, 0.32f), true);
                    if (config.WinchModel != null)
                    {
                        // A real winch standing on the floor; a box its size is what the player bumps into.
                        Object.DestroyImmediate(drum);
                        GameObject winch = Game.ModelFit.Place(config.WinchModel, visual, Game.ModelFit.Measure.Height, 0.9f, config.WinchYaw);
                        Bounds wb = Game.ModelFit.LocalBounds(visual, winch);
                        var box = visual.gameObject.AddComponent<BoxCollider>();
                        box.center = wb.center;
                        box.size = wb.size;
                    }
                    else if (config.GateModel != null)
                    {
                        drum.GetComponent<Renderer>().enabled = false;
                        Game.ModelFit.Place(config.GateModel, visual, Game.ModelFit.Measure.Height, 1.2f, config.GateGrateYaw, keepOnly: config.GateWinchPart);
                    }
                    else
                        Part(visual, PrimitiveType.Cube, new Vector3(0.5f, 0.9f, 0.3f), new Vector3(0.08f, 0.08f, 0.6f), Vector3.zero, new Color(0.45f, 0.3f, 0.18f), false);
                    break;
                }
                case LootKind.RuneVault:
                {
                    GameObject slab = Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.3f, 0f), new Vector3(2.2f, 2.6f, 0.4f), Vector3.zero, new Color(0.28f, 0.3f, 0.38f), true);
                    float face = 0.2f;
                    if (config.VaultDoorModel != null)
                    {
                        // A real door, shut, with its back to the wall; the slab stays as its collider.
                        slab.GetComponent<Renderer>().enabled = false;
                        var holder = new GameObject("Door").transform;
                        holder.SetParent(visual, false);
                        GameObject door = Game.ModelFit.Place(config.VaultDoorModel, holder, Game.ModelFit.Measure.Height, 2.6f, config.VaultDoorYaw);
                        var leaves = new List<Transform>(LootInteractable.Leaves(visual));
                        foreach (Transform leaf in leaves) leaf.localRotation = Quaternion.identity;   // the file has them ajar
                        Bounds db = Game.ModelFit.LocalBounds(visual, door);
                        holder.localPosition = new Vector3(-db.center.x, -db.min.y, -VaultBack - db.min.z);
                        face = -VaultBack + db.size.z;
                        slab.transform.localScale = new Vector3(db.size.x, 2.6f, 0.3f);
                        slab.transform.localPosition = new Vector3(0f, 1.3f, face - 0.15f);
                        // What shows once the leaves swing open: the dark inside, in the leaves' own shape, and a plain board
                        // behind it, since the leaves have barred windows and the wall would show through those of both.
                        var within = new Bounds();
                        foreach (Transform leaf in leaves)
                        {
                            GameObject dark = Object.Instantiate(leaf.gameObject, leaf.parent);
                            dark.name = leaf.name + "_dark";
                            dark.transform.position -= visual.forward * 0.03f;
                            foreach (Renderer r in dark.GetComponentsInChildren<Renderer>())
                            {
                                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                                if (config.VaultDark == null) continue;
                                var mats = new Material[r.sharedMaterials.Length];
                                for (int i = 0; i < mats.Length; i++) mats[i] = config.VaultDark;
                                r.sharedMaterials = mats;
                            }
                            if (config.VaultDark == null) Game.ModelFit.Recolor(dark, Color.black);
                            Bounds shade = Game.ModelFit.LocalBounds(visual, dark);
                            if (within.size == Vector3.zero) within = shade;
                            else within.Encapsulate(shade);
                        }
                        if (leaves.Count > 0)
                        {
                            float high = within.size.y * VaultBoard;
                            GameObject board = Part(visual, PrimitiveType.Cube, new Vector3(within.center.x, within.min.y + high * 0.5f, within.min.z - 0.005f), new Vector3(within.size.x * 0.96f, high, 0.01f), Vector3.zero, Color.black, false);
                            board.name = "Dark";
                            var plain = board.GetComponent<Renderer>();
                            plain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            if (config.VaultDark != null) plain.sharedMaterial = config.VaultDark;
                        }
                    }
                    // The ward: a circle glowing on the door. One that is burnt into the wood is put on when a raid begins, see WardRig.
                    if (config.WardMark == null || config.VaultDoorModel == null) Sigil(visual, new Vector3(0f, 1.4f, face + 0.02f), Vector3.zero, config.VaultDoorModel != null ? 1.05f : 0.9f, config.WardSigil, new Color(0.45f, 0.6f, 0.9f));
                    break;
                }
                case LootKind.CursedRelic:
                {
                    GameObject block = Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1.0f, 0.8f), Vector3.zero, new Color(0.35f, 0.33f, 0.3f), true);
                    GameObject idol = Part(visual, PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(0.25f, 0.3f, 0.25f), new Vector3(0f, 45f, 0f), new Color(0.4f, 0.75f, 0.35f), false);
                    idol.name = LootInteractable.RelicName;
                    if (config.RelicAltarModel != null)
                    {
                        block.GetComponent<Renderer>().enabled = false;
                        GameObject altar = Game.ModelFit.Place(config.RelicAltarModel, visual, Game.ModelFit.Measure.Width, 1.6f, config.RelicAltarYaw, keepOnly: config.RelicAltarPart);
                        Game.ModelFit.Swap(altar, config.RelicAltarSwaps);
                        idol.transform.localPosition = new Vector3(0f, Game.ModelFit.LocalBounds(visual, altar).max.y + 0.15f, 0f);
                    }
                    if (config.RelicIdolModel != null)
                    {
                        // The relic itself, resting where the block stood.
                        Vector3 on = idol.transform.localPosition - Vector3.up * 0.15f;
                        Object.DestroyImmediate(idol);
                        var holder = new GameObject(LootInteractable.RelicName).transform;
                        holder.SetParent(visual, false);
                        holder.localPosition = on;
                        Game.ModelFit.Place(config.RelicIdolModel, holder, Game.ModelFit.Measure.Height, 0.3f, config.RelicIdolYaw);
                    }
                    break;
                }
            }
            return visual;
        }

        // The trap's four cords, drawn tight down the coffer's front. Each lies on the wood where that is: the coffer's foot and
        // ledges reach further out.
        private static void TieCords(Transform visual, GameObject coffer, LootConfig config)
        {
            const float Apart = 0.2f, Feel = 0.04f;
            float ahead = Game.ModelFit.ShownBounds(visual, coffer).max.z + 0.1f;
            using (var wood = new Game.ModelSurface(coffer))
                for (int i = 0; i < 4; i++)
                {
                    var at = new Vector3((i - 1.5f) * Apart, config.TrapCordHeight, ahead);
                    float face = float.MinValue;
                    for (int step = -3; step <= 3; step++)
                        if (wood.Meets(visual.TransformPoint(at + Vector3.up * (step * Feel)), -visual.forward, ahead * 2f, out RaycastHit hit))
                            face = Mathf.Max(face, visual.InverseTransformPoint(hit.point).z);
                    if (face == float.MinValue) continue;   // no wood there to tie a cord to
                    GameObject cord = Object.Instantiate(config.TrapCordModel, visual);
                    cord.name = LootInteractable.CordName + i;
                    cord.transform.localPosition = new Vector3(at.x, at.y, face);
                    foreach (Renderer r in cord.GetComponentsInChildren<Renderer>())
                        if (r.name == "Cord" && config.TrapCordColors.Length > 0) r.gameObject.AddComponent<GreyboxTint>().SetColor(config.TrapCordColors[i % config.TrapCordColors.Length]);
                }
        }

        // The hint for the class that can open the thing: a small spark that shines on it.
        private static Renderer BuildGlint(Transform root, Transform visual, LootConfig config)
        {
            GameObject g = config.GlintSpark != null
                ? Card(root, GlintSpot(root, visual), Quaternion.identity, config.GlintSize, config.GlintSpark)
                : Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.45f, 0.45f), Vector3.one * 0.08f, Vector3.zero, config.GlintColor, false);
            g.name = "Glint";
            var r = g.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.enabled = false;
            return r;
        }

        // Where a thing's spark is: just off its front, near its top but no higher than eyes look for it, and where it faces who
        // comes to it. Where there is nothing at its middle (a winch is open there), as near to that as there is something.
        private static Vector3 GlintSpot(Transform root, Transform visual)
        {
            const float UnderTop = 0.03f, Highest = 1.5f, Clear = 0.04f, Aside = 0.06f, Down = 0.03f, Facing = 0.5f;
            const int Rows = 15, Columns = 9;
            Bounds b = Game.ModelFit.ShownBounds(root, visual.gameObject);
            float top = Mathf.Min(b.max.y - UnderTop, Highest), ahead = b.max.z + 0.1f;
            Vector3? leaning = null;   // the first place that faces up more than forward
            using (var surface = new Game.ModelSurface(visual.gameObject))
                for (int row = 0; row < Rows; row++)
                    for (int i = 0; i < Columns; i++)
                    {
                        float x = b.center.x + (i + 1) / 2 * (i % 2 == 0 ? -Aside : Aside);   // the middle, then ever further to both sides
                        var from = new Vector3(x, top - row * Down, ahead);
                        if (!surface.Meets(root.TransformPoint(from), -root.forward, b.size.z + 0.2f, out RaycastHit hit)) continue;
                        Vector3 spark = root.InverseTransformPoint(hit.point) + Vector3.forward * Clear;
                        if (Vector3.Dot(hit.normal, root.forward) >= Facing) return spark;
                        leaning ??= spark;
                    }
            return leaning ?? new Vector3(b.center.x, top, b.max.z + Clear);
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

        // A magic circle "size" across: a glowing card when there is a sigil to draw on it, else a flat coloured disc.
        // Turned by "euler" from standing upright and facing forward.
        private static GameObject Sigil(Transform parent, Vector3 pos, Vector3 euler, float size, Material sigil, Color plain)
        {
            GameObject go;
            if (sigil != null)
                go = Card(parent, pos, Quaternion.Euler(euler), size, sigil);
            else
            {
                go = Part(parent, PrimitiveType.Cylinder, pos, new Vector3(size, 0.01f, size), Vector3.zero, plain, false);
                go.transform.localRotation = Quaternion.Euler(euler) * Quaternion.Euler(90f, 0f, 0f);
            }
            go.name = "Sigil";
            return go;
        }

        // A square card "size" across that shows a picture which shines.
        private static GameObject Card(Transform parent, Vector3 pos, Quaternion turn, float size, Material picture)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = turn;
            go.transform.localScale = new Vector3(size, size, 1f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = picture;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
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

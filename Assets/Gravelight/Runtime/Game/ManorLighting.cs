using System.Collections.Generic;
using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Game
{
    /// <summary>
    /// The manor's night lighting (build step 6): the global atmosphere volume, moonlight, roofs over
    /// every room except the open ones, and wall torches placed clear of doors, exits and wall loot.
    /// </summary>
    public static class ManorLighting
    {
        // The prop models for the build in progress (set by Build; builders run on the main thread only).
        private static PropModels _props;
        // What its torches shine through (TorchShade): one picture for all of them, since they all hang alike.
        private static Cubemap _shade;

        // How far over the lantern on the floor its light stands, metres: from inside it, it would burn the floor white.
        private const float LanternLightOver = 0.2f;

        /// <summary>A lantern on the floor with a small warm light (exits).</summary>
        public static void BuildLantern(Transform parent, Vector3 position, AtmosphereConfig a, PropModels props, ArenaMaterials m, int index)
        {
            var go = new GameObject("Lantern" + index);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, 0f, position.z);
            PlaceLantern(go.transform, props, props.LanternHeight, index * 37f, m.Flame);
            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, props.LanternHeight + LanternLightOver, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.lightUnit = LightUnit.Lumen;
            light.intensity = props.LanternLumens;
            light.color = a.CandleColor;
            light.range = 5f;
            light.shadows = LightShadows.None;
            HdData(light).volumetricDimmer = a.TorchFogDimmer;
            HdData(light).lightlayersMask = FireHolder.RoomLight(FireHolder.Kind.SmallFire);
            FireHolder.Widen(HdData(light), a.SmallLightRadius);
            lightGo.AddComponent<TorchFlicker>().Configure(props.LanternLumens, a.FlickerAmount * 0.5f, a.FlickerSpeed, 500f + index * 3.1f, crackles: false);
        }

        /// <summary>
        /// The lantern's model under <paramref name="parent"/>, <paramref name="height"/> metres tall and turned by
        /// <paramref name="yaw"/>: its panes clear (<see cref="PropModels.LanternSwaps"/>) and its candle alight. It gives
        /// its surroundings no light: whoever adds one keeps it off the lantern itself (<see cref="FireHolder.RoomLight"/>).
        /// </summary>
        public static GameObject PlaceLantern(Transform parent, PropModels props, float height, float yaw, Material flame)
        {
            GameObject model = ModelFit.Place(props.Lantern, parent, ModelFit.Measure.Height, height, yaw);
            ModelFit.Swap(model, props.LanternSwaps);
            Vector3 flameAt = Quaternion.Euler(0f, yaw, 0f) * props.LanternFlame * height;
            Vector2 size = props.LanternFlameSize * height;
            if (size.x > 0f && size.y > 0f) BuildFlame(parent, flameAt, size, FlamePicture.Kind.Candle, flame);
            FireHolder.Hold(model, FireHolder.Kind.SmallFire, parent, flameAt, props);
            return model;
        }

        // A flame with its middle at "at", "size" wide and tall: a glowing drop that casts no shadow and stops nothing, and that
        // gives way to a moving picture of a flame when the map loads.
        private static void BuildFlame(Transform parent, Vector3 at, Vector2 size, FlamePicture.Kind kind, Material material)
        {
            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.transform.SetParent(parent, false);
            flame.transform.localPosition = at;
            flame.transform.localScale = new Vector3(size.x, size.y, size.x);
            var renderer = flame.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (material != null) renderer.sharedMaterial = material;
            flame.AddComponent<FlamePicture>().Configure(kind, size.y);
        }

        // How far off the wall a torch's spot is, metres.
        private const float OffTheWall = 0.12f;
        // How far behind a torch another room still catches much of its light, metres.
        private const float BehindATorch = 3f;

        /// <summary>A torch spot on a wall: where it hangs and which way the room is.</summary>
        public readonly struct TorchSpot
        {
            public readonly Vector3 Position;
            public readonly Vector3 Inward;

            public TorchSpot(Vector3 position, Vector3 inward)
            {
                Position = position;
                Inward = inward;
            }
        }

        /// <summary>Builds the volume, moon, roofs and torches under <paramref name="root"/>.</summary>
        public static void Build(Transform root, ManorConfig layout, AtmosphereConfig a, ArenaMaterials m, PropModels props = null)
        {
            _props = props;
            _shade = null;
            var parent = new GameObject("Lighting").transform;
            parent.SetParent(root, false);
            parent.gameObject.AddComponent<TorchShadows>().Configure(a.ShadowPicturesPerFrame);

            var volumeGo = new GameObject("Atmosphere");
            volumeGo.transform.SetParent(parent, false);
            volumeGo.AddComponent<Volume>();
            volumeGo.AddComponent<ManorAtmosphere>().Configure(a);

            var moonGo = new GameObject("Moonlight");
            moonGo.transform.SetParent(parent, false);
            moonGo.transform.rotation = Quaternion.Euler(a.MoonEuler);
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.lightUnit = LightUnit.Lux;
            moon.intensity = a.MoonLux;
            moon.color = a.MoonColor;
            moon.shadows = LightShadows.Soft;
            HdData(moon).volumetricDimmer = a.MoonFogDimmer;
            HdData(moon).lightlayersMask = FireHolder.Everything;

            BuildRoofs(parent, layout, a, m);
            BuildCandles(parent, layout, a, m);
            ManorReflections.Build(parent, layout, a);

            int index = 0;
            foreach (ManorRoom room in layout.Rooms)
            {
                if (System.Array.IndexOf(a.OpenRooms, room.Name) >= 0) continue;   // moonlit, no torches
                if (layout.UnlitRooms != null && System.Array.IndexOf(layout.UnlitRooms, room.Name) >= 0)   // tunnels
                {
                    // Off-centre on a diagonal, so it sits inside a 4 m tunnel whichever way it runs and clear of the walking line.
                    if (a.LanternsInUnlitRooms && props != null && props.Lantern != null)
                    {
                        float side = (index % 2 == 0) ? 1.4f : -1.4f;
                        BuildLantern(parent, new Vector3(room.Center.x + side, 0f, room.Center.y + 1.4f), a, props, m, 900 + index++);
                    }
                    continue;
                }
                List<TorchSpot> spots = TorchSpots(layout, room, a);
                bool[] shadows = Shadowed(layout, room, spots, a);
                for (int i = 0; i < spots.Count; i++)
                    BuildTorch(parent, $"Torch_{room.Name}_{i}", spots[i], a, m, shadows[i], index++, layout.WallHeight);
            }
        }

        // A candle in front of each placed loot spot (pickpocket spots sit on sleepers and get none).
        /// <summary>How far in front of its loot spot a candle stands, metres.</summary>
        public const float CandleAhead = 0.8f;
        /// <summary>
        /// How far in front of a heap of loose stones its candle stands, metres. The heap reaches out from its
        /// wall to where a candle would else stand, and a flame at its edge burns the stones out white.
        /// </summary>
        public const float HeapCandleAhead = 1.35f;
        /// <summary>
        /// The same for the alchemist's table and for the steps of the ritual skulls' shrine, which reach further out still,
        /// and for the cursed relic's altar, whose marble is the palest thing in the house.
        /// </summary>
        public const float TableCandleAhead = 1.4f, ShrineCandleAhead = 1.65f, AltarCandleAhead = 1.1f;

        /// <summary>
        /// Where the candle of the loot spot <paramref name="s"/> stands: on the floor in front of it, further out
        /// where what is there reaches far into the room.
        /// </summary>
        public static Vector3 CandleSpot(LootSpot s)
        {
            Vector3 forward = Quaternion.Euler(0f, s.Yaw, 0f) * Vector3.forward;
            float ahead = Loot.LootBuilder.IsHeap(s) ? HeapCandleAhead : s.Kind == LootKind.AlchemistSeal ? TableCandleAhead : s.Kind == LootKind.RitualSkulls ? ShrineCandleAhead
                : s.Kind == LootKind.CursedRelic ? AltarCandleAhead : CandleAhead;
            Vector3 at = s.Position + forward * ahead;
            return new Vector3(at.x, 0f, at.z);
        }

        private static void BuildCandles(Transform parent, ManorConfig layout, AtmosphereConfig a, ArenaMaterials m)
        {
            if (a.CandleLumens <= 0f || layout.LootSpots == null) return;
            int index = 1000;
            foreach (LootSpot s in layout.LootSpots)
            {
                if (s.Position == Vector3.zero) continue;
                var go = new GameObject(Loot.LootInteractable.CandleName + s.Name);
                go.transform.SetParent(parent, false);
                go.transform.position = CandleSpot(s);

                float top = 0.24f;
                GameObject stick;
                if (_props != null && _props.Candlestick != null)
                {
                    // A real candlestick (dense mesh: hidden when far away).
                    stick = ModelFit.Place(_props.Candlestick, go.transform, ModelFit.Measure.Height, _props.CandlestickHeight, index * 53f);
                    go.AddComponent<DistanceCull>().Configure(_props.DenseCullDistance);
                    top = _props.CandlestickHeight;
                }
                else
                {
                    stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stick.name = "Wax";
                    Object.DestroyImmediate(stick.GetComponent<Collider>());
                    stick.transform.SetParent(go.transform, false);
                    stick.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                    stick.transform.localScale = new Vector3(0.07f, 0.12f, 0.07f);
                    stick.AddComponent<GreyboxTint>().SetColor(new Color(0.85f, 0.8f, 0.68f));
                }

                var flameAt = new Vector3(0f, top + 0.025f, 0f);   // its foot a centimetre down the wick
                BuildFlame(go.transform, flameAt, new Vector2(0.035f, 0.07f), FlamePicture.Kind.Candle, m.Flame);
                FireHolder.Hold(stick, FireHolder.Kind.SmallFire, go.transform, flameAt, _props);

                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(go.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, top + 0.16f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.lightUnit = LightUnit.Lumen;
                light.intensity = a.CandleLumens;
                light.color = a.CandleColor;
                light.range = a.CandleRange;
                light.shadows = LightShadows.None;
                HdData(light).volumetricDimmer = a.TorchFogDimmer;
                HdData(light).lightlayersMask = FireHolder.RoomLight(FireHolder.Kind.SmallFire);
                FireHolder.Widen(HdData(light), a.SmallLightRadius);
                lightGo.AddComponent<TorchFlicker>().Configure(a.CandleLumens, a.FlickerAmount * 0.6f, a.FlickerSpeed * 1.3f, index++ * 2.3f, crackles: false);
            }
        }

        private static HDAdditionalLightData HdData(Light light) =>
            light.TryGetComponent(out HDAdditionalLightData hd) ? hd : light.gameObject.AddComponent<HDAdditionalLightData>();

        private static void BuildRoofs(Transform parent, ManorConfig layout, AtmosphereConfig a, ArenaMaterials m)
        {
            float t = layout.WallThickness;
            if (layout.KitTiles == null || layout.KitTiles.Length == 0)
            {
                // Rooms built from walls get real ceilings, starting where the kit's curved brick stops.
                bool clad = !layout.TimberFramed && _props != null && _props.KitWall != null;
                float inset = clad ? t * 0.5f + _props.KitWallGap + _props.KitWallBack : t * 0.5f;
                float spring = clad ? layout.KitCeilingSpring : layout.WallHeight;
                ManorCeilings.Build(parent, layout, a.OpenRooms, m, inset, spring);
                return;
            }
            foreach (ManorRoom room in layout.Rooms)
            {
                if (System.Array.IndexOf(a.OpenRooms, room.Name) >= 0) continue;
                var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                roof.name = "Roof_" + room.Name;
                roof.transform.SetParent(parent, false);
                roof.transform.localPosition = new Vector3(room.Center.x, layout.WallHeight + 0.15f, room.Center.y);
                roof.transform.localScale = new Vector3(room.Size.x + t, 0.3f, room.Size.y + t);
                if (m.Roof != null) roof.GetComponent<Renderer>().sharedMaterial = m.Roof;
                else roof.AddComponent<GreyboxTint>().SetColor(a.RoofColor);
            }
        }

        /// <summary>
        /// Candidate torch spots for a room: two per wall at the quarter points, minus any too close
        /// to a door, an exit or a wall-mounted loot spot, up to the per-room limit. A wall that loses both
        /// gets one in its middle instead, if that is free, so that no side of a big room is left in the dark.
        /// </summary>
        public static List<TorchSpot> TorchSpots(ManorConfig layout, ManorRoom room, AtmosphereConfig a)
        {
            var spots = new List<TorchSpot>();
            float inset = layout.WallInset + OffTheWall;
            Vector2 c = room.Center, h = room.Size * 0.5f;
            var candidates = new (Vector2 wall, Vector2 inward)[]
            {
                (new Vector2(c.x - h.x * 0.5f, c.y + h.y), Vector2.down), (new Vector2(c.x + h.x * 0.5f, c.y - h.y), Vector2.up),
                (new Vector2(c.x - h.x, c.y + h.y * 0.5f), Vector2.right), (new Vector2(c.x + h.x, c.y - h.y * 0.5f), Vector2.left),
                (new Vector2(c.x + h.x * 0.5f, c.y + h.y), Vector2.down), (new Vector2(c.x - h.x * 0.5f, c.y - h.y), Vector2.up),
                (new Vector2(c.x - h.x, c.y - h.y * 0.5f), Vector2.right), (new Vector2(c.x + h.x, c.y + h.y * 0.5f), Vector2.left),
            };
            void Hang(Vector2 wall, Vector2 inward)
            {
                if (spots.Count >= a.TorchesPerRoom || Blocked(layout, wall, a.TorchDoorClearance)) return;
                Vector2 p = wall + inward * inset;
                spots.Add(new TorchSpot(new Vector3(p.x, a.TorchHeight, p.y), new Vector3(inward.x, 0f, inward.y)));
            }
            foreach (var (wall, inward) in candidates) Hang(wall, inward);
            foreach (Vector2 inward in new[] { Vector2.down, Vector2.up, Vector2.right, Vector2.left })
                if (!spots.Exists(s => new Vector2(s.Inward.x, s.Inward.z) == inward)) Hang(c - inward * h, inward);
            return spots;
        }

        /// <summary>
        /// Which of a room's torches cast shadows. One that hangs back to back with another room always does: without them its
        /// light goes through the wall and draws bright lines on the timbers there. Then the others in turn, until the room has
        /// <see cref="AtmosphereConfig.ShadowedTorchesPerRoom"/>.
        /// </summary>
        public static bool[] Shadowed(ManorConfig layout, ManorRoom room, List<TorchSpot> spots, AtmosphereConfig a)
        {
            var shadowed = new bool[spots.Count];
            int count = 0;
            for (int i = 0; i < spots.Count; i++)
                if (BacksOntoARoom(layout, room, spots[i])) { shadowed[i] = true; count++; }
            for (int i = 0; i < spots.Count && count < a.ShadowedTorchesPerRoom; i++)
                if (!shadowed[i]) { shadowed[i] = true; count++; }
            return shadowed;
        }

        // Whether another room begins close enough behind a torch to catch much of its light.
        private static bool BacksOntoARoom(ManorConfig layout, ManorRoom room, TorchSpot spot)
        {
            for (float back = 0.5f; back <= BehindATorch; back += 0.5f)
            {
                string there = LootRules.RoomAt(layout, spot.Position - spot.Inward * back);
                if (there != null && there != room.Name) return true;
            }
            return false;
        }

        private static bool Blocked(ManorConfig layout, Vector2 point, float clearance)
        {
            foreach (ManorOpening d in layout.AllDoors())
                if (Vector2.Distance(point, d.Position) < layout.WidthOf(d) * 0.5f + clearance) return true;
            foreach (ManorOpening e in layout.Exits)
                if (Vector2.Distance(point, e.Position) < layout.WidthOf(e) * 0.5f + clearance) return true;
            if (layout.LootSpots != null)
                foreach (LootSpot s in layout.LootSpots)
                    if (s.Position != Vector3.zero && Vector2.Distance(point, new Vector2(s.Position.x, s.Position.z)) < 1.4f) return true;
            return false;
        }

        private static void BuildTorch(Transform parent, string name, TorchSpot spot, AtmosphereConfig a, ArenaMaterials m, bool shadows, int index, float ceiling)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = spot.Position;
            go.transform.localRotation = Quaternion.LookRotation(spot.Inward);

            bool modelled = _props != null && _props.WallTorch != null;
            Vector3 flameAt = modelled ? _props.WallTorchFlame : new Vector3(0f, 0.25f, 0.24f);
            GameObject torchModel = null;
            if (modelled)
            {
                // Mount the torch against the wall; the flame sits on its head (the top, out from the wall).
                torchModel = ModelFit.Place(_props.WallTorch, go.transform, ModelFit.Measure.Height, _props.WallTorchHeight, _props.WallTorchYaw);
                Bounds tb = ModelFit.LocalBounds(go.transform, torchModel);
                torchModel.transform.localPosition += new Vector3(0f, 0f, -0.1f - tb.min.z);
                tb = ModelFit.LocalBounds(go.transform, torchModel);
                flameAt = new Vector3(tb.center.x, tb.max.y + 0.05f, tb.max.z - 0.07f) + _props.WallTorchFlame;
            }

            var bracket = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bracket.name = "Bracket";
            Object.DestroyImmediate(bracket.GetComponent<Collider>());
            bracket.transform.SetParent(go.transform, false);
            bracket.transform.localPosition = new Vector3(0f, -0.12f, 0.12f);
            bracket.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            bracket.transform.localScale = new Vector3(0.06f, 0.06f, 0.34f);
            if (m.Iron != null) bracket.GetComponent<Renderer>().sharedMaterial = m.Iron;

            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            handle.transform.SetParent(go.transform, false);
            handle.transform.localPosition = new Vector3(0f, 0.02f, 0.24f);
            handle.transform.localScale = new Vector3(0.06f, 0.16f, 0.06f);
            if (m.Roof != null) handle.GetComponent<Renderer>().sharedMaterial = m.Roof;
            if (modelled)
            {
                Object.DestroyImmediate(bracket);
                Object.DestroyImmediate(handle);
            }

            // The flame stands in the torch's head; its light, out in the room (AtmosphereConfig.TorchLightAhead).
            Vector3 middle = flameAt + new Vector3(0f, 0.03f, 0f);
            BuildFlame(go.transform, middle, new Vector2(0.13f, 0.34f), FlamePicture.Kind.Torch, m.Flame);
            if (torchModel != null) FireHolder.Hold(torchModel, FireHolder.Kind.WallTorch, go.transform, middle, _props);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = flameAt + new Vector3(0f, 0.05f, a.TorchLightAhead);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.lightUnit = LightUnit.Lumen;
            light.intensity = a.TorchLumens;
            light.color = a.TorchColor;
            light.range = a.TorchRange;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            HdData(light).volumetricDimmer = a.TorchFogDimmer;
            HdData(light).lightlayersMask = FireHolder.RoomLight(FireHolder.Kind.WallTorch);
            FireHolder.Widen(HdData(light), a.TorchLightRadius);
            HdData(light).SetShadowResolutionOverride(false);   // as large as the quality level makes the least of its shadows
            if (a.TorchWallLux > 0f)
            {
                Vector3 at = lightGo.transform.localPosition;
                if (_shade == null) _shade = TorchShade.Picture(a.TorchLumens, a.TorchLightRadius, at.z + OffTheWall, ceiling - spot.Position.y - at.y, a.TorchWallLux);
                TorchShade.Put(light, _shade);
            }
            lightGo.AddComponent<TorchFlicker>().Configure(a.TorchLumens, a.FlickerAmount, a.FlickerSpeed, index * 3.7f, crackles: false);   // silent (playtest 2026-12-04)
        }
    }
}

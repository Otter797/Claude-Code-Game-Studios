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

        /// <summary>A lantern on the floor with a small warm light (exits).</summary>
        public static void BuildLantern(Transform parent, Vector3 position, AtmosphereConfig a, PropModels props, ArenaMaterials m, int index)
        {
            var go = new GameObject("Lantern" + index);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, 0f, position.z);
            ModelFit.Place(props.Lantern, go.transform, ModelFit.Measure.Height, props.LanternHeight, index * 37f);
            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, props.LanternHeight * 0.45f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.lightUnit = LightUnit.Lumen;
            light.intensity = props.LanternLumens;
            light.color = a.CandleColor;
            light.range = 5f;
            light.shadows = LightShadows.None;
            HdData(light).volumetricDimmer = a.TorchFogDimmer;
            lightGo.AddComponent<TorchFlicker>().Configure(props.LanternLumens, a.FlickerAmount * 0.5f, a.FlickerSpeed, 500f + index * 3.1f, crackles: false);
        }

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
            var parent = new GameObject("Lighting").transform;
            parent.SetParent(root, false);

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

            BuildRoofs(parent, layout, a, m);
            BuildCandles(parent, layout, a, m);

            int index = 0;
            foreach (ManorRoom room in layout.Rooms)
            {
                if (System.Array.IndexOf(a.OpenRooms, room.Name) >= 0) continue;   // moonlit, no torches
                if (layout.UnlitRooms != null && System.Array.IndexOf(layout.UnlitRooms, room.Name) >= 0) continue;   // tunnels
                List<TorchSpot> spots = TorchSpots(layout, room, a);
                for (int i = 0; i < spots.Count; i++)
                    BuildTorch(parent, $"Torch_{room.Name}_{i}", spots[i], a, m, i < a.ShadowedTorchesPerRoom, index++);
            }
        }

        // A candle in front of each placed loot spot (pickpocket spots sit on sleepers and get none).
        private static void BuildCandles(Transform parent, ManorConfig layout, AtmosphereConfig a, ArenaMaterials m)
        {
            if (a.CandleLumens <= 0f || layout.LootSpots == null) return;
            int index = 1000;
            foreach (LootSpot s in layout.LootSpots)
            {
                if (s.Position == Vector3.zero) continue;
                Vector3 forward = Quaternion.Euler(0f, s.Yaw, 0f) * Vector3.forward;
                Vector3 at = s.Position + forward * 0.8f;
                var go = new GameObject("Candle_" + s.Name);
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(at.x, 0f, at.z);

                float top = 0.24f;
                if (_props != null && _props.Candlestick != null)
                {
                    // A real candlestick (dense mesh: hidden when far away).
                    ModelFit.Place(_props.Candlestick, go.transform, ModelFit.Measure.Height, _props.CandlestickHeight, index * 53f);
                    go.AddComponent<DistanceCull>().Configure(_props.DenseCullDistance);
                    top = _props.CandlestickHeight;
                }
                else
                {
                    var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stick.name = "Wax";
                    Object.DestroyImmediate(stick.GetComponent<Collider>());
                    stick.transform.SetParent(go.transform, false);
                    stick.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                    stick.transform.localScale = new Vector3(0.07f, 0.12f, 0.07f);
                    stick.AddComponent<GreyboxTint>().SetColor(new Color(0.85f, 0.8f, 0.68f));
                }

                var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flame.name = "Flame";
                Object.DestroyImmediate(flame.GetComponent<Collider>());
                flame.transform.SetParent(go.transform, false);
                flame.transform.localPosition = new Vector3(0f, top + 0.04f, 0f);
                flame.transform.localScale = new Vector3(0.035f, 0.07f, 0.035f);
                flame.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                if (m.Flame != null) flame.GetComponent<Renderer>().sharedMaterial = m.Flame;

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
                lightGo.AddComponent<TorchFlicker>().Configure(a.CandleLumens, a.FlickerAmount * 0.6f, a.FlickerSpeed * 1.3f, index++ * 2.3f, crackles: false);
            }
        }

        private static HDAdditionalLightData HdData(Light light) =>
            light.TryGetComponent(out HDAdditionalLightData hd) ? hd : light.gameObject.AddComponent<HDAdditionalLightData>();

        private static void BuildRoofs(Transform parent, ManorConfig layout, AtmosphereConfig a, ArenaMaterials m)
        {
            float t = layout.WallThickness;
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
        /// to a door, an exit or a wall-mounted loot spot, up to the per-room limit.
        /// </summary>
        public static List<TorchSpot> TorchSpots(ManorConfig layout, ManorRoom room, AtmosphereConfig a)
        {
            var spots = new List<TorchSpot>();
            float inset = layout.WallThickness * 0.5f + 0.12f;
            Vector2 c = room.Center, h = room.Size * 0.5f;
            var candidates = new (Vector2 wall, Vector2 inward)[]
            {
                (new Vector2(c.x - h.x * 0.5f, c.y + h.y), Vector2.down), (new Vector2(c.x + h.x * 0.5f, c.y - h.y), Vector2.up),
                (new Vector2(c.x - h.x, c.y + h.y * 0.5f), Vector2.right), (new Vector2(c.x + h.x, c.y - h.y * 0.5f), Vector2.left),
                (new Vector2(c.x + h.x * 0.5f, c.y + h.y), Vector2.down), (new Vector2(c.x - h.x * 0.5f, c.y - h.y), Vector2.up),
                (new Vector2(c.x - h.x, c.y - h.y * 0.5f), Vector2.right), (new Vector2(c.x + h.x, c.y + h.y * 0.5f), Vector2.left),
            };
            foreach (var (wall, inward) in candidates)
            {
                if (spots.Count >= a.TorchesPerRoom) break;
                if (Blocked(layout, wall, a.TorchDoorClearance)) continue;
                Vector2 p = wall + inward * inset;
                spots.Add(new TorchSpot(new Vector3(p.x, a.TorchHeight, p.y), new Vector3(inward.x, 0f, inward.y)));
            }
            return spots;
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

        private static void BuildTorch(Transform parent, string name, TorchSpot spot, AtmosphereConfig a, ArenaMaterials m, bool shadows, int index)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = spot.Position;
            go.transform.localRotation = Quaternion.LookRotation(spot.Inward);

            bool modelled = _props != null && _props.WallTorch != null;
            Vector3 flameAt = modelled ? _props.WallTorchFlame : new Vector3(0f, 0.25f, 0.24f);
            if (modelled)
            {
                // Mount the torch against the wall; the flame sits on its head (the top, out from the wall).
                GameObject torchModel = ModelFit.Place(_props.WallTorch, go.transform, ModelFit.Measure.Height, _props.WallTorchHeight, _props.WallTorchYaw);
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

            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.transform.SetParent(go.transform, false);
            flame.transform.localPosition = flameAt;
            flame.transform.localScale = new Vector3(0.1f, 0.2f, 0.1f);
            var flameRenderer = flame.GetComponent<Renderer>();
            flameRenderer.shadowCastingMode = ShadowCastingMode.Off;
            if (m.Flame != null) flameRenderer.sharedMaterial = m.Flame;

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = flameAt + new Vector3(0f, 0.05f, 0.21f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.lightUnit = LightUnit.Lumen;
            light.intensity = a.TorchLumens;
            light.color = a.TorchColor;
            light.range = a.TorchRange;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            HdData(light).volumetricDimmer = a.TorchFogDimmer;
            lightGo.AddComponent<TorchFlicker>().Configure(a.TorchLumens, a.FlickerAmount, a.FlickerSpeed, index * 3.7f, crackles: false);   // silent (playtest 2026-12-04)
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// A fire must light its room without burning white what is right beside it (model pass, 2026-12-25). A torch's light stood
    /// a hand's breadth from its own wall and drew a white patch round every torch, and a candle's or a lantern's drew the
    /// floor, the altar and the furniture by it white. These are the game's own settings.
    /// </summary>
    public sealed class FireLightTests
    {
        private const string Manor = "AtmosphereConfig", Undercity = "UndercityAtmosphere", Folder = "Assets/Gravelight/Config/";
        // How far into its room a torch's light is measured, how far off everything a torch's light must keep, and how far round it to look, metres.
        private const float IntoTheRoom = 3f, Clear = 0.3f, Round = 1.5f;
        // How far behind a torch another room still catches much of its light, metres.
        private const float BehindTheWall = 3f;
        // What begins to wash the stones by a torch out, as a multiple of the light out on the floor and, on the real maps, in lux.
        private const float Washed = 2.5f, WashedLux = 100f;

        private LitMap _map;

        [TearDown]
        public void TearDown() => _map?.Clear();

        private void Light(string settings)
        {
            var atmosphere = AssetDatabase.LoadAssetAtPath<AtmosphereConfig>(Folder + settings + ".asset");
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(Folder + "PropModels.asset");
            Assert.IsNotNull(atmosphere, "no " + settings);
            Assert.IsNotNull(props, "no PropModels");
            _map = new LitMap(atmosphere, props);
        }

        // The light a fire gives its room is the one that flickers.
        private Light Of(string named) => _map.Fire(named).GetComponentInChildren<TorchFlicker>().GetComponent<Light>();

        // What falls on a surface at "at" that faces "facing", lux, by the renderer's own rule (its PunctualLightCommon.hlsl).
        private static float Falls(Light light, Vector3 at, Vector3 facing)
        {
            float radius = light.GetComponent<HDAdditionalLightData>().shapeRadius;
            Vector3 way = light.transform.position - at;
            float far = way.sqrMagnitude, fade = Mathf.Max(0f, 1f - Mathf.Pow(far / (light.range * light.range), 2f));
            return LitMap.Through(light, at) * light.intensity * Mathf.Max(0f, Vector3.Dot(way.normalized, facing)) * fade * fade / (far + radius * radius);
        }

        // The torchlight on the floor well out into the room: what the eye, and the camera, are set for.
        private float OnTheFloor()
        {
            Transform torch = _map.Fire(LitMap.Torch);
            Vector3 there = torch.position + torch.forward * IntoTheRoom;
            return Falls(Of(LitMap.Torch), new Vector3(there.x, 0f, there.z), Vector3.up);
        }

        [TestCase(Manor)]
        [TestCase(Undercity)]
        public void ATorch_DoesNotBurnOutTheWallItHangsOn_NorTheCeilingOverIt(string settings)
        {
            Light(settings);
            Transform torch = _map.Fire(LitMap.Torch);
            Light light = Of(LitMap.Torch);
            Vector3 wall = light.transform.position - torch.forward * Vector3.Dot(light.transform.position - torch.position + torch.forward * 0.12f, torch.forward);
            var ceiling = new Vector3(light.transform.position.x, _map.Height, light.transform.position.z);

            float room = OnTheFloor();
            foreach (float aside in new[] { 0f, 0.5f, 1f, 2f })
            {
                Assert.Less(Falls(light, wall + torch.right * aside, torch.forward), room * Washed, $"the wall behind the torch, {aside} m aside, lux");
                Assert.Less(Falls(light, ceiling + torch.right * aside, Vector3.down), room * Washed, $"the ceiling over it, {aside} m aside, lux");
            }
            Assert.Greater(Falls(light, wall, torch.forward), room * 0.8f, "but it does light that wall");
        }

        // It is held back only from what is too near it (2026-12-27): no room is to be darker for that.
        [TestCase(Manor)]
        [TestCase(Undercity)]
        public void TheRestOfTheRoom_GetsAllTheLightOfATorch(string settings)
        {
            Light(settings);
            Transform torch = _map.Fire(LitMap.Torch);
            Light light = Of(LitMap.Torch);
            Assert.IsNotNull(light.cookie, "the picture that holds it back from the wall");
            var foot = new Vector3(torch.position.x, 0f, torch.position.z);
            foreach ((string what, Vector3 at) in new[]
            {
                ("the floor under it", foot + torch.forward), ("the floor out in the room", foot + torch.forward * 5f), ("somebody who comes towards it", foot + torch.forward * 3f + Vector3.up * 1.5f),
                ("the wall across the room", torch.position + torch.forward * 9f), ("somebody by its own wall", foot + torch.forward * 0.6f + torch.right * 3f + Vector3.up), ("that wall, further along", torch.position - torch.right * 4f),
            })
                Assert.Greater(LitMap.Through(light, at), 0.95f, what);
        }

        // The picture is made for a wall and a ceiling at a certain distance: here are the walls as they were really built.
        [TestCase("AshfordManorGreybox", 30)]
        [TestCase("UndercityGreybox", 20)]
        public void NoTorchOnTheMap_WashesOutTheWallItHangsOn(string map, int atLeast)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                Light[] torches = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TorchFlicker>()).Select(f => f.GetComponent<Light>())
                    .Where(l => l.transform.parent.name.StartsWith(LitMap.Torch)).ToArray();
                Assert.GreaterOrEqual(torches.Length, atLeast, "torches on the map");
                Physics.SyncTransforms();
                foreach (Light light in torches)
                {
                    Transform torch = light.transform.parent;
                    Assert.AreEqual($"Assets/Gravelight/Scenes/{map}_Meshes.asset", AssetDatabase.GetAssetPath(light.cookie), $"what {torch.name} shines through is kept beside the map");
                    Assert.IsTrue(Physics.Raycast(light.transform.position, -torch.forward, out RaycastHit wall, 3f, ~0, QueryTriggerInteraction.Ignore), $"no wall behind {torch.name}");
                    Assert.Less(Falls(light, wall.point, wall.normal), WashedLux, $"on '{wall.collider.name}' behind {torch.name} at {torch.position}, lux");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(Manor, LitMap.Candle)]
        [TestCase(Undercity, LitMap.Candle)]
        [TestCase(Undercity, LitMap.Lantern)]
        public void ACandle_LightsAPoolOnTheFloor_NotAWhiteDisc(string settings, string named)
        {
            Light(settings);
            Light light = Of(named);
            Vector3 beside = _map.Fire(named).position + Vector3.right * 0.25f;

            float pool = Falls(light, beside, Vector3.up), room = OnTheFloor();
            Assert.Greater(pool, room, "it shows what is worth stealing");
            Assert.Less(pool, room * 5f, "and leaves it its colour");
        }

        // The light stands out in the room, away from the torch: it must not end up in a pier, a beam or a chandelier.
        [TestCase("AshfordManorGreybox", 30)]
        [TestCase("UndercityGreybox", 20)]
        public void EveryTorchsLight_StandsInTheOpen_InSightOfItsFlame(string map, int atLeast)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Transform[] lights = roots.SelectMany(r => r.GetComponentsInChildren<TorchFlicker>()).Select(f => f.transform).Where(t => t.parent.name.StartsWith(LitMap.Torch)).ToArray();
                Assert.GreaterOrEqual(lights.Length, atLeast, "torches on the map");
                // Beams and other things to look at stop nobody; here they stop the feelers below.
                foreach (MeshFilter part in roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>()))
                {
                    if (part.sharedMesh == null || part.TryGetComponent(out Collider _) || !part.TryGetComponent(out Renderer drawn) || !drawn.enabled) continue;
                    if (lights.Any(l => !part.transform.IsChildOf(l.parent) && drawn.bounds.SqrDistance(l.position) < Round * Round)) part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                }
                Physics.SyncTransforms();

                foreach (Transform light in lights)
                {
                    Vector3 flame = LitMap.Flame(light.parent).position;
                    foreach (Collider near in Physics.OverlapSphere(light.position, Clear, ~0, QueryTriggerInteraction.Ignore))
                        Assert.Fail($"the light of {light.parent.name} at {light.position} is in '{near.name}' of {near.transform.parent?.name}, or almost");
                    if (Physics.Linecast(flame, light.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                        Assert.Fail($"'{hit.collider.name}' stands between the flame of {light.parent.name} and its light");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // Shadows are the dearest part of a frame, so not every torch casts them; and the light of one that casts none goes through
        // the wall behind it. It drew dashes of light along the timbers on the dark side of the Great Hall (2026-12-25).
        [TestCase("AshfordManorGreybox", 8)]
        [TestCase("UndercityGreybox", 0)]
        public void ATorchWithoutShadows_HasNoOtherRoomBehindItsWall(string map, int atLeast)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                ManorConfig layout = roots.SelectMany(r => r.GetComponentsInChildren<ManorNavigator>(true)).First().Layout;
                Light[] bare = roots.SelectMany(r => r.GetComponentsInChildren<TorchFlicker>()).Select(f => f.GetComponent<Light>())
                    .Where(l => l.transform.parent.name.StartsWith(LitMap.Torch) && l.shadows == LightShadows.None).ToArray();
                Assert.GreaterOrEqual(bare.Length, atLeast, "torches that cast no shadows");

                var through = new List<string>();
                foreach (Light light in bare)
                {
                    Transform torch = light.transform.parent;
                    string own = LootRules.RoomAt(layout, torch.position);
                    for (float back = 0.25f; back <= BehindTheWall; back += 0.25f)
                    {
                        string room = LootRules.RoomAt(layout, torch.position - torch.forward * back);
                        if (room == null || room == own) continue;
                        through.Add($"{torch.name} at {torch.position}: its light goes through the wall into {room}");
                        break;
                    }
                }
                Assert.IsEmpty(through, string.Join("\n", through));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // The far side of the Great Hall has a door at both places where a torch would hang, and so had none: all the light its table
        // got came through the wall from the Library (2026-12-25).
        [Test]
        public void TheGreatHall_HasATorchOnEveryWall()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Gravelight/Scenes/AshfordManorGreybox.unity", OpenSceneMode.Additive);
            try
            {
                Transform[] torches = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TorchFlicker>()).Select(f => f.transform.parent)
                    .Where(t => t.name.StartsWith(LitMap.Torch + "Great Hall")).ToArray();
                foreach (Vector3 inward in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
                    Assert.IsTrue(torches.Any(t => Vector3.Dot(t.forward, inward) > 0.9f), $"no torch among {torches.Length} looks {inward} into the hall: that side lies in the dark");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // The lanterns in the yard and the street stayed as red as the torches had been when those became yellower (2026-12-26).
        [Test]
        public void TheLanternsOutside_BurnAsYellowAsTheTorchesIndoors()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Gravelight/Scenes/AshfordManorGreybox.unity", OpenSceneMode.Additive);
            try
            {
                Light[] lights = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Light>()).ToArray(), lanterns = lights.Where(l => l.name == "LanternLight").ToArray();
                Color torch = lights.First(l => l.transform.parent != null && l.transform.parent.name.StartsWith(LitMap.Torch)).color;
                Assert.GreaterOrEqual(lanterns.Length, 4, "lanterns outside");
                foreach (Light lantern in lanterns)
                    Assert.Less(((Vector4)(lantern.color - torch)).magnitude, 0.02f, $"the lantern at {lantern.transform.position} burns {lantern.color}, the torches {torch}");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // The renderer draws so many shadows at once and keeps so many, and silently leaves out the rest: whichever lights those are then
        // shine through walls. Each quality level has its own limits (2026-12-25: only the highest had room).
        [Test]
        public void ThereIsRoomForEveryShadow_WithTheWholeMapInView([Values("AshfordManorGreybox", "UndercityGreybox")] string map, [Values("High Fidelity", "Balanced", "Performant")] string quality)
        {
            var renderer = QualitySettings.GetRenderPipelineAssetAt(System.Array.IndexOf(QualitySettings.names, quality)) as HDRenderPipelineAsset;
            Assert.IsNotNull(renderer, "the game is drawn by HDRP");
            HDShadowInitParameters room = renderer.currentPlatformRenderPipelineSettings.hdShadowInitParams;
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                int needed = 0, kept = 0, size = 0;
                foreach (Light light in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Light>()))
                {
                    if (light.shadows == LightShadows.None) continue;
                    needed += light.type == LightType.Point ? TorchShadows.Faces : light.type == LightType.Directional ? 4 : 1;
                    if (light.type != LightType.Point) continue;
                    kept += TorchShadows.Faces;
                    size = Mathf.Max(size, light.GetComponent<HDAdditionalLightData>().shadowResolution.Value(room.shadowResolutionPunctual));
                }
                Assert.Greater(kept, 0, "pictures of the torches' shadows");
                Assert.LessOrEqual(needed, room.maxShadowRequests, "shadow pictures to draw, against the most the renderer draws");
                int across = room.cachedPunctualLightShadowAtlas / size;
                Assert.LessOrEqual(kept, across * across, $"pictures of the torches' shadows, {size} pixels wide each, against the most the renderer keeps");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // A torch's shadow is a small picture, and along the torch's own wall each of its dots is drawn out to a finger's length:
        // the shadows of frames and banners there had edges like combs (2026-12-26).
        [Test]
        public void AFiresShadow_IsSoftEnoughToHideTheDotsItIsMadeOf([Values("AshfordManorGreybox", "UndercityGreybox")] string map)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                Light[] casting = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TorchFlicker>()).Select(f => f.GetComponent<Light>())
                    .Where(l => l.shadows != LightShadows.None).ToArray();
                Assert.Greater(casting.Length, 10, "fires that cast shadows");
                foreach (Light light in casting)
                    Assert.That(light.GetComponent<HDAdditionalLightData>().minFilterSize, Is.InRange(0.6f, 0.9f), $"the least softness of the shadows of {light.transform.parent.name} at {light.transform.position}");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // All of them anew each frame took a quarter of it (2026-12-25); what a few cost, TorchShadows says.
        [TestCase(Manor)]
        [TestCase(Undercity)]
        public void AMap_DrawsItsTorchesShadowsAFewAtATime(string settings)
        {
            Light(settings);
            Assert.IsNotNull(_map.Root.GetComponentInChildren<TorchShadows>(), "the part that takes them in turn");
            int each = AssetDatabase.LoadAssetAtPath<AtmosphereConfig>(Folder + settings + ".asset").ShadowPicturesPerFrame;
            Assert.That(each, Is.InRange(TorchShadows.Faces, TorchShadows.Faces * 4), "pictures drawn anew each frame");
        }

        [TestCase(Manor)]
        [TestCase(Undercity)]
        public void AFiresLight_LeavesSteelItsShine_AndShadowsTheirEdge(string settings)
        {
            Light(settings);
            foreach (HDAdditionalLightData light in _map.Root.GetComponentsInChildren<TorchFlicker>().Select(f => f.GetComponent<HDAdditionalLightData>()))
            {
                // The renderer lets nothing shine more sharply than a light is wide: at half a metre polished steel still does, at one and a half it is matt white.
                float radius = light.shapeRadius, sharpest = Mathf.Clamp01(1.1725f / (1.01f + (radius + 0.1f) * (radius + 0.1f)) - 0.15f);
                Assert.GreaterOrEqual(sharpest, 0.7f, $"{light.transform.parent.name}, {radius} m wide");
                Assert.Less(radius * light.softnessScale, 0.03f, $"{light.transform.parent.name} blurs its shadows");
            }
        }
    }
}

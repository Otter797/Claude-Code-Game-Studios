using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// A fire must not burn out the thing that holds it (model audit, 2026-12-25): the light a lantern, a candle or a
    /// torch gives its room stands a few centimetres from its own frame, stick or cage, and drew each plain white.
    /// </summary>
    public sealed class FireHolderTests
    {
        private LitMap _map;

        [SetUp]
        public void SetUp() => _map = new LitMap();

        [TearDown]
        public void TearDown() => _map.Clear();

        // The light a fire gives its room is the one that flickers.
        private static HDAdditionalLightData RoomLight(Transform fire) => fire.GetComponentInChildren<TorchFlicker>().GetComponent<HDAdditionalLightData>();

        private static List<HDAdditionalLightData> OtherLights(Transform fire)
        {
            var others = new List<HDAdditionalLightData>();
            foreach (Light l in fire.GetComponentsInChildren<Light>())
                if (!l.TryGetComponent(out TorchFlicker _)) others.Add(l.GetComponent<HDAdditionalLightData>());
            return others;
        }

        private static bool Reaches(uint light, Renderer r) => (light & r.renderingLayerMask) != 0;

        private Renderer AnythingElse() => _map.Made(GameObject.CreatePrimitive(PrimitiveType.Cube)).GetComponent<Renderer>();

        [TestCase(LitMap.Lantern)]
        [TestCase(LitMap.Candle)]
        [TestCase(LitMap.Torch)]
        public void TheLightAFireGivesItsRoom_LeavesOutWhatHoldsIt(string named)
        {
            Transform fire = _map.Fire(named);
            uint room = RoomLight(fire).GetLightLayers();

            foreach (Renderer r in LitMap.Holder(fire)) Assert.IsFalse(Reaches(room, r), $"{fire.name} burns out its own '{r.name}'");
            Assert.IsTrue(Reaches(room, AnythingElse()), $"{fire.name} no longer lights its room");
        }

        [TestCase(LitMap.Lantern)]
        [TestCase(LitMap.Candle)]
        [TestCase(LitMap.Torch)]
        public void WhatHoldsAFire_GetsASmallGlowFromTheFlame_ThatReachesNothingElse(string named)
        {
            Transform fire = _map.Fire(named);
            List<HDAdditionalLightData> glows = OtherLights(fire);

            Assert.AreEqual(1, glows.Count, $"{fire.name} has one glow");
            var light = glows[0].GetComponent<Light>();
            foreach (Renderer r in LitMap.Holder(fire)) Assert.IsTrue(Reaches(glows[0].GetLightLayers(), r), $"the glow does not reach '{r.name}'");
            Assert.IsFalse(Reaches(glows[0].GetLightLayers(), AnythingElse()), "the glow lights more than what holds the fire");
            Assert.AreEqual(_map.Props.HolderGlowLumens / (4f * Mathf.PI), light.intensity, 0.0001f, "a point light's brightness is set in candela, of which a lumen is 1/4π");
            Assert.AreEqual(_map.Props.HolderGlowRange, light.range, 0.0001f);
            Assert.AreEqual(LightShadows.None, light.shadows);
            Assert.Less(Vector3.Distance(LitMap.Flame(fire).position, light.transform.position), 0.001f, "the glow comes from the flame");
        }

        [TestCase(LitMap.Lantern)]
        [TestCase(LitMap.Candle)]
        [TestCase(LitMap.Torch)]
        public void WhatHoldsAFire_IsStillLitByTheMoon_AndReflectsItsRoom(string named)
        {
            uint moon = 0, reflection = 0;
            foreach (Light l in _map.Root.GetComponentsInChildren<Light>())
                if (l.type == LightType.Directional) moon = l.GetComponent<HDAdditionalLightData>().GetLightLayers();
            foreach (HDAdditionalReflectionData p in _map.Root.GetComponentsInChildren<HDAdditionalReflectionData>()) reflection = p.lightLayersAsUInt;
            Assert.AreNotEqual(0u, moon, "there is no moon");
            Assert.AreNotEqual(0u, reflection, "there is no reflection");

            foreach (Renderer r in LitMap.Holder(_map.Fire(named)))
            {
                Assert.IsTrue(Reaches(moon, r), $"the moon leaves out '{r.name}'");
                Assert.IsTrue(Reaches(reflection, r), $"'{r.name}' has nothing to reflect");
            }
            Assert.IsTrue(Reaches(moon, AnythingElse()) && Reaches(reflection, AnythingElse()), "both still reach everything else");
        }

        [Test]
        public void ATorch_LightsTheLanternsAndCandlesInItsRoom_AndTheyLightIt()
        {
            uint torch = RoomLight(_map.Fire(LitMap.Torch)).GetLightLayers(), candle = RoomLight(_map.Fire(LitMap.Candle)).GetLightLayers();

            foreach (Renderer r in LitMap.Holder(_map.Fire(LitMap.Candle))) Assert.IsTrue(Reaches(torch, r), "a candlestick by a torch is lit by it");
            foreach (Renderer r in LitMap.Holder(_map.Fire(LitMap.Lantern))) Assert.IsTrue(Reaches(torch, r), "a lantern by a torch is lit by it");
            foreach (Renderer r in LitMap.Holder(_map.Fire(LitMap.Torch))) Assert.IsTrue(Reaches(candle, r), "a torch by a candle is lit by it");
        }
    }
}

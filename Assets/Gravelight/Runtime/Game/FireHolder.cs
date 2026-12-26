using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using LightLayers = UnityEngine.Rendering.HighDefinition.RenderingLayerMask;

namespace Gravelight.Game
{
    /// <summary>
    /// Keeps a fire from burning out the thing that holds it. The light a lantern, a candle or a torch gives its room
    /// stands a few centimetres from its own frame, stick or cage and draws that plain white. So these are on light
    /// layers of their own, which the room light of their kind leaves out, and the flame gives them a small glow that
    /// reaches nothing else. All other light reaches them as before: the moon, what the room reflects, and for a
    /// lantern or a candlestick the torches on the wall.
    /// <example><code>
    /// GameObject model = ModelFit.Place(props.Lantern, parent, ModelFit.Measure.Height, 0.55f, 0f);
    /// FireHolder.Hold(model, FireHolder.Kind.SmallFire, parent, flameAt, props);
    /// roomLight.lightlayersMask = FireHolder.RoomLight(FireHolder.Kind.SmallFire);
    /// </code></example>
    /// </summary>
    public static class FireHolder
    {
        /// <summary>What holds the fire: a lantern or a candlestick, or a torch on a wall.</summary>
        public enum Kind { SmallFire, WallTorch }

        // Unity puts everything it makes on the first layer.
        private const LightLayers Rest = LightLayers.RenderingLayer1, SmallFires = LightLayers.RenderingLayer2, WallTorches = LightLayers.RenderingLayer3;
        // Softens the glow where it is closest: the wick is almost in the light.
        private const float GlowRadius = 0.05f;
        // How much and how fast the candles and embers of furniture flicker: a crowd of flames is steadier than one.
        private const float FlickerAmount = 0.12f, FlickerSpeed = 6f;
        // The least softness of a fire's shadows, 0..1 (compared in 12 views of the manor, 2026-12-26: at 0.35 one still sees the
        // dots that a shadow is made of, as a comb along its edge; the softer ones cost no more).
        private const float SoftEdge = 0.7f;

        /// <summary>What light from elsewhere reaches (the moon, a room's reflection): everything, what holds a fire too.</summary>
        public const LightLayers Everything = Rest | SmallFires | WallTorches;

        /// <summary>What the light that a fire of this <paramref name="kind"/> gives its room reaches: everything but what holds such fires.</summary>
        public static LightLayers RoomLight(Kind kind) => Everything & ~Layer(kind);

        /// <summary>
        /// Makes the light that a fire gives its room <paramref name="radius"/> metres wide: gentler on what stands close to it,
        /// and further off the same as before. Its shadows keep their edge, softened just enough to hide the dots they are made of.
        /// </summary>
        public static void Widen(HDAdditionalLightData light, float radius)
        {
            // The renderer blurs a light's shadows by its radius times its softness.
            if (radius > 0f) light.softnessScale *= light.shapeRadius / radius;
            light.shapeRadius = radius;
            light.minFilterSize = SoftEdge;
        }

        /// <summary>
        /// Takes <paramref name="model"/>, which holds a fire, out of the room light of its <paramref name="kind"/>
        /// (see <see cref="RoomLight"/>) and lights it with the small glow of its flame instead.
        /// </summary>
        /// <param name="flame">Where the flame is, in <paramref name="parent"/>'s space.</param>
        /// <param name="props">How strong the glow is (<see cref="PropModels.HolderGlowLumens"/>); null or 0 = none.</param>
        public static void Hold(GameObject model, Kind kind, Transform parent, Vector3 flame, PropModels props)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                r.renderingLayerMask = (r.renderingLayerMask & ~(uint)Rest) | (uint)Layer(kind);
            if (props == null || props.HolderGlowLumens <= 0f) return;
            // Too small to be seen from further off than its holder is.
            Shine("HolderGlow", parent, flame, props.HolderGlowLumens, props.HolderGlowRange, props.HolderGlowColor, Layer(kind), props.DenseCullDistance);
        }

        /// <summary>
        /// Lights the flames that are part of a piece of furniture, <paramref name="model"/>: a light for its room, which
        /// leaves the piece out (see <see cref="RoomLight"/>), and a fainter one for the piece alone.
        /// </summary>
        /// <param name="parent">The piece's holder; the lights are put under it.</param>
        /// <param name="seenFrom">How far off the piece is shown, metres: its light fades out by then.</param>
        /// <param name="seed">Any number: fires with different ones flicker out of step.</param>
        public static void Kindle(GameObject model, Transform parent, DecorFire fire, float seenFrom, float seed)
        {
            if (fire.Lumens <= 0f) return;
            Bounds b = ModelFit.LocalBounds(parent, model);
            Vector3 flame = b.min + Vector3.Scale(b.size, fire.At);
            Hold(model, Kind.SmallFire, parent, flame, null);
            Light room = Shine("Light", parent, flame, fire.Lumens, fire.Range, fire.Color, RoomLight(Kind.SmallFire), seenFrom);
            room.gameObject.AddComponent<TorchFlicker>().Configure(room.intensity, FlickerAmount, FlickerSpeed, seed, crackles: false);
            if (fire.OwnLumens > 0f) Shine("HolderGlow", parent, flame, fire.OwnLumens, b.size.magnitude, fire.Color, Layer(Kind.SmallFire), seenFrom);
        }

        /// <summary>A point of light that casts no shadow and lights no fog, for what is on <paramref name="reaches"/> alone.</summary>
        /// <param name="at">Where it is, in <paramref name="parent"/>'s space.</param>
        /// <param name="seenFrom">How far off it fades out, metres.</param>
        public static Light Shine(string name, Transform parent, Vector3 at, float lumens, float range, Color color, LightLayers reaches, float seenFrom)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.lightUnit = LightUnit.Lumen;
            // A light's intensity is always set in candela, whatever unit it is shown in.
            light.intensity = LightUnitUtils.LumenToCandela(lumens, LightUnitUtils.SphereSolidAngle);
            light.color = color;
            light.range = range;
            light.shadows = LightShadows.None;
            HDAdditionalLightData hd = go.TryGetComponent(out HDAdditionalLightData existing) ? existing : go.AddComponent<HDAdditionalLightData>();
            hd.lightlayersMask = reaches;
            hd.shapeRadius = GlowRadius;
            hd.volumetricDimmer = 0f;
            hd.fadeDistance = seenFrom;
            return light;
        }

        private static LightLayers Layer(Kind kind) => kind == Kind.WallTorch ? WallTorches : SmallFires;
    }
}

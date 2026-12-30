using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// How the player goes up close to a thing that they work on with their hands: how fast, how much they see of it, and by what light.
    /// Only the look; no rule of any game depends on it.
    /// </summary>
    [System.Serializable]
    public sealed class CloseUpLook
    {
        [Tooltip("Seconds to lean in, to lean back again, and to be thrown back by a blow or a blast.")]
        [Min(0.01f)] public float LeanIn = 0.55f;
        [Min(0.01f)] public float LeanBack = 0.4f;
        [Min(0.01f)] public float ThrownBack = 0.16f;
        [Tooltip("How much one sees up close, degrees from top to bottom.")]
        [Range(20f, 80f)] public float ViewAngle = 48f;
        [Tooltip("How far the hand goes for each pixel that the mouse does, metres.")]
        [Min(0.0001f)] public float MetresPerPixel = 0.0007f;
        [Tooltip("Where the left fist holds up the candle, metres from the eyes: right, up, ahead.")]
        public Vector3 CandleAt = new Vector3(-0.33f, -0.17f, 0.56f);
        [Tooltip("Where its light comes from: a little nearer and higher than its flame, which would burn the wood white from where it is.")]
        public Vector3 LampAt = new Vector3(-0.4f, 0.28f, 0.22f);
        [Min(0f)] public float LampCandela = 46f;
        [Min(0.1f)] public float LampRange = 6f;
        public Color LampColor = new Color(1f, 0.72f, 0.42f);
        [Tooltip("The same for the hands and the tool alone, which are much closer to it.")]
        public Vector3 HandsLampAt = new Vector3(-0.55f, 0.5f, 0.05f);
        [Min(0f)] public float HandsLampCandela = 40f;
    }
}

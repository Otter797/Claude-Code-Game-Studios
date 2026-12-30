using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// How the player's own hands and what they hold move before the eyes, and how they are lit. Only for the look: nothing here
    /// changes what a blow hits or when.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Hands Config", fileName = "HandsConfig")]
    public sealed class HandsConfig : ScriptableObject
    {
        [Header("Weight")]
        [Tooltip("How many degrees a weapon hangs behind for each degree the head turns, and the most it does.")]
        [Min(0f)] public float LookLag = 0.55f;
        [Min(0f)] public float MostLag = 7f;
        [Tooltip("How fast it catches up, for each second.")]
        [Min(0.1f)] public float CatchUp = 9f;
        [Tooltip("Seconds to raise a weapon of ordinary weight when it is taken out.")]
        [Min(0.01f)] public float RaiseSeconds = 0.45f;

        [Header("Walking and breathing")]
        [Tooltip("How far the hands swing with each step, metres: aside, and down.")]
        public Vector2 Step = new Vector2(0.011f, 0.009f);
        [Tooltip("Metres from one step to the next.")]
        [Min(0.1f)] public float StepLength = 0.85f;
        [Tooltip("The walking speed at which they swing so far, metres a second.")]
        [Min(0.1f)] public float StepSpeed = 3.5f;
        [Tooltip("How far they rise with each breath, metres, and breaths for each second.")]
        [Min(0f)] public float Breath = 0.0035f;
        [Min(0f)] public float BreathRate = 0.26f;

        [Header("Jolts (degrees that the view turns, for a moment)")]
        [Min(0f)] public float HitJolt = 0.7f;
        [Min(0f)] public float BounceJolt = 1.3f;
        [Min(0f)] public float BlockedJolt = 0.8f;
        [Min(0f)] public float HurtJolt = 1.8f;
        [Min(0f)] public float ShotJolt = 0.5f;

        [Header("Light on the hands and what they hold (nothing else gets it)")]
        [Min(0f)] public float Lumens = 520f;
        public Color LightColor = new Color(1f, 0.86f, 0.7f);
        [Tooltip("Where it comes from, metres from the eyes: right, up, ahead.")]
        public Vector3 LightAt = new Vector3(-0.6f, 0.9f, -0.35f);
        [Min(0.1f)] public float LightRange = 4f;
        [Header("A sheen on their steel, from where the blade at rest mirrors it")]
        [Tooltip("A blade mirrors what is before it, and in a dark room that is black. Zero = no sheen.")]
        [Min(0f)] public float SheenLumens = 420f;
        [Tooltip("How far from the blade it is, metres.")]
        [Min(0.3f)] public float SheenAway = 1.5f;
        [Tooltip("Where it is, metres from the eyes, for what has no blade: right, up, ahead.")]
        public Vector3 SheenAt = new Vector3(-0.4f, 0.5f, 1.8f);
        [Tooltip("How wide its source is, metres: the wider, the more of a blade it is seen in.")]
        [Min(0f)] public float SheenWidth = 0.7f;
    }
}

using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the wizard's Blink.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Blink Config", fileName = "BlinkConfig")]
    public sealed class BlinkConfig : ScriptableObject
    {
        [Tooltip("Furthest teleport, metres, along the view direction (flattened to the floor).")]
        [Min(0.5f)] public float Range = 8f;
        [Tooltip("Gap kept between the body and a wall the blink would hit.")]
        [Min(0f)] public float WallClearance = 0.2f;
        [Min(0f)] public float Cooldown = 5f;
        [Min(0f)] public float ManaCost = 25f;
        [Tooltip("Seconds of the screen flash.")]
        [Min(0f)] public float FlashTime = 0.18f;
        public Color FlashColor = new Color(0.6f, 0.7f, 1f, 0.5f);
    }
}

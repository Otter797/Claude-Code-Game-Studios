using System;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// How the player feels for the catch of one kind of hidden mechanism: where on it the hand goes, what the catch may be in, and where the
    /// eyes are meanwhile.
    /// </summary>
    [Serializable]
    public sealed class LatchPlace
    {
        [Tooltip("The part of the thing that this is for: \"Portrait\", \"Tapestry\", \"BookcaseDoor\" or \"Heap\". Empty = anything else.")]
        public string Part = "";
        [Tooltip("What the player is told when they begin.")]
        public string Hint = "Feel for the catch.";
        [Tooltip("The catch is in a piece of it whose name has this in it, and the hand goes as far as such pieces reach. Empty = any of them.")]
        public string On = "";
        [Tooltip("Each of its pieces gives by itself, as loose stones do. Off = it all gives together.")]
        public bool EachGives;
        [Tooltip("How far within its edges the hand stays, metres, to the sides and up and down.")]
        public Vector2 Inside = new Vector2(0.04f, 0.04f);
        [Tooltip("How high over the floor the hand goes at least and at most, metres. Only for a thing that is felt from the front.")]
        public Vector2 Heights = new Vector2(0f, 3f);
        [Tooltip("Which side of it the hand goes along, degrees: 0 = its front, 90 = its top.")]
        [Range(0f, 90f)] public float Slope;
        [Tooltip("Where the eyes are, metres from the middle of where the hand goes: to the right, up, and away from it.")]
        public Vector3 Eyes = new Vector3(0.03f, 0.05f, 0.86f);
        [Tooltip("How much of the way that the hand goes from the middle the eyes go along with it, to the sides and up and down.")]
        public Vector2 Follow = new Vector2(0.4f, 0.55f);
        [Tooltip("How bright the candle is before it: less than 1 for what is pale.")]
        [Range(0f, 2f)] public float Light = 1f;
    }
}

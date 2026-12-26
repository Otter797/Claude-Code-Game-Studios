using System;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// Places all over the skin of an enemy's model, each held by its bones just as the skin is there. With it the game knows
    /// where the body is as it is drawn and posed, without reading its mesh. Made from the model by the map builder
    /// (<c>BodySkins</c>).
    /// </summary>
    [PreferBinarySerialization]
    public sealed class BodySkin : ScriptableObject
    {
        /// <summary>One place of the skin.</summary>
        [Serializable]
        public struct Place
        {
            [Tooltip("The first of the pulls on it, and how many there are; the strongest comes first.")]
            public int Pull, Pulls;
            [Tooltip("Which way is out of the body there, in the space of the bone with the strongest pull.")]
            public Vector3 Out;
            [Tooltip("How far it is through the body from there, straight in, metres. 0 = there is nothing but cloth.")]
            public float Deep;
        }

        /// <summary>The hold one bone has of a place.</summary>
        [Serializable]
        public struct Pull
        {
            public int Bone;
            [Tooltip("Where the place would be if this bone alone held it, in the bone's space.")]
            public Vector3 At;
            [Tooltip("Its share in where the place is, 0 to 1.")]
            public float Share;
        }

        /// <summary>The places on which one bone has the strongest pull.</summary>
        [Serializable]
        public struct Part
        {
            public int First, Count;
            [Tooltip("The middle of a ball round them, in the bone's space, and how far it reaches, metres.")]
            public Vector3 Middle;
            public float Reach;
        }

        [Tooltip("What it was made from; the map builder makes it again when that has changed.")]
        public string Stamp = "";
        [Tooltip("The bones, by their path under the model.")]
        public string[] Bones = new string[0];
        [Tooltip("For each bone, the places it has.")]
        public Part[] Parts = new Part[0];
        public Place[] Places = new Place[0];
        public Pull[] Pulls = new Pull[0];

        /// <summary>The bones as they are in <paramref name="model"/>, a copy of the model it was made from. Null when one is missing.</summary>
        public Transform[] Find(Transform model)
        {
            var found = new Transform[Bones.Length];
            for (int i = 0; i < found.Length; i++)
            {
                found[i] = Bones[i].Length == 0 ? model : model.Find(Bones[i]);
                if (found[i] == null) return null;
            }
            return found;
        }

        /// <summary>Where a place is in the world, with the bones as <paramref name="bones"/> says (<c>localToWorldMatrix</c> of each).</summary>
        public Vector3 Where(int place, Matrix4x4[] bones)
        {
            Vector3 at = Vector3.zero;
            int first = Places[place].Pull;
            for (int i = first + Places[place].Pulls - 1; i >= first; i--)
                at += bones[Pulls[i].Bone].MultiplyPoint3x4(Pulls[i].At) * Pulls[i].Share;
            return at;
        }
    }
}

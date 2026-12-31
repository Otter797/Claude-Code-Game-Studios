using System.Collections.Generic;
using Gravelight.Config;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Where the player's own hands go on each weapon, where it rests before the eyes and how it is held up to guard. It follows from
    /// the models' files (measured along their handles, 2026-12-29), so a weapon is filled again whenever this recipe changes.
    /// </summary>
    internal static class WeaponHands
    {
        // Raised whenever a line below changes.
        private const int Recipe = 5;

        private static readonly Vector3 Ahead = Vector3.forward, Leftward = Vector3.left, Rightward = Vector3.right;
        // The hand at a crossbow's trigger comes from the right: its thumb over the stock, its fingers beneath it. So far it may turn from there to spare the wrist, degrees.
        private static readonly Vector3 AtTrigger = new Vector3(-0.5f, -0.86f, 0f);
        private const float TriggerPlay = 15f;

        private static Dictionary<string, HandHold> Holds => new Dictionary<string, HandHold>
        {
            // Two hands on one handle.
            ["longsword"] = Two(On(0.045f, 0.0115f), On(-0.055f, 0.0115f), 1f, new Vector3(0.17f, -0.17f, 0.45f), new Vector3(-0.15f, 0.86f, 0.48f), new Vector3(0.19f, -0.12f, 0.42f), new Vector3(-0.84f, 0.46f, 0.3f)),
            ["greatsword"] = Two(On(0.03f, 0.0135f), On(-0.14f, 0.0135f), 1.6f, new Vector3(0.16f, -0.14f, 0.45f), new Vector3(-0.16f, 0.84f, 0.52f), new Vector3(0.2f, -0.1f, 0.42f), new Vector3(-0.86f, 0.42f, 0.3f)),
            ["staff"] = Two(On(0.06f, 0.0115f, 0.008f, -0.006f), On(-0.24f, 0.0115f, 0.007f, -0.006f), 1.15f, new Vector3(0.17f, -0.13f, 0.46f), new Vector3(-0.16f, 0.9f, 0.4f), new Vector3(0.14f, -0.08f, 0.42f), new Vector3(-0.8f, 0.52f, 0.3f)),
            ["spear"] = Two(On(-0.36f, 0.0135f), On(0.06f, 0.0145f), 1.2f, new Vector3(0.12f, -0.17f, 0.52f), new Vector3(-0.1f, 0.3f, 0.95f), new Vector3(0.1f, -0.08f, 0.46f), new Vector3(-0.75f, 0.6f, 0.28f)),
            // One hand.
            ["mace"] = One(On(-0.02f, 0.014f), 1.2f, new Vector3(0.22f, -0.19f, 0.46f), new Vector3(-0.12f, 0.8f, 0.58f), new Vector3(0.17f, -0.1f, 0.42f), new Vector3(-0.74f, 0.6f, 0.3f)),
            ["axe_shield"] = One(On(-0.02f, 0.016f), 1.15f, new Vector3(0.24f, -0.19f, 0.46f), new Vector3(-0.1f, 0.8f, 0.6f), Vector3.zero, Vector3.zero),
            ["short_sword"] = One(On(-0.1f, 0.0135f), 0.85f, new Vector3(0.21f, -0.11f, 0.49f), new Vector3(-0.14f, 0.8f, 0.58f), new Vector3(0.12f, -0.05f, 0.45f), new Vector3(-0.8f, 0.52f, 0.3f)),
            ["daggers"] = One(On(-0.0136f, 0.0155f), 0.7f, new Vector3(0.21f, -0.14f, 0.46f), new Vector3(-0.24f, 0.74f, 0.63f), new Vector3(0.12f, -0.09f, 0.42f), new Vector3(-0.76f, 0.58f, 0.3f)),
            ["ritual_dagger"] = One(On(-0.1f, 0.0095f, -0.016f), 0.7f, new Vector3(0.21f, -0.12f, 0.46f), new Vector3(-0.24f, 0.74f, 0.63f), new Vector3(0.12f, -0.07f, 0.42f), new Vector3(-0.76f, 0.58f, 0.3f)),
            ["hunting_knives"] = One(On(-0.065f, 0.0125f), 0.7f, new Vector3(0.22f, -0.15f, 0.46f), new Vector3(-0.3f, 0.7f, 0.65f), new Vector3(0.09f, -0.1f, 0.42f), new Vector3(-0.62f, 0.72f, 0.3f)),
            ["wand"] = One(On(-0.08f, 0.0045f), 0.6f, new Vector3(0.2f, -0.12f, 0.47f), new Vector3(-0.2f, 0.5f, 0.84f), Vector3.zero, Vector3.zero),
            ["throwing_knives"] = One(On(-0.076f, 0.0066f), 0.6f, new Vector3(0.22f, -0.14f, 0.45f), new Vector3(-0.2f, 0.75f, 0.62f), Vector3.zero, Vector3.zero),
            ["spell_orb"] = One(new HandAt { Holds = true, Hovers = 0.1f }, 0.8f, new Vector3(0.17f, -0.1f, 0.5f), Vector3.up, Vector3.zero, Vector3.zero),
            // The bow is in the left hand, and the right one is on its string.
            ["longbow"] = Strung(new Vector3(0f, -0.07f, -0.118f), new Vector3(0f, 0f, -0.25f), new Vector3(-0.014f, 0.004f, 0.18f), 0f,
                new HandAt { Holds = true, At = new Vector3(0f, -0.088f, -0.118f), Thick = 0.004f, Knuckles = Ahead },
                new HandAt { Holds = true, At = new Vector3(0f, -0.12f, 0.062f), Thick = 0.0145f, Knuckles = Ahead }, 0.9f,
                (new Vector3(0.06f, -0.11f, 0.5f), new Vector3(0.55f, 0.83f, 0.05f), new Vector3(-0.25f, -0.12f, 0.96f)),
                (new Vector3(0.079f, -0.019f, 0.62f), new Vector3(0.342f, 0.94f, 0f), Ahead)),
            // Held level: the right hand round the stock behind the trigger, the left one under it, its fingers below the groove.
            ["crossbow"] = Strung(new Vector3(0f, 0.0475f, 0.236f), new Vector3(0f, 0f, -0.0954f), new Vector3(0f, 0f, 0.3f), 0.38f,
                new HandAt { Holds = true, At = new Vector3(0f, 0.0175f, -0.05f), Along = Ahead, Knuckles = AtTrigger, Play = TriggerPlay, Thick = 0.0185f },
                new HandAt { Holds = true, At = new Vector3(0f, -0.003f, 0.14f), Along = Ahead, Knuckles = Rightward, Thick = 0.018f }, 1.2f,
                (new Vector3(0.12f, -0.16f, 0.36f), Vector3.up, new Vector3(-0.03f, 0.03f, 1f)), (new Vector3(0f, -0.1f, 0.3f), Vector3.up, new Vector3(0f, 0.01f, 1f))),
            ["hand_crossbow"] = Strung(new Vector3(0f, 0.0215f, 0.139f), new Vector3(0f, 0f, -0.0612f), new Vector3(0f, 0f, 0.2f), 0.2f,
                new HandAt { Holds = true, At = new Vector3(0f, 0.0105f, -0.05f), Along = Ahead, Knuckles = AtTrigger, Play = TriggerPlay, Thick = 0.0075f }, default, 0.8f,
                (new Vector3(0.16f, -0.15f, 0.42f), Vector3.up, new Vector3(-0.03f, 0.03f, 1f)), (new Vector3(0.02f, -0.09f, 0.4f), Vector3.up, new Vector3(0f, 0.01f, 1f))),
        };

        /// <summary>Fills in the hands of every weapon that was last filled by another recipe.</summary>
        internal static void Fill(params WeaponConfig[] weapons)
        {
            foreach (WeaponConfig w in weapons)
            {
                if (w == null || !Holds.TryGetValue(w.ItemId, out HandHold hold) || w.Held.Hands.Written == Recipe) continue;
                hold.Written = Recipe;
                w.Held.Hands = hold;
                EditorUtility.SetDirty(w);
            }
        }

        private static HandAt On(float up, float thick, float x = 0f, float z = 0f) => new HandAt { Holds = true, At = new Vector3(x, up, z), Thick = thick };

        private static HandHold Two(HandAt right, HandAt left, float heavy, Vector3 rest, Vector3 points, Vector3 guard, Vector3 guardPoints) =>
            new HandHold { Right = right, Left = left, Heavy = heavy, Rest = rest, RestPoints = points, Guard = guard, GuardPoints = guardPoints };

        private static HandHold Strung(Vector3 at, Vector3 pull, Vector3 lies, float shotLength, HandAt right, HandAt left, float heavy,
            (Vector3 at, Vector3 points, Vector3 faces) rest, (Vector3 at, Vector3 points, Vector3 faces) raised)
        {
            HandHold hold = Two(right, left, heavy, rest.at, rest.points, raised.at, raised.points);
            (hold.RestFaces, hold.GuardFaces) = (rest.faces, raised.faces);
            (hold.String, hold.Pull, hold.Lies, hold.ShotLength) = (at, pull, lies, shotLength);
            return hold;
        }

        private static HandHold One(HandAt right, float heavy, Vector3 rest, Vector3 points, Vector3 guard, Vector3 guardPoints) =>
            Two(right, default, heavy, rest, points, guard, guardPoints);
    }
}

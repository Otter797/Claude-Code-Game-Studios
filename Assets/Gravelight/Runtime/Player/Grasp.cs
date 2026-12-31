using System;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// How a finger closes on something round. All of it is told in the hand's own space: from the wrist, z runs to the knuckle of the
    /// middle finger and y out of the back of the hand, so that fingers bend about x, towards -y. Main thread only.
    /// <example><code>
    /// Grasp.Close(knuckle, lengths, halfThick, barAt, barAlong, barRadius, bends);
    /// </code></example>
    /// </summary>
    public static class Grasp
    {
        // How far each joint is bent when the hand is open, and when it is a fist, degrees from the joint before.
        private static readonly float[] Opened = { -6f, 6f, 3f }, Fist = { 84f, 108f, 62f };
        private const int Steps = 72;
        // A joint's own root lies against what the last one lies on: only what is farther along it than this share can meet the bar.
        private const float Beyond = 0.4f;
        private const int Parts = 4;
        // Flesh gives way a little.
        private const float Gives = 0.9f;

        /// <summary>
        /// Closes a finger on a bar as a hand does: all its joints bend together until one lies on the bar, and those beyond it go on by
        /// themselves until they do too, or are bent as far as they go.
        /// </summary>
        /// <param name="root">Where the finger begins.</param>
        /// <param name="lengths">How long each of its three joints is.</param>
        /// <param name="thick">Half the finger's thickness.</param>
        /// <param name="at">A point on the bar's middle line, and which way that runs.</param>
        /// <param name="radius">Half the bar's thickness.</param>
        /// <param name="bends">Filled with how far each joint is bent from the one before, degrees.</param>
        public static void Close(Vector3 root, float[] lengths, float thick, Vector3 at, Vector3 along, float radius, float[] bends) =>
            Close(root, lengths, thick, place => FromLine(place, at, along) - radius, bends);

        /// <summary>Closes a finger likewise on a thing of any shape.</summary>
        /// <param name="off">How far a place is from the skin of the thing, metres, less than 0 inside it.</param>
        /// <returns>How many of its joints lie on it: 0 for a finger that goes past it.</returns>
        public static int Close(Vector3 root, float[] lengths, float thick, Func<Vector3, float> off, float[] bends)
        {
            float gap = thick * Gives;
            int free = 0;   // the first joint that still moves
            for (int j = 0; j < 3; j++) bends[j] = Opened[j];
            for (int step = 1; step <= Steps && free < 3; step++)
            {
                for (int j = free; j < 3; j++) bends[j] = Mathf.Lerp(Opened[j], Fist[j], step / (float)Steps);
                int met = Met(root, lengths, off, gap, bends, free);
                if (met < 0) continue;
                for (int j = free; j <= met; j++) bends[j] = Mathf.Lerp(Opened[j], Fist[j], (step - 1) / (float)Steps);
                free = met + 1;
            }
            return free;
        }

        /// <summary>Which way a finger's joint points when it is bent by so many degrees.</summary>
        public static Vector3 Bent(float degrees) => new Vector3(0f, -Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

        /// <summary>How far <paramref name="point"/> is from the line through <paramref name="at"/>.</summary>
        public static float FromLine(Vector3 point, Vector3 at, Vector3 along) => Vector3.Cross(point - at, along).magnitude;

        // The last joint from `first` on that lies on the thing, or -1.
        private static int Met(Vector3 root, float[] lengths, Func<Vector3, float> off, float gap, float[] bends, int first)
        {
            int met = -1;
            float bent = 0f;
            for (int j = 0; j < 3; j++)
            {
                bent += bends[j];
                Vector3 way = Bent(bent) * lengths[j];
                if (j >= first)
                    for (int i = 0; i < Parts; i++)
                        if (off(root + way * Mathf.Lerp(Beyond, 1f, i / (Parts - 1f))) < gap) { met = j; break; }
                root += way;
            }
            return met;
        }
    }
}

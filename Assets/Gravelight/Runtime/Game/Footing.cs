using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Walks whoever has a CharacterController over the ground, and drops them onto it. A body whose feet are just at the floor, as
    /// the player's are when a raid begins, can pass through it in one step longer than the floor is thick, so a long frame is walked
    /// in short steps.
    /// <example><code>
    /// Footing.Move(_controller, walk, ref _verticalVelocity, _config.Gravity, Time.deltaTime);
    /// </code></example>
    /// </summary>
    public static class Footing
    {
        // The speed that holds a body down on the floor, metres a second.
        private const float Held = -2f;
        // From rest a body drops 15 cm in this time, seconds. The thinnest floor in the game is half a metre.
        private const float LongestStep = 0.05f;

        /// <summary>Moves <paramref name="body"/> for <paramref name="dt"/> seconds. Main thread only.</summary>
        /// <param name="walk">Its way over the ground, metres a second.</param>
        /// <param name="rising">Its speed upward, below zero as it falls, metres a second. Kept from frame to frame.</param>
        /// <param name="gravity">Below zero, metres a second per second.</param>
        public static void Move(CharacterController body, Vector3 walk, ref float rising, float gravity, float dt)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / LongestStep));
            float step = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                if (body.isGrounded && rising < 0f) rising = Held;
                rising += gravity * step;
                body.Move((walk + Vector3.up * rising) * step);
            }
        }
    }
}

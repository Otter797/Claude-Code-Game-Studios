using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// The clock that flames go by. It is the game's own; but where a menu has stopped the world and its fires are to burn on
    /// behind it (<see cref="RunsOn"/>), it goes on by the clock on the wall.
    /// </summary>
    public static class FlameTime
    {
        private const float Longest = 0.1f;   // seconds: a frame that took longer (a map being loaded) counts as this
        private static float _beyond;
        private static int _frame = -1;

        /// <summary>Fires burn on while the world stands still.</summary>
        public static bool RunsOn { get; set; }

        /// <summary>Seconds since the frame before.</summary>
        public static float Delta => Still ? Mathf.Min(Time.unscaledDeltaTime, Longest) : Time.deltaTime;

        /// <summary>Seconds since the game started, those included in which only the fires went on.</summary>
        public static float Now
        {
            get
            {
                if (_frame != Time.frameCount)
                {
                    _frame = Time.frameCount;
                    if (Still) _beyond += Delta;
                }
                return Time.time + _beyond;
            }
        }

        private static bool Still => RunsOn && Time.timeScale == 0f;
    }
}

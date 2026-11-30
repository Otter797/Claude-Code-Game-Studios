using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Enemies
{
    /// <summary>
    /// Lives on the player. Enemies register here while engaging, which feeds the
    /// Overwhelmed rule and hands out attack tokens.
    /// </summary>
    public sealed class EngagementRegistry : MonoBehaviour
    {
        /// <summary>The engaged set and attack tokens.</summary>
        public EngagementTracker Tracker { get; } = new EngagementTracker();

        /// <summary>Number of enemies engaging the player right now.</summary>
        public int EngagedCount => Tracker.EngagedCount;

        private void OnDisable() => Tracker.Clear();
    }
}

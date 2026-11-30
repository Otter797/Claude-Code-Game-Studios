using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>
    /// Counts the enemies currently engaging the player, and hands out a limited
    /// number of attack tokens so only a few attack at once while the rest circle.
    /// Keys are any reference (the enemy component). Engaging twice counts once.
    /// </summary>
    public sealed class EngagementTracker
    {
        private readonly HashSet<object> _engaged = new HashSet<object>();
        private readonly HashSet<object> _tokens = new HashSet<object>();

        /// <summary>Number of distinct engaged enemies.</summary>
        public int EngagedCount => _engaged.Count;

        /// <summary>Number of attack tokens currently held.</summary>
        public int TokensHeld => _tokens.Count;

        /// <summary>Marks an enemy as engaged. Returns true if it was not engaged before.</summary>
        public bool Engage(object enemy) => enemy != null && _engaged.Add(enemy);

        /// <summary>Removes an enemy from the engaged set and releases its token.</summary>
        public bool Disengage(object enemy)
        {
            if (enemy == null) return false;
            _tokens.Remove(enemy);
            return _engaged.Remove(enemy);
        }

        /// <summary>True when the enemy is engaged.</summary>
        public bool IsEngaged(object enemy) => enemy != null && _engaged.Contains(enemy);

        /// <summary>
        /// Gives the enemy an attack token if fewer than <paramref name="maxTokens"/> are held.
        /// An enemy that already holds one keeps it and gets true.
        /// </summary>
        public bool TryTakeAttackToken(object enemy, int maxTokens)
        {
            if (enemy == null) return false;
            if (_tokens.Contains(enemy)) return true;
            if (_tokens.Count >= maxTokens) return false;
            _tokens.Add(enemy);
            return true;
        }

        /// <summary>Returns the enemy's attack token, if it holds one.</summary>
        public void ReleaseAttackToken(object enemy)
        {
            if (enemy != null) _tokens.Remove(enemy);
        }

        /// <summary>Forgets every enemy and token.</summary>
        public void Clear()
        {
            _engaged.Clear();
            _tokens.Clear();
        }
    }
}

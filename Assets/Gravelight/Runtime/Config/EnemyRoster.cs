using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>The config for each enemy type, so a level can place types by kind.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Enemy Roster", fileName = "EnemyRoster")]
    public sealed class EnemyRoster : ScriptableObject
    {
        public BanditConfig[] Configs = new BanditConfig[0];

        /// <summary>The config for <paramref name="kind"/>, or null.</summary>
        public BanditConfig For(EnemyKind kind)
        {
            foreach (BanditConfig c in Configs) if (c != null && c.Kind == kind) return c;
            return null;
        }
    }
}

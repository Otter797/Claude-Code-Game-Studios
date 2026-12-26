using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>The classes offered on the stash screen, in key order (1-4).</summary>
    [CreateAssetMenu(menuName = "Gravelight/Class Roster", fileName = "ClassRoster")]
    public sealed class ClassRoster : ScriptableObject
    {
        public ClassConfig[] Classes = new ClassConfig[0];
        [Tooltip("Index into Classes picked when nothing was chosen before.")]
        [Min(0)] public int DefaultIndex;

        /// <summary>The config for <paramref name="playerClass"/>, or null.</summary>
        public ClassConfig Find(PlayerClass playerClass)
        {
            foreach (ClassConfig c in Classes) if (c != null && c.Class == playerClass) return c;
            return null;
        }

        /// <summary>True when <paramref name="itemId"/> is a weapon some class can take.</summary>
        public bool IsClassWeapon(string itemId)
        {
            foreach (ClassConfig c in Classes) if (c != null && c.CanWield(itemId)) return true;
            return false;
        }
    }
}

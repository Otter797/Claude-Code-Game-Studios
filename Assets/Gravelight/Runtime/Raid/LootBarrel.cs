using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>A barrel anyone can search for free: a few coins at most, and only once a raid.</summary>
    public sealed class LootBarrel : MonoBehaviour
    {
        [SerializeField] private float _height = 1f;

        /// <summary>Gold inside for this raid (0 = empty).</summary>
        public int Gold { get; private set; }
        /// <summary>True once it has been searched this raid.</summary>
        public bool IsSearched { get; private set; }
        /// <summary>Where the player looks to search it.</summary>
        public Vector3 InteractPoint => transform.position + Vector3.up * (_height * 0.75f);

        /// <summary>Sets the barrel's height, for the point the player aims at.</summary>
        public void Configure(float height) => _height = Mathf.Max(0.2f, height);

        /// <summary>Fills the barrel for a new raid.</summary>
        public void SetContents(int gold)
        {
            Gold = Mathf.Max(0, gold);
            IsSearched = false;
        }

        /// <summary>Searches it: returns the gold inside, once.</summary>
        public int Search()
        {
            if (IsSearched) return 0;
            IsSearched = true;
            return Gold;
        }
    }
}

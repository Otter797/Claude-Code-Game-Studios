using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>One treasure item lying in the open: walk up and take it, no lock and no class needed.</summary>
    public sealed class TreasurePickup : MonoBehaviour
    {
        [SerializeField] private string _itemId;
        [SerializeField] private string _displayName;

        /// <summary>The item this gives ("silver_goblet").</summary>
        public string ItemId => _itemId;
        /// <summary>The name shown in the prompt.</summary>
        public string DisplayName => _displayName;
        /// <summary>True once taken this raid.</summary>
        public bool IsTaken { get; private set; }
        /// <summary>Where the player looks to take it.</summary>
        public Vector3 InteractPoint => transform.position + Vector3.up * 0.1f;

        /// <summary>Sets which item this is.</summary>
        public void Configure(string itemId, string displayName)
        {
            _itemId = itemId;
            _displayName = displayName;
        }

        /// <summary>Puts the item out (or leaves the spot bare) for a new raid.</summary>
        public void SetPresent(bool present)
        {
            IsTaken = false;
            gameObject.SetActive(present);
        }

        /// <summary>Takes the item: it disappears from the world.</summary>
        public bool Take()
        {
            if (IsTaken || !gameObject.activeInHierarchy) return false;
            IsTaken = true;
            gameObject.SetActive(false);
            return true;
        }
    }
}

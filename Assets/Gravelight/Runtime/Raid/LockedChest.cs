using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// A greybox chest locked with a pick lock. Its contents are rolled when it is built;
    /// opening it hands them to the raid carry (at risk until extraction).
    /// </summary>
    public sealed class LockedChest : MonoBehaviour
    {
        [SerializeField] private Transform _lid;
        [SerializeField] private GameObject _treasure;
        [SerializeField] private int _gold;
        [SerializeField] private string _itemId;

        [SerializeField] private Animation _animation;
        [SerializeField] private GameObject[] _treasureParts = new GameObject[0];

        private float _lidAngle;

        /// <summary>True once the lock has been picked.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>Gold inside.</summary>
        public int Gold => _gold;
        /// <summary>How hard the lock is (rolled each raid).</summary>
        public LockTier Tier { get; private set; }
        /// <summary>Treasure item inside, or empty.</summary>
        public string ItemId => _itemId;
        /// <summary>Point the player looks at to interact.</summary>
        public Vector3 InteractPoint => transform.position + Vector3.up * 0.45f;

        /// <summary>Sets up the chest visuals (used by ArenaBuilder).</summary>
        public void Configure(Transform lid, GameObject treasure)
        {
            _lid = lid;
            _treasure = treasure;
            if (_treasure != null) _treasure.SetActive(false);
        }

        /// <summary>A real chest model: its opening clip, and the parts (gold) shown only once it is open.</summary>
        public void SetModel(Animation animation, GameObject[] treasureParts)
        {
            _animation = animation;
            _treasureParts = treasureParts ?? new GameObject[0];
        }

        /// <summary>Fills the chest. The raid rolls contents when it starts, so each raid differs.</summary>
        public void SetContents(int gold, string itemId, LockTier tier)
        {
            Tier = tier;
            SetContents(gold, itemId);
        }

        /// <summary>Sets what the chest holds (a Novice lock).</summary>
        public void SetContents(int gold, string itemId)
        {
            if (IsOpen) return;
            _gold = Mathf.Max(0, gold);
            _itemId = itemId;
        }

        /// <summary>Opens the chest and moves its contents into <paramref name="carry"/>.</summary>
        public void Open(RaidCarry carry)
        {
            if (IsOpen) return;
            IsOpen = true;
            if (carry != null)
            {
                carry.AddLootGold(_gold);
                if (!string.IsNullOrEmpty(_itemId)) carry.LootItems.Add(_itemId);
            }
            if (_treasure != null) _treasure.SetActive(true);
            foreach (GameObject part in _treasureParts)
                if (part != null) part.SetActive(true);
            if (_animation != null)
            {
                foreach (AnimationState s in _animation) s.wrapMode = WrapMode.ClampForever;
                _animation.Play();
            }
        }

        private void Update()
        {
            if (!IsOpen || _lid == null || _lidAngle >= 105f) return;
            _lidAngle = Mathf.MoveTowards(_lidAngle, 105f, 300f * Time.deltaTime);
            _lid.localRotation = Quaternion.Euler(-_lidAngle, 0f, 0f);
        }
    }
}

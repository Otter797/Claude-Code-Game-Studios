using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>A scrap of paper with the order for an alchemist's seal or ritual skulls. Reading it (F) remembers the clue.</summary>
    public sealed class ClueNote : MonoBehaviour
    {
        [SerializeField] private string _text = "";

        /// <summary>What the note says.</summary>
        public string Text => _text;
        /// <summary>True once read this raid.</summary>
        public bool IsRead { get; private set; }
        /// <summary>Point the player looks at to read it.</summary>
        public Vector3 InteractPoint => transform.position + Vector3.up * 0.3f;

        /// <summary>Writes the note (each raid rolls a new order).</summary>
        public void SetText(string text)
        {
            _text = text;
            IsRead = false;
        }

        /// <summary>Reads the note.</summary>
        public string Read()
        {
            IsRead = true;
            return "The note reads: \u201C" + _text + "\u201D";
        }
    }
}

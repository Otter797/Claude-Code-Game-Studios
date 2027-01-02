using System;
using System.Collections.Generic;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>One piece of armour: what it does, its name, and what the player's own hands look like in it.</summary>
    [Serializable]
    public struct ArmourItem
    {
        [Tooltip("The item, where it is worn, what it is made of; the share of a blow it stops there, the share of the walking speed it costs, and how much farther its wearer is heard.")]
        public ArmourPiece Piece;
        public string DisplayName;
        [Tooltip("The player's own arms with it on. Only for what is worn on the hands. Null = as the class's own are.")]
        public GameObject Arms;
        [Tooltip("How often it turns up in chests beside the other pieces. 0 = never.")]
        [Min(0f)] public float Often;

        public ArmourItem(string itemId, string displayName, ArmourPlace place, ArmourWeight weight, float stops, float slows, float heard, float often)
        {
            Piece = new ArmourPiece(itemId, place, weight, stops, slows, heard);
            DisplayName = displayName;
            Arms = null;
            Often = often;
        }
    }

    /// <summary>
    /// The armour there is: three sets, of leather, of mail and of plate, each with a piece for the head, the body, the hands and the feet.
    /// What each costs is in <see cref="ShopConfig"/>, how large it is in <see cref="RaidConfig"/>, and who may wear it in
    /// <see cref="ClassConfig.HeaviestArmour"/>. Rationale for the numbers: design/balance/economy.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Armour Config", fileName = "ArmourConfig")]
    public sealed class ArmourConfig : ScriptableObject
    {
        [Tooltip("Every piece. The first one for a place is also what its empty place on the pages is marked with.")]
        public ArmourItem[] Pieces =
        {
            new ArmourItem("leather_cap", "Leather cap", ArmourPlace.Head, ArmourWeight.Leather, 0.15f, 0f, 0f, 5f),
            new ArmourItem("leather_jerkin", "Leather jerkin", ArmourPlace.Body, ArmourWeight.Leather, 0.15f, 0.01f, 0f, 5f),
            new ArmourItem("leather_gloves", "Leather gloves", ArmourPlace.Hands, ArmourWeight.Leather, 0.15f, 0f, 0f, 5f),
            new ArmourItem("leather_boots", "Leather boots", ArmourPlace.Feet, ArmourWeight.Leather, 0.15f, 0.01f, 0f, 5f),
            new ArmourItem("mail_coif", "Mail coif", ArmourPlace.Head, ArmourWeight.Mail, 0.25f, 0.01f, 0.02f, 2.5f),
            new ArmourItem("mail_hauberk", "Mail hauberk", ArmourPlace.Body, ArmourWeight.Mail, 0.25f, 0.03f, 0.08f, 2.5f),
            new ArmourItem("mail_gauntlets", "Mail gauntlets", ArmourPlace.Hands, ArmourWeight.Mail, 0.25f, 0.01f, 0.01f, 2.5f),
            new ArmourItem("mail_chausses", "Mail chausses", ArmourPlace.Feet, ArmourWeight.Mail, 0.25f, 0.01f, 0.04f, 2.5f),
            new ArmourItem("great_helm", "Great helm", ArmourPlace.Head, ArmourWeight.Plate, 0.4f, 0.02f, 0.04f, 1f),
            new ArmourItem("steel_cuirass", "Steel cuirass", ArmourPlace.Body, ArmourWeight.Plate, 0.4f, 0.06f, 0.14f, 1f),
            new ArmourItem("steel_gauntlets", "Steel gauntlets", ArmourPlace.Hands, ArmourWeight.Plate, 0.4f, 0.01f, 0.03f, 1f),
            new ArmourItem("steel_greaves", "Steel greaves", ArmourPlace.Feet, ArmourWeight.Plate, 0.4f, 0.03f, 0.09f, 1f),
        };

        [Tooltip("What a new stash holds of it, and what a class wears until the player has chosen for it. Stashes from before there was armour get it once.")]
        public string[] StarterSet = { "leather_cap", "leather_jerkin", "leather_gloves", "leather_boots" };

        [Tooltip("Chance that a piece of it lies in a chest.")]
        [Range(0f, 1f)] public float ChestChance = 0.12f;

        /// <summary>The piece with <paramref name="itemId"/>; false when that is no armour.</summary>
        public bool TryGet(string itemId, out ArmourItem item)
        {
            if (Pieces != null && !string.IsNullOrEmpty(itemId))
                foreach (ArmourItem p in Pieces)
                    if (p.Piece.ItemId == itemId)
                    {
                        item = p;
                        return true;
                    }
            item = default;
            return false;
        }

        /// <summary>The first piece for a place, or null.</summary>
        public string FirstFor(ArmourPlace place)
        {
            if (Pieces != null)
                foreach (ArmourItem p in Pieces)
                    if (p.Piece.Place == place && !string.IsNullOrEmpty(p.Piece.ItemId)) return p.Piece.ItemId;
            return null;
        }

        /// <summary>One of the pieces, each as often as it says.</summary>
        /// <param name="at">0 to 1, drawn at random.</param>
        /// <returns>Its item, or null when none ever turns up.</returns>
        public string Found(float at)
        {
            float all = 0f;
            var able = new List<ArmourItem>();
            if (Pieces != null)
                foreach (ArmourItem p in Pieces)
                    if (p.Often > 0f && !string.IsNullOrEmpty(p.Piece.ItemId))
                    {
                        able.Add(p);
                        all += p.Often;
                    }
            if (able.Count == 0) return null;
            float left = Mathf.Clamp01(at) * all;
            foreach (ArmourItem p in able)
                if ((left -= p.Often) < 0f) return p.Piece.ItemId;
            return able[able.Count - 1].Piece.ItemId;
        }
    }
}

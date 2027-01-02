using System;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Puts the armour into the game's settings: the pieces themselves, what of them is seen on the player's own hands, how large each is
    /// in the bag, what it costs and who sells it, and how heavy a one each class can wear. Only what is missing is written, with the numbers that the settings' own classes begin
    /// with; what has been set by hand stays.
    /// </summary>
    internal static class ArmourAssets
    {
        private const string Dir = "Assets/Gravelight/Config/";

        internal static void Fill(ClassConfig fighter, ClassConfig ranger)
        {
            // Everyone else wears leather only, which is what a class begins with.
            (fighter.HeaviestArmour, ranger.HeaviestArmour) = (ArmourWeight.Plate, ArmourWeight.Mail);
            EditorUtility.SetDirty(fighter);
            EditorUtility.SetDirty(ranger);

            var armour = AssetDatabase.LoadAssetAtPath<ArmourConfig>(Dir + "ArmourConfig.asset");
            if (armour == null) AssetDatabase.CreateAsset(armour = ScriptableObject.CreateInstance<ArmourConfig>(), Dir + "ArmourConfig.asset");
            for (int i = 0; i < armour.Pieces.Length; i++)
            {
                if (armour.Pieces[i].Piece.Place != ArmourPlace.Hands) continue;
                GameObject arms = Gauntlets.Of(armour.Pieces[i].Piece.Weight);
                if (arms != null) armour.Pieces[i].Arms = arms;
            }
            EditorUtility.SetDirty(armour);
            bool IsArmour(string id) => armour.TryGet(id, out _);

            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>(Dir + "RaidConfig.asset");
            if (raid != null)
            {
                raid.Armour = armour;
                raid.ItemSizes = With(raid.ItemSizes, AsNew<RaidConfig, ItemSize[]>(c => c.ItemSizes), s => s.ItemId, IsArmour);
                EditorUtility.SetDirty(raid);
            }

            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(Dir + "ShopConfig.asset");
            if (shop != null)
            {
                shop.Items = With(shop.Items, AsNew<ShopConfig, ItemOffer[]>(c => c.Items), o => o.ItemId, IsArmour);
                Merchant[] merchants = shop.Merchants ?? new Merchant[0];
                if (!merchants.Any(Sells)) shop.Merchants = merchants.Concat(AsNew<ShopConfig, Merchant[]>(c => c.Merchants).Where(Sells)).ToArray();
                EditorUtility.SetDirty(shop);
            }
            bool Sells(Merchant m) => m.ItemIds != null && m.ItemIds.Any(IsArmour);
        }

        // What is there, and after it the armour that it lacks.
        private static T[] With<T>(T[] there, T[] asNew, Func<T, string> id, Func<string, bool> isArmour)
        {
            var all = new List<T>(there ?? new T[0]);
            all.AddRange(asNew.Where(n => isArmour(id(n)) && !all.Exists(t => id(t) == id(n))).ToArray());
            return all.ToArray();
        }

        private static T AsNew<TConfig, T>(Func<TConfig, T> what) where TConfig : ScriptableObject
        {
            var made = ScriptableObject.CreateInstance<TConfig>();
            try
            {
                return what(made);
            }
            finally
            {
                Object.DestroyImmediate(made);
            }
        }
    }
}

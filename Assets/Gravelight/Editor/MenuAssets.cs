using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What the menus between raids take from the assets: which of the game's people stands there for each class, and the picture on
    /// each map's card. Every map build fills in what is missing; what is set already stays.
    /// </summary>
    internal static class MenuAssets
    {
        private const string Pictures = "Assets/Gravelight/Textures/Menu/";
        // At the end of their restless way of standing three of the four hold still for once, the weapon upright beside them, seconds.
        private static readonly Vector2 HoldsStill = new Vector2(6.85f, 7.45f);

        /// <summary>Fills in what is missing. Needs the enemies, so call it after <see cref="EnemyAssets.Fill"/>.</summary>
        public static void Fill(ArenaConfigs configs)
        {
            if (configs.Roster != null && configs.Enemies != null)
                foreach (ClassConfig cls in configs.Roster.Classes)
                {
                    if (cls == null) continue;
                    if (cls.Figure == null)
                    {
                        cls.Figure = configs.Enemies.For(StandsFor(cls.Class));
                        // He holds what he has in his right hand; a bow is held in the left one.
                        cls.FigureMirrored = cls.Class == PlayerClass.Ranger;
                        if (cls.Class == PlayerClass.Rogue) cls.FigureWeapon = cls.WeaponItemId;    // the same daggers, and he has two
                        EditorUtility.SetDirty(cls);
                    }
                    if (cls.FigureStands != Vector2.zero || cls.Class == PlayerClass.Rogue) continue;   // the thief stands still as it is
                    cls.FigureStands = HoldsStill;
                    EditorUtility.SetDirty(cls);
                }

            RaidConfig raid = configs.Raid;
            for (int i = 0; raid != null && raid.Maps != null && i < raid.Maps.Length; i++)
            {
                if (raid.Maps[i].Picture != null) continue;
                raid.Maps[i].Picture = Picture(raid.Maps[i].SceneName);
                EditorUtility.SetDirty(raid);
            }
            AssetDatabase.SaveAssets();
        }

        private static EnemyKind StandsFor(PlayerClass cls)
        {
            switch (cls)
            {
                case PlayerClass.Rogue: return EnemyKind.Thief;         // a hood and two knives
                case PlayerClass.Wizard: return EnemyKind.Cultist;      // the plague doctor
                case PlayerClass.Ranger: return EnemyKind.Bandit;       // the man in the padded doublet
                default: return EnemyKind.Skeleton;                     // the knight with sword and shield
            }
        }

        // The picture on a map's card, a photograph of the map itself under the scene's name.
        private static Sprite Picture(string scene)
        {
            string path = Pictures + scene + ".jpg";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return null;
            if (importer.textureType != TextureImporterType.Sprite || importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = true;      // a card is smaller than its picture
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

using System.Text;
using Gravelight.Config;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Build step 6 models: hooks the imported glTF models (see CREDITS.md) up to the configs that use
    /// them. The dire wolf becomes the hound's body with its own animations; the old iron safe
    /// replaces the strongbox's greybox body. Missing models leave the greybox shapes in place.
    /// </summary>
    internal static class ModelAssets
    {
        public const string WolfPath = "Assets/Gravelight/Models/DireWolf/DireWolf.gltf";
        public const string SafePath = "Assets/Gravelight/Models/OldIronSafe/OldIronSafe.gltf";

        /// <summary>Puts the wolf model and its clip names on the hound config, if both exist.</summary>
        public static void Fill(BanditConfig hound)
        {
            if (hound == null) return;
            var wolf = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPath);
            if (wolf == null) return;
            hound.Model = wolf;
            hound.ModelLength = 2.1f;
            hound.ModelYaw = 0f;
            hound.IdleClip = "Wolf_Normal_BattleStand";
            hound.WalkClip = "Wolf_Normal_BattleWalk";
            hound.RunClip = "Wolf_Normal_BattleRun";
            hound.AttackClip = "DireWolf_Boss_Battle_Skill02_01";
            hound.HitClip = "DireWolf_Normal_Damage_FrontWeak01";
            hound.DeathClip = "DireWolf_Boss_Damage_Death01";
            EditorUtility.SetDirty(hound);
        }

        /// <summary>The ranger's wolf companion uses the same wolf, tinted and smaller (see RangerSkillsConfig).</summary>
        public static void FillCompanion(RangerSkillsConfig ranger)
        {
            if (ranger == null) return;
            var wolf = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPath);
            if (wolf == null) return;
            ranger.WolfModel = wolf;
            EditorUtility.SetDirty(ranger);
        }

        /// <summary>The safe model, or null.</summary>
        public static GameObject Safe() => AssetDatabase.LoadAssetAtPath<GameObject>(SafePath);

        /// <summary>Logs every clip the wolf import produced (for picking clip names).</summary>
        [MenuItem("Gravelight/Debug/List Wolf Clips")]
        public static void ListWolfClips()
        {
            var sb = new StringBuilder("[Gravelight] Wolf clips:\n");
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(WolfPath))
                if (o is AnimationClip clip) sb.AppendLine($"{clip.name}  legacy={clip.legacy}  {clip.length:0.00}s");
            Debug.Log(sb.ToString());
        }

        /// <summary>For -batchmode -executeMethod: list the clips, then exit.</summary>
        public static void ListWolfClipsFromCommandLine()
        {
            ListWolfClips();
            EditorApplication.Exit(0);
        }
    }
}

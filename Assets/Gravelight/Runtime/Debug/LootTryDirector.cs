using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Puts the player right before a loot spot to try its minigame by hand: as the class that can do it, with plenty of the tools that
    /// such spots take, and with no enemy about. When it is over, the map is set up anew and the player stands before it again. The stash
    /// is a throwaway one, so that nothing which happens is saved. Starts only when asked: <c>--try-loot TrappedChest</c>, or any other
    /// <see cref="LootKind"/>.
    /// </summary>
    public sealed class LootTryDirector : MonoBehaviour
    {
        /// <summary>So long after it is over it can be tried again, seconds.</summary>
        public const float Again = 4f;
        // How far before it the player stands, metres, and how many there are of each tool.
        private const float Before = 1.6f;
        private const int Tools = 9;

        private LootKind _kind;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "--try-loot");
            if (at < 0) return;
            if (at + 1 < args.Length && Enum.TryParse(args[at + 1], true, out LootKind kind)) Try(kind);
            else Debug.LogError("[Gravelight] --try-loot needs one of these: " + string.Join(", ", Enum.GetNames(typeof(LootKind))));
        }

        /// <summary>Begins at the first spot of this kind in the map that is loaded.</summary>
        public static LootTryDirector Try(LootKind kind)
        {
            var director = new GameObject(nameof(LootTryDirector)).AddComponent<LootTryDirector>();
            director._kind = kind;
            DontDestroyOnLoad(director.gameObject);
            return director;
        }

        private IEnumerator Start()
        {
            string map = SceneManager.GetActiveScene().name;
            while (true)
            {
                yield return null;   // the game's own screens are made first
                var raid = FindFirstObjectByType<RaidSession>();
                var player = FindFirstObjectByType<FighterController>();
                LootInteractable loot = raid != null ? raid.LootSpots.FirstOrDefault(l => l != null && l.Kind == _kind) : null;
                if (player == null || loot == null)
                {
                    Debug.LogError($"[Gravelight] There is nothing of the kind {_kind} in {map}.");
                    yield break;
                }
                raid.BeginEphemeralRaid(loot.RequiredClass ?? PlayerClass.Fighter);
                foreach (string tool in LootTourDirector.LootTools) raid.Carry.Gear.Add(tool, Tools);
                StandBefore(loot, player);
                Debug.Log($"[Gravelight] To be tried: {loot.DisplayName}, as {raid.ChosenClass.Class}.");
                while (!loot.Done || raid.LootHost.IsActive)
                {
                    if (raid.CurrentPhase != RaidSession.Phase.Raid) yield break;   // the raid is over: from here on it is the game as ever
                    foreach (BanditAI enemy in new List<BanditAI>(BanditAI.Living))
                        if (enemy != loot.Victim) enemy.gameObject.SetActive(false);
                    yield return null;
                }
                yield return new WaitForSeconds(Again);
                if (raid.CurrentPhase != RaidSession.Phase.Raid) yield break;
                yield return SceneManager.LoadSceneAsync(map);
            }
        }

        private static void StandBefore(LootInteractable loot, FighterController player)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = loot.transform.position + loot.transform.forward * Before;
            body.enabled = true;
            Vector3 to = loot.InteractPoint - player.Eyes.position;
            player.SetViewAngles(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
        }
    }
}

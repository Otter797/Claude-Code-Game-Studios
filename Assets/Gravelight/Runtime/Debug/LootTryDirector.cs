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
    /// such spots take, and with no enemy about. When it is over, the map is set up anew and the player stands before the next spot of its
    /// kind: from the first to the last one in the map, then in the next map, and round again. The stash is a throwaway one, so that
    /// nothing which happens is saved. Starts only when asked: <c>--try-loot TrappedChest</c>, or any other <see cref="LootKind"/>; with a
    /// part of its name after that it is always the same one: <c>--try-loot HiddenMechanism "Loose stones"</c>.
    /// </summary>
    public sealed class LootTryDirector : MonoBehaviour
    {
        /// <summary>So long after it is over it can be tried again, seconds.</summary>
        public const float Again = 4f;
        // How far before it the player stands, metres, and how many there are of each tool.
        private const float Before = 1.6f;
        private const int Tools = 9;

        private LootKind _kind;
        private string _named;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "--try-loot");
            if (at < 0) return;
            if (at + 1 < args.Length && Enum.TryParse(args[at + 1], true, out LootKind kind)) Try(kind, at + 2 < args.Length && !args[at + 2].StartsWith("-") ? args[at + 2] : "");
            else Debug.LogError("[Gravelight] --try-loot needs one of these: " + string.Join(", ", Enum.GetNames(typeof(LootKind))));
        }

        /// <summary>Begins at the first spot of this kind in the map that is loaded, or in the next one that has such a spot.</summary>
        /// <param name="named">Only spots that have this in their name.</param>
        public static LootTryDirector Try(LootKind kind, string named = "")
        {
            var director = new GameObject(nameof(LootTryDirector)).AddComponent<LootTryDirector>();
            (director._kind, director._named) = (kind, named);
            DontDestroyOnLoad(director.gameObject);
            return director;
        }

        private IEnumerator Start()
        {
            var without = new HashSet<string>();   // maps that have no such spot
            int turn = 0;
            while (true)
            {
                yield return null;   // the game's own screens are made first
                string map = SceneManager.GetActiveScene().name;
                var raid = FindFirstObjectByType<RaidSession>();
                var player = FindFirstObjectByType<FighterController>();
                LootInteractable[] spots = raid == null || player == null ? Array.Empty<LootInteractable>()
                    : raid.LootSpots.Where(l => l != null && l.Kind == _kind && l.DisplayName.IndexOf(_named, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                if (spots.Length == 0) without.Add(map);
                else
                {
                    LootInteractable loot = spots[turn++];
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
                    while (raid.InventoryOpen) yield return null;      // what was in it is being looked through
                    if (raid.CurrentPhase != RaidSession.Phase.Raid) yield break;
                }
                if (turn >= spots.Length)
                {
                    turn = 0;
                    map = Next(map, raid, without);
                    if (map == null)
                    {
                        Debug.LogError($"[Gravelight] There is nothing of the kind {_kind} {_named} in any map.");
                        yield break;
                    }
                }
                yield return SceneManager.LoadSceneAsync(map);
            }
        }

        // The map after this one that may have such a spot. It is this one again when no other has; null = none has.
        private static string Next(string map, RaidSession raid, HashSet<string> without)
        {
            string[] maps = raid != null ? raid.MapScenes : Array.Empty<string>();
            int here = Array.IndexOf(maps, map);
            for (int i = 1; i <= maps.Length; i++)
            {
                string other = maps[(Mathf.Max(here, 0) + i) % maps.Length];
                if (!without.Contains(other)) return other;
            }
            return null;
        }

        // How far behind someone whose pocket is to be picked, metres.
        private const float Behind = 1.3f;

        private static void StandBefore(LootInteractable loot, FighterController player)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = loot.Victim != null ? loot.Victim.transform.position - loot.Victim.transform.forward * Behind   // someone's pocket is picked from behind them
                : loot.transform.position + loot.transform.forward * Before;
            body.enabled = true;
            Vector3 to = loot.InteractPoint - player.Eyes.position;
            player.SetViewAngles(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
        }
    }
}

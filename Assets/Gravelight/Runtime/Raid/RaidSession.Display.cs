using System.Collections.Generic;
using Gravelight.Core;
using Gravelight.Loot;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// What the raid session tells the player while a raid is under way: the time, the ways out, what is carried, what can be done with
    /// the thing before them, the name of the room, and short messages. <see cref="RaidScreen"/> shows it.
    /// </summary>
    public sealed partial class RaidSession
    {
        private RaidScreen _screen;
        private RangedAttack _bow;
        private string _toast;
        private float _toastTimer;
        private string _lastRoom;
        // What the prompt was made for: it is made anew only when one of these changes.
        private Component _promptFor;
        private int _promptGear, _promptLoot;
        private bool _promptLeaving;

        /// <summary>The raid's display, once it is built (for tests).</summary>
        public RaidScreen RaidDisplay => _screen;

        /// <summary>The short message shown last, empty before the first.</summary>
        public string LastMessage => _toast ?? "";
        /// <summary>How many short messages there have been, so that one can tell whether there is a new one.</summary>
        public int MessagesSaid { get; private set; }

        private void Toast(string text, float seconds = 2.2f)
        {
            MessagesSaid++;
            _toast = text;
            _toastTimer = seconds;
            if (_screen == null) return;
            _screen.Say(text, seconds);
            _noticeText.text = text;
            _notice.rectTransform.sizeDelta = new Vector2(_noticeText.preferredWidth + 32f, _notice.rectTransform.sizeDelta.y);
        }

        // Which ways out are open: told when a raid starts, and there to be read from then on.
        private void ShowWaysOut()
        {
            if (_screen == null) return;
            var open = new List<string>();
            if (_exits.Length > 1)
                foreach (ExitPoint exit in _exits)
                    if (exit != null && exit.IsOpen) open.Add(exit.DisplayName);
            _screen.SetWaysOut(open);
        }

        private void UpdateDisplay()
        {
            _toastTimer -= Time.unscaledDeltaTime;
            _notice.gameObject.SetActive(_toastTimer > 0f && CurrentPhase == Phase.Stash);
            bool inRaid = CurrentPhase == Phase.Raid && Carry != null;
            _screen.Visible = inRaid;
            if (!inRaid) return;

            var view = new RaidView
            {
                Gold = Carry.LootGold, Treasures = Carry.LootItems.TotalCount, BellsRung = _bellsRung,
                UntilBells = _clock != null ? Mathf.CeilToInt(_clock.UntilBells) : -1,
            };
            if (_bow == null) _bow = _player.GetComponent<RangedAttack>();
            if (_bow != null && _bow.enabled && _bow.AmmoName != null)
            {
                string id = _bow.Config.ArrowItemId;
                (view.AmmoName, view.AmmoMost) = (_bow.AmmoName, _bow.AmmoMost);
                view.AmmoLeft = _bow.AmmoLeft(string.IsNullOrEmpty(id) ? 0 : Carry.Gear.Count(id));
            }
            _screen.Show(view);
            _screen.Tick(Time.deltaTime, Time.unscaledDeltaTime);
        }

        // While something is being worked on, nothing else stands in the middle of the screen, and nothing new beside it.
        private void ClearTheMiddle()
        {
            _screen.Prompt(null);
            _promptFor = null;          // to be made anew when the work is done
            _screen.Hold(0f);
            _screen.ForgetRoom();
        }

        private void NameTheRoom()
        {
            string room = _navigator != null ? _navigator.RoomName(_player.transform.position) : null;
            if (room == null || room == _lastRoom) return;
            _lastRoom = room;
            _screen.Enter(room);
        }

        private void ShowPrompt(bool leaving)
        {
            _screen.Hold(leaving ? ExtractProgress : 0f);
            int gear = Carry.Gear.TotalCount, loot = Carry.LootItems.TotalCount;
            if (Target != null && Target == _promptFor && gear == _promptGear && loot == _promptLoot && leaving == _promptLeaving) return;
            (_promptFor, _promptGear, _promptLoot, _promptLeaving) = (Target, gear, loot, leaving);
            _screen.Prompt(Target != null ? PromptFor(Target, leaving) : (PromptView?)null);
        }

        private const string Interact = "F";

        private PromptView PromptFor(Component target, bool leaving)
        {
            if (HasMore(target)) return PromptForBox(target);
            switch (target)
            {
                case LockedChest chest: return AtLock("Pick the lock", chest.Tier);
                case LockedDoor door: return AtLock($"Pick the {door.DisplayName.ToLowerInvariant()}", door.Tier);
                case ExitPoint barred when !barred.IsOpen: return new PromptView { Text = barred.DisplayName, Note = "barred tonight" };
                case ExitPoint exit: return new PromptView { Key = Interact, Text = leaving ? "Getting out" : "Hold to get out", Note = exit.DisplayName };
                case LootInteractable loot when WhyNot(loot) is string why: return new PromptView { Text = loot.DisplayName, Note = why };
                case LootInteractable loot: return new PromptView { Key = Interact, Text = loot.Verb };
                case ClueNote _: return new PromptView { Key = Interact, Text = "Read the note" };
                case LootBarrel _: return new PromptView { Key = Interact, Text = "Search the barrel" };
                case TreasurePickup treasure: return PromptForTreasure(treasure);
                default: return default;
            }
        }

        // The kind of lock, and how many tries there are.
        private PromptView AtLock(string what, LockTier tier)
        {
            int picks = Carry.Gear.Count(_config.LockpickId);
            string lockName = $"{LockTiers.Name(tier)} lock";
            return picks > 0 ? new PromptView { Key = Interact, Text = what, Note = $"{lockName}  \u00B7  {picks} lockpick{(picks == 1 ? "" : "s")}" }
                : new PromptView { Text = lockName, Note = "no lockpicks left" };
        }
    }
}

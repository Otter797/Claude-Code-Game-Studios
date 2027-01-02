using System;
using System.Collections;
using System.IO;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Evidence for how the weapons move in the player's hands: each one at rest and on guard, and pictures from the middle of each of
    /// its blows, its draw, its reload or its throw, and what each skill does to the weapon that its class begins with. Every frame takes
    /// a sixtieth of a second, so they are the same each time. Starts only when asked: <c>--weapon-moves &lt;dir&gt;</c>, and
    /// <c>--weapon-only longsword,longbow,skills</c> for some of them, <c>--wearing mail_gauntlets</c> for other gloves than those of leather.
    /// </summary>
    public sealed class WeaponMovesDirector : MonoBehaviour
    {
        private string _dir;
        private string[] _only;
        private ScriptedFighterInput _input;
        private FighterController _fighter;
        private string _weapon;
        private int _shot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--weapon-moves");
            if (string.IsNullOrEmpty(dir)) return;
            var director = new GameObject(nameof(WeaponMovesDirector)).AddComponent<WeaponMovesDirector>();
            director._dir = dir;
            director._only = (Arg("--weapon-only") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        private IEnumerator Start()
        {
            var raid = FindFirstObjectByType<RaidSession>();
            _fighter = FindFirstObjectByType<FighterController>();
            if (raid == null || _fighter == null)
            {
                Debug.LogError("[Gravelight] Weapon moves: open AshfordManorGreybox first.");
                Application.Quit();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            _input = new ScriptedFighterInput();
            raid.BeginEphemeralRaid(PlayerClass.Fighter);
            _fighter.SetInput(_input);
            var caster = _fighter.GetComponent<SkillCaster>();
            yield return new WaitForSeconds(1f);
            foreach (BanditAI b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            raid.Carry.Gear.Add("arrows", 60);
            raid.Carry.Gear.Add("bolts", 60);
            string gloves = Arg("--wearing");
            if (!string.IsNullOrEmpty(gloves))
            {
                raid.Bag.Take(gloves, 1);
                Debug.Log($"[Gravelight] Puts on {gloves}: {raid.PutOn(raid.Bag.Store.Blocks.FirstOrDefault(b => b.Id == gloves))}");
            }
            WeaponShotsDirector.ClearSpot(_fighter.transform, out Vector3 spot, out Vector3 facing);
            var body = _fighter.GetComponent<CharacterController>();
            body.enabled = false;
            _fighter.transform.position = spot;
            body.enabled = true;
            _fighter.SetViewAngles(Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, 4f);
            Time.captureFramerate = 60;

            foreach (ClassConfig cls in caster.Roster.Classes)
            {
                if (cls == null || cls.Weapons == null) continue;
                foreach (WeaponConfig w in cls.Weapons)
                {
                    if (w == null || _only.Length > 0 && !_only.Contains(w.ItemId)) continue;
                    ClassConfig armed = cls.WithWeapon(w.ItemId);
                    caster.ApplyClass(armed, new SkillId[0], new PerkId[0]);
                    _weapon = w.ItemId;
                    _shot = 0;
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot("rest");
                    if (armed.Bow == null) yield return Blows(armed.Weapon);
                    else yield return Shots(armed.Bow);
                }
                if (_only.Length == 0 || _only.Contains("skills")) yield return SkillsOf(cls, caster);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private IEnumerator SkillsOf(ClassConfig cls, SkillCaster caster)
        {
            foreach (SkillId skill in ClassKits.SkillsOf(cls.Class))
            {
                caster.ApplyClass(cls, new[] { skill }, new PerkId[0]);
                _weapon = $"skill-{skill}";
                _shot = 0;
                yield return new WaitForSeconds(1f);
                float from = Time.time;
                Debug.Log($"[Gravelight] {skill}: {(caster.Cast(0) ? "used" : "nothing to use it on")}");
                foreach (float at in new[] { 0.1f, 0.2f, 0.32f, 0.5f })
                {
                    yield return Until(from + at);
                    yield return Shot($"after-{at:0.00}");
                }
                yield return new WaitForSeconds(0.6f);
            }
        }

        private IEnumerator Blows(LongswordConfig weapon)
        {
            _input.BlockHeld = true;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("guard");
            _input.BlockHeld = false;
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < weapon.Steps.Length; i++)
            {
                SwingStep s = weapon.Steps[i];
                float from = Time.time;
                _input.PressAttack();
                foreach ((string name, float at) in new[]
                         {
                             ("raise", s.Windup * 0.6f), ("strike-a", s.Windup + s.Active * 0.3f), ("strike-b", s.Windup + s.Active * 0.65f), ("back", s.Windup + s.Active + s.Recovery * 0.3f),
                         })
                {
                    yield return Until(from + at);
                    yield return Shot($"{i + 1}-{s.Path}-{name}");
                }
                yield return Until(from + s.Windup + s.Active + s.Recovery + 0.06f);
            }
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator Shots(BowConfig bow)
        {
            _input.BlockHeld = true;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("aim");
            _input.BlockHeld = false;
            yield return new WaitForSeconds(0.6f);
            _input.AttackHeld = true;
            if (bow.Mode == RangedMode.Draw)
            {
                float drawn = Time.time;
                yield return Until(drawn + bow.DrawTime * 0.5f);
                yield return Shot("half-drawn");
                yield return Until(drawn + bow.DrawTime + 0.15f);
                yield return Shot("drawn");
            }
            else yield return null;
            _input.AttackHeld = false;
            float from = Time.time;
            float[] moments = bow.ReloadTime > 0f ? new[] { 0.03f, 0.2f, 0.29f, 0.42f, 0.52f, 0.72f, 0.82f, 0.92f }.Select(k => k < 0.1f ? k : k * bow.ReloadTime).ToArray()
                : bow.Mode == RangedMode.Draw ? new[] { 0.04f, 0.18f, 0.42f, 0.58f, 0.68f, 0.85f }
                : bow.Mode == RangedMode.Thrown ? new[] { 0.03f, 0.08f, 0.15f, 0.25f, 0.42f, 0.55f }
                : new[] { 0.04f, 0.1f, 0.2f, 0.4f };
            foreach (float at in moments)
            {
                yield return Until(from + at);
                yield return Shot($"after-{at:0.00}");
            }
            yield return new WaitForSeconds(1f);
        }

        private static IEnumerator Until(float time)
        {
            while (Time.time < time - 0.001f) yield return null;
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"{_weapon}-{_shot++:00}-{name}.png"));
        }
    }
}

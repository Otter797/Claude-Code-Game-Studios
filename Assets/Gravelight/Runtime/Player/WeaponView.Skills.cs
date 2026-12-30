using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Skills;
using UnityEngine;

namespace Gravelight.Player
{
    // What a skill does to what is in the hands: it is pushed at what one looks at, lowered to the ground or raised, or swung all the
    // way across. What the skill does itself comes at once and from elsewhere; this is only what its caster sees of their own hands.
    public sealed partial class WeaponView
    {
        // Seconds that a gesture takes, there and back.
        private const float GestureTakes = 0.55f;
        // A cleave all round, seconds: into its arc, through it, and home.
        private const float CleaveFalls = 0.08f, CleaveRuns = 0.24f, CleaveComesHome = 0.34f;
        private const SwingPath CleavePath = SwingPath.SlashRightToLeft;

        private SkillCaster _caster;
        private Vector3 _gesture;
        private float _tips, _sinceGesture = 99f, _sinceCleave = 99f;
        private HeldPose _cleaveFrom;

        private void Cast(PlayerSkill skill)
        {
            switch (skill.Id)
            {
                case SkillId.Fireball:
                case SkillId.ChainLightning:
                case SkillId.ShieldBash:
                case SkillId.Charge:
                    Gesture(new Vector3(-0.06f, 0.05f, 0.15f), 18f);
                    break;
                case SkillId.FrostNova:
                case SkillId.SmokeBomb:
                case SkillId.Caltrops:
                case SkillId.SnareTrap:
                    Gesture(new Vector3(-0.02f, -0.1f, 0.06f), 14f);
                    break;
                case SkillId.ArcaneWard:
                case SkillId.BattleCry:
                case SkillId.IronStance:
                case SkillId.HuntersMark:
                case SkillId.WolfCompanion:
                case SkillId.PoisonedBlades:
                    Gesture(new Vector3(-0.03f, 0.1f, 0.03f), -10f);
                    break;
                case SkillId.Volley:
                    if (Shoots && Strung && _ranged.Config != null && _ranged.Config.Mode == RangedMode.Draw) Loosed(null);   // the arrow goes up with the others
                    Gesture(new Vector3(-0.02f, 0.12f, 0f), -26f);
                    break;
                case SkillId.WhirlwindCleave:
                    _cleaveFrom = Home;
                    _sinceCleave = 0f;
                    Turn(CleavePath, _config.HitJolt);
                    break;
            }
        }

        private void Gesture(Vector3 by, float tips) => (_gesture, _tips, _sinceGesture) = (by, tips, 0f);

        private bool Cleaves => _sinceCleave < CleaveFalls + CleaveRuns + CleaveComesHome && _melee != null && _melee.enabled;

        private HeldPose Cleave()
        {
            float blade = _melee.BladeLength, runs = _sinceCleave - CleaveFalls, home = runs - CleaveRuns;
            return runs < 0f ? SwingMotion.Raise(_cleaveFrom, CleavePath, _sinceCleave, CleaveFalls, CleaveRuns, blade)
                : home < 0f ? SwingMotion.Strike(CleavePath, runs / CleaveRuns, blade)
                : SwingMotion.Recover(CleavePath, 1f, Moved(_base, 1f), home, CleaveComesHome, CleaveRuns, blade);
        }
    }
}

using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The six enemy movesets of design/combat-movesets.md section 4. Each attack has its own tell
    /// colour (the body flushes to it over the windup) so the player can read what is coming.
    /// </summary>
    internal static class Movesets
    {
        private static readonly Color Red = new Color(1f, 0.25f, 0.15f);
        private static readonly Color Orange = new Color(1f, 0.6f, 0.1f);
        private static readonly Color Yellow = new Color(1f, 0.92f, 0.3f);
        private static readonly Color White = new Color(0.95f, 0.95f, 1f);
        private static readonly Color Violet = new Color(0.7f, 0.3f, 1f);
        private static readonly Color Cyan = new Color(0.3f, 0.85f, 1f);

        private static EnemyAttack A(string name, SwingPath path, float damage, float windup, float active, float recovery, float reach,
            float minRange, float maxRange, float weight, Color tell, int hits = 1, float pivot = 0.78f,
            EnemyAttackSpecial special = EnemyAttackSpecial.None, float amount = 0f, float belowHealth = 1f, string clip = null) => new EnemyAttack
        {
            Name = name, Path = path, Damage = damage, Windup = windup, Active = active, Recovery = recovery, Reach = reach,
            Range = new Vector2(minRange, maxRange), Weight = weight, Hits = hits, PivotHeight = pivot, Special = special,
            SpecialAmount = amount, BelowHealth = belowHealth, Tell = tell, Clip = clip,
        };

        /// <summary>Bandit cutthroat (short sword): diagonal, double slash, lunge thrust.</summary>
        public static EnemyAttack[] Bandit(BanditConfig c) => new[]
        {
            A("Diagonal slash", SwingPath.DiagonalRightToLeft, 14f, 0.5f, 0.2f, 0.5f, 2.1f, 0f, 2.0f, 3f, Red),
            A("Double slash", SwingPath.SlashLeftToRight, 10f, 0.6f, 0.35f, 0.55f, 2.1f, 0f, 2.0f, 2f, Orange, hits: 2),
            A("Lunge thrust", SwingPath.Thrust, 18f, 0.75f, 0.18f, 0.7f, 2.2f, 1.8f, 3.2f, 2f, Yellow, special: EnemyAttackSpecial.StepIn, amount: 1.4f),
        };

        /// <summary>
        /// Thief (a knife in each hand): fast stabs that only reach as far as an arm and a 0.3 m blade
        /// (about 0.95 m from the shoulder), so it has to get close; a darting lunge closes the gap.
        /// Each attack plays its own knife clip when the model has it.
        /// </summary>
        public static EnemyAttack[] Thief() => new[]
        {
            A("Quick stab", SwingPath.Thrust, 9f, 0.3f, 0.12f, 0.35f, 0.95f, 0f, 1.15f, 3f, Orange, clip: "Thief_Stab"),
            A("Reverse-grip stab", SwingPath.DiagonalRightToLeft, 12f, 0.45f, 0.16f, 0.45f, 0.9f, 0f, 1.1f, 2f, Red, clip: "Thief_StabReverse"),
            A("Twin stab", SwingPath.Thrust, 7f, 0.5f, 0.3f, 0.5f, 0.95f, 0f, 1.15f, 2f, White, hits: 2, clip: "Thief_TwinStab"),
            A("Darting lunge", SwingPath.Thrust, 14f, 0.45f, 0.14f, 0.6f, 0.95f, 1.5f, 2.6f, 2f, Yellow,
                special: EnemyAttackSpecial.StepIn, amount: 1.5f, clip: "Thief_StabLead"),
        };

        /// <summary>Skeleton warrior (sword and shield): overhead chop, slash, shield bash (only on a block).</summary>
        public static EnemyAttack[] Skeleton() => new[]
        {
            A("Overhead chop", SwingPath.Overhead, 18f, 0.8f, 0.22f, 0.6f, 2.1f, 0f, 2.0f, 2f, Red),
            A("Slash", SwingPath.SlashRightToLeft, 14f, 0.6f, 0.22f, 0.55f, 2.1f, 0f, 2.0f, 3f, Orange),
            A("Shield bash", SwingPath.Thrust, 8f, 0.4f, 0.15f, 0.5f, 1.5f, 0f, 1.6f, 4f, White, special: EnemyAttackSpecial.ShieldBash, amount: 0.6f),
        };

        /// <summary>Ghoul (claws): swipes, a flurry, and the pounce into its grab.</summary>
        public static EnemyAttack[] Ghoul(BanditConfig c) => new[]
        {
            A("Swipe left", SwingPath.SlashLeftToRight, 10f, 0.35f, 0.16f, 0.35f, 1.5f, 0f, 1.6f, 3f, Orange, pivot: 0.7f),
            A("Swipe right", SwingPath.SlashRightToLeft, 10f, 0.35f, 0.16f, 0.35f, 1.5f, 0f, 1.6f, 3f, Orange, pivot: 0.7f),
            A("Flurry", SwingPath.DiagonalRightToLeft, 7f, 0.7f, 0.5f, 0.6f, 1.5f, 0f, 1.6f, 2f, Red, hits: 3, pivot: 0.7f),
            A("Pounce", SwingPath.Thrust, 0f, c.AttackWindup, 0.2f, 0.6f, 1.5f, 2.2f, c.LungeRange > 0f ? c.LungeRange : 5.5f, 2f, Yellow,
                special: EnemyAttackSpecial.Pounce),
        };

        /// <summary>Dire hound (jaws): a low bite at the legs, a leaping bite at the chest.</summary>
        public static EnemyAttack[] Hound() => new[]
        {
            A("Bite", SwingPath.Thrust, 10f, 0.35f, 0.15f, 0.45f, 1.5f, 0f, 1.7f, 3f, Orange, pivot: 0.45f),
            A("Leap bite", SwingPath.Thrust, 14f, 0.55f, 0.2f, 0.6f, 1.6f, 2.2f, 4.0f, 2f, Red, pivot: 1.25f,
                special: EnemyAttackSpecial.StepIn, amount: 2.4f),
        };

        /// <summary>Cultist (caster): lightning bolt, the hex, and a dagger stab up close.</summary>
        public static EnemyAttack[] Cultist(BanditConfig c) => new[]
        {
            A("Lightning bolt", SwingPath.Thrust, c.BoltDamage, 0.9f, 0.1f, 0.6f, 1f, 2.5f, c.RangedRange > 0f ? c.RangedRange : 14f, 3f, Cyan,
                special: EnemyAttackSpecial.Bolt),
            A("Hex", SwingPath.Thrust, 0f, 1.2f, 0.1f, 0.6f, 1f, 3f, 10f, 1.5f, Violet, special: EnemyAttackSpecial.Hex, amount: 3f),
            A("Dagger stab", SwingPath.Thrust, 10f, 0.5f, 0.15f, 0.5f, 1.6f, 0f, 2.5f, 4f, Red),
        };

        /// <summary>The Grave Knight (greatsword): slam, wide slash at head height, long thrust, and a combo when hurt.</summary>
        public static EnemyAttack[] Knight() => new[]
        {
            A("Overhead slam", SwingPath.Overhead, 40f, 1.1f, 0.25f, 0.9f, 2.6f, 0f, 2.4f, 2f, Red),
            A("Wide slash", SwingPath.SlashRightToLeft, 34f, 1.0f, 0.3f, 0.85f, 2.7f, 0f, 2.5f, 2f, Orange, pivot: 0.85f),
            A("Long thrust", SwingPath.Thrust, 30f, 0.9f, 0.2f, 0.8f, 3.2f, 2.0f, 3.6f, 2f, Yellow, special: EnemyAttackSpecial.StepIn, amount: 0.8f),
            A("Slash, slash, slam", SwingPath.DiagonalRightToLeft, 28f, 0.9f, 0.75f, 1.0f, 2.6f, 0f, 2.4f, 3f, White, hits: 3, belowHealth: 0.5f),
        };
    }
}

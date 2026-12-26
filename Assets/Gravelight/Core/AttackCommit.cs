namespace Gravelight.Core
{
    /// <summary>
    /// Attacks are committed: once a swing has started, being hit does not stop it. Only an
    /// interrupting blow does (a stagger skill such as Shield Bash or Charge, a freeze, a grab,
    /// anything the ranged enemy lands), and the ranged enemy itself can always be interrupted.
    /// The same rule holds for the player's swings and the enemies'. Pure, so tests check it.
    /// <example><code>
    /// if (AttackCommit.Interrupts(attacking: true, victimIsRanged: false, interruptingBlow: false)) Stagger();   // not taken
    /// </code></example>
    /// </summary>
    public static class AttackCommit
    {
        /// <summary>Whether a hit that would otherwise stagger its victim does so.</summary>
        /// <param name="attacking">The victim is in an attack (winding up, striking or recovering).</param>
        /// <param name="victimIsRanged">The victim is the ranged enemy, whose casts any hit breaks.</param>
        /// <param name="interruptingBlow">The hit is one that interrupts (the ranged enemy's, or a stagger skill's).</param>
        public static bool Interrupts(bool attacking, bool victimIsRanged, bool interruptingBlow) =>
            !attacking || victimIsRanged || interruptingBlow;
    }
}

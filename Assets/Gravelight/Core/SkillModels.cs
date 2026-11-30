using System;

namespace Gravelight.Core
{
    /// <summary>
    /// A skill cooldown. Ready at creation; <see cref="Start"/> begins a countdown of <see cref="Duration"/>.
    /// <example><code>
    /// var cd = new CooldownTimer(20f);
    /// cd.Start(); cd.Tick(5f);   // cd.Remaining == 15
    /// </code></example>
    /// </summary>
    public sealed class CooldownTimer
    {
        /// <summary>Creates a ready timer.</summary>
        public CooldownTimer(float duration) => Duration = Math.Max(0f, duration);

        /// <summary>Seconds a full cooldown lasts.</summary>
        public float Duration { get; }
        /// <summary>Seconds until ready (0 when ready).</summary>
        public float Remaining { get; private set; }
        /// <summary>True when the skill can be used again.</summary>
        public bool IsReady => Remaining <= 0f;
        /// <summary>Remaining / Duration, 0 when ready (for HUD fills).</summary>
        public float Normalized => Duration > 0f ? Remaining / Duration : 0f;

        /// <summary>Begins the cooldown from full.</summary>
        public void Start() => Remaining = Duration;

        /// <summary>Counts down.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime > 0f && Remaining > 0f) Remaining = Math.Max(0f, Remaining - deltaTime);
        }

        /// <summary>Makes the skill ready at once.</summary>
        public void Reset() => Remaining = 0f;
    }

    /// <summary>Why Vanish ended.</summary>
    public enum RevealReason
    {
        /// <summary>The rogue pressed the skill again.</summary>
        Manual,
        /// <summary>The rogue attacked.</summary>
        Attacked,
        /// <summary>The rogue took loot.</summary>
        Looted,
    }

    /// <summary>
    /// The rogue's Vanish (brief Reference A): invisible with no time limit. Attacking or
    /// looting reveals the rogue and starts the cooldown; once it ends Vanish can be cast again.
    /// Pure C# so EditMode tests drive it.
    /// </summary>
    public sealed class VanishModel
    {
        /// <summary>Creates a ready Vanish with a cooldown of <paramref name="cooldown"/> seconds.</summary>
        public VanishModel(float cooldown) => Cooldown = new CooldownTimer(cooldown);

        /// <summary>The cooldown, which runs only while visible.</summary>
        public CooldownTimer Cooldown { get; }
        /// <summary>True while invisible.</summary>
        public bool IsHidden { get; private set; }
        /// <summary>Why the last Vanish ended.</summary>
        public RevealReason LastReveal { get; private set; }

        /// <summary>Goes invisible when the cooldown is over.</summary>
        /// <returns>False, with no change, while hidden already or on cooldown.</returns>
        public bool TryCast()
        {
            if (IsHidden || !Cooldown.IsReady) return false;
            IsHidden = true;
            return true;
        }

        /// <summary>Ends the invisibility and starts the cooldown.</summary>
        /// <returns>False when not hidden.</returns>
        public bool Reveal(RevealReason reason)
        {
            if (!IsHidden) return false;
            IsHidden = false;
            LastReveal = reason;
            Cooldown.Start();
            return true;
        }

        /// <summary>Advances the cooldown (it does not run while hidden).</summary>
        public void Tick(float deltaTime)
        {
            if (!IsHidden) Cooldown.Tick(deltaTime);
        }
    }

    /// <summary>The wizard's Blink distance rule.</summary>
    public static class BlinkMath
    {
        /// <summary>
        /// How far a blink actually travels: the full <paramref name="range"/> when the path is clear,
        /// else up to <paramref name="hitDistance"/> minus <paramref name="clearance"/> so the body
        /// stops short of the wall. Never negative.
        /// </summary>
        public static float Distance(float range, bool blocked, float hitDistance, float clearance)
        {
            range = Math.Max(0f, range);
            if (!blocked) return range;
            return Math.Max(0f, Math.Min(range, hitDistance - Math.Max(0f, clearance)));
        }
    }
}

using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>What a skull's whisper claims about where the true flame is.</summary>
    public enum SkullClaimKind
    {
        /// <summary>"The flame is in me."</summary>
        IsMe,
        /// <summary>"It is not in me."</summary>
        NotMe,
        /// <summary>"The flame sleeps in [subject]."</summary>
        Is,
        /// <summary>"It is not in [subject]."</summary>
        IsNot,
        /// <summary>"It lies somewhere to my left."</summary>
        LeftOfMe,
        /// <summary>"It lies somewhere to my right."</summary>
        RightOfMe,
    }

    /// <summary>One skull's whisper. Skulls stand in a row, index 0 on the left.</summary>
    public readonly struct SkullClaim
    {
        /// <summary>Creates a claim made by <paramref name="speaker"/> (about <paramref name="subject"/> where it matters).</summary>
        public SkullClaim(SkullClaimKind kind, int speaker, int subject)
        {
            Kind = kind;
            Speaker = speaker;
            Subject = subject;
        }

        public SkullClaimKind Kind { get; }
        public int Speaker { get; }
        public int Subject { get; }

        /// <summary>True when this claim holds if the flame is in skull <paramref name="target"/>.</summary>
        public bool IsTrueFor(int target)
        {
            switch (Kind)
            {
                case SkullClaimKind.IsMe: return target == Speaker;
                case SkullClaimKind.NotMe: return target != Speaker;
                case SkullClaimKind.Is: return target == Subject;
                case SkullClaimKind.IsNot: return target != Subject;
                case SkullClaimKind.LeftOfMe: return target < Speaker;
                default: return target > Speaker;
            }
        }

        /// <summary>The whisper as the player reads it.</summary>
        public string Describe(IReadOnlyList<string> names) => "\u201C" + Words(names) + "\u201D";

        private string Words(IReadOnlyList<string> names)
        {
            string subject = Subject >= 0 && Subject < names.Count ? names[Subject] : "?";
            switch (Kind)
            {
                case SkullClaimKind.IsMe: return "The flame burns in me.";
                case SkullClaimKind.NotMe: return "The flame is not in me.";
                case SkullClaimKind.Is: return $"The flame sleeps in the {subject}.";
                case SkullClaimKind.IsNot: return $"The flame is not in the {subject}.";
                case SkullClaimKind.LeftOfMe: return "It lies somewhere to my left.";
                default: return "It lies somewhere to my right.";
            }
        }
    }

    /// <summary>
    /// Ritual skulls (wizard), a truth-teller riddle: each skull whispers one claim about which
    /// skull holds the true flame, and a clue note says how many of them speak true. Exactly one
    /// skull fits. Generated riddles always have a single answer. Pure C#.
    /// <example><code>
    /// SkullRiddleModel riddle = SkullRiddleModel.Generate(new Random(seed), 4, truthful: 1);
    /// if (riddle.Choose(2) == PuzzleState.Solved) ...
    /// </code></example>
    /// </summary>
    public sealed class SkullRiddleModel
    {
        private readonly SkullClaim[] _claims;

        /// <summary>Creates a riddle from given claims; throws unless they have exactly one answer.</summary>
        public SkullRiddleModel(int skulls, int truthful, SkullClaim[] claims)
        {
            if (claims == null || claims.Length != skulls) throw new ArgumentException("One claim per skull.", nameof(claims));
            Skulls = skulls;
            Truthful = truthful;
            _claims = (SkullClaim[])claims.Clone();
            if (CountAnswers(_claims, skulls, truthful, out int target) != 1)
                throw new ArgumentException("These claims do not have exactly one answer.", nameof(claims));
            Target = target;
        }

        /// <summary>How many skulls.</summary>
        public int Skulls { get; }
        /// <summary>How many of them speak true (the clue note's number).</summary>
        public int Truthful { get; }
        /// <summary>The skull holding the true flame.</summary>
        public int Target { get; }
        /// <summary>Each skull's whisper, in skull order.</summary>
        public IReadOnlyList<SkullClaim> Claims => _claims;
        /// <summary>Working, Solved, or Failed for one call after a wrong pick.</summary>
        public PuzzleState State { get; private set; }
        /// <summary>Wrong picks so far.</summary>
        public int Mistakes { get; private set; }

        /// <summary>Places the offering in <paramref name="skull"/>.</summary>
        public PuzzleState Choose(int skull)
        {
            if (State == PuzzleState.Solved || skull < 0 || skull >= Skulls) return State;
            if (skull == Target) return State = PuzzleState.Solved;
            Mistakes++;
            return State = PuzzleState.Failed;
        }

        /// <summary>How many flame positions fit <paramref name="claims"/> with exactly <paramref name="truthful"/> true; the last one found in <paramref name="answer"/>.</summary>
        public static int CountAnswers(IReadOnlyList<SkullClaim> claims, int skulls, int truthful, out int answer)
        {
            answer = -1;
            int answers = 0;
            for (int t = 0; t < skulls; t++)
            {
                int trueCount = 0;
                foreach (SkullClaim c in claims) if (c.IsTrueFor(t)) trueCount++;
                if (trueCount != truthful) continue;
                answers++;
                answer = t;
            }
            return answers;
        }

        /// <summary>A random riddle with exactly one answer.</summary>
        public static SkullRiddleModel Generate(Random rng, int skulls, int truthful)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (skulls < 2) throw new ArgumentOutOfRangeException(nameof(skulls));
            var kinds = (SkullClaimKind[])Enum.GetValues(typeof(SkullClaimKind));
            var claims = new SkullClaim[skulls];
            for (int attempt = 0; attempt < 10000; attempt++)
            {
                for (int s = 0; s < skulls; s++)
                {
                    SkullClaimKind kind = kinds[rng.Next(kinds.Length)];
                    int subject = rng.Next(skulls - 1);
                    if (subject >= s) subject++;   // "the [subject]" is always another skull
                    claims[s] = new SkullClaim(kind, s, subject);
                }
                if (CountAnswers(claims, skulls, truthful, out _) == 1) return new SkullRiddleModel(skulls, truthful, claims);
            }
            throw new InvalidOperationException("Could not build a riddle with one answer.");
        }
    }
}

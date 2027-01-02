using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>What can be found, and what it fetches.</summary>
    public readonly struct Ware
    {
        /// <summary>A ware of this price.</summary>
        public Ware(string id, int price)
        {
            (Id, Price) = (id, price);
        }

        /// <summary>What it is.</summary>
        public string Id { get; }
        /// <summary>What it fetches, gold.</summary>
        public int Price { get; }
    }

    /// <summary>
    /// Makes things out of gold: a hoard that is worth so much holds some treasures of that worth, and the rest in coins. So what a place
    /// is worth stays as it is set, and one still has to choose what to carry. Pure; the chance comes from outside.
    /// <example><code>
    /// var things = new List&lt;string&gt;();
    /// int coins = FindRoll.Split(60, 0.5, wares, 4, () => Random.value, things);     // coins + the things' prices = 60
    /// </code></example>
    /// </summary>
    public static class FindRoll
    {
        // Nothing is picked that fetches less than this part of the whole hoard: a rich one is not full of trifles.
        private const double LeastPart = 0.1;

        /// <summary>Picks things for a part of <paramref name="worth"/> and leaves the rest in coins.</summary>
        /// <param name="worth">What the hoard is worth, gold.</param>
        /// <param name="share">The part of it to make things of, 0 to 1.</param>
        /// <param name="wares">What there is to pick from.</param>
        /// <param name="most">So many things at most.</param>
        /// <param name="next">A number from 0 up to, but not, 1, a new one each time.</param>
        /// <param name="things">Gets the ids of what was picked, added to what is in it.</param>
        /// <returns>The coins left: with the prices of the things they make up <paramref name="worth"/>.</returns>
        public static int Split(int worth, double share, IReadOnlyList<Ware> wares, int most, Func<double> next, List<string> things)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));
            if (things == null) throw new ArgumentNullException(nameof(things));
            if (worth <= 0) return 0;
            int coins = worth, toSpend = (int)Math.Floor(worth * Math.Min(1.0, Math.Max(0.0, share)));
            var fitting = new List<Ware>();
            for (int i = 0; i < most && wares != null; i++)
            {
                fitting.Clear();
                foreach (Ware w in wares)
                    if (w.Price > 0 && w.Price <= toSpend && w.Price >= worth * LeastPart) fitting.Add(w);
                if (fitting.Count == 0) break;
                Ware pick = fitting[Math.Min(fitting.Count - 1, (int)(next() * fitting.Count))];
                things.Add(pick.Id);
                toSpend -= pick.Price;
                coins -= pick.Price;
            }
            return coins;
        }
    }
}

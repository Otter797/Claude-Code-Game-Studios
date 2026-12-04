namespace Gravelight.Core
{
    /// <summary>What a free search of a barrel turns up: usually a few coins, often nothing.</summary>
    public static class BarrelLoot
    {
        /// <summary>
        /// Gold in one barrel. <paramref name="emptyRoll"/> and <paramref name="goldRoll"/> are random
        /// numbers in [0, 1): below <paramref name="emptyChance"/> the barrel is empty, otherwise the
        /// gold is spread evenly over <paramref name="min"/>..<paramref name="max"/> inclusive.
        /// </summary>
        public static int Gold(double emptyRoll, double goldRoll, float emptyChance, int min, int max)
        {
            if (emptyRoll < emptyChance) return 0;
            if (min < 0) min = 0;
            if (max < min) max = min;
            int gold = min + (int)(goldRoll * (max - min + 1));
            return gold > max ? max : gold;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Corpanimente.Rules.Core
{
    /// <summary>IRandom that repeats the same sequence for the same seed.</summary>
    public sealed class SeededRandom : IRandom
    {
        private readonly Random random;

        public int Seed { get; }

        public SeededRandom(int seed)
        {
            Seed = seed;
            random = new Random(seed);
        }

        public int Next(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive),
                    "The maximum must be greater than the minimum.");
            }

            return random.Next(minInclusive, maxExclusive);
        }

        public void Shuffle<T>(IList<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = Next(0, i + 1);

                T temp = items[i];
                items[i] = items[j];
                items[j] = temp;
            }
        }
    }
}
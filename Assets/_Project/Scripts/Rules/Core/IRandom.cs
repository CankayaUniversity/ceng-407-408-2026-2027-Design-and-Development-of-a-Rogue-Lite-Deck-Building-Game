using System.Collections.Generic;

namespace Corpanimente.Rules.Core
{
    /// <summary>The only source of randomness in Rules.</summary>
    public interface IRandom
    {
        int Next(int minInclusive, int maxExclusive);

        void Shuffle<T>(IList<T> items);
    }
}
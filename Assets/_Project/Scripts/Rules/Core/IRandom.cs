using System.Collections.Generic;

namespace Corpanimente.Rules.Core
{
    public interface IRandom
    {
        int Next(int minInclusive, int maxExclusive);

        void Shuffle<T>(IList<T> items);
    }
}
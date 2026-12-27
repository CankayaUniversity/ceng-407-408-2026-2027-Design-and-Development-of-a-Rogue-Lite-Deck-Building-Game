using System;

namespace Corpanimente.Rules.Characters
{
    /// <summary>Tracks the Nazar charges of a single enemy.</summary>
    public sealed class NazarCharges
    {
        public int Count { get; private set; }

        public void Add(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "Nazar charges cannot be negative.");
            }

            Count = checked(Count + amount);
        }
    }
}
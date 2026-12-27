using System;

namespace Corpanimente.Rules.Cards
{
    /// <summary>The growing damage of one Fibonacci card. Views can read it; only the rules change it.</summary>
    public sealed class FibonacciState
    {
        private const int FirstNumber = 1;

        private readonly int firstLimit;

        // The number after Damage. A long, because it can be too large for an int.
        private long nextNumber;

        // The damage of every attack in this turn, before other cards add to it.
        public int Damage { get; private set; }

        // Damage never grows above this number.
        public int Limit { get; private set; }

        internal FibonacciState(int limit)
        {
            if (limit < FirstNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(limit), "The limit must be at least 1.");
            }

            firstLimit = limit;
            Reset();
        }

        // Called at the end of every turn in a slot.
        internal void EndTurn()
        {
            if (nextNumber > Limit)
            {
                return;
            }

            int current = (int)nextNumber;
            nextNumber += Damage;
            Damage = current;
        }

        // The limit becomes the next Fibonacci number. Returns true when it changed.
        internal bool RaiseLimit()
        {
            long previous = FirstNumber;
            long number = FirstNumber;
            while (number <= Limit)
            {
                long sum = previous + number;
                previous = number;
                number = sum;
            }

            if (number > int.MaxValue)
            {
                return false;
            }

            Limit = (int)number;
            return true;
        }

        internal void Reset()
        {
            Damage = FirstNumber;
            nextNumber = FirstNumber;
            Limit = firstLimit;
        }
    }
}
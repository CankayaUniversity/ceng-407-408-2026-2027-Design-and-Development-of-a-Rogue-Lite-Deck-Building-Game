using System;

namespace Corpanimente.Rules.Cards
{
    /// <summary>The gear of one Engine card. Views can read it; only the rules change it.</summary>
    public sealed class EngineState
    {
        private const int FirstGear = 1;

        public int MaxGear { get; }
        public int Gear { get; private set; }

        // Before other cards add attacks.
        public int AttacksPerTurn => Gear;

        internal EngineState(int maxGear)
        {
            if (maxGear < FirstGear)
            {
                throw new ArgumentOutOfRangeException(nameof(maxGear), "The highest gear must be at least 1.");
            }

            MaxGear = maxGear;
            Gear = FirstGear;
        }

        // Returns true when the gear changed. The gear never leaves its limits,
        // even if two cards shift it in the same turn.
        internal bool Shift(int amount)
        {
            int newGear = Math.Max(FirstGear, Math.Min(MaxGear, Gear + amount));
            bool hasChanged = newGear != Gear;
            Gear = newGear;
            return hasChanged;
        }

        internal void Reset()
        {
            Gear = FirstGear;
        }
    }
}
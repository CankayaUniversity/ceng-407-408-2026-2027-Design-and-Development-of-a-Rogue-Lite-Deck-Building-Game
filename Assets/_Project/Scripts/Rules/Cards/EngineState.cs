using System;

namespace Corpanimente.Rules.Cards
{
    /// <summary>The gear and the stall of one Engine card. Views can read it; only the rules change it.</summary>
    public sealed class EngineState
    {
        private const int FirstGear = 1;

        // How many turns the two highest gears allow, and how many turns a stall takes.
        private const int HighGearTurnLimit = 3;
        private const int StallTurns = 3;

        // Turns in the two highest gears since the count started.
        private int highGearTurns;

        public int MaxGear { get; }
        public int Gear { get; private set; }

        // Turns without an attack that are left. 0 when the Engine is not stalled.
        public int StallTurnsLeft { get; private set; }
        public bool IsStalled => StallTurnsLeft > 0;

        // Before other cards add attacks.
        public int AttacksPerTurn => IsStalled ? 0 : Gear;

        private bool IsInHighGear => Gear >= MaxGear - 1;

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
        // even if two cards shift it in the same turn. A stalled Engine stays in gear 1.
        internal bool Shift(int amount)
        {
            if (IsStalled)
            {
                return false;
            }

            int newGear = Math.Max(FirstGear, Math.Min(MaxGear, Gear + amount));
            if (newGear == Gear)
            {
                return false;
            }

            bool hasShiftedUp = newGear > Gear;
            Gear = newGear;

            // Only the change from the highest gear to the one below keeps the count.
            if (hasShiftedUp || !IsInHighGear)
            {
                highGearTurns = 0;
            }

            return true;
        }

        // Called in every turn in an attack slot, after the gear was shifted and before the attacks.
        internal void BeginAttacks()
        {
            if (IsStalled || !IsInHighGear)
            {
                return;
            }

            if (highGearTurns < HighGearTurnLimit)
            {
                highGearTurns++;
                return;
            }

            Reset();
            StallTurnsLeft = StallTurns;
        }

        // Called at the end of every turn, in a slot and in the hand.
        internal void EndTurn()
        {
            if (IsStalled)
            {
                StallTurnsLeft--;
            }
        }

        // Does not end a stall. Otherwise the player could take the card out to skip it.
        internal void Reset()
        {
            Gear = FirstGear;
            highGearTurns = 0;
        }
    }
}
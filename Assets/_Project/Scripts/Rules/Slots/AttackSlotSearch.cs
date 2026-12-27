using System;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Slots
{
    /// <summary>Finds attack cards with a special state in the attack slots.</summary>
    internal static class AttackSlotSearch
    {
        // Returns the first Engine from the left, or null if there is none.
        internal static EngineState FindEngine(SlotArea slots)
        {
            return FindFirst(slots, card => card.Engine != null)?.Engine;
        }

        // Returns the first Fibonacci card from the left, or null if there is none.
        internal static FibonacciState FindFibonacci(SlotArea slots)
        {
            return FindFirst(slots, card => card.Fibonacci != null)?.Fibonacci;
        }

        private static BaseCard FindFirst(SlotArea slots, Func<BaseCard, bool> matches)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Type == SlotType.Attack && slot.Occupant is BaseCard card && matches(card))
                {
                    return card;
                }
            }

            return null;
        }
    }
}
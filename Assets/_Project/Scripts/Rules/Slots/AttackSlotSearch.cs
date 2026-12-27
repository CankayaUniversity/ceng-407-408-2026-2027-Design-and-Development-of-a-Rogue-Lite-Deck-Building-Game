using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Slots
{
    /// <summary>Finds attack cards with a special state in the attack slots.</summary>
    internal static class AttackSlotSearch
    {
        // Returns the first Engine from the left, or null if there is none.
        internal static EngineState FindEngine(SlotArea slots)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Type == SlotType.Attack && slot.Occupant is BaseCard card && card.Engine != null)
                {
                    return card.Engine;
                }
            }

            return null;
        }
    }
}
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Decides whether a card that shifts the gear can be placed now.</summary>
    internal static class GearPlacementRule
    {
        // Returns None when the card can be placed, also for a card that does not shift the gear.
        internal static RejectReason Check(CardInstance card, SlotArea slots)
        {
            int shift = GetShift(card);
            if (shift == 0)
            {
                return RejectReason.None;
            }

            EngineState engine = AttackSlotSearch.FindEngine(slots);
            if (engine != null && !CanShift(engine, shift))
            {
                return RejectReason.CardNotUsable;
            }

            return HasOppositeShift(slots, shift) ? RejectReason.CardConflict : RejectReason.None;
        }

        private static bool CanShift(EngineState engine, int shift)
        {
            // A stalled Engine stays in gear 1 until the stall ends.
            if (engine.IsStalled)
            {
                return false;
            }

            return shift > 0 ? engine.Gear < engine.MaxGear : engine.Gear > 1;
        }

        private static bool HasOppositeShift(SlotArea slots, int shift)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Occupant is FunctionalCard placed)
                {
                    int placedShift = GetShift(placed);
                    if ((shift > 0 && placedShift < 0) || (shift < 0 && placedShift > 0))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Above 0 for Gear Up, below 0 for Gear Down, 0 for every other card.
        private static int GetShift(CardInstance card)
        {
            int shift = 0;
            foreach (IEffectDefinition effect in card.Definition.Effects)
            {
                if (effect.Kind == EffectKind.ShiftGear)
                {
                    shift += effect.Amount;
                }
            }

            return shift;
        }
    }
}
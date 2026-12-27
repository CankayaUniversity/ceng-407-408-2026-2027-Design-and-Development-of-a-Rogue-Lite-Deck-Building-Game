using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Raises the armor of a card with EvenSlotsArmor while the number of functional cards is even.</summary>
    internal static class EvenSlotsArmorRule
    {
        internal static long GetArmor(BaseCard card, long armor, SlotArea slots)
        {
            int percent = GetPercent(card);
            if (percent == 0 || CountFunctionalCards(slots) % 2 != 0)
            {
                return armor;
            }

            // Round to the nearest whole number, with halves rounded up.
            return (armor * (100 + percent) + 50) / 100;
        }

        private static int GetPercent(BaseCard card)
        {
            int percent = 0;
            foreach (IEffectDefinition effect in card.Definition.Effects)
            {
                if (effect.Kind == EffectKind.EvenSlotsArmor)
                {
                    percent += effect.Amount;
                }
            }

            return percent;
        }

        private static int CountFunctionalCards(SlotArea slots)
        {
            return slots.GetCapacity(SlotType.Functional) - slots.CountEmpty(SlotType.Functional);
        }
    }
}
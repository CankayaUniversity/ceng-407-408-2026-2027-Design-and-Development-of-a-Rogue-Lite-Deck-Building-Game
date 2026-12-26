using System;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Calculates enemy damage after applying matching armor.</summary>
    public sealed class DefenseCalculator
    {
        public IEffectDefinition GetDamageEffect(
            IEffectDefinition effect,
            Character target,
            SlotArea slots)
        {
            RequireNotNull(effect, nameof(effect));
            RequireNotNull(target, nameof(target));
            RequireNotNull(slots, nameof(slots));

            if (effect.Kind != EffectKind.Damage)
            {
                throw new ArgumentException(
                    "Only a damage effect can be reduced by armor.",
                    nameof(effect));
            }

            long armor = SumArmor(effect, target, slots);

            if (armor == 0)
            {
                return effect;
            }

            long denominator = 100L + armor;

            // Round to the nearest whole number, with halves rounded up.
            int reducedDamage = (int)(
                (effect.Amount * 100L + denominator / 2) / denominator);

            return new ModifiedEffect(effect, reducedDamage);
        }

        private static long SumArmor(
            IEffectDefinition damage,
            Character target,
            SlotArea slots)
        {
            long sum = 0;

            if (damage.DamageType == null)
            {
                return sum;
            }

            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Type == SlotType.Defense
                    && slot.Occupant is BaseCard card
                    && card.Owner == target
                    && card.Definition.Category == CardCategory.Defense)
                {
                    sum += SumArmorOfCard(card, damage.DamageType);
                }
            }

            return sum;
        }

        private static long SumArmorOfCard(
            BaseCard card,
            IDamageType damageType)
        {
            long sum = 0;

            foreach (IEffectDefinition effect in card.Definition.Effects)
            {
                if (effect.Kind == EffectKind.Armor
                    && effect.DamageType != null
                    && effect.DamageType.Id == damageType.Id
                    && effect.Amount > 0)
                {
                    sum += effect.Amount;
                }
            }

            return sum;
        }

        private static void RequireNotNull(
            object argument,
            string parameterName)
        {
            if (argument == null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }
    }
}
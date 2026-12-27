using System;
using System.Collections.Generic;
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
            SlotArea slots,
            IReadOnlyList<Enemy> enemies = null)
        {
            RequireDamage(effect);
            RequireNotNull(target, nameof(target));
            RequireNotNull(slots, nameof(slots));

            long armor = 0;
            foreach (BaseCard card in FindProtectingCards(effect.DamageType, target, slots))
            {
                long cardArmor = SumArmorOfCard(card, effect.DamageType);
                armor += EvenSlotsArmorRule.GetArmor(card, cardArmor, slots);
                armor = checked(armor + NazarArmorBonus.Calculate(card, enemies));
            }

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

        // The defense cards whose armor counts against this damage, from left to right.
        public IReadOnlyList<BaseCard> GetProtectingCards(
            IEffectDefinition effect,
            Character target,
            SlotArea slots)
        {
            RequireDamage(effect);
            RequireNotNull(target, nameof(target));
            RequireNotNull(slots, nameof(slots));

            return FindProtectingCards(effect.DamageType, target, slots);
        }

        private static List<BaseCard> FindProtectingCards(
            IDamageType damageType,
            Character target,
            SlotArea slots)
        {
            var cards = new List<BaseCard>();

            if (damageType == null)
            {
                return cards;
            }

            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Type == SlotType.Defense
                    && slot.Occupant is BaseCard card
                    && card.Owner == target
                    && card.Definition.Category == CardCategory.Defense
                    && SumArmorOfCard(card, damageType) > 0)
                {
                    cards.Add(card);
                }
            }

            return cards;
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

        private static void RequireDamage(IEffectDefinition effect)
        {
            RequireNotNull(effect, nameof(effect));

            if (effect.Kind != EffectKind.Damage)
            {
                throw new ArgumentException(
                    "Only a damage effect can be reduced by armor.",
                    nameof(effect));
            }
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
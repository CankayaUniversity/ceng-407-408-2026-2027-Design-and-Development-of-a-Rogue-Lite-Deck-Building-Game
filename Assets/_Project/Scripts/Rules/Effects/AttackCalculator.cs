using System;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Works out how often an attack card hits and with how much damage.</summary>
    public sealed class AttackCalculator
    {
        public int GetAttackCount(BaseCard attack, SlotArea slots)
        {
            RequireNotNull(attack, nameof(attack));
            RequireNotNull(slots, nameof(slots));

            return attack.Properties.Get(PropertyKey.AttacksPerTurn)
                + SumModifiers(EffectKind.AddAttacks, attack, slots);
        }

        public IEffectDefinition GetDamageEffect(IEffectDefinition effect, BaseCard attack, SlotArea slots)
        {
            RequireNotNull(effect, nameof(effect));
            RequireNotNull(attack, nameof(attack));
            RequireNotNull(slots, nameof(slots));

            if (effect.Kind != EffectKind.Damage)
            {
                throw new ArgumentException("Only a damage effect can get added damage.", nameof(effect));
            }

            return new ModifiedEffect(effect, effect.Amount + SumModifiers(EffectKind.AddDamage, attack, slots));
        }

        // The sum is worked out again on every call. Nothing is stored on a card,
        // so nothing has to be undone when a functional card ends.
        private static int SumModifiers(EffectKind kind, BaseCard attack, SlotArea slots)
        {
            int sum = 0;

            // SlotArea keeps the slots in order, so functional cards are read from left to right.
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Occupant is FunctionalCard functional && functional.IsActive)
                {
                    sum += SumModifiersOfCard(kind, functional, attack);
                }
            }

            return sum;
        }

        private static int SumModifiersOfCard(EffectKind kind, FunctionalCard functional, BaseCard attack)
        {
            int sum = 0;
            foreach (IEffectDefinition effect in functional.Definition.Effects)
            {
                if (effect.Kind == kind && IsInScope(effect.Scope, functional, attack))
                {
                    sum += effect.Amount;
                }
            }

            return sum;
        }

        private static bool IsInScope(ModifierScope scope, FunctionalCard functional, BaseCard attack)
        {
            return scope == ModifierScope.AllAttackCards
                || (scope == ModifierScope.OwnerAttackCards && functional.Owner == attack.Owner);
        }

        private static void RequireNotNull(object argument, string parameterName)
        {
            if (argument == null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }
    }
}